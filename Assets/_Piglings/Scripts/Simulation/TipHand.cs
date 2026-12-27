using Piglings.Definitions;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Piglings.Simulation
{
    /// <summary>
    /// The resting hand that brings out the little wooden tags (#162): it reads the mouse or the finger, knows when a tag may not come, and says
    /// which thing's tag is out (TipClock). A finger that holds a thing is taken from the game until it lifts (NightSession.TouchIsTips), so it never
    /// throws a stone or opens a picker. In the night nothing comes out while the hand aims, or while a stone or a wolfbot is in the air.
    /// What things there are is Presentation's: TipsView answers ThingAt.
    /// </summary>
    public sealed class TipHand : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private Camera cam;
        [Tooltip("The words, and how long a hand rests (Definitions/Tips.asset).")]
        [SerializeField] private TipsDefinition definition;
        [Tooltip("A mouse that moves less than this stands still: a share of the picture's height.")]
        [SerializeField, Range(0f, 0.05f)] private float slip = 0.008f;

        private readonly TipClock _clock = new TipClock();
        private bool _heldBefore;

        /// <summary>Set by the view: the number of the thing under a point of the screen, 0 = nothing. Simulation can't read Presentation.</summary>
        public System.Func<Vector2, int> ThingAt { get; set; }
        /// <summary>The thing whose tag is out; 0 = none.</summary>
        public int Open => _clock.Open;
        /// <summary>The hand, in screen pixels.</summary>
        public Vector2 Point { get; private set; }
        public bool IsFinger { get; private set; }

        private void Update()
        {
            var pointer = Pointer.current;
            bool down = pointer != null && pointer.press.isPressed;
            if (pointer == null || definition == null || !MayShow()) _clock.Block(down);
            else
            {
                Point = pointer.position.ReadValue();
                IsFinger = pointer is Touchscreen;
                _clock.Rest = definition.restSeconds; _clock.Press = definition.holdSeconds;
                _clock.NextRest = definition.nextSeconds; _clock.NextFor = definition.nextFor; _clock.Stay = definition.staySeconds;
                _clock.Slip = slip * cam.pixelHeight;
                // A finger that has left the screen is on nothing; its tag is read from memory.
                int under = ThingAt != null && (down || !IsFinger) && cam.pixelRect.Contains(Point) ? ThingAt(Point) : 0;
                if (IsFinger) _clock.Finger(Time.unscaledDeltaTime, under, Point.x, Point.y, down);
                else _clock.Mouse(Time.unscaledDeltaTime, under, Point.x, Point.y, down);
            }
            // One frame longer than the finger: the frame it lifts in is the one that throws or opens.
            if (session != null) session.TouchIsTips = _clock.Held || _heldBefore;
            _heldBefore = _clock.Held;
        }

        private void OnDisable()
        {
            _clock.Block(false);
            _heldBefore = false;
            if (session != null) session.TouchIsTips = false;
        }

        private bool MayShow()
        {
            if (session == null || flow == null || cam == null || session.State == null) return false;
            if (!session.TipsOn || session.PanelOpen || flow.CameraMoving || flow.TowerChanging || !FlowSteps.TagsMayShow(flow.State)) return false;
            return flow.State != FlowState.Night || (session.WallSettled && !session.State.Dawn && !session.State.Ended);
        }
    }
}
