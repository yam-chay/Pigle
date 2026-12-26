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
    ///  - The arrow is always there only in a close-up (the drum, the stones, the tower), and leads back to the barn. Elsewhere it waits until
    ///    nobody has touched anything for a while, then points at the thing itself: the cord in the barn, the moon in the sky.
    ///  - Esc goes toward the barn. Enter goes forward: it pulls the cord, and held down it holds the moon. Left and right move the moon.
    /// What each state allows is FlowSteps'. Simulation, because a press changes what's running; FloatingArrowView draws it.
    /// </summary>
    public sealed class WorldTouch : MonoBehaviour
    {
        [SerializeField] private NightFlow flow;
        [SerializeField] private BarnInteraction interaction;
        [SerializeField] private NightMoon moon;
        [SerializeField] private Camera cam;

        [Header("The arrow")]
        [Tooltip("Where nothing was touched for this long (seconds), the arrow comes. In a close-up it's always there.")]
        [SerializeField, Min(0f)] private float arrowAfterSeconds = 5f;
        [Tooltip("Its height, as a share of the picture's.")]
        [SerializeField, Range(0.02f, 0.3f)] private float arrowHeight = 0.095f;
        [Tooltip("Where it stands in a close-up, as shares of the picture (0, 0 = the bottom left): at the drum, at the stones, at the tower.")]
        [SerializeField] private Vector2 atDrum = new Vector2(0.5f, 0.085f);
        [SerializeField] private Vector2 atStones = new Vector2(0.28f, 0.09f);
        [SerializeField] private Vector2 atTower = new Vector2(0.5f, 0.085f);

        private float _quietSince;
        private FlowState _state;
        private bool _pressedArrow, _enterIsMine;
        private WayArrow _arrow;

        /// <summary>The arrow this frame.</summary>
        public WayArrow Arrow => _arrow;

        private void OnEnable() { if (interaction != null) interaction.EmptyTouched += CallArrow; }
        private void OnDisable() { if (interaction != null) interaction.EmptyTouched -= CallArrow; }

        // A press on nothing asks "what now?": the arrow doesn't wait any longer.
        private void CallArrow() => _quietSince = Time.unscaledTime - arrowAfterSeconds;

        private void Update()
        {
            if (flow == null || cam == null) return;
            if (flow.State != _state) { _state = flow.State; _quietSince = Time.unscaledTime; _pressedArrow = false; _enterIsMine = false; }
            var pointer = Pointer.current;
            bool blocked = flow.GameplayInputBlocked;
            if (pointer != null && pointer.press.wasPressedThisFrame) _quietSince = Time.unscaledTime;
            if (!blocked) Keys();
            if (moon != null && moon.Moving) _quietSince = Time.unscaledTime;

            PlaceArrow();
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

        // ---------- the keys ----------

        private void Keys()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.anyKey.wasPressedThisFrame) _quietSince = Time.unscaledTime;
            if (keys.escapeKey.wasPressedThisFrame) { flow.BackToBarn(); return; }

            bool pressed = keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame;
            bool down = keys.enterKey.isPressed || keys.numpadEnterKey.isPressed;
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
            var when = FlowSteps.Arrow(flow.State);
            _arrow.Shown = !flow.CameraMoving && !flow.TowerChanging && FlowSteps.ArrowShows(when, Time.unscaledTime - _quietSince, arrowAfterSeconds);
            if (when == ArrowWhen.Never) return;      // it fades where it stood
            _arrow.Up = false;
            switch (flow.State)
            {
                case FlowState.PegPicker: _arrow.At = InPicture(atDrum); break;
                case FlowState.WeaponPicker: _arrow.At = InPicture(atStones); break;
                case FlowState.Tower: _arrow.At = InPicture(atTower); break;
                case FlowState.BarnRoom:
                    // Over the cord's moon, pointing down at it.
                    if (interaction != null && interaction.TryBoundsOf(BarnSpot.Cord, out var cord))
                        _arrow.At = new Vector2(cord.center.x, cord.min.y + cord.size.x + _arrow.Size * 0.65f);
                    else _arrow.Shown = false;
                    break;
                case FlowState.NightMap:
                    // Under the moon, pointing up at it.
                    if (moon != null && moon.Path != null && moon.Fill <= 0f)
                    {
                        _arrow.At = moon.PointAt(moon.Position) + Vector2.down * (moon.MoonRadius * 1.5f + _arrow.Size * 0.6f);
                        _arrow.Up = true;
                    }
                    else _arrow.Shown = false;
                    break;
            }
        }

        private Vector2 InPicture(Vector2 share) => cam.ViewportToWorldPoint(new Vector3(share.x, share.y, -cam.transform.position.z));
    }
}
