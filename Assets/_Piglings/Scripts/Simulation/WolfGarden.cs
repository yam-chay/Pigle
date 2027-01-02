using Piglings.Definitions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Piglings.Simulation
{
    /// <summary>
    /// The wolf's tree beside the barn (#164), the oak's mirror (OakGarden): the player's hand on NightSession.WolfTree, out on the night map.
    ///  - From the map: a touch on the wolfbots who stand on the right, or on the tower, takes the camera to it (NightFlow.OpenWolfTree).
    ///  - At the tower: a touch on a kind shows what he does; dragged into the tyre he is tonight's guest, dragged out he goes home.
    ///    A touch past everything, the floating arrow or Esc: back to the map.
    /// WolfPlay is what happens in the hand, WolfStage where things are, WolfTree the rules; WolfTreeView draws it. There only while the map's sky is.
    /// Set up by Piglings ▸ Wolfbots ▸ Set up the wolf's tree's screen.
    /// </summary>
    [DefaultExecutionOrder(-50)]   // before WorldTouch, like the oak: a press is answered here first
    public sealed class WolfGarden : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private CameraDirector director;
        [SerializeField] private Camera cam;

        [Header("Where it stands (world units)")]
        [Tooltip("The night map's ground.")]
        [SerializeField] private float groundY = -0.12f;
        [Tooltip("Moves the tower away from the barn. 0 = as far as the oak on the other side.")]
        [SerializeField, Min(0f)] private float further;
        [Tooltip("The barn is touched this far from its middle (NightMoon has the same): this touch begins after it.")]
        [SerializeField, Min(0f)] private float barnHalfWidth = 2.7f;
        [Tooltip("How high the wolfbots beside the barn are touched, from the ground.")]
        [SerializeField, Min(0f)] private float wolfbotsHigh = 1.3f;

        [Header("Feel")]
        [Tooltip("How far over a finger, and over the mouse, a held wolfbot is (units of the picture, 495 high).")]
        [SerializeField, Min(0f)] private float overFinger = 30f;
        [SerializeField, Min(0f)] private float overMouse = 4f;

        private WolfPlay _play;
        private float _trunkX;
        private bool _pressedHere;

        /// <summary>Null until the map is seen for the first time, or when the campaign has no wolf's tree.</summary>
        public WolfPlay Play => _play;
        /// <summary>It is in the picture.</summary>
        public bool Shown { get; private set; }
        /// <summary>0..1: it comes and goes with the map's sky.</summary>
        public float Alpha => flow != null ? flow.SkyShown : 0f;
        /// <summary>The camera is here, or on its way: the map's own wolfbots make room.</summary>
        public bool Near => Shown && flow != null && flow.State == FlowState.WolfTree;
        /// <summary>The tower's foot in the world.</summary>
        public Vector2 Foot => new Vector2(_trunkX, groundY);
        /// <summary>It shines by itself, as under a hand: a lesson shows the way to it (#190).</summary>
        public bool Glow { get; set; }
        /// <summary>The tyre, in the world: what the lesson's arrow points at. False = not in the picture, or no tyre tonight.</summary>
        public bool TryTyre(out Bounds place)
        {
            place = default;
            if (!Shown || _play == null || _play.Tyres == 0) return false;
            _play.TyreAt(0, out float x, out float y);
            place = new Bounds(new Vector3(_trunkX + (x - WolfStage.TreeX) * OakStage.Pixel, groundY - (y - WolfStage.GroundY) * OakStage.Pixel, 0f), Vector3.one * (60f * OakStage.Pixel));
            return true;
        }

        /// <summary>It is part of this campaign, and open (#190: from the first night with a tyre).</summary>
        public bool Stands => isActiveAndEnabled && session != null && session.WolfTree != null && session.WolfTree.Plan.Kinds.Count > 0 && session.WolfTreeOpen;
        /// <summary>For the sound, and whoever wants to answer.</summary>
        public event System.Action<WolfTreeBeat> Beat;

        private Vector2 ToStage(Vector2 world) => new Vector2(WolfStage.TreeX + (world.x - _trunkX) / OakStage.Pixel, WolfStage.GroundY - (world.y - groundY) / OakStage.Pixel);

        /// <summary>The camera's frame at the tower.</summary>
        public CameraPose Frame(float aspect, float homeX) { if (!Shown) Measure(); return WolfStage.Frame(_trunkX, groundY, aspect, homeX); }

        // Start: the session makes its tree in Awake.
        private void Start() { if (session != null && session.WolfTree != null) session.WolfTree.Changed += OnChanged; }
        private void OnDestroy() { if (session != null && session.WolfTree != null) session.WolfTree.Changed -= OnChanged; }
        private void OnDisable() { Shown = false; }

        // By the widest barn the moon can reach, like the oak, so it never moves while the tower changes.
        private void Measure()
        {
            if (session == null || session.Tower == null) return;
            float eaves = session.Tower.Width.Eaves;
            var plan = session.Plan;
            for (int i = 0; plan != null && i < plan.NightCount; i++) if (plan.CanPlay(session.Profile, i)) eaves = Mathf.Max(eaves, session.WidthOn(i).Eaves);
            _trunkX = WolfStage.TrunkX(session.Tower.CentreX, eaves) + further;
        }

        private void Enter()
        {
            Measure();
            if (_play == null)
            {
                _play = new WolfPlay(session.WolfTree);
                _play.Beat += beat => Beat?.Invoke(beat);
            }
            _play.Zoom = 0f;
            _play.Enter();
            _night = session.Night;
            _pressedHere = false;
            Shown = true;
        }
        private NightDefinition _night;

        // By the hand here, or by the debug panel.
        private void OnChanged() { if (Shown) _play.Follow(); }

        private void Update()
        {
            if (flow == null || director == null || cam == null || !Stands || session.Tower == null) { Shown = false; return; }
            bool here = flow.UnderNightSky;
            if (here && !Shown) Enter();
            if (!here) { Shown = false; return; }
            // The moon went to another night: another leader, and maybe no tyre.
            if (_night != session.Night) { _night = session.Night; _play.Follow(); }

            _play.Zoom = flow.WolfTreeShown;
            bool still = !flow.CameraMoving && !flow.TowerChanging && !flow.GameplayInputBlocked;
            bool map = still && flow.CanOpenWolfTree, near = still && flow.State == FlowState.WolfTree;
            var pointer = Pointer.current;
            _play.WantLit = false;
            if (pointer == null || !(map || near)) { _play.LetGo(); _pressedHere = false; }
            else
            {
                Vector2 world = cam.ScreenToWorldPoint(pointer.position.ReadValue());
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (map) FromMap(pointer, world, overUi); else AtTree(pointer, ToStage(world), overUi);
            }

            if (map && Glow) _play.WantLit = true;

            // Small steps: the springs feel the same at any frame rate.
            for (float left = Mathf.Min(Time.deltaTime, 0.1f); left > 1e-5f; left -= 1f / 60f) _play.Step(Mathf.Min(left, 1f / 60f));
        }

        private void FromMap(Pointer pointer, Vector2 world, bool overUi)
        {
            bool on = !overUi && OnIt(world);
            _play.WantLit = on && (pointer.press.isPressed ? _pressedHere : !(pointer is Touchscreen));
            if (pointer.press.wasPressedThisFrame) _pressedHere = on;
            if (!pointer.press.wasReleasedThisFrame) return;
            bool go = _pressedHere && on;
            _pressedHere = false;
            if (go) flow.OpenWolfTree();
        }

        // The wolfbots who stand between the barn and the tower, or the tower. The barn's own touch wins on the barn.
        private bool OnIt(Vector2 world)
        {
            if (world.x < session.Tower.CentreX + barnHalfWidth + session.Tower.WidthDrawn.Grow) return false;
            if (world.x < _trunkX && world.y > groundY - 0.3f && world.y < groundY + wolfbotsHigh) return true;
            var at = ToStage(world);
            return _play.OnTree(at.x, at.y);
        }

        private void AtTree(Pointer pointer, Vector2 at, bool overUi)
        {
            if (pointer.press.wasPressedThisFrame) { if (!overUi) _play.Press(at.x, at.y); }
            else if (pointer.press.isPressed) _play.Move(at.x, at.y, pointer is Touchscreen ? overFinger : overMouse);
            else if (_play.Pressed && _play.Release(at.x, at.y)) flow.BackToBarn();
        }

        /// <summary>One step back (Esc, through WorldTouch): who is looked at is put away. False = nobody was, go back to the map.</summary>
        public bool Back() => flow != null && flow.State == FlowState.WolfTree && _play != null && _play.Back();
    }
}
