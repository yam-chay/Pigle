using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Piglings.Simulation
{
    /// <summary>
    /// The oak beside the barn (#164): the player's hand on NightSession.Oak, out on the night map.
    ///  - From the map: a touch on the oak or its basket takes the camera to it (NightFlow.OpenOak). Before the first apple only its mound is there.
    ///  - At the oak: drag an apple from the basket to a flower, pull one off to take it back; a touch on a flower looks at it, a second one hangs it
    ///    or takes it back. A touch past everything, the floating arrow or Esc: what is looked at is put away, then back to the map.
    ///  - An apple the player hasn't seen yet comes down to the basket from its night's star, once the map stands still. The very first plants the oak.
    /// OakPlay is what happens with the apples, OakStage where things are, OakTree the rules; OakView draws it. There only while the map's sky is:
    /// never in the night or in its summary. Set up by Piglings ▸ Oak ▸ Set up the oak's screen.
    /// </summary>
    [DefaultExecutionOrder(-50)]   // before WorldTouch, like the stone choice: a press is answered here first
    public sealed class OakGarden : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private CameraDirector director;
        [SerializeField] private Camera cam;
        [Tooltip("The nights' stars: a new apple comes from the one that was won.")]
        [SerializeField] private NightMoon moon;

        [Header("Where it stands (world units)")]
        [Tooltip("The night map's ground.")]
        [SerializeField] private float groundY = -0.12f;
        [Tooltip("Moves the oak away from the barn. 0 = its fullest crown just clears the eaves.")]
        [SerializeField, Min(0f)] private float further;
        [Tooltip("The barn is touched this far from its middle (NightMoon has the same): the basket's touch begins after it.")]
        [SerializeField, Min(0f)] private float barnHalfWidth = 2.7f;

        [Header("Feel")]
        [Tooltip("A new apple waits this long after the map stands still (seconds).")]
        [SerializeField, Min(0f)] private float newAppleAfter = 0.4f;
        [Tooltip("How far over a finger, and over the mouse, a held apple is (units of the oak's picture, 495 high).")]
        [SerializeField, Min(0f)] private float overFinger = 34f;
        [SerializeField, Min(0f)] private float overMouse = 8f;

        private OakPlay _play;
        private float _trunkX, _stillFor;
        private bool _pressedHere;
        private readonly List<int> _won = new List<int>();

        // ---------- what the view reads ----------

        /// <summary>Null until the map is seen for the first time, or when the campaign has no oak.</summary>
        public OakPlay Play => _play;
        /// <summary>It is in the picture.</summary>
        public bool Shown { get; private set; }
        /// <summary>0..1: it comes and goes with the map's sky.</summary>
        public float Alpha => flow != null ? flow.SkyShown : 0f;
        /// <summary>The trunk's foot in the world.</summary>
        public Vector2 Foot => new Vector2(_trunkX, groundY);
        public Vector2 ToStage(Vector2 world) => new Vector2(OakStage.TreeX + (world.x - _trunkX) / OakStage.Pixel, OakStage.GroundY - (world.y - groundY) / OakStage.Pixel);
        private Vector2 ToWorld(float x, float y) => new Vector2(_trunkX + (x - OakStage.TreeX) * OakStage.Pixel, groundY - (y - OakStage.GroundY) * OakStage.Pixel);

        // ---------- for the lessons (#190) ----------

        /// <summary>It shines by itself, as under a hand: this is where to go.</summary>
        public bool Glow { get; set; }
        /// <summary>An apple lies in the basket, and there is a flower it can hang on.</summary>
        public bool HasAppleToHang => Shown && _play != null && _play.Waiting == 0 && _play.Lying > 0 && _play.AnyReady;
        /// <summary>The basket, in the world.</summary>
        public Bounds BasketPlace
        {
            get
            {
                _play.Basket(out float x, out float y);
                return new Bounds(ToWorld(x, y - 32f), new Vector3(100f, 70f, 0f) * OakStage.Pixel);
            }
        }
        /// <summary>A flower that hangs, in the world. False = none does.</summary>
        public bool TryHung(out Bounds place)
        {
            place = default;
            if (!Shown || _play == null) return false;
            foreach (var node in _play.Shape.Nodes)
            {
                if (!node.Own) continue;
                _play.Spot(node, out float x, out float y);
                place = new Bounds(ToWorld(x, y), Vector3.one * (56f * OakStage.Pixel));
                return true;
            }
            return false;
        }

        /// <summary>The oak is part of this campaign: the map keeps its place free.</summary>
        public bool Stands => isActiveAndEnabled && session != null && session.Oak != null && session.Oak.Plan.Nodes.Count > 0;
        /// <summary>For the sound, and whoever wants to answer.</summary>
        public event System.Action<OakBeat> Beat;

        /// <summary>The camera's frame at the oak.</summary>
        public CameraPose Frame(float aspect, float homeX) { if (!Shown) Measure(); return OakStage.Frame(_trunkX, groundY, aspect, homeX); }

        // ---------- set-up ----------

        // Start: the session makes its oak in Awake.
        private void Start() { if (session != null && session.Oak != null) session.Oak.Changed += OnChanged; }
        private void OnDestroy() { if (session != null && session.Oak != null) session.Oak.Changed -= OnChanged; }
        private void OnDisable() { Shown = false; }

        // The widest barn the moon can reach decides, so the oak never moves while the tower changes.
        private void Measure()
        {
            if (session == null || session.Tower == null) return;
            float eaves = session.Tower.Width.Eaves;
            var plan = session.Plan;
            for (int i = 0; plan != null && i < plan.NightCount; i++) if (plan.CanPlay(session.Profile, i)) eaves = Mathf.Max(eaves, session.WidthOn(i).Eaves);
            _trunkX = OakStage.TrunkX(session.Tower.CentreX, eaves) - further;
        }

        private void Enter()
        {
            Measure();
            var oak = session.Oak;
            if (_play == null)
            {
                _play = new OakPlay(oak.Plan, session.Plan != null ? session.Plan.NightCount : 15);
                _play.Hang = oak.Hang;
                _play.TakeBack = oak.TakeBack;
                _play.ComingWith = ComingWith;
                _play.Beat += beat => Beat?.Invoke(beat);
            }
            _play.Zoom = 0f;
            DoorNow();
            _play.Enter(oak.Plan, oak.Hung, oak.ApplesEarned, oak.ApplesNew);
            _stillFor = 0f;
            _pressedHere = false;
            Shown = true;
        }

        // The basket stands by the barn as wide as it is drawn right now.
        private void DoorNow() => _play.DoorX = OakStage.BasketAtDoor(_trunkX, session.Tower.CentreX, session.Tower.WidthDrawn.Eaves);

        private readonly Dictionary<string, List<OakShape.Twig>> _with = new Dictionary<string, List<OakShape.Twig>>();

        // Asked while something is pulled or looked at: worked out once for each until the oak changes.
        private void ComingWith(OakShape.Twig node, List<OakShape.Twig> into)
        {
            if (!_with.TryGetValue(node.Id, out var more))
            {
                _with[node.Id] = more = new List<OakShape.Twig>();
                foreach (var id in session.Oak.ComingBack(node.Id)) { var one = id != node.Id ? _play.Shape.Find(id) : null; if (one != null) more.Add(one); }
            }
            for (int i = 0; i < more.Count; i++) into.Add(more[i]);
        }

        // By the hand here, or by the debug panel.
        private void OnChanged()
        {
            _with.Clear();
            if (Shown) _play.Follow(session.Oak.Plan, session.Oak.Hung, session.Oak.ApplesEarned);
        }

        // ---------- every frame ----------

        private void Update()
        {
            if (flow == null || director == null || cam == null || !Stands || session.Tower == null) { Shown = false; return; }
            bool here = flow.UnderNightSky;
            if (here && !Shown) Enter();
            if (!here) { Shown = false; return; }

            _play.Zoom = flow.OakShown;
            DoorNow();
            bool still = !flow.CameraMoving && !flow.TowerChanging && !flow.GameplayInputBlocked;
            bool map = still && flow.CanOpenOak, near = still && flow.State == FlowState.Oak;
            var pointer = Pointer.current;
            _play.WantLit = false;
            if (pointer == null || !(map || near)) { _play.LetGo(); _pressedHere = false; }
            else
            {
                Vector2 at = ToStage(cam.ScreenToWorldPoint(pointer.position.ReadValue()));
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (map) FromMap(pointer, at, overUi); else AtOak(pointer, at, overUi);
            }

            if (map && Glow) _play.WantLit = true;

            _stillFor = map || near ? _stillFor + Time.deltaTime : 0f;
            if (_play.Waiting > 0 && _stillFor >= newAppleAfter) NewApples(near);

            // Small steps: the springs feel the same at any frame rate.
            for (float left = Mathf.Min(Time.deltaTime, 0.1f); left > 1e-5f; left -= 1f / 60f) _play.Step(Mathf.Min(left, 1f / 60f));
        }

        private void FromMap(Pointer pointer, Vector2 at, bool overUi)
        {
            bool on = !overUi && OnIt(at);
            _play.WantLit = on && (pointer.press.isPressed ? _pressedHere : !(pointer is Touchscreen));
            if (pointer.press.wasPressedThisFrame) _pressedHere = on;
            if (!pointer.press.wasReleasedThisFrame) return;
            bool go = _pressedHere && on;
            _pressedHere = false;
            if (!go) return;
            if (session.Oak.ApplesEarned > 0) { flow.OpenOak(); return; }
            // Only earth yet. It answers, and that's all.
            _play.Shape.Shake(0.6f);
            Beat?.Invoke(OakBeat.Refused);
        }

        private bool OnIt(Vector2 at)
        {
            // The barn's own touch wins on the barn.
            float barnFrom = OakStage.TreeX + (session.Tower.CentreX - barnHalfWidth - session.Tower.WidthDrawn.Grow - _trunkX) / OakStage.Pixel;
            return at.x < barnFrom && (_play.OnTree(at.x, at.y) || _play.OnBasket(at.x, at.y));
        }

        private void AtOak(Pointer pointer, Vector2 at, bool overUi)
        {
            if (pointer.press.wasPressedThisFrame) { if (!overUi) _play.Press(at.x, at.y); }
            else if (pointer.press.isPressed) _play.Move(at.x, at.y, pointer is Touchscreen ? overFinger : overMouse);
            else if (_play.Pressed && _play.Release(at.x, at.y)) flow.BackToBarn();
        }

        // Each from the star of its night, the newest ones; a gift (the debug panel) from over the oak.
        private void NewApples(bool near)
        {
            _won.Clear();
            var plan = session.Plan;
            for (int i = 0; plan != null && i < plan.NightCount; i++) if (plan.HasDawn(session.Profile, i)) _won.Add(i);
            int first = _won.Count - _play.Waiting;
            _play.Land(k =>
            {
                int which = first + k;
                if (near || moon == null || moon.Path == null || which < 0 || which >= _won.Count) return (OakStage.TreeX - 120f + k * 16f % 240f, near ? -40f : -160f);
                var star = ToStage(moon.PointAt(_won[which]));
                return (star.x, star.y);
            });
            session.SeeApples();
        }

        /// <summary>One step back (Esc, through WorldTouch): what is looked at is put away. False = nothing was, go back to the map.</summary>
        public bool Back() => flow != null && flow.State == FlowState.Oak && _play != null && _play.Back();
    }
}
