using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Piglings.Simulation
{
    /// <summary>Where a peg on the drum is right now.</summary>
    public enum DrumPegState { OnDrum, OnShelf, Held, Flying }

    /// <summary>One peg type on the drum (#125). Views read it; only PegDrum writes it.</summary>
    public sealed class DrumPeg
    {
        public PegPickerEntry Entry { get; internal set; }
        public int Index { get; internal set; }              // its entry in the PegPicker
        public DrumSpot Spot { get; internal set; }
        public DrumPegState State { get; internal set; }
        public int Place { get; internal set; } = -1;        // on the shelf, or flying to it; -1 = the drum
        public Vector2 At { get; internal set; }             // Held / Flying: its middle (the drum's local units)
        public float Swing { get; internal set; }            // degrees: the rattle and the landing wobble

        internal float Rattle;                               // 0..1, eased
        internal float LandedAt = float.NegativeInfinity;
        internal Vector2 FlyFrom;
        internal float FlySince, FlySeconds;
    }

    /// <summary>
    /// The peg drum (#125; Yam picked it from the sketches): the barn's pegs hang on a wooden drum, a side per family, over a small
    /// shelf with tonight's pegs. The player's hand on the PegPicker, by the slice picker's own rules and numbers (SlicePicker, SliceDrag):
    ///  - what rattles can be held; a click moves nothing, it only wobbles;
    ///  - drag a peg onto the shelf: it takes that place and the one that stood there flies home, so the shelf is never short of one;
    ///  - drop it anywhere else: it flies back. Two pegs of the shelf trade places;
    ///  - drag the wood (or the drum's head): the drum rolls with the hand and settles by itself on a side that has pegs. A click on a
    ///    wedge of the head rolls to it, and every peg of its families rattles, wherever it hangs.
    /// New, because a finger has no hover: until the player has moved something, something rattles by itself every few seconds.
    ///
    /// Everything is in this object's own units (its Transform places and scales the whole thing); no colliders, like the rest of the barn
    /// room. NightFlow opens the picker (WHEN), this owns HOW. PegDrumView draws it. What it does to the shelf goes through PegPicker.Put.
    /// </summary>
    public sealed class PegDrum : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private PegPicker picker;
        [SerializeField] private Camera cam;

        [Header("The drum (world units at scale 1, from this object)")]
        [SerializeField] private Vector2 drumCentre = new Vector2(0.33f, 0f);
        [SerializeField, Min(0.05f)] private float drumWidth = 1.04f;
        [SerializeField, Min(0.05f)] private float drumRadius = 0.31f;
        [Tooltip("The biggest a peg hangs (its diameter): few pegs hang big, many hang smaller (DrumLayout).")]
        [SerializeField, Min(0.02f)] private float maxPegSize = 0.24f;
        [Tooltip("The drum's round end, turned to the player: every side at a glance. Its right edge is what faces the player on the drum.")]
        [SerializeField] private Vector2 headCentre = new Vector2(-0.6f, 0f);
        [SerializeField, Min(0.05f)] private float headRadius = 0.31f;

        [Header("The shelf (tonight's pegs)")]
        [Tooltip("The middle place, where a peg stands.")]
        [SerializeField] private Vector2 shelfCentre = new Vector2(0f, -0.49f);
        [SerializeField, Min(0.05f)] private float shelfGap = 0.27f;
        [SerializeField, Min(0.02f)] private float shelfPegSize = 0.17f;
        [Tooltip("How near a place a peg must be dropped.")]
        [SerializeField, Min(0.02f)] private float dropReach = 0.2f;

        [Header("Feel (the slice picker's numbers)")]
        [SerializeField, Min(0f)] private float rattleDegrees = 2.5f;
        [SerializeField, Min(0f)] private float rattleHz = 4f;
        [SerializeField, Min(0.01f)] private float rattleEase = 0.1f;
        [SerializeField, Min(0f)] private float landDegrees = 6f;
        [SerializeField, Min(0.01f)] private float landSeconds = 0.4f;
        [Tooltip("How far the pointer moves before a press becomes a drag. The slice picker's 0.1 is on a tower 1.6 a floor; the drum is seen from much closer.")]
        [SerializeField, Min(0f)] private float dragThreshold = 0.02f;
        [Tooltip("Degrees of lean per unit/second of sideways speed.")]
        [SerializeField, Min(0f)] private float dragTilt = 12f;
        [SerializeField, Min(0.01f)] private float homeSeconds = 0.18f;
        [Tooltip("The drum settling on a side, and a peg flying home from the shelf (seconds).")]
        [SerializeField, Min(0.01f)] private float rollSeconds = 0.4f;
        [Tooltip("A clicked peg shows its name this long (seconds).")]
        [SerializeField, Min(0f)] private float nameSeconds = 1.6f;
        [Tooltip("The drum's own wobble as it settles (degrees of roll).")]
        [SerializeField, Min(0f)] private float rollWobble = 2.4f;
        [Tooltip("Until the player has moved something: something rattles by itself this often (seconds; 0 = never).")]
        [SerializeField, Min(0f)] private float hintSeconds = 4f;

        private const float SeenEnough = 0.35f;   // cos of the roll: a peg further round the drum than this can't be taken

        private readonly List<DrumPeg> _pegs = new List<DrumPeg>();
        private readonly DrumRoll _roll = new DrumRoll();
        private readonly ShelfPlaces _places = new ShelfPlaces();
        private DrumLayout _layout;
        private string _built;                       // what the layout was made for

        private DrumPeg _clicked;
        private DrumPeg _pressed, _held;             // under the pointer since the press; being dragged
        private bool _rolling, _rolled, _onHead;     // the press is on the wood; it has moved; it's on the head
        private Vector2 _pressPoint, _grabOffset;
        private float _rollFrom, _headTurn, _headLast, _lastX, _lean;
        private float _rolledLandedAt = float.NegativeInfinity;
        private PegFamily _calling;                  // the families rattling after a click on the head
        private float _callingUntil;
        private readonly HintClock _hint = new HintClock();
        private bool _shown;

        // ---------- what the view reads ----------

        public IReadOnlyList<DrumPeg> Pegs => _pegs;
        /// <summary>Null until the session is ready; a new one when the pegs change (the view builds again).</summary>
        public DrumLayout Layout => _layout;
        /// <summary>The roll to draw, with the settling wobble.</summary>
        public float Roll { get; private set; }
        public int Places => _places.Count;
        public DrumPeg Held => _held;
        /// <summary>The peg whose name shows: the one in the hand, or an owned one just clicked (for a moment). Null = none.</summary>
        public DrumPeg Named =>
            _held ?? (_clicked != null && _clicked.Entry.Owned && _clicked.State != DrumPegState.Flying && Time.time - _clicked.LandedAt < nameSeconds
                ? _clicked : null);
        /// <summary>The held peg's lean (degrees).</summary>
        public float Lean => _lean;
        /// <summary>The place the held peg would land on; -1 = none.</summary>
        public int TargetPlace { get; private set; } = -1;

        public Vector2 DrumCentre => drumCentre;
        public float DrumWidth => drumWidth;
        public float DrumRadius => drumRadius;
        public Vector2 HeadCentre => headCentre;
        public float HeadRadius => headRadius;
        public float ShelfPegSize => shelfPegSize;
        public float ShelfGap => shelfGap;
        public Vector2 PlaceAt(int place) => shelfCentre + new Vector2((place - (_places.Count - 1) / 2f) * shelfGap, 0f);

        /// <summary>Where a peg hangs on the drum right now, and how much it faces the player (1 = straight on, 0 = edge on, below = behind).</summary>
        public Vector2 HomeOf(DrumPeg peg, out float facing)
        {
            float a = (peg.Spot.Angle + Roll) * Mathf.Deg2Rad;
            facing = Mathf.Cos(a);
            return drumCentre + new Vector2(peg.Spot.X, HeightOnDrum(a, _layout.PegSize));
        }

        /// <summary>How high something of a size lies on the drum's curve at an angle (radians), from the drum's middle: bent with the wood, so it never sticks out over the edge.</summary>
        public float HeightOnDrum(float angle, float size)
        {
            float half = Mathf.Clamp01(size / 2f / drumRadius);
            return drumRadius * Mathf.Sin(angle) * Mathf.Sqrt(1f - half * half);
        }

        /// <summary>The drum has settled on a side after a roll: the sound hook.</summary>
        public event System.Action Settled;

        // ---------- set-up ----------

        private void Start()
        {
            Follow();
            session.ShelfChanged += OnShelfChanged;
            session.PegsSeen += Follow;
            if (picker != null) picker.Changed += OnPickerChanged;
        }

        private void OnDestroy()
        {
            if (session != null) { session.ShelfChanged -= OnShelfChanged; session.PegsSeen -= Follow; }
            if (picker != null) picker.Changed -= OnPickerChanged;
        }

        private void OnShelfChanged(ShelfPickResult _) => Follow();
        private void OnPickerChanged() { if (_held == null) Follow(); }

        // The pegs and the shelf from the session: once at the start, and whenever either changes.
        private void Follow()
        {
            var entries = PegPicker.EntriesOf(session);
            string now = "";
            foreach (var e in entries) now += e.Peg.Id + (int)e.Peg.Families + (e.Owned ? "+" : "-");
            if (now != _built)
            {
                _built = now;
                _pegs.Clear();
                var families = new List<PegFamily>();
                foreach (var e in entries)
                {
                    families.Add(e.Peg.Families);
                    if (e.Peg.Families == PegFamily.None)
                        Debug.LogWarning($"PegDrum: {e.Peg.name} has no family — it gets a bare side of its own. Tick Families on the asset " +
                                         "(or run Piglings ▸ Barn ▸ Set peg families).", e.Peg);
                }
                _layout = DrumLayout.For(families, drumWidth, drumRadius, maxPegSize);
                for (int i = 0; i < entries.Count; i++) _pegs.Add(new DrumPeg { Index = i, Spot = _layout.Spots[i] });
                _roll.Set(_layout, rollSeconds);
                Forget();
            }
            for (int i = 0; i < entries.Count; i++) _pegs[i].Entry = entries[i];

            _places.Follow(session.ShelfTypes, session.ShelfPlaces);
            foreach (var peg in _pegs)
            {
                int place = _places.PlaceOf(peg.Entry.Peg.Id);
                if (peg.State == DrumPegState.Held || (peg.State == DrumPegState.Flying && peg.Place == place)) continue;
                peg.Place = place;
                peg.State = place >= 0 ? DrumPegState.OnShelf : DrumPegState.OnDrum;
            }
            if (_shown) return;
            _shown = true;
            _roll.Show(OpeningSide());
        }

        // The side to open on: a new peg's, else the first with a peg that can be taken, else the first.
        private int OpeningSide()
        {
            foreach (var p in _pegs) if (p.Entry.New) return p.Spot.Group;
            foreach (var p in _pegs) if (p.Entry.Owned && p.State == DrumPegState.OnDrum) return p.Spot.Group;
            return 0;
        }

        // ---------- every frame ----------

        private void Update()
        {
            if (_layout == null) return;
            bool open = picker != null && picker.IsOpen && !session.GameplayInputBlocked && cam != null && Pointer.current != null;
            Vector2 point = default;
            DrumPeg hovered = null;
            if (open)
            {
                var pointer = Pointer.current;
                point = transform.InverseTransformPoint(cam.ScreenToWorldPoint(pointer.position.ReadValue()));
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                bool down = pointer.press.isPressed;
                if (pointer.press.wasPressedThisFrame && !overUi) Press(point);
                else if (down) Move(point);
                else if (_pressed != null || _held != null || _rolling) Release(point);
                // A finger that has left the screen hovers over nothing.
                if (!down && !overUi && !(pointer is Touchscreen)) hovered = PegAt(point);
                if (!down && _hint.Due(Time.time, hintSeconds)) Hint();
            }
            else if (_pressed != null || _held != null || _rolling) Cancel();

            if (_roll.Step(Time.deltaTime)) { _rolledLandedAt = Time.time; Settled?.Invoke(); }
            float landed = Landed(_rolledLandedAt);
            Roll = _roll.Angle + SliceDrag.Jiggle(Time.time, rollWobble, rattleHz * 1.5f) * landed * landed;
            Animate(hovered);
        }

        // ---------- the hand ----------

        private void Press(Vector2 point)
        {
            _pressPoint = point;
            _pressed = PegAt(point);
            if (_pressed != null) { _grabOffset = PositionOf(_pressed) - point; return; }
            _onHead = OnHead(point);
            if (!_onHead && !OnDrum(point)) return;
            _rolling = true;
            _rolled = false;
            _headTurn = 0f;
            _headLast = AngleOnHead(point);
            _roll.Grab();
        }

        private void Move(Vector2 point)
        {
            var moved = point - _pressPoint;
            if (_rolling)
            {
                if (!_rolled) { if (!SliceDrag.IsDrag(moved.x, moved.y, dragThreshold)) return; _rolled = true; _hint.Finish(); }
                // On the drum the wood under the hand moves with it; on the head it's a wheel.
                if (_onHead)
                {
                    float a = AngleOnHead(point);
                    _headTurn += Mathf.DeltaAngle(_headLast, a);
                    _headLast = a;
                    _roll.DragTo(_headTurn);
                }
                else _roll.DragTo(moved.y / drumRadius * Mathf.Rad2Deg);
                return;
            }
            if (_pressed != null && _held == null)
            {
                if (!_pressed.Entry.Owned || !SliceDrag.IsDrag(moved.x, moved.y, dragThreshold)) return;
                _hint.Finish();
                _held = _pressed;
                _held.State = DrumPegState.Held;
                _lastX = point.x;
                _lean = 0f;
            }
            if (_held == null) return;
            _held.At = point + _grabOffset;
            float speed = Time.deltaTime > 0f ? (point.x - _lastX) / Time.deltaTime : 0f;
            _lastX = point.x;
            _lean = Mathf.Lerp(_lean, Mathf.Clamp(-speed * dragTilt, -12f, 12f), 1f - Mathf.Exp(-12f * Time.deltaTime));
            TargetPlace = NearestPlace(_held.At);
        }

        private void Release(Vector2 point)
        {
            if (_rolling)
            {
                _rolling = false;
                _roll.LetGo();
                if (!_rolled) ClickWood(point);
                return;
            }
            var peg = _pressed;
            _pressed = null;
            if (_held == null) { if (peg != null) { peg.LandedAt = Time.time; _clicked = peg; } return; }   // a click: a wobble (a locked peg says no the same way)

            var held = _held;
            int target = TargetPlace, from = held.Place;
            _held = null;
            TargetPlace = -1;
            switch (SliceDrag.Resolve(from < 0, from, target))
            {
                case SliceDropKind.Swap:
                    var other = PegOn(target);
                    _places.Swap(from, target);
                    picker.Arrange(_places.InOrder());   // the shelf over the pig stands the same way
                    held.Place = target;
                    if (other != null) { other.Place = from; Fly(other, PlaceAt(target), rollSeconds); }
                    break;
                case SliceDropKind.Replace:
                    PutOn(held, target);
                    break;
            }
            Fly(held, held.At, homeSeconds);
        }

        private void PutOn(DrumPeg peg, int place)
        {
            var out_ = PegOn(place);
            string id = peg.Entry.Peg.Id;
            var before = _places.At(place);
            _places.Put(id, place);          // first, so the shelf's change finds it standing there
            if (!picker.Put(peg.Index, before))
            {
                _places.Follow(session.ShelfTypes, session.ShelfPlaces);
                return;
            }
            peg.Place = place;
            if (out_ == null) return;
            out_.Place = -1;
            Fly(out_, PlaceAt(place), rollSeconds);
            // Show where it went, if it hangs out of sight.
            if (Mathf.Cos((out_.Spot.Angle + _roll.Angle) * Mathf.Deg2Rad) < SeenEnough) _roll.RollTo(out_.Spot.Group);
        }

        // A click on the head: that side comes round and its families call out. On the drum: the side above or below comes round.
        private void ClickWood(Vector2 point)
        {
            if (_onHead)
            {
                int side = _layout.GroupAt(AngleOnHead(point) - _roll.Angle);
                if (side < 0) return;
                _hint.Finish();
                _roll.RollTo(side);
                _calling = _layout.Groups[side];
                _callingUntil = Time.time + rollSeconds + 0.9f;
                return;
            }
            float up = (point.y - drumCentre.y) / drumRadius;
            if (up > 0.42f) _roll.RollBy(1);
            else if (up < -0.42f) _roll.RollBy(-1);
            else _rolledLandedAt = Time.time;
        }

        // The picker closed (Back, Esc) or the debug panel opened with something in the hand: nothing is chosen, everything goes home.
        private void Cancel()
        {
            if (_rolling) _roll.LetGo();
            if (_held != null) Fly(_held, _held.At, homeSeconds);
            Forget();
        }

        private void Forget() { _pressed = _held = _clicked = null; _rolling = false; TargetPlace = -1; }

        private void Fly(DrumPeg peg, Vector2 from, float seconds)
        {
            peg.State = DrumPegState.Flying;
            peg.At = peg.FlyFrom = from;
            peg.FlySince = Time.time;
            peg.FlySeconds = seconds;
        }

        // ---------- moving by itself ----------

        private void Hint()
        {
            var can = _pegs.FindAll(p => p.Entry.Owned && p.State == DrumPegState.OnDrum && FacingOf(p) > 0.7f);
            if (can.Count > 0) can[Random.Range(0, can.Count)].LandedAt = Time.time;
            else _rolledLandedAt = Time.time;   // nothing to take on this side: the drum itself
        }

        private void Animate(DrumPeg hovered)
        {
            float ease = 1f - Mathf.Exp(-Time.deltaTime / rattleEase);
            float rolling = Mathf.Clamp01(Mathf.Abs(_roll.Speed) / 260f);
            for (int i = 0; i < _pegs.Count; i++)
            {
                var p = _pegs[i];
                if (p.State == DrumPegState.Flying)
                {
                    float t = (Time.time - p.FlySince) / p.FlySeconds;
                    var to = p.Place >= 0 ? PlaceAt(p.Place) : HomeOf(p, out _);
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                    float arc = p.FlySeconds > homeSeconds ? Mathf.Sin(k * Mathf.PI) * maxPegSize * 0.5f : 0f;
                    p.At = Vector2.Lerp(p.FlyFrom, to, k) + new Vector2(0f, arc);
                    if (t >= 1f) { p.State = p.Place >= 0 ? DrumPegState.OnShelf : DrumPegState.OnDrum; p.LandedAt = Time.time; }
                }
                bool wanted = _held != null ? p.State == DrumPegState.OnShelf && p.Place == TargetPlace
                    : (p == hovered && p.Entry.Owned) || (Time.time < _callingUntil && (p.Entry.Peg.Families & _calling) != 0);
                p.Rattle = Mathf.Lerp(p.Rattle, wanted ? 1f : 0f, ease);
                float landed = Landed(p.LandedAt);
                p.Swing = SliceDrag.Jiggle(Time.time + i * 0.37f, rattleDegrees, rattleHz) * p.Rattle
                          + SliceDrag.Jiggle(Time.time, landDegrees, rattleHz * 1.5f) * landed * landed
                          + (p.State == DrumPegState.OnDrum ? SliceDrag.Jiggle(Time.time + i * 0.21f, rattleDegrees, 7f) * rolling : 0f);
            }
        }

        private float Landed(float at) => Mathf.Clamp01(1f - (Time.time - at) / landSeconds);

        // ---------- what's where ----------

        private float FacingOf(DrumPeg p) { HomeOf(p, out float facing); return facing; }

        private Vector2 PositionOf(DrumPeg p) =>
            p.State == DrumPegState.OnShelf ? PlaceAt(p.Place) : p.State == DrumPegState.OnDrum ? HomeOf(p, out _) : p.At;

        private DrumPeg PegOn(int place)
        {
            string id = _places.At(place);
            return id == null ? null : _pegs.Find(p => p.Entry.Peg.Id == id);
        }

        // The peg under a point: a little bigger than it looks, for fingers. The nearest one wins.
        private DrumPeg PegAt(Vector2 point)
        {
            DrumPeg best = null;
            float nearest = float.MaxValue;
            foreach (var p in _pegs)
            {
                if (p.State != DrumPegState.OnShelf && p.State != DrumPegState.OnDrum) continue;
                if (p.State == DrumPegState.OnDrum && FacingOf(p) < SeenEnough) continue;
                float reach = (p.State == DrumPegState.OnShelf ? shelfPegSize : _layout.PegSize) * 0.65f;
                float d = (PositionOf(p) - point).magnitude;
                if (d > reach || d >= nearest) continue;
                best = p;
                nearest = d;
            }
            return best;
        }

        private int NearestPlace(Vector2 point)
        {
            int best = -1;
            float nearest = dropReach;
            for (int i = 0; i < _places.Count; i++)
            {
                float d = (PlaceAt(i) - point).magnitude;
                if (d < nearest) { nearest = d; best = i; }
            }
            return best;
        }

        private bool OnDrum(Vector2 p) => Mathf.Abs(p.x - drumCentre.x) < drumWidth / 2f + 0.1f && Mathf.Abs(p.y - drumCentre.y) < drumRadius;
        private bool OnHead(Vector2 p) => (p - headCentre).magnitude < headRadius * 1.05f;
        private float AngleOnHead(Vector2 p) => Mathf.Atan2(p.y - headCentre.y, p.x - headCentre.x) * Mathf.Rad2Deg;
    }
}
