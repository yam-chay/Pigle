using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Piglings.Simulation
{
    /// <summary>
    /// Choosing what the pig throws (#159; Yam picked it from the sketches): the camera goes in to the stone pile on the rug, and the piles stand
    /// in a row. The player's hand on the WeaponPicker, in place of a list of rows:
    ///  - drag the row, tap a pile beside the middle one, or the left and right keys: another pile comes into the light, and the pig takes it;
    ///  - a locked sack can be pulled in to look at, and springs back;
    ///  - tap the pile in the light (or Enter): it opens, one throw large beside six bars. A later evolution tapped is compared with the one now;
    ///  - the hanging arrow, the bare floor or Esc: closes what is open, then goes back to the barn.
    /// StoneStage says where everything is, StoneRow how the row moves, StoneFacts the numbers; StoneChoiceView draws it. NightFlow opens the
    /// picker (WHEN), this owns HOW. Nothing here is physical, no colliders, like the rest of the barn room.
    /// A tooltip asks Hovered, and WorldOf for where to point. Set up by Piglings ▸ Barn ▸ Set up the stone choice.
    /// </summary>
    [DefaultExecutionOrder(-50)]   // before WorldTouch: a key or a press is answered here first
    public sealed class StoneChoice : MonoBehaviour
    {
        [SerializeField] private NightFlow flow;
        [SerializeField] private WeaponPicker picker;
        [SerializeField] private CameraDirector director;
        [SerializeField] private Camera cam;
        [Tooltip("The rug's stones: the ground under the middle pile, and how big a stone is there. The view fills both in from RugStonesView.")]
        [SerializeField] private Vector2 floor = new Vector2(0.0565f, 0.354f);
        [SerializeField, Min(0.01f)] private float stoneScale = 0.7f;

        [Header("Feel")]
        [Tooltip("A pile opens, and closes, in this time (seconds).")]
        [SerializeField, Min(0.01f)] private float openSeconds = 0.5f;
        [Tooltip("Until the player has moved the row: the pile beside the middle one rattles this often (seconds; 0 = never).")]
        [SerializeField, Min(0f)] private float hintSeconds = 4f;

        // How far a press moves before it is a drag, and how far a tap may slip (stage pixels).
        private const float DragFrom = 8f, TapSlips = 12f;

        private readonly StoneRow _row = new StoneRow();
        private readonly HintClock _hint = new HintClock();
        private bool _pressed, _dragging;
        private Vector2 _pressAt;
        private StoneSpot _pressOn, _was;      // where the press began; what was under the hand the frame before

        // ---------- what the view and the tooltips read ----------

        /// <summary>The choice is in the picture, or the camera is on its way in or out.</summary>
        public bool Shown { get; private set; }
        /// <summary>0 = the barn room, 1 = in front of the piles. It follows the camera.</summary>
        public float Zoom { get; private set; }
        /// <summary>The camera stands still in front of the piles and they can be touched.</summary>
        public bool Ready => picker != null && picker.IsOpen;
        /// <summary>0..1: how far the pile in the light is opened.</summary>
        public float Open { get; private set; }
        public bool WantsOpen { get; private set; }
        /// <summary>The later evolution it is compared with; -1 = none, only the numbers now.</summary>
        public int Peek { get; private set; } = -1;
        public StoneRow Row => _row;
        public WeaponPicker Picker => picker;
        /// <summary>The kind the pig holds.</summary>
        public int On { get; private set; }
        public StoneFacts Facts => On < picker.Count ? picker.Entries[On].Facts : null;
        public bool Dragging => _dragging;

        /// <summary>What is under the pointer now; Thing None = nothing (or a finger that isn't on the screen).</summary>
        public StoneSpot Hovered { get; private set; }
        /// <summary>The pointer, in stage pixels.</summary>
        public Vector2 Pointer { get; private set; }

        /// <summary>The ground under the middle pile (world), and how many world units a stage pixel is.</summary>
        public Vector2 Floor => floor;
        public float Pixel => stoneScale / StoneStage.Unit;
        public Vector2 ToWorld(float x, float y) => floor + new Vector2(x - StoneStage.MiddleX, StoneStage.FloorY - y) * Pixel;
        public Vector2 ToStage(Vector2 world) => new Vector2(StoneStage.MiddleX + (world.x - floor.x) / Pixel, StoneStage.FloorY - (world.y - floor.y) / Pixel);
        /// <summary>The middle of a thing (world): where a tooltip points.</summary>
        public Vector2 WorldOf(StoneSpot spot)
        {
            StoneStage.MiddleOf(spot, _row, Facts, Open, out float x, out float y);
            return ToWorld(x, y);
        }

        /// <summary>The pig took another kind: the one he had, and the new one.</summary>
        public event System.Action<int, int> Taken;
        /// <summary>The pile was opened, or another evolution is compared.</summary>
        public event System.Action Opened;
        /// <summary>The trough was tapped: the pig throws one.</summary>
        public event System.Action TroughTapped;

        /// <summary>The camera's frame in front of the piles.</summary>
        public CameraPose Frame(float aspect, float homeX) => StoneStage.Frame(floor.x, floor.y, Pixel, aspect, homeX);

        /// <summary>From the view that draws the rug's pile: where it stands and how big its stones are. Simulation can't read Presentation.</summary>
        public void StandOn(Vector2 ground, float scale) { floor = ground; stoneScale = Mathf.Max(0.01f, scale); }

        // ---------- every frame ----------

        private void Update()
        {
            if (flow == null || picker == null || director == null || cam == null) return;
            bool here = flow.State == FlowState.WeaponPicker;
            if (here && !Shown) Enter();
            if (!Shown) return;

            Zoom = StoneStage.Zoom(director.RestSize, director.PoseOf(CameraFrame.BarnRoom).Size, director.PoseOf(CameraFrame.Stones).Size);
            // With a new kind it stays until the scene starts again: the rug still has the old one.
            if (!here && flow.State != FlowState.NewStones && !flow.CameraMoving) { Leave(); return; }

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            Hovered = default;
            if (Ready && !flow.GameplayInputBlocked && UnityEngine.InputSystem.Pointer.current != null) Hand(UnityEngine.InputSystem.Pointer.current);
            else Cancel();
            if (Ready && !flow.GameplayInputBlocked) Keys();

            for (float left = dt; left > 1e-5f; left -= 0.0085f) _row.Step(Mathf.Min(left, 0.0085f));   // small steps: the spring feels the same at any frame rate
            if (Ready && _row.Settled) TakeGoal();
            if (Ready && !WantsOpen && !_pressed && picker.Count > 1 && _hint.Due(Time.time, hintSeconds)) _row.Shake(On > 0 ? On - 1 : On + 1, 0.6f);
            Open = Mathf.MoveTowards(Open, WantsOpen ? 1f : 0f, dt / openSeconds);
        }

        private void Enter()
        {
            picker.Peek();      // the piles are in the picture while the camera comes
            if (picker.Count == 0 || picker.Selected < 0) return;
            Shown = true;
            On = picker.Selected;
            Peek = -1;
            Open = 0f;
            WantsOpen = false;
            _pressed = _dragging = false;
            _row.Set(picker.Count, picker.Owned, On);
        }

        private void Leave()
        {
            Shown = false;
            Zoom = Open = 0f;
            WantsOpen = false;
            Hovered = default;
        }

        // ---------- the hand ----------

        private void Hand(UnityEngine.InputSystem.Pointer pointer)
        {
            Pointer = ToStage(cam.ScreenToWorldPoint(pointer.position.ReadValue()));
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool down = pointer.press.isPressed;
            // A finger that has left the screen hovers over nothing.
            var on = overUi || (pointer is Touchscreen && !down) ? default : SpotAt(Pointer);
            if (on.Thing == StoneThing.Pile && _was.Thing != StoneThing.Pile) _row.Shake(on.Index, 0.5f);
            Hovered = _was = on;

            if (pointer.press.wasPressedThisFrame)
            {
                if (overUi) return;
                _pressed = true;
                _dragging = false;
                _pressAt = Pointer;
                _pressOn = SpotAt(Pointer);
            }
            else if (_pressed && down)
            {
                float moved = Pointer.x - _pressAt.x;
                if (!_dragging && !WantsOpen && Mathf.Abs(moved) > DragFrom) { _dragging = true; _hint.Finish(); _row.Grab(); }
                if (_dragging) _row.DragTo((_pressAt.x - Pointer.x) / StoneStage.Gap);
            }
            else if (_pressed)
            {
                _pressed = false;
                if (_dragging) { _dragging = false; _row.LetGo(); }
                else if ((Pointer - _pressAt).sqrMagnitude <= TapSlips * TapSlips) Tap(_pressOn);
            }
        }

        private StoneSpot SpotAt(Vector2 at) => StoneStage.At(at.x, at.y, _row, Facts, WantsOpen);

        private void Cancel()
        {
            if (_dragging) _row.LetGo();
            _pressed = _dragging = false;
            _was = default;
        }

        private void Tap(StoneSpot on)
        {
            switch (on.Thing)
            {
                case StoneThing.Evolution:
                    // One ahead: what it would change. The same one again, the one now, or one behind: only the numbers now.
                    Peek = Facts != null && on.Index > Facts.Evolution && on.Index != Peek ? on.Index : -1;
                    OpenPile();
                    return;
                case StoneThing.Trough: TroughTapped?.Invoke(); return;
                case StoneThing.Stat: return;
                case StoneThing.Pile when !WantsOpen: OpenPile(); return;
                case StoneThing.OtherPile when !WantsOpen:
                    if (picker.CanChoose(on.Index)) { _hint.Finish(); _row.Go(on.Index); }
                    else _row.Refuse(on.Index);
                    return;
                default: Back(); return;
            }
        }

        private void Keys()
        {
            var keys = Keyboard.current;
            if (keys == null || _dragging) return;
            if (!WantsOpen && keys.leftArrowKey.wasPressedThisFrame) { _hint.Finish(); _row.Go(_row.Goal - 1); }
            if (!WantsOpen && keys.rightArrowKey.wasPressedThisFrame) { _hint.Finish(); _row.Go(_row.Goal + 1); }
            if (!keys.enterKey.wasPressedThisFrame && !keys.numpadEnterKey.wasPressedThisFrame) return;
            if (WantsOpen) Close(); else OpenPile();
        }

        private void OpenPile()
        {
            TakeGoal();
            if (!WantsOpen) _row.Shake(On, 1f);
            WantsOpen = true;
            Opened?.Invoke();
        }

        private void Close()
        {
            WantsOpen = false;
            Peek = -1;
            _row.Shake(On, 1f);
        }

        // The pile the row stands on, or is about to: the pig takes it.
        private void TakeGoal()
        {
            int goal = _row.Goal, had = On;
            if (goal == had || flow.GameplayInputBlocked || !picker.CanChoose(goal)) return;
            On = goal;
            Peek = -1;
            _row.Shake(goal, 1f);
            picker.Choose(goal);
            Taken?.Invoke(had, goal);
        }

        /// <summary>
        /// One step back (the arrow, the bare floor, Esc through WorldTouch): what is open closes, then home. False = the choice isn't
        /// what's in front of the player.
        /// </summary>
        public bool Back()
        {
            if (flow == null || flow.State != FlowState.WeaponPicker || !Shown) return false;
            if (!Ready) return true;      // the camera is still coming
            if (WantsOpen) { Close(); return true; }
            Cancel();
            TakeGoal();                   // let go and gone at once: he still gets the pile that was coming
            flow.BackToBarn();
            return true;
        }
    }
}
