using System.Collections.Generic;
using Piglings.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Piglings.Simulation
{
    /// <summary>
    /// The night map without a map (#125; Yam picked it from the sketches): the nights are stops on the moon's way over the barn. The
    /// player's hand on the NightMapPicker:
    ///  - drag the moon: the tower follows it, floors sliding in and out under a lifted roof (TowerChange, by hand);
    ///  - let go: it settles on the nearest night that can be played, that is the night now (NightMapPicker.Take), the roof lands, and
    ///    the barn's doors open. A click on another night's star sends the moon there;
    ///  - past the last open night it only gives a little, and that night's lock shakes;
    ///  - a click on the open doors goes in (so does Back). One move of the camera, nothing loads.
    /// A click on the moon itself only wobbles it, like a slice. Until the player has moved it, it rattles by itself every few seconds.
    /// The rules are MoonPath's and MoonRide's; NightMoonView draws it. A roof that can be pulled (Yam: maybe later) would drive the same TowerChange.
    /// </summary>
    public sealed class NightMoon : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private NightMapPicker picker;
        [SerializeField] private TowerChange towerChange;
        [SerializeField] private CameraDirector director;
        [SerializeField] private Camera cam;

        [Header("The moon's way (world units)")]
        [Tooltip("How far below the picture's top its highest point is, and how much lower the ends are.")]
        [SerializeField, Min(0f)] private float fromTop = 1.35f;
        [SerializeField, Min(0f)] private float drop = 1.1f;
        [Tooltip("Half its width, at most; and the space it keeps from the picture's sides.")]
        [SerializeField, Min(0.1f)] private float halfWidth = 8f;
        [SerializeField, Min(0f)] private float fromSides = 1.5f;
        [Tooltip("The moon's radius. Fingers get a bit more.")]
        [SerializeField, Min(0.05f)] private float moonRadius = 0.85f;
        [Tooltip("How near a night's star a click must be.")]
        [SerializeField, Min(0.05f)] private float starReach = 0.7f;

        [Header("The way in: the barn's doors (from the tower's middle, on the ground)")]
        [SerializeField, Min(0f)] private float doorsHalfWidth = 1.4f;
        [SerializeField, Min(0f)] private float doorsTop = 2.4f;

        [Header("Feel (the slice picker's numbers)")]
        [SerializeField, Min(0f)] private float rattleDegrees = 2.5f;
        [SerializeField, Min(0f)] private float rattleHz = 4f;
        [SerializeField, Min(0.01f)] private float rattleEase = 0.1f;
        [SerializeField, Min(0f)] private float landDegrees = 6f;
        [SerializeField, Min(0.01f)] private float landSeconds = 0.4f;
        [SerializeField, Min(0f)] private float dragThreshold = 0.1f;
        [Tooltip("Until the player has moved it, it rattles by itself this often (seconds; 0 = never).")]
        [SerializeField, Min(0f)] private float hintSeconds = 4f;

        private MoonPath _path;
        private CameraPose _frame;                  // the night map's picture: the sky stays where it is while the camera leaves
        private MoonRide _ride;
        private readonly HintClock _hint = new HintClock();
        private bool _door;
        private int _star = -1;                     // a night's star was pressed
        private Vector2 _pressPoint;
        private float _rattle, _wobbledAt = float.NegativeInfinity, _lockedAt = float.NegativeInfinity;

        // ---------- what the view reads ----------

        /// <summary>Null while there's no night map to show.</summary>
        public MoonPath Path => _path;
        /// <summary>Where the moon is along its way (0 = night 1).</summary>
        public float Position => _ride != null ? _ride.Position : 0f;
        /// <summary>The night it stands for right now (it changes on the way), 0-based.</summary>
        public int Night { get; private set; }
        /// <summary>The moon is moving, by hand or by itself: the choice isn't made yet.</summary>
        public bool Moving => _ride != null && _ride.Moving;
        /// <summary>The rattle and the landing wobble (degrees).</summary>
        public float Swing { get; private set; }
        /// <summary>0..1: hovered or held.</summary>
        public float Lit => _rattle;
        /// <summary>1 as a locked night was pulled at, fading: its lock shakes.</summary>
        public float LockShake => Landed(_lockedAt);
        public float MoonRadius => moonRadius;
        /// <summary>How much of it shows: it comes with the night sky and goes with it.</summary>
        public float Shown => flow != null && flow.UnderNightSky ? 1f - flow.Daylight : 0f;
        public IReadOnlyList<NightMapEntry> Nights => picker.Entries;

        /// <summary>The world point of a position on the way, fitted to the night map's picture.</summary>
        public Vector2 PointAt(float position)
        {
            var frame = _frame;
            var (across, below) = _path.At(position);
            return new Vector2(director.HomeX + frame.X + across * HalfWidth, frame.Y + frame.Size - fromTop - below * drop);
        }

        /// <summary>The night map's picture (world units): the sky is painted to fit it, and stays put while the camera leaves.</summary>
        public Rect Picture
        {
            get
            {
                float half = _frame.Size * cam.aspect;
                return new Rect(director.HomeX + _frame.X - half, _frame.Y - _frame.Size, half * 2f, _frame.Size * 2f);
            }
        }

        private float HalfWidth => Mathf.Max(0.5f, Mathf.Min(halfWidth, _frame.Size * cam.aspect - fromSides));

        // ---------- set-up ----------

        private void OnEnable() { if (picker != null) picker.Changed += Follow; }
        private void OnDisable() { if (picker != null) picker.Changed -= Follow; }

        // The nights from the campaign and the save. The picker reads them again as it opens, and after a choice.
        private void Follow()
        {
            var floors = new List<int>();
            var open = new List<bool>();
            foreach (var night in picker.Entries)
            {
                floors.Add(session.FloorsOn(night.Index));
                open.Add(night.Status != NightStatus.Locked);
            }
            _path = new MoonPath(floors, open);
            if (Moving) return;
            Night = Mathf.Max(0, session.NightIndex);
            if (_ride == null) _ride = new MoonRide(towerChange != null ? towerChange.FloorSeconds : 0.4f);
            _ride.Set(Night);
        }

        // ---------- every frame ----------

        private void Update()
        {
            if (picker == null || session == null || flow == null || director == null || cam == null || towerChange == null) return;
            // The sky opens before the picker does (the camera is still on its way): the moon has to hang there already.
            if (flow.UnderNightSky && !picker.IsOpen && !Moving && flow.State == FlowState.NightMap && _path == null) { picker.Peek(); Follow(); }
            if (_path == null || _path.Count == 0) return;
            if (flow.State == FlowState.NightMap) _frame = director.Goal;

            bool open = picker.IsOpen && !session.GameplayInputBlocked && Pointer.current != null;
            bool hovered = false;
            if (open)
            {
                var pointer = Pointer.current;
                Vector2 point = cam.ScreenToWorldPoint(pointer.position.ReadValue());
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                bool down = pointer.press.isPressed;
                if (pointer.press.wasPressedThisFrame && !overUi) Press(point);
                else if (down) Drag(point);
                else if (_ride.Pressed || _star >= 0 || _door) Release(point);
                hovered = !down && !overUi && !(pointer is Touchscreen) && OnMoon(point);
                if (!down && !Moving && _hint.Due(Time.time, hintSeconds)) _wobbledAt = Time.time;
            }
            else if (_ride.Pressed) LetGo();

            if (_ride.Going) Go();
            _rattle = Mathf.Lerp(_rattle, hovered && !Moving ? 1f : 0f, 1f - Mathf.Exp(-Time.deltaTime / rattleEase));
            float landed = Landed(_wobbledAt);
            Swing = SliceDrag.Jiggle(Time.time, rattleDegrees, rattleHz) * _rattle + SliceDrag.Jiggle(Time.time, landDegrees, rattleHz * 1.5f) * landed * landed;
        }

        // ---------- the hand ----------

        private void Press(Vector2 point)
        {
            _pressPoint = point;
            if (OnMoon(point)) { _ride.Press(PositionUnder(point)); return; }   // on its way: it stops in the hand
            _star = StarAt(point);
            _door = _star < 0 && !Moving && OnDoors(point);
        }

        private void Drag(Vector2 point)
        {
            if (!_ride.Pressed) return;
            if (!_ride.Held)
            {
                if (!SliceDrag.IsDrag(point.x - _pressPoint.x, point.y - _pressPoint.y, dragThreshold)) return;
                if (!TakeTower()) return;   // the roof is just landing: the hand waits for it
                _hint.Finish();
            }
            _ride.DragTo(PositionUnder(point), _path, out float strain);
            Carry(_ride.Position);
            if (strain > 0.12f && Time.time - _lockedAt > landSeconds) _lockedAt = Time.time;
        }

        private void Release(Vector2 point)
        {
            int star = _star;
            bool door = _door;
            _star = -1;
            _door = false;
            if (_ride.Pressed) { LetGo(); return; }
            if (star >= 0 && StarAt(point) == star)
            {
                if (_path.IsOpen(star)) { if (TakeTower()) { _hint.Finish(); _ride.GoTo(star); } }
                else _lockedAt = Time.time;
            }
            else if (door && OnDoors(point)) flow.BackToBarn();
        }

        // A click on a still moon: a wobble, nothing moves.
        private void LetGo() { if (!_ride.Release(_path)) _wobbledAt = Time.time; }

        // ---------- moving by itself ----------

        private void Go()
        {
            bool there = _ride.Step(Time.deltaTime);
            Carry(_ride.Position);
            if (!there) return;
            _wobbledAt = Time.time;
            int night = _ride.To;
            // The roof is still up: the night changes under it, then it lands.
            towerChange.Drop(() => picker.Take(night));
            Night = session.NightIndex;   // what the session says, if it refused
            _ride.Set(Night);
        }

        // The night it stands for, and the tower, go with the moon.
        private void Carry(float position)
        {
            Night = Mathf.Clamp(Mathf.RoundToInt(position), 0, _path.Count - 1);
            if (!_path.IsOpen(Night)) Night = _path.Nearest(position);
            // Its height and width go through every night on the way, a locked one too.
            towerChange.Hold(_path.FloorsAt(position), session.WidthOn(Mathf.Clamp(Mathf.RoundToInt(position), 0, _path.Count - 1)));
        }

        private bool TakeTower() => towerChange.Take(session.SlicesFor(_path.MostFloors()));

        private float Landed(float at) => Mathf.Clamp01(1f - (Time.time - at) / landSeconds);

        // ---------- what's where ----------

        private float PositionUnder(Vector2 point) => _path.PositionAt((point.x - director.HomeX - _frame.X) / HalfWidth);

        private bool OnMoon(Vector2 point) => (PointAt(Position) - point).magnitude < moonRadius * 1.3f;

        private int StarAt(Vector2 point)
        {
            int best = -1;
            float nearest = starReach;
            for (int i = 0; i < _path.Count; i++)
            {
                float d = (PointAt(i) - point).magnitude;
                if (d < nearest) { nearest = d; best = i; }
            }
            return best;
        }

        private bool OnDoors(Vector2 point) =>
            flow.DoorsOpen && session.Tower != null && Mathf.Abs(point.x - session.Tower.CentreX) < doorsHalfWidth && point.y > 0f && point.y < doorsTop;
    }
}
