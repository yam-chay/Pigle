using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Piglings.Simulation
{
    /// <summary>What can be pointed at in the barn room. Append only (MaterialsPileView saves one as a number).</summary>
    public enum BarnSpot { None, Materials, PegShelf, Stones, Pig, Cord, Tips }

    /// <summary>
    /// The barn room's input (M10.F; every spot since #107): hovering a spot leans the camera toward it, clicking it opens
    /// its picker — the materials pile → the Tower (slice placement), the peg shelf → the peg picker, the stone pile → the
    /// main-weapon picker, the cord with the small moon → the sky (#148; the pig only hops). Only in the BarnRoom state, never while the camera moves, never
    /// through a UI button. The way back and the keys are WorldTouch's.
    /// The hit areas are the art's bounds (BarnBounds) — no colliders, so nothing in the physics ever meets them.
    /// The materials pile keeps its single Renderer (as wired since M10.F); the other spots take a root, because the
    /// pegboard, the rug's stones and the pig are drawn by many renderers.
    /// Views (lift, glow, sparkles) read Hovered; HoverStarted is the sound hook.
    /// </summary>
    public sealed class BarnInteraction : MonoBehaviour
    {
        [SerializeField] private NightFlow flow;
        [SerializeField] private CameraDirector director;
        [SerializeField] private Camera cam;
        [Tooltip("The materials pile's sprite: its bounds are what can be hovered and clicked.")]
        [SerializeField] private Renderer materials;
        [Tooltip("The pegboard (#107): every sprite under it counts. Empty = not clickable.")]
        [SerializeField] private Transform pegShelf;
        [Tooltip("The stone pile on the rug (#107): every sprite under it counts — the stones are spawned at start. Empty = not clickable.")]
        [SerializeField] private Transform stones;
        [Tooltip("The barn room's pig: every sprite under it counts. He only answers. Empty = not clickable.")]
        [SerializeField] private Transform pig;
        [Tooltip("The cord with the small moon (#148 → the sky): every sprite under it counts, so its glow is not under it. Empty = not clickable.")]
        [SerializeField] private Transform cord;
        [Tooltip("The TIPS sign (#162): every sprite under it counts. Touching it turns the little tags on and off. Empty = not clickable.")]
        [SerializeField] private Transform tips;
        [Tooltip("The cord is thin: its hit area grows this much on every side (world units), for a finger.")]
        [SerializeField, Min(0f)] private float cordPadding = 0.05f;
        [Tooltip("Grows (or shrinks, if negative) the hit area beyond the sprite's bounds, in world units.")]
        [SerializeField] private float hitPadding = 0f;

        [Header("Camera nudge on hover")]
        [Tooltip("How far the camera leans toward the hovered thing: a fraction of the way from the frame's centre to it.")]
        [SerializeField, Range(0f, 0.5f)] private float leanToward = 0.05f;
        [Tooltip("How much closer it zooms (0.05 = 5%).")]
        [SerializeField, Range(0f, 0.3f)] private float zoomIn = 0.05f;

        // The spots' bounds, read when the barn room is entered (the rug's stones exist by then) — not every frame.
        private Bounds _pegShelf, _stones, _pig, _cord, _tips;
        private bool _hasPegShelf, _hasStones, _hasPig, _hasCord, _hasTips, _measured;
        private BarnSpot _fingerOn;      // where a finger came down: it opens as it lifts, so it can also rest there for a tag (#162)

        public BarnSpot Hovered { get; private set; }
        /// <summary>The player is in the barn room, so its things can be pointed at (their idle glow means "click me").</summary>
        public bool InRoom => flow == null || flow.State == FlowState.BarnRoom;

        /// <summary>The one spot that glows by itself (#190): the cord, until it was pulled for the first time. None = all of them do. The others still
        /// answer a hand.</summary>
        public BarnSpot OnlyGlows { get; set; }
        /// <summary>This spot glows by itself now.</summary>
        public bool Glows(BarnSpot spot) => InRoom && (OnlyGlows == BarnSpot.None || OnlyGlows == spot);

        /// <summary>The pointer started hovering a spot (the material sound plays here, later).</summary>
        public event System.Action<BarnSpot> HoverStarted;
        /// <summary>A spot was pressed: its view answers (the pig hops, the cord is pulled).</summary>
        public event System.Action<BarnSpot> Touched;
        /// <summary>The player pressed where there's nothing: everything that can be touched answers (#148).</summary>
        public event System.Action EmptyTouched;

        private void Update()
        {
            // Measure once per visit to the barn room: the pieces don't move while it's showing.
            bool inRoom = flow != null && flow.State == FlowState.BarnRoom;
            if (!inRoom) _measured = false;
            else if (!_measured && !flow.CameraMoving) Measure();

            var was = Hovered;
            Hovered = PointedAt(out var pointer);
            if (Hovered != was)
            {
                if (Hovered != BarnSpot.None) HoverStarted?.Invoke(Hovered);
                Lean(Hovered);
            }
            bool finger = pointer is Touchscreen;
            if (finger && pointer.press.wasPressedThisFrame) _fingerOn = Hovered;
            bool chosen = Hovered != BarnSpot.None && (finger ? pointer.press.wasReleasedThisFrame && _fingerOn == Hovered : pointer.press.wasPressedThisFrame);
            if (chosen)
            {
                var spot = Hovered;
                Hovered = BarnSpot.None;
                Touched?.Invoke(spot);
                flow.OpenSpot(spot);   // the camera's move eases the nudge out
            }
            else if (Hovered == BarnSpot.None && CanPoint && !OverUi && Pointer.current.press.wasPressedThisFrame) EmptyTouched?.Invoke();
        }

        private void Measure()
        {
            _measured = true;
            _hasPegShelf = BarnBounds.TryOf(pegShelf, out _pegShelf);
            _hasStones = BarnBounds.TryOf(stones, out _stones);
            _hasPig = BarnBounds.TryOf(pig, out _pig);
            _hasCord = BarnBounds.TryOf(cord, out _cord);
            _hasTips = BarnBounds.TryOf(tips, out _tips);
        }

        private bool CanPoint => flow != null && flow.State == FlowState.BarnRoom && !flow.CameraMoving && !flow.GameplayInputBlocked
                                 && cam != null && Pointer.current != null;
        private static bool OverUi => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        private BarnSpot PointedAt(out Pointer pointer)
        {
            pointer = Pointer.current;
            if (!CanPoint || OverUi) return BarnSpot.None;
            Vector2 world = cam.ScreenToWorldPoint(pointer.position.ReadValue());
            if (_hasTips && BarnBounds.Contains(_tips, world, hitPadding)) return BarnSpot.Tips;
            if (_hasCord && flow.HasSpot(BarnSpot.Cord) && BarnBounds.Contains(_cord, world, cordPadding)) return BarnSpot.Cord;
            // The pig sits in front of everything, so it wins an overlap.
            if (_hasPig && flow.HasSpot(BarnSpot.Pig) && BarnBounds.Contains(_pig, world, hitPadding)) return BarnSpot.Pig;
            // The stones stand in front of the materials (#147), so they win where the two overlap.
            if (_hasStones && flow.HasSpot(BarnSpot.Stones) && BarnBounds.Contains(_stones, world, hitPadding)) return BarnSpot.Stones;
            if (materials != null && BarnBounds.Contains(materials.bounds, world, hitPadding)) return BarnSpot.Materials;
            if (_hasPegShelf && flow.HasSpot(BarnSpot.PegShelf) && BarnBounds.Contains(_pegShelf, world, hitPadding)) return BarnSpot.PegShelf;
            return BarnSpot.None;
        }

        /// <summary>Where a spot is drawn (for its hover view). False if it isn't wired or nothing is drawn.</summary>
        public bool TryBoundsOf(BarnSpot spot, out Bounds bounds)
        {
            switch (spot)
            {
                case BarnSpot.Materials:
                    bounds = materials != null ? materials.bounds : default;
                    return materials != null;
                case BarnSpot.PegShelf: bounds = _pegShelf; return _hasPegShelf;
                case BarnSpot.Stones: bounds = _stones; return _hasStones;
                case BarnSpot.Pig: bounds = _pig; return _hasPig;
                case BarnSpot.Cord: bounds = _cord; return _hasCord;
                case BarnSpot.Tips: bounds = _tips; return _hasTips;
                default: bounds = default; return false;
            }
        }

        // Lean toward what's hovered (a small pan + zoom); back to the plain frame when nothing is.
        private void Lean(BarnSpot spot)
        {
            if (director == null) return;
            if (spot == BarnSpot.None || !TryBoundsOf(spot, out var b)) { director.Nudge(Vector2.zero, 0f); return; }
            Vector2 toward = (Vector2)b.center - (Vector2)cam.transform.position;
            director.Nudge(toward * leanToward, zoomIn);
        }
    }
}
