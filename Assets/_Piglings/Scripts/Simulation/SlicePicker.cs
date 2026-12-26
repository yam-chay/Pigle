using System.Collections.Generic;
using Piglings.Definitions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Piglings.Simulation
{
    /// <summary>
    /// Slice placement in the day phase (M10.F, the Tower frame), by hand:
    ///  - hover a slice of the tower: it jiggles;
    ///  - drag it out and drop it on another slot: the two trade places;
    ///  - drag a slice from the hoist beside the tower (SliceHoist, #153) onto a slot: that slot becomes it, and the slice that was there falls
    ///    into the hoist's crate, from where it can be dragged back;
    ///  - drop anywhere else: it slides back. The tower is always whole (SliceDrag.Resolve), so there's never a gap.
    /// Every change rebuilds the tower and saves it as the player's tower (NightSession.SetSlice / SwapSlices). The hoist
    /// holds the Campaign's owned slices; ones not unlocked yet hang below them, dimmed under a lock, and can't be picked (R3).
    /// NightFlow starts it (Begin, once the camera has reached the Tower frame) and stops it (End, when the Tower state is
    /// left): the flow knows WHEN, this component owns HOW (all its settings are its own). Never through a UI button.
    ///
    /// The slices that move are the tower's own looks (TowerBuilder.SliceLook, holds included) — before the night begins
    /// nothing physical runs, and every look is put back exactly (TowerBuilder.ResetSlice) when placement ends. What hangs,
    /// falls and lies in the crate is the hoist's. Simulation: it's the input and it moves scene objects.
    /// </summary>
    public sealed class SlicePicker : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private Camera cam;
        [Tooltip("How far from the tower's centre a slice can be grabbed or dropped on (the narrow barn is 6 wide; a wider one adds its own).")]
        [SerializeField, Min(0.1f)] private float slotHalfWidth = 2.6f;

        [Header("Hover jiggle")]
        [SerializeField, Min(0f)] private float jiggleDegrees = 2.5f;
        [SerializeField, Min(0f)] private float jiggleHz = 4f;
        [Tooltip("Seconds to ease into and out of the jiggle.")]
        [SerializeField, Min(0.01f)] private float jiggleEase = 0.1f;
        [Tooltip("A dropped slice wobbles harder for this long.")]
        [SerializeField, Min(0.01f)] private float landSeconds = 0.4f;
        [SerializeField, Min(0f)] private float landDegrees = 6f;

        [Header("Drag")]
        [Tooltip("World units the pointer moves before a press becomes a drag.")]
        [SerializeField, Min(0f)] private float dragThreshold = 0.1f;
        [Tooltip("Degrees of tilt per unit/second of sideways speed while dragging (it leans into the motion).")]
        [SerializeField, Min(0f)] private float dragTilt = 2f;
        [SerializeField, Min(0.01f)] private float returnSeconds = 0.18f;

        [Header("The slices to choose from")]
        [Tooltip("The hoist beside the tower (#153, made by Piglings ▸ Barn ▸ Set up the hoist). Empty = the tower's slices can only trade places.")]
        [SerializeField] private SliceHoist hoist;

        /// <summary>Placing now: NightFlow began it and hasn't ended it.</summary>
        public bool IsPlacing { get; private set; }

        /// <summary>NightFlow: the camera has reached the Tower frame — slices can be picked.</summary>
        public void Begin() => IsPlacing = true;

        /// <summary>NightFlow: leaving the Tower state — every slice goes back exactly, the hoist goes in.</summary>
        public void End()
        {
            IsPlacing = false;
            StopPlacing(session != null ? session.Tower : null);
        }

        /// <summary>The tower slot under the pointer (bottom = 0), -1 = none or not placing now.</summary>
        public int HoveredSlice { get; private set; } = -1;

        /// <summary>A slot changed (its index): the sound hook.</summary>
        public event System.Action<int> SliceChanged;

        private HoistPiece _ghost;               // the hoist's slice in the hand
        private WallSliceDefinition _held;
        private float _ghostScale;
        private bool _warnedNoHoist;
        private float[] _jiggle = new float[0];  // 0..1 per slot, eased
        private float[] _landedAt = new float[0];

        private bool _pending, _dragging, _fromRope;
        private int _fromSlot = -1, _fromHoist = -1, _target = -1;
        private Vector2 _pressPoint;
        private Vector3 _grabOffset;
        private float _tilt, _lastX;
        private SortingGroup _lifted;            // raises the dragged slice (and its holds) above the others

        private int _returning = -1;             // a slot sliding home after a drop that changed nothing
        private Vector3 _returnFrom;
        private Quaternion _returnFromRotation;
        private float _returnT;

        private bool _posed;                     // something was moved, and must be put back when placement ends

        private void Update()
        {
            var tower = session != null ? session.Tower : null;
            bool active = IsPlacing && session.CanEditTower && !session.GameplayInputBlocked && cam != null && tower != null;
            if (!active) { StopPlacing(tower); return; }

            EnsureSlots();
            OpenHoist();

            var pointer = Pointer.current;
            if (pointer == null) return;
            Vector2 world = cam.ScreenToWorldPoint(pointer.position.ReadValue());
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            HoveredSlice = overUi ? -1 : tower.SliceAt(world, slotHalfWidth + tower.Width.Grow);
            int hung = overUi || _dragging || hoist == null ? -1 : hoist.PieceAt(world);
            if (hoist != null) hoist.Hand(hung, world);

            // Press: a hanging slice starts dragging at once; a tower slice waits for the pointer to move.
            if (!_pending && !_dragging && pointer.press.wasPressedThisFrame && !overUi)
            {
                if (hung >= 0) BeginHoistDrag(hung, world);
                else if (HoveredSlice >= 0)
                {
                    _pending = true;
                    _fromSlot = HoveredSlice;
                    _pressPoint = world;
                    _grabOffset = tower.SliceLook(_fromSlot).transform.position - (Vector3)world;
                }
            }
            if (_pending)
            {
                if (!pointer.press.isPressed) { _pending = false; Land(_fromSlot); }   // a click: a little wobble, nothing moves
                else if (SliceDrag.IsDrag(world.x - _pressPoint.x, world.y - _pressPoint.y, dragThreshold)) BeginTowerDrag(tower, world);
            }
            if (_dragging)
            {
                _target = HoveredSlice;
                Drag(tower, world);
                if (!pointer.press.isPressed) Drop(tower, world);
            }

            Animate(tower);
        }

        // ---------- dragging ----------

        private void BeginHoistDrag(int piece, Vector2 world)
        {
            _held = hoist.SliceOf(piece);
            if (_held == null) return;
            _dragging = true;
            _fromRope = true;
            _fromHoist = piece;
            _fromSlot = -1;
            _ghostScale = hoist.Take(piece);
            // As wide as the slot it is for, and held by its middle.
            _ghost = hoist.NewPiece(_held);
            _grabOffset = Vector3.zero;
            _ghost.Place(world, 0f, _ghostScale);
            _lastX = world.x;
            _posed = true;
        }

        private void DropGhost()
        {
            if (_ghost != null && _ghost.Root != null) Destroy(_ghost.Root.gameObject);
            _ghost = null;
            _held = null;
        }

        private void BeginTowerDrag(TowerBuilder tower, Vector2 world)
        {
            _pending = false;
            _dragging = true;
            _fromRope = false;
            // A slice still sliding home lands now: one lifted slice at a time.
            if (_returning >= 0) { tower.ResetSlice(_returning); _returning = -1; }
            Unlift();
            var look = tower.SliceLook(_fromSlot);
            _lifted = look.gameObject.AddComponent<SortingGroup>();
            _lifted.sortingLayerID = look.sortingLayerID;
            _lifted.sortingOrder = look.sortingOrder + 100;
            _lastX = world.x;
            _posed = true;
        }

        private void Drag(TowerBuilder tower, Vector2 world)
        {
            // Lean into the motion: tilt follows the sideways speed, settling when the pointer stops.
            float speed = Time.deltaTime > 0f ? (world.x - _lastX) / Time.deltaTime : 0f;
            _lastX = world.x;
            _tilt = Mathf.Lerp(_tilt, Mathf.Clamp(-speed * dragTilt, -12f, 12f), 1f - Mathf.Exp(-12f * Time.deltaTime));
            if (_fromRope)
            {
                // It grows to its real size in the hand, in a blink.
                _ghostScale = Mathf.Lerp(_ghostScale, 1f, 1f - Mathf.Exp(-30f * Time.deltaTime));
                if (_ghost != null) _ghost.Place(world, _tilt, _ghostScale);
                return;
            }
            var look = tower.SliceLook(_fromSlot);
            if (look != null) look.transform.SetPositionAndRotation((Vector3)world + _grabOffset, Quaternion.Euler(0f, 0f, _tilt));
        }

        private void Drop(TowerBuilder tower, Vector2 world)
        {
            _dragging = false;
            float tilt = _tilt;
            _tilt = 0f;
            var kind = SliceDrag.Resolve(_fromRope, _fromSlot, _target);
            bool changed = false;
            var old = _target >= 0 && _target < session.TowerSlices.Count ? session.TowerSlices[_target] : null;   // read now: the tower is built again
            if (kind == SliceDropKind.Replace && _held != null) changed = session.SetSlice(_target, _held);
            else if (kind == SliceDropKind.Swap) changed = session.SwapSlices(_fromSlot, _target);

            if (_fromRope && hoist != null)
            {
                if (!changed) hoist.Return(_fromHoist, _held, world, tilt);
                else
                {
                    hoist.Placed(_fromHoist);
                    hoist.Knock(old, tower.SliceHome(_target) + new Vector3(0f, tower.SliceHeight / 2f, 0f));
                }
            }
            DropGhost();
            if (changed)
            {
                // The tower was rebuilt: new looks at home (the dragged one, and its SortingGroup, went with the old ones).
                _lifted = null;
                Land(_target);
                if (kind == SliceDropKind.Swap) Land(_fromSlot);
                SliceChanged?.Invoke(_target);
                if (kind == SliceDropKind.Swap) SliceChanged?.Invoke(_fromSlot);
            }
            else if (!_fromRope) StartReturn(tower, _fromSlot);
            _fromSlot = _fromHoist = _target = -1;
        }

        private void StartReturn(TowerBuilder tower, int slot)
        {
            var look = tower.SliceLook(slot);
            if (look == null) return;
            _returning = slot;
            _returnFrom = look.transform.position;
            _returnFromRotation = look.transform.rotation;
            _returnT = 0f;
        }

        private void Land(int slot)
        {
            if (slot >= 0 && slot < _landedAt.Length) _landedAt[slot] = Time.time;
        }

        // ---------- every frame: jiggles, the slide home ----------

        private void Animate(TowerBuilder tower)
        {
            float ease = 1f - Mathf.Exp(-Time.deltaTime / jiggleEase);
            for (int i = 0; i < _jiggle.Length; i++)
            {
                bool dragged = _dragging && !_fromRope && i == _fromSlot;
                if (dragged) continue;
                var look = tower.SliceLook(i);
                if (look == null) continue;

                if (i == _returning)
                {
                    _returnT += Time.deltaTime / returnSeconds;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_returnT));
                    look.transform.position = Vector3.Lerp(_returnFrom, tower.SliceHome(i), t);
                    look.transform.rotation = Quaternion.Slerp(_returnFromRotation, Quaternion.identity, t);
                    if (_returnT >= 1f) { _returning = -1; Unlift(); tower.ResetSlice(i); Land(i); }
                    continue;
                }

                // Hovered (or the slot a dragged slice would land on) jiggles; a fresh landing wobbles harder.
                bool wanted = _dragging ? i == _target : i == HoveredSlice;
                _jiggle[i] = Mathf.Lerp(_jiggle[i], wanted ? 1f : 0f, ease);
                float landed = Mathf.Clamp01(1f - (Time.time - _landedAt[i]) / landSeconds);
                float angle = SliceDrag.Jiggle(Time.time + i * 0.37f, jiggleDegrees, jiggleHz) * _jiggle[i]
                              + SliceDrag.Jiggle(Time.time, landDegrees, jiggleHz * 1.5f) * landed * landed;
                Pose(tower, i, angle);
            }
        }

        // Rotates slice i about its centre (its pivot is the bottom edge), so the jiggle wobbles in place.
        private void Pose(TowerBuilder tower, int i, float angle)
        {
            _posed = true;
            var look = tower.SliceLook(i);
            var home = tower.SliceHome(i);
            var centre = home + new Vector3(0f, tower.SliceHeight / 2f, 0f);
            var rotation = Quaternion.Euler(0f, 0f, angle);
            look.transform.SetPositionAndRotation(centre + rotation * (home - centre), rotation);
        }

        private void EnsureSlots()
        {
            int n = session.TowerSlices.Count;
            if (_jiggle.Length == n) return;
            _jiggle = new float[n];
            _landedAt = new float[n];
            for (int i = 0; i < n; i++) _landedAt[i] = float.NegativeInfinity;
        }

        private void OpenHoist()
        {
            if (hoist != null) { hoist.Open(session, cam); return; }
            if (_warnedNoHoist) return;
            _warnedNoHoist = true;
            Debug.LogWarning("SlicePicker: no hoist, so there are no slices to choose from. Run Piglings ▸ Barn ▸ Set up the hoist.", this);
        }

        // ---------- leaving placement: everything back exactly ----------

        private void StopPlacing(TowerBuilder tower)
        {
            HoveredSlice = -1;
            if (_dragging && _fromRope && _ghost != null && hoist != null) hoist.Return(_fromHoist, _held, _ghost.Root.position, _tilt);
            DropGhost();
            if (hoist != null) hoist.Close();
            if (!_posed && !_dragging && !_pending) return;
            _pending = _dragging = false;
            _returning = -1;
            _fromSlot = _fromHoist = _target = -1;
            Unlift();
            if (tower != null) for (int i = 0; i < session.TowerSlices.Count; i++) tower.ResetSlice(i);
            for (int i = 0; i < _jiggle.Length; i++) _jiggle[i] = 0f;
            _posed = false;
        }

        private void Unlift()
        {
            if (_lifted != null) Destroy(_lifted);
            _lifted = null;
        }
    }
}
