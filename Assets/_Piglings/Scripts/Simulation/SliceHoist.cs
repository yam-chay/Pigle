using System.Collections.Generic;
using Piglings.Definitions;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// The wall choice's hoist (#153): a beam comes out from under the roof; the slices to choose from hang on its ropes, and the slice that
    /// comes off the wall falls into the crate on the other side. The crate's weight lifts the slices; what lies in it can be taken back.
    /// The crate holds one slice, the last that came off, until another night is picked.
    ///
    /// SlicePicker owns the hand and the rules: it asks what is under the pointer (PieceAt), takes a piece (Take) and says how it ended
    /// (Placed, Return, Knock). This component owns where things hang and how they move; HoistLayout does the maths. Nothing here is physical:
    /// springs on pictures, made when the hoist opens and lit like the tower's slices. Set up by Piglings ▸ Barn ▸ Set up the hoist.
    /// </summary>
    public sealed class SliceHoist : MonoBehaviour
    {
        /// <summary>The piece in the crate, as an index (the hanging ones are 0, 1, 2…).</summary>
        public const int Crate = 1000;

        [Header("Pictures (Art/Barn/Hoist)")]
        [SerializeField] private Sprite beam;
        [SerializeField] private Sprite wheel;
        [Tooltip("One length of rope, repeated along the way.")]
        [SerializeField] private Sprite rope;
        [SerializeField] private Sprite knot;
        [Tooltip("Under every loose slice: its outline and its thickness. And the rim around that, under the pointer.")]
        [SerializeField] private Sprite slab;
        [SerializeField] private Sprite rim;
        [SerializeField] private Sprite crateBack;
        [SerializeField] private Sprite crateFront;
        [Tooltip("Sits on the crate, and flies off when something falls in. Empty = no bird.")]
        [SerializeField] private Sprite bird;
        [SerializeField] private Sprite birdFlying;

        [Header("Not won yet")]
        [SerializeField] private Color lockedTint = new Color(0.5f, 0.43f, 0.53f, 1f);
        [SerializeField] private Sprite lockSprite;
        [Tooltip("The lock's height × a slice's.")]
        [SerializeField, Range(0.1f, 1f)] private float lockSize = 0.6f;

        [Header("Feel")]
        [Tooltip("The beam comes out, and goes back in, in this time (seconds).")]
        [SerializeField, Min(0.01f)] private float openSeconds = 0.45f;
        [Tooltip("How much the wind moves what hangs (0 = still).")]
        [SerializeField, Range(0f, 2f)] private float wind = 1f;
        [Tooltip("How much a passing hand pushes what hangs (0 = not at all).")]
        [SerializeField, Range(0f, 2f)] private float push = 1f;
        [Tooltip("A slice from the wall falls into the crate in this time (seconds).")]
        [SerializeField, Min(0.05f)] private float fallSeconds = 0.72f;
        [Tooltip("A slice dropped beside the wall goes back to its place in this time (seconds).")]
        [SerializeField, Min(0.05f)] private float returnSeconds = 0.3f;
        [Tooltip("After a slice went onto the wall, a new one hangs in its place this much later (seconds).")]
        [SerializeField, Min(0f)] private float refillSeconds = 0.5f;
        [Tooltip("A slice grows by this under the pointer (0.05 = 5%).")]
        [SerializeField, Range(0f, 0.3f)] private float hoverGrow = 0.05f;

        // One number on a spring: kicked, pulled back, settling.
        private struct Spring
        {
            public float At, Speed;
            public void Step(float to, float pull, float drag, float dt) { Speed = (Speed + (to - At) * pull * dt) * Mathf.Exp(-drag * dt); At += Speed * dt; }
            public void Clamp(float most) { if (Mathf.Abs(At) <= most) return; At = Mathf.Clamp(At, -most, most); Speed = 0f; }
        }

        private sealed class Row
        {
            public WallSliceDefinition Slice; public HoistPiece Piece; public bool Locked;
            public bool Here = true;           // hanging (not in the hand, not on its way back)
            public float Grown = 1f, Wait;     // a new one: how far it has grown, and how long until it comes
            public Spring X, Y, Turn; public float Hover;
        }

        private sealed class Flight
        {
            public HoistPiece Piece; public int To; public Vector2 From; public float Degrees, Scale, Seconds, Arc, Squeeze, T;
        }

        private readonly List<Row> _rows = new List<Row>();
        private readonly List<Flight> _flights = new List<Flight>();
        private readonly List<SpriteRenderer> _ropes = new List<SpriteRenderer>(), _knots = new List<SpriteRenderer>();
        private Transform _root;
        private NightSession _session;
        // Values, not the slice they come from: the tower is built again at every change, and its old slices are gone.
        private HoistPiece.Style _like;
        private int _order;                    // the tower's slices' sorting order: everything here is sorted around it
        private HoistLayout _at;
        private float _centre, _height;        // the barn's middle; a slice's height
        private SpriteRenderer _beamRight, _beamLeft, _wheelRight, _wheelLeft, _crateBack, _crateFront, _bird;
        private HoistPiece _inCrate;
        private WallSliceDefinition _crateSlice;
        private int _night = -1;               // the night the crate's slice belongs to
        private Spring _crateX, _crateY, _crateTurn, _lift;
        private float _crateHover, _turned, _open;
        private bool _wanted;
        private int _hovered = -1, _taken = -1;
        private Vector2 _lastHand; private bool _handKnown;
        private int _ropeCount, _knotCount;
        private Vector2 _birdFrom; private float _birdT = 1f, _birdBack; private bool _birdOnBeam;

        /// <summary>It is out, or coming out.</summary>
        public bool IsOut => _wanted;

        // ---------- what the picker calls ----------

        /// <summary>The camera stands at the tower: hang tonight's slices and come out. Nothing happens if it is out already.</summary>
        public void Open(NightSession session, Camera cam)
        {
            if (_wanted || session == null || cam == null) return;
            var tower = session.Tower;
            var like = tower != null ? tower.SliceLook(0) : null;
            if (like == null) return;
            _wanted = true;
            _session = session;
            if (_night != session.NightIndex) { _night = session.NightIndex; _crateSlice = null; }
            Build(tower, like, cam);
        }

        /// <summary>Back in under the roof.</summary>
        public void Close() { _wanted = false; _hovered = -1; _handKnown = false; }

        /// <summary>The slice under a world point that can be taken: a hanging one, Crate, or -1. Locked ones can't.</summary>
        public int PieceAt(Vector2 world)
        {
            if (!_wanted || _open < 0.95f) return -1;
            if (_crateSlice != null && _inCrate.Shown && !_flights.Exists(f => f.To == Crate) && Over(world, InCrate(out _))) return Crate;
            for (int i = 0; i < _rows.Count; i++)
                if (!_rows[i].Locked && _rows[i].Here && Over(world, RowAt(i, out _))) return i;
            return -1;
        }

        /// <summary>The middle of a piece that hangs or lies in the crate, and its size (world): for its tag (#162).</summary>
        public Bounds PlaceOf(int piece)
        {
            float size = HoistLayout.PieceSize * _at.Scale;
            return new Bounds(piece == Crate ? InCrate(out _) : RowAt(piece, out _), new Vector3(BarnWidth.Narrow * size, _height * size, 0f));
        }

        public WallSliceDefinition SliceOf(int piece) => piece == Crate ? _crateSlice : piece >= 0 && piece < _rows.Count ? _rows[piece].Slice : null;

        /// <summary>Every frame from the picker: what the pointer is on (PieceAt; -1 = nothing, or something is being dragged) and where it is.</summary>
        public void Hand(int hovered, Vector2 world)
        {
            _hovered = hovered;
            float dx = _handKnown ? Mathf.Clamp(world.x - _lastHand.x, -0.45f, 0.45f) * push : 0f;
            _lastHand = world;
            _handKnown = true;
            if (dx == 0f || _root == null) return;
            for (int i = 0; i < _rows.Count; i++)
                if (Over(world, RowAt(i, out _))) { _rows[i].X.Speed += dx * 0.25f; _rows[i].Turn.Speed -= dx * 6f; }
            if (Over(world, InCrate(out _))) _crateX.Speed += dx * 0.4f;
        }

        /// <summary>A piece leaves for the hand. Its size there (× the tower's).</summary>
        public float Take(int piece)
        {
            float size = HoistLayout.PieceSize * _at.Scale;
            _taken = piece;
            if (piece == Crate) { _crateSlice = null; _inCrate.Shown = false; _crateY.Speed = 1f; return size; }
            var row = _rows[piece];
            row.Here = false;
            row.Y.Speed = 2.1f;     // the ropes jump, lighter by one
            row.Turn.Speed = Random.Range(-45f, 45f);
            for (int i = 0; i < _rows.Count; i++) if (i != piece) _rows[i].Y.Speed += 0.8f;
            return size;
        }

        /// <summary>The taken piece is on the wall: another like it comes onto the ropes (the crate stays empty until something falls in).</summary>
        public void Placed(int piece)
        {
            _taken = -1;
            if (piece < 0 || piece >= _rows.Count) return;
            _rows[piece].Wait = refillSeconds;
            _rows[piece].Grown = 0f;
        }

        /// <summary>The taken piece was dropped beside the wall: it flies home from where the hand let go.</summary>
        public void Return(int piece, WallSliceDefinition slice, Vector2 from, float degrees)
        {
            _taken = -1;
            if (slice == null || _root == null) return;
            if (piece == Crate) _crateSlice = slice;
            Fly(slice, piece, from, degrees, returnSeconds, 0.35f);
        }

        /// <summary>This slice came off the wall (its middle at <paramref name="from"/>): it falls into the crate.</summary>
        public void Knock(WallSliceDefinition slice, Vector2 from)
        {
            if (slice == null || _root == null) return;
            _crateSlice = slice;
            Fly(slice, Crate, from, 0f, fallSeconds, 1.45f);
        }

        /// <summary>A loose slice for the hand, as wide as the wall it is for, drawn over everything here. The caller destroys it (its Root).</summary>
        public HoistPiece NewPiece(WallSliceDefinition slice) => Loose("Dragged slice", transform, slice, _order + 110);

        private HoistPiece Loose(string name, Transform parent, WallSliceDefinition slice, int order)
        {
            var piece = new HoistPiece(name, parent, _like, order);
            piece.Dress(_session.Tower.SpriteFor(slice.Sprite), _session.Tower.Width.Wall - BarnWidth.Narrow);
            return piece;
        }

        // ---------- making it ----------

        private void Build(TowerBuilder tower, SpriteRenderer like, Camera cam)
        {
            if (_root != null) Destroy(_root.gameObject);
            _rows.Clear(); _flights.Clear(); _ropes.Clear(); _knots.Clear();
            _open = 0f;
            _taken = -1;
            _lift = _crateX = _crateY = _crateTurn = default;
            _root = new GameObject("Hoist (made at play)").transform;
            _root.SetParent(transform, worldPositionStays: false);
            _centre = tower.CentreX;
            _height = tower.SliceHeight;
            _order = like.sortingOrder;
            _like = new HoistPiece.Style
            {
                Material = like.sharedMaterial, Layer = like.sortingLayerID, WallHeight = _height,
                WallScale = Mathf.Abs(like.transform.lossyScale.x), Slab = slab, Rim = rim,
            };

            var choices = _session.SlicesToChoose();
            int owned = choices.Count;
            choices.AddRange(_session.LockedSlices());
            float half = cam.orthographicSize;
            _at = HoistLayout.Fit(tower.TopY, tower.Width.Wall / 2f, cam.transform.position.y - half, half * cam.aspect, half, choices.Count);

            // Sorted around the tower's slices: the beam behind the barn, all that hangs in front of it.
            int on = _order;
            _beamRight = Look("Beam right", beam, on - 50);
            _beamLeft = Look("Beam left", beam, on - 50);
            _beamLeft.flipX = true;
            _crateBack = Look("Crate back", crateBack, on + 21);
            _inCrate = new HoistPiece("In the crate", _root, _like, on + 22);
            _crateFront = Look("Crate front", crateFront, on + 28);
            _wheelRight = Look("Wheel right", wheel, on + 29);
            _wheelLeft = Look("Wheel left", wheel, on + 29);
            _bird = Look("Bird", bird, on + 40);
            _birdT = 1f; _birdOnBeam = _crateSlice != null; _birdBack = Time.time + 3f;
            ShowInCrate();

            for (int i = 0; i < choices.Count; i++)
            {
                var row = new Row { Slice = choices[i], Locked = i >= owned, Piece = new HoistPiece($"Hanging {choices[i].Id}", _root, _like, on + 30) };
                row.Piece.Dress(choices[i].Sprite != null ? choices[i].Sprite : like.sprite, 0f);
                if (row.Locked) row.Piece.ShowLocked(lockedTint, lockSprite, lockSize);
                _rows.Add(row);
            }
            Draw();
        }

        private SpriteRenderer Look(string name, Sprite sprite, int order)
        {
            var look = new GameObject(name).AddComponent<SpriteRenderer>();
            look.transform.SetParent(_root, worldPositionStays: false);
            look.sprite = sprite;
            look.sharedMaterial = _like.Material;
            look.sortingLayerID = _like.Layer;
            look.sortingOrder = order;
            return look;
        }

        private void ShowInCrate()
        {
            _inCrate.Shown = _crateSlice != null;
            if (_crateSlice != null) _inCrate.Dress(_crateSlice.Sprite, 0f);
        }

        private void Fly(WallSliceDefinition slice, int to, Vector2 from, float degrees, float seconds, float arc)
        {
            // From the wall or the hand it is as wide as the barn, and in its place as narrow as the others: squeezed on the way.
            float wider = _session.Tower.Width.Wall - BarnWidth.Narrow;
            var flight = new Flight
            {
                Piece = Loose("Flying " + slice.Id, _root, slice, _order + 60), To = to, From = from, Degrees = degrees, Scale = 1f, Seconds = seconds, Arc = arc,
                Squeeze = BarnWidth.Narrow / (BarnWidth.Narrow + wider),
            };
            _flights.Add(flight);
            Pose(flight);
        }

        // ---------- where things are ----------

        private Vector2 WheelAt(float side)
        {
            // Closed, the beam's end is behind the wall.
            float hidden = _at.Wall - 0.5f * _at.Scale;
            return new Vector2(_centre + side * Mathf.Lerp(hidden, _at.HangX, Eased), _at.BeamY + 0.13f * _at.Scale);
        }

        private float Eased => _open * _open * (3f - 2f * _open);

        private Vector2 RowAt(int i, out float degrees)
        {
            var row = _rows[i];
            degrees = HoistLayout.Tilt(i) + row.Turn.At;
            var home = new Vector2(_centre + _at.HangX + _at.Aside(i) + row.X.At * _at.Scale, _at.PieceY(i) + (row.Y.At + _lift.At) * _at.Scale);
            return Vector2.Lerp(WheelAt(1f), home, Eased);
        }

        private Vector2 CrateAt(out float degrees)
        {
            degrees = _crateTurn.At;
            var home = new Vector2(_centre - _at.HangX + _crateX.At * _at.Scale, _at.CrateY + (_crateY.At - _lift.At * 1.7f) * _at.Scale);
            return Vector2.Lerp(WheelAt(-1f), home, Eased);
        }

        private Vector2 InCrate(out float degrees)
        {
            var crate = CrateAt(out float turn);
            degrees = turn + 7.5f;     // it lies as it fell, one corner up
            return From(crate, turn, 0.02f, 0.73f);
        }

        // A point fixed to something: across and up from its middle (for Scale 1), turned with it.
        private Vector2 From(Vector2 at, float degrees, float across, float up) =>
            at + (Vector2)(Quaternion.Euler(0f, 0f, degrees) * new Vector3(across, up, 0f)) * (_at.Scale * Eased);

        private bool Over(Vector2 world, Vector2 middle)
        {
            float size = HoistLayout.PieceSize * _at.Scale;
            return Mathf.Abs(world.x - middle.x) < BarnWidth.Narrow / 2f * size + 0.08f && Mathf.Abs(world.y - middle.y) < _height / 2f * size + 0.12f;
        }

        // ---------- every frame ----------

        private void Update()
        {
            if (_root == null) return;
            _open = Mathf.MoveTowards(_open, _wanted ? 1f : 0f, Time.deltaTime / openSeconds);
            if (!_wanted && _open <= 0f)
            {
                Destroy(_root.gameObject);
                _root = null;
                _rows.Clear(); _flights.Clear(); _ropes.Clear(); _knots.Clear();
                return;
            }
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            for (; dt > 0f; dt -= 0.01f) Step(Mathf.Min(dt, 0.01f));   // small steps: the springs feel the same at any frame rate
            for (int i = _flights.Count - 1; i >= 0; i--) Advance(_flights[i]);
            MoveBird();
            Draw();
        }

        private void Step(float dt)
        {
            float t = Time.time;
            float gust = (Mathf.Sin(t * 0.9f) * 0.045f + Mathf.Sin(t * 0.37f + 1f) * 0.055f) * wind;
            float before = _lift.At;
            bool full = _crateSlice != null && _inCrate.Shown;
            _lift.Step((full ? 0.22f : 0f) - (_taken >= 0 && _taken != Crate ? 0.05f : 0f), 40f, 3.2f, dt);
            _turned += (_lift.At - before) * 240f;

            float aboveX = 0f, aboveY = 0f;
            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                // Each one follows the one it hangs from.
                row.X.Step(Mathf.Clamp(aboveX * 1.08f, -0.33f, 0.33f) + gust * 0.5f, 14f, 1.4f, dt);
                row.X.Clamp(HoistLayout.PieceSway);
                row.Y.Step(aboveY * 0.7f - (i == _hovered ? 0.05f : 0f) + (row.Here ? 0f : 0.1f), 130f, 5f, dt);
                row.Y.Clamp(0.3f);
                row.Turn.Step(Mathf.Clamp((row.X.At - aboveX) * 30f, -5f, 5f) + Mathf.Sin(t * 1.15f + i * 1.9f) * 0.8f * wind, 42f, 2.2f, dt);
                row.Turn.Clamp(9f);
                aboveX = row.X.At;
                aboveY = row.Y.At;
                row.Hover = Mathf.Lerp(row.Hover, i == _hovered ? 1f : 0f, 1f - Mathf.Exp(-14f * dt));
                if (row.Wait > 0f)
                {
                    row.Wait -= dt;
                    if (row.Wait > 0f) continue;
                    row.Here = true;
                    row.Y.Speed = -1.4f;     // its weight pulls the ropes
                    row.Turn.Speed = Random.Range(-55f, 55f);
                }
                if (row.Here) row.Grown = Mathf.MoveTowards(row.Grown, 1f, dt * 5f);
            }
            _crateX.Step(gust * -1.3f, 11f, 0.8f, dt);
            _crateX.Clamp(HoistLayout.CrateSway);
            _crateY.Step(0f, 120f, 5f, dt);
            _crateY.Clamp(0.4f);
            _crateTurn.Step(_crateX.At * 20f, 40f, 2f, dt);
            _crateTurn.Clamp(8f);
            _crateHover = Mathf.Lerp(_crateHover, _hovered == Crate ? 1f : 0f, 1f - Mathf.Exp(-14f * dt));
        }

        private void Advance(Flight flight)
        {
            flight.T = Mathf.Min(1f, flight.T + Time.deltaTime / flight.Seconds);
            if (flight.T < 1f) { Pose(flight); return; }
            _flights.Remove(flight);
            Destroy(flight.Piece.Root.gameObject);
            if (flight.To == Crate)
            {
                ShowInCrate();
                _crateY.Speed = -2.9f;
                _crateTurn.Speed += Random.Range(-55f, 55f);
                ScareBird(4.5f);
            }
            else
            {
                var row = _rows[flight.To];
                row.Here = true;
                row.Grown = 1f;
                row.Y.Speed = -1.7f;
                row.Turn.Speed = Random.Range(-55f, 55f);
            }
        }

        private void Pose(Flight flight)
        {
            float t = flight.T, degrees;
            var to = flight.To == Crate ? InCrate(out degrees) : RowAt(flight.To, out degrees);
            // Up a little, then down faster and faster, with a turn on the way.
            float x = Mathf.Lerp(flight.From.x, to.x, t);
            float y = Mathf.Lerp(flight.From.y, to.y, t * t) + Mathf.Sin(t * Mathf.PI) * flight.Arc * (1f - t * 0.5f);
            float turn = Mathf.LerpAngle(flight.Degrees, degrees, t) + Mathf.Sin(t * Mathf.PI) * (flight.To == Crate ? 28f : 0f);
            flight.Piece.Place(new Vector2(x, y), turn, Mathf.Lerp(flight.Scale, HoistLayout.PieceSize * _at.Scale, t), Mathf.Lerp(1f, flight.Squeeze, t));
        }

        // ---------- the bird ----------

        private Vector2 Perch(bool onBeam)
        {
            if (onBeam) return WheelAt(-1f) + new Vector2(0.45f, 0f) * _at.Scale;
            var crate = CrateAt(out float turn);
            return From(crate, turn, 1.02f, 0.81f);
        }

        private void ScareBird(float seconds)
        {
            if (!_birdOnBeam) { _birdFrom = Perch(false); _birdOnBeam = true; _birdT = 0f; }
            _birdBack = Time.time + seconds;
        }

        private void MoveBird()
        {
            if (_bird.sprite == null) return;
            if (!_birdOnBeam && _birdT >= 1f && _handKnown && (_lastHand - Perch(false)).magnitude < 0.8f * _at.Scale) ScareBird(5f);
            if (_birdOnBeam && _birdT >= 1f && Time.time > _birdBack && _flights.Count == 0) { _birdFrom = Perch(true); _birdOnBeam = false; _birdT = 0f; }
            bool flying = _birdT < 1f;
            _birdT = Mathf.Min(1f, _birdT + Time.deltaTime / 0.8f);
            var to = Perch(_birdOnBeam);
            float t = Mathf.SmoothStep(0f, 1f, _birdT), hop = Time.time % 3.4f;
            var at = flying ? Vector2.Lerp(_birdFrom, to, t) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 0.65f * _at.Scale)
                : to + Vector2.up * (hop < 0.24f ? Mathf.Sin(hop / 0.24f * Mathf.PI) * 0.1f * _at.Scale : 0f);
            _bird.sprite = flying && birdFlying != null && Time.time % 0.18f < 0.09f ? birdFlying : bird;
            _bird.flipX = _birdOnBeam;
            Put(_bird, at, 0f);
        }

        // ---------- drawing ----------

        private void Draw()
        {
            _ropeCount = _knotCount = 0;
            Vector2 right = WheelAt(1f), left = WheelAt(-1f);
            float k = _at.Scale;
            Put(_beamRight, right + new Vector2(-0.22f, -0.13f) * k, 0f, 1f);
            Put(_beamLeft, left + new Vector2(0.22f, -0.13f) * k, 0f, 1f);
            Put(_wheelRight, right, -_turned);
            Put(_wheelLeft, left, -_turned);
            int behind = _order - 50, front = _order + 20;
            Rope(left + new Vector2(0f, 0.17f * k), right + new Vector2(0f, 0.17f * k), behind);

            if (_rows.Count > 0)
            {
                // The ropes run behind the slices from top to bottom, so a slice that was taken leaves them hanging.
                float across = BarnWidth.Narrow * HoistLayout.PieceSize * 0.36f, up = _height * HoistLayout.PieceSize / 2f;
                var first = RowAt(0, out _);
                var yoke = Vector2.Lerp(right, first + new Vector2(0f, 1.02f * k), Eased);
                Rope(right + new Vector2(0.18f * k * Eased, 0f), yoke, front);
                Knot(yoke, 0f, front + 1);
                for (int side = -1; side <= 1; side += 2)
                {
                    var from = yoke;
                    for (int i = 0; i < _rows.Count; i++)
                    {
                        var at = RowAt(i, out float degrees);
                        Vector2 top = From(at, degrees, side * across, up), bottom = From(at, degrees, side * across, -up);
                        Rope(from, top, front);
                        Rope(top, bottom, front);
                        Knot(top + Vector2.down * (0.03f * k), degrees, front + 16);
                        from = bottom;
                    }
                    var end = from + new Vector2(_rows[_rows.Count - 1].X.At * 0.3f, -0.24f) * (k * Eased);
                    Rope(from, end, front);
                    Knot(end, 0f, front + 1);
                }
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                row.Piece.Shown = row.Here && row.Grown > 0.01f;
                if (!row.Piece.Shown) continue;
                var at = RowAt(i, out float degrees);
                row.Piece.Place(at, degrees, HoistLayout.PieceSize * k * Eased * (1f + hoverGrow * row.Hover) * Mathf.SmoothStep(0.4f, 1f, row.Grown));
                row.Piece.Glow = row.Hover;
            }

            var crate = CrateAt(out float turn);
            var hook = Vector2.Lerp(left, crate + new Vector2(0f, 1.58f * k), Eased);
            Rope(left + new Vector2(-0.18f * k * Eased, 0f), hook, front);
            Knot(hook, 0f, front + 8);
            for (int side = -1; side <= 1; side += 2) Rope(hook, From(crate, turn, side * 1.11f, 0.64f), front + 7);
            Put(_crateBack, crate, turn);
            Put(_crateFront, From(crate, turn, 0f, -0.067f), turn);
            if (_inCrate.Shown)
            {
                var at = InCrate(out float degrees);
                _inCrate.Place(at, degrees, HoistLayout.PieceSize * k * Eased);
                _inCrate.Glow = _crateHover;
            }
            for (int i = _ropeCount; i < _ropes.Count; i++) _ropes[i].enabled = false;
            for (int i = _knotCount; i < _knots.Count; i++) _knots[i].enabled = false;
        }

        // The beam keeps its size while it slides; everything else grows as the hoist comes out.
        private void Put(SpriteRenderer look, Vector2 at, float degrees, float grown = -1f)
        {
            look.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, degrees));
            look.transform.localScale = Vector3.one * (_at.Scale * (grown < 0f ? Mathf.Max(0.01f, Eased) : grown));
        }

        private void Rope(Vector2 from, Vector2 to, int order)
        {
            if (rope == null) return;
            if (_ropeCount == _ropes.Count)
            {
                var made = Look("Rope", rope, order);
                made.drawMode = SpriteDrawMode.Tiled;
                _ropes.Add(made);
            }
            var look = _ropes[_ropeCount++];
            Vector2 way = to - from;
            look.enabled = way.sqrMagnitude > 1e-5f;
            look.sortingOrder = order;
            look.transform.SetPositionAndRotation((from + to) / 2f, Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg));
            look.transform.localScale = Vector3.one * _at.Scale;
            look.size = new Vector2(Mathf.Max(0.01f, way.magnitude / _at.Scale), rope.bounds.size.y);
        }

        private void Knot(Vector2 at, float degrees, int order)
        {
            if (knot == null) return;
            if (_knotCount == _knots.Count) _knots.Add(Look("Knot", knot, order));
            var look = _knots[_knotCount++];
            look.enabled = true;
            look.sortingOrder = order;
            Put(look, at, degrees);
        }
    }
}
