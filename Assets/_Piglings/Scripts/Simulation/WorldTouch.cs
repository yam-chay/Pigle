using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Piglings.Simulation
{
    /// <summary>A floating arrow, as the view draws it: where (world), which way it points, how big (world units), and whether it's under the hand.</summary>
    public struct WayArrow
    {
        public bool Shown, Hovered, Pressed;
        public Vector2 At;
        public bool Up;
        public float Size;
    }

    /// <summary>
    /// The way on and the way home, without buttons (#148): the floating arrow and the keys.
    ///  - The arrow is always there only in a close-up (the drum, the tower, the oak; the stones hang their own), and leads back. Elsewhere it waits until
    ///    nobody has touched anything for a while, then points at the thing itself: the cord in the barn, the moon in the sky.
    ///  - Esc goes toward the barn. Enter goes forward: it pulls the cord, and held down it holds the moon. Left and right move the moon.
    ///  - After the night a touch goes on to the next step, up to the night's summary (#154); there the barn is touched to go in. After a loss the
    ///    moon is touched to try again at any moment (a tap: this one is no accident), with a small arrow on the barn for going home.
    /// What each state allows is FlowSteps'. Simulation, because a press changes what's running; FloatingArrowView draws it.
    /// </summary>
    public sealed class WorldTouch : MonoBehaviour
    {
        [SerializeField] private NightFlow flow;
        [SerializeField] private BarnInteraction interaction;
        [SerializeField] private NightMoon moon;
        [SerializeField] private Camera cam;
        [Tooltip("The stone choice (#159): Esc closes its open pile first. Empty = Esc goes home at once.")]
        [SerializeField] private StoneChoice stones;
        [Tooltip("The oak (#164): Esc puts away what is looked at first. Empty = Esc goes back at once.")]
        [SerializeField] private OakGarden oak;
        [Tooltip("The wolf's tree (#164): the same.")]
        [SerializeField] private WolfGarden wolfTree;

        [Header("The arrow")]
        [Tooltip("Where nothing was touched for this long (seconds), the arrow comes. In a close-up it's always there.")]
        [SerializeField, Min(0f)] private float arrowAfterSeconds = 5f;
        [Tooltip("Its height, as a share of the picture's.")]
        [SerializeField, Range(0.02f, 0.3f)] private float arrowHeight = 0.095f;
        [Tooltip("Where it stands in a close-up, as shares of the picture (0, 0 = the bottom left): at the drum, at the tower. (The stones have a hanging arrow of their own, #159.)")]
        [SerializeField] private Vector2 atDrum = new Vector2(0.5f, 0.055f);
        [SerializeField] private Vector2 atTower = new Vector2(0.5f, 0.085f);
        [Tooltip("The same at the oak, on the barn's side: back to the night map.")]
        [SerializeField] private Vector2 atOak = new Vector2(0.95f, 0.085f);
        [Tooltip("The same at the wolf's tree, on the barn's side.")]
        [SerializeField] private Vector2 atWolfTree = new Vector2(0.05f, 0.085f);

        [Header("After the night (#148)")]
        [Tooltip("A lost night's small arrow over the barn's doors: its size × the other's.")]
        [SerializeField, Range(0.2f, 1f)] private float smallArrow = 0.7f;
        [Tooltip("Touches this soon after a step has begun don't count: they were meant for the one before (seconds).")]
        [SerializeField, Min(0f)] private float lateTouchSeconds = 0.4f;
        [Tooltip("The barn's half width with its roof, and how far the roof reaches over the top floor (world units).")]
        [SerializeField, Min(0f)] private float barnHalfWidth = 3f;
        [SerializeField, Min(0f)] private float roofHeight = 3.3f;
        [SerializeField] private TowerBuilder tower;

        private float _quietSince;
        private FlowState _state;
        private bool _pressedArrow, _enterIsMine;
        private WayArrow _arrow, _small;
        private Thing _pressed;

        private enum Thing { None, Moon, Barn }

        /// <summary>The arrow this frame.</summary>
        public WayArrow Arrow => _arrow;
        /// <summary>The small one: home, after a loss.</summary>
        public WayArrow SmallArrow => _small;

        /// <summary>
        /// Set by the view that draws the night's moon (HourStarsView): where it is (world x, y) and its radius (z). Simulation can't read
        /// Presentation, so the view answers. Nobody set it = it can't be touched (Enter still tries again).
        /// </summary>
        public System.Func<Vector3> NightMoon { get; set; }

        /// <summary>
        /// Set by the view that hangs a tag under the moon (WayTags, #181): half its width, and how far under the moon's middle it reaches (world units).
        /// The arrow comes under it, and after a loss a touch on it is a touch on the moon. Zero = no tag.
        /// </summary>
        public Vector2 TagUnderMoon { get; set; }
        /// <summary>The same for the tag over the barn's doors: its top (world y). 0 = no tag.</summary>
        public float TagOverDoors { get; set; }

        /// <summary>A lesson shows the way (LessonGuide, #190): the arrow comes at once, without waiting for a quiet moment.</summary>
        public bool ArrowAtOnce { get; set; }
        /// <summary>What the lesson points at in the barn room or on the night map (world), instead of the way on. Null = the way on, as always.</summary>
        public Bounds? LessonAt { get; set; }
        /// <summary>Set by the view that hangs the lesson's tag on it: the tag's top (world y), so the arrow stands past it. 0 = it isn't over the thing.</summary>
        public float LessonTagTop { get; set; }

        /// <summary>The hand is on the night's moon, or over it.</summary>
        public bool OnNightMoon { get; private set; }

        private void OnEnable() { if (interaction != null) interaction.EmptyTouched += CallArrow; }
        private void OnDisable() { if (interaction != null) interaction.EmptyTouched -= CallArrow; }

        // A press on nothing asks "what now?": the arrow doesn't wait any longer.
        private void CallArrow() => _quietSince = Time.unscaledTime - arrowAfterSeconds;

        private void Update()
        {
            if (flow == null || cam == null) return;
            if (flow.State != _state) { _state = flow.State; _quietSince = Time.unscaledTime; _pressedArrow = false; _enterIsMine = false; _pressed = Thing.None; }
            var pointer = Pointer.current;
            bool blocked = flow.GameplayInputBlocked;
            if (pointer != null && pointer.press.wasPressedThisFrame) _quietSince = Time.unscaledTime;
            if (!blocked) Keys();
            if (moon != null && moon.Moving) _quietSince = Time.unscaledTime;

            PlaceArrow();
            OnNightMoon = false;
            if (!blocked && pointer != null && FlowSteps.IsAfterNight(flow.State)) { AfterNight(pointer); return; }
            _arrow.Hovered = _arrow.Pressed = false;
            if (blocked || pointer == null || !_arrow.Shown) { _pressedArrow = false; return; }

            Vector2 point = cam.ScreenToWorldPoint(pointer.position.ReadValue());
            bool on = (point - _arrow.At).magnitude < _arrow.Size * 0.75f && !(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());
            // Only the arrow of a close-up is pressed. The others point at a thing, and the thing is right there.
            if (!FlowSteps.IsCloseUp(flow.State)) return;
            if (pointer.press.wasPressedThisFrame) _pressedArrow = on;
            _arrow.Hovered = on;
            _arrow.Pressed = _pressedArrow && pointer.press.isPressed;
            if (!pointer.press.wasReleasedThisFrame) return;
            bool go = _pressedArrow && on;
            _pressedArrow = false;
            if (go) flow.BackToBarn();
        }

        // ---------- after the night ----------

        private void AfterNight(Pointer pointer)
        {
            bool pressed = pointer.press.wasPressedThisFrame && flow.StateSeconds >= lateTouchSeconds;
            Vector2 point = cam.ScreenToWorldPoint(pointer.position.ReadValue());
            var on = ThingAt(point);
            OnNightMoon = on == Thing.Moon && flow.CanTryAgain;
            if (pressed)
            {
                _pressed = OnNightMoon || flow.CanGoIn ? on : Thing.None;
                if (!OnNightMoon && !flow.CanGoIn) flow.Skip();      // the next step, or the whole page at once
                else if (on == Thing.None) CallArrow();
            }
            if (!pointer.press.wasReleasedThisFrame) return;
            var chosen = _pressed == on ? on : Thing.None;
            _pressed = Thing.None;
            if (chosen == Thing.Moon) flow.TryAgain();
            else if (chosen == Thing.Barn) flow.GoHome();
        }

        private Thing ThingAt(Vector2 point)
        {
            if (flow.Lost && NightMoon != null)
            {
                Vector3 m = NightMoon();
                // Never smaller than a finger: about a twelfth of the picture.
                if ((point - new Vector2(m.x, m.y)).magnitude < Mathf.Max(m.z * 1.4f, cam.orthographicSize * 0.16f)) return Thing.Moon;
                if (Mathf.Abs(point.x - m.x) < TagUnderMoon.x && point.y < m.y && point.y > m.y - TagUnderMoon.y) return Thing.Moon;
            }
            bool barn = tower != null && Mathf.Abs(point.x - tower.CentreX) < barnHalfWidth + tower.Width.Grow && point.y > 0f && point.y < tower.TopY + roofHeight;
            return barn ? Thing.Barn : Thing.None;
        }

        // ---------- the keys ----------

        private void Keys()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.anyKey.wasPressedThisFrame) _quietSince = Time.unscaledTime;
            bool after = FlowSteps.IsAfterNight(flow.State);
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (!after) { if ((stones == null || !stones.Back()) && (oak == null || !oak.Back()) && (wolfTree == null || !wolfTree.Back())) flow.BackToBarn(); }
                else if (flow.CanGoIn) flow.GoHome();
                else if (flow.StateSeconds >= lateTouchSeconds) flow.Skip();
                return;
            }

            bool pressed = keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame;
            bool down = keys.enterKey.isPressed || keys.numpadEnterKey.isPressed;
            if (after)
            {
                if (!pressed || flow.StateSeconds < lateTouchSeconds) return;
                if (flow.CanTryAgain) flow.TryAgain();
                else if (flow.CanGoIn) flow.GoHome();
                else flow.Skip();
                return;
            }
            var forward = FlowSteps.Forward(flow.State);
            if (pressed && forward == ForwardStep.ToTheSky) { flow.OpenSky(); return; }
            if (moon == null) return;
            // The Enter that pulled the cord doesn't hold the moon too: that takes a press of its own.
            if (forward != ForwardStep.HoldTheMoon || !down) _enterIsMine = false;
            else if (pressed && flow.CanStartNight) _enterIsMine = true;
            moon.HoldByKey(_enterIsMine);
            if (keys.leftArrowKey.wasPressedThisFrame) moon.StepBy(-1);
            if (keys.rightArrowKey.wasPressedThisFrame) moon.StepBy(1);
        }

        // ---------- the arrow ----------

        private void PlaceArrow()
        {
            float tall = cam.orthographicSize * 2f;
            _arrow.Size = arrowHeight * tall;
            var when = FlowSteps.Arrow(flow.State, flow.Lost);
            _arrow.Shown = !flow.CameraMoving && !flow.TowerChanging && FlowSteps.ArrowShows(when, ArrowAtOnce ? float.MaxValue : Time.unscaledTime - _quietSince, arrowAfterSeconds);
            if (flow.State == FlowState.Summary && !flow.CanGoIn) _arrow.Shown = false;      // still being written
            _small.Shown = _arrow.Shown && flow.State == FlowState.Summary && flow.Lost;
            if (LessonAt.HasValue && (flow.State == FlowState.BarnRoom || flow.State == FlowState.NightMap))
            {
                var thing = LessonAt.Value;
                _arrow.Shown = !flow.CameraMoving && !flow.TowerChanging && (moon == null || moon.Fill <= 0f);
                _arrow.Up = false;
                _arrow.At = new Vector2(thing.center.x, Mathf.Max(thing.max.y, LessonTagTop) + _arrow.Size * 0.65f);
                return;
            }
            if (when == ArrowWhen.Never) return;      // it fades where it stood
            _arrow.Up = false;
            switch (flow.State)
            {
                case FlowState.PegPicker: _arrow.At = InPicture(atDrum); break;
                case FlowState.WeaponPicker: _arrow.Shown = false; break;      // StoneChoice hangs its own
                case FlowState.Tower: _arrow.At = InPicture(atTower); break;
                case FlowState.Oak: _arrow.At = InPicture(atOak); break;
                case FlowState.WolfTree: _arrow.At = InPicture(atWolfTree); break;
                case FlowState.BarnRoom:
                    // Over the cord's moon, pointing down at it.
                    if (interaction != null && interaction.TryBoundsOf(BarnSpot.Cord, out var cord))
                        _arrow.At = new Vector2(cord.center.x, cord.min.y + cord.size.x + _arrow.Size * 0.65f);
                    else _arrow.Shown = false;
                    break;
                case FlowState.Summary when flow.Lost:
                    // A loss: under the night's moon, pointing up at it, and the small one home.
                    if (NightMoon != null)
                    {
                        Vector3 m = NightMoon();
                        _arrow.At = new Vector2(m.x, m.y - Mathf.Max(m.z * 1.5f, TagUnderMoon.y) - _arrow.Size * 0.6f);
                        _arrow.Up = true;
                    }
                    else _arrow.Shown = false;
                    _small.Size = _arrow.Size * smallArrow;
                    _small.At = OverDoors(_small.Size);
                    break;
                case FlowState.Summary:
                    _arrow.At = OverDoors(_arrow.Size);
                    break;
                case FlowState.NightMap:
                    // Under the moon, pointing up at it.
                    if (moon != null && moon.Path != null && moon.Fill <= 0f)
                    {
                        _arrow.At = moon.PointAt(moon.Position) + Vector2.down * (Mathf.Max(moon.MoonRadius * 1.5f, TagUnderMoon.y) + _arrow.Size * 0.6f);
                        _arrow.Up = true;
                    }
                    else _arrow.Shown = false;
                    break;
            }
        }

        private Vector2 OverDoors(float size) => new Vector2(tower != null ? tower.CentreX : 0f, Mathf.Max(2.6f, TagOverDoors) + size * 0.5f);

        private Vector2 InPicture(Vector2 share) => cam.ViewportToWorldPoint(new Vector3(share.x, share.y, -cam.transform.position.z));
    }
}
