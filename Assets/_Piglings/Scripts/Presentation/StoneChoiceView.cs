using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Piglings.Presentation
{
    /// <summary>
    /// Draws the stone choice (#159, StoneChoice) as in the approved sketch: the rug's own pile grows with the camera into the middle of a row
    /// of piles, each on its cloth with a wooden sign. The pig stands beside the light with one throw on his head. Under them a trough that
    /// hits have filled, a wolfbot at its front, and at its end the next evolution as a dark shape, with only what it adds in gold. Opened, one
    /// throw is large beside six bars with one scale for every kind.
    /// Everything is drawn again every frame by StagePainter, in the stage's pixels, on its own layer over the room. Reads only.
    /// Set up by Piglings ▸ Barn ▸ Set up the stone choice.
    /// </summary>
    public sealed class StoneChoiceView : MonoBehaviour
    {
        /// <summary>A stone's sprite as the game has it, the same drawing large, and its plain white shape (the dark ones ahead and the gold rims).</summary>
        [System.Serializable]
        public struct StoneArt { public Sprite look, large, shape; }

        [SerializeField] private StoneChoice choice;
        [SerializeField] private NightSession session;
        [SerializeField] private RugStonesView rug;
        [Tooltip("The cloth under the rug's stones (StoneCloth): the middle pile's cloth starts from it.")]
        [SerializeField] private SpriteRenderer rugCloth;
        [Tooltip("The barn room's pig. A copy of him, breathing, stands beside the piles.")]
        [SerializeField] private Transform roomPig;

        [Header("Pictures (Art/Barn/StoneChoice). A picture's Pixels Per Unit is its pixels per stage pixel")]
        [SerializeField] private Sprite ground;
        [SerializeField] private Sprite corners;
        [SerializeField] private Sprite lightCone;
        [SerializeField] private Sprite glow;
        [SerializeField] private Sprite disc;
        [SerializeField] private Sprite cloth;
        [SerializeField] private Sprite clothShape;
        [SerializeField] private Sprite sign;
        [SerializeField] private Sprite sack;
        [SerializeField] private Sprite padlock;
        [SerializeField] private Sprite back;
        [SerializeField] private Sprite rope;
        [SerializeField] private Sprite trough;
        [SerializeField] private Sprite troughInside;
        [SerializeField] private Sprite troughFill;
        [SerializeField] private Sprite notch;
        [SerializeField] private Sprite wolf;
        [SerializeField] private Sprite board;
        [SerializeField] private Sprite bar;
        [SerializeField] private Sprite ring;
        [SerializeField] private Sprite ringLarge;
        [SerializeField] private Sprite dashes;
        [SerializeField] private Sprite dashesLarge;
        [SerializeField] private Sprite hitStar;
        [SerializeField] private Sprite points;
        [SerializeField] private Sprite size;
        [SerializeField] private Sprite weight;
        [SerializeField] private Sprite clock;
        [SerializeField] private StoneArt[] stones = new StoneArt[0];

        [Header("Drawing")]
        [Tooltip("Sprite-Unlit-Default: the choice has its own light.")]
        [SerializeField] private Material material;
        [Tooltip("The game font's outline. Set by Piglings > UI > 3.")]
        [SerializeField] private Material wordMaterial;
        [Tooltip("How thick the letters' outline is here (the big signs carry more than the numbers over the wall).")]
        [SerializeField, Range(0f, 0.5f)] private float wordOutline = 0.4f;
        [SerializeField] private string sortingLayer = "PopUp";
        [SerializeField] private int firstOrder = 500;

        [Header("Life")]
        [Tooltip("The pig throws one at the wolfbot on the trough this often (seconds; 0 = never by himself).")]
        [SerializeField, Min(0f)] private float throwEvery = 4.2f;

        private static readonly Color Gold = new Color32(0xFF, 0xD4, 0x5E, 255), RimGold = new Color32(0xFF, 0xD6, 0x6E, 230), Dark = new Color32(0x3A, 0x24, 0x30, 255),
            Ink = new Color32(0x29, 0x21, 0x2F, 255), Cream = new Color32(0xFF, 0xF6, 0xE6, 255), PaleGold = new Color32(0xFF, 0xF3, 0xCF, 255), Dust = new Color32(0xC9, 0xA6, 0x85, 255), Hole = new Color32(0x4A, 0x33, 0x2B, 255);

        private const float ArtMargin = 128f / 114f;      // a stone's drawing is this much wider than the stone
        private const float RingRoom = 1.1f;             // a ring's picture is this much wider than its line
        private const float PigHeight = 356f;
        private static readonly StoneStat[] Stats = { StoneStat.Pieces, StoneStat.Points, StoneStat.Size, StoneStat.Weight, StoneStat.Pile, StoneStat.PerHour };

        private struct Spring
        {
            public float At, Speed;
            public void Step(float to, float pull, float drag, float dt) { Speed = (Speed + (to - At) * pull * dt) * Mathf.Exp(-drag * dt); At += Speed * dt; }
        }

        // One throw in the air.
        private sealed class Flight { public int Kind; public Vector2 From, To; public float Up, Seconds, T, SizeFrom, SizeTo, Turns; public bool ToHead, AtWolf; }
        private struct Puff { public Vector2 At, Speed; public float Life, Fade, Size; }

        private struct RugStone { public float X, Y, Diameter, Turn; }

        private StagePainter _paint;
        private Transform _root;
        private Material _words;
        private GameObject _pig;
        private SortingGroup _pigOrder;
        private float _pigScale = 1f; private Vector2 _pigFeet;      // his size in the stage's pixels, and his feet from his own pivot
        private readonly Dictionary<Sprite, StoneArt> _art = new Dictionary<Sprite, StoneArt>();
        private readonly List<Flight> _flights = new List<Flight>();
        private readonly List<Puff> _puffs = new List<Puff>();
        private readonly List<Vector3> _stars = new List<Vector3>();      // x, y, age 0..1
        private readonly List<PileStand> _stands = new List<PileStand>();
        private readonly List<int> _drawOrder = new List<int>();
        private readonly Dictionary<int, List<HeapPlace>> _places = new Dictionary<int, List<HeapPlace>>();
        private readonly float[] _most = new float[6];
        private readonly Dictionary<int, string> _names = new Dictionary<int, string>();
        private List<RugStone> _onRug; private int _onRugKind = -1;
        private Spring _big, _swing, _wolfX, _wolfTurn;
        private float _t, _hop, _bump, _nextThrow;
        private bool _drawing;
        private string _done; private int _doneFor = -1, _doneOf = -1;
        private float _lastPointerX;

        // This frame's, read once.
        private float _zoom, _open, _in;
        private StoneFacts _facts; private int _on;

        // ---------- life ----------

        private void Awake()
        {
            foreach (var stone in stones) if (stone.look != null) _art[stone.look] = stone;
        }

        private void Start()
        {
            if (choice == null || session == null || rug == null) { Debug.LogWarning("StoneChoiceView: run Piglings > Barn > Set up the stone choice.", this); return; }
            choice.StandOn(rug.Ground, rug.StoneScale);
            choice.Taken += OnTaken;
            choice.Opened += OnOpened;
            choice.TroughTapped += OnTroughTapped;
        }

        private void OnDestroy()
        {
            if (choice != null) { choice.Taken -= OnTaken; choice.Opened -= OnOpened; choice.TroughTapped -= OnTroughTapped; }
            if (_words != null) Destroy(_words);
        }

        private void LateUpdate()
        {
            bool shown = choice != null && choice.Shown && choice.Facts != null && session != null && rug != null;
            if (shown != _drawing) { _drawing = shown; if (shown) Enter(); else Leave(); }
            if (!shown) return;

            _zoom = choice.Zoom; _open = StoneStage.Ease(choice.Open); _on = choice.On; _facts = choice.Facts; _in = StoneStage.Part(_zoom, 0.7f, 1f);
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            for (float left = dt; left > 1e-5f; left -= 0.0085f) Step(Mathf.Min(left, 0.0085f));
            // The rug's stones stay under ours for the first moment, so nothing blinks. With another kind in his hand they are the old ones.
            rug.Show(_zoom < 0.15f && !choice.Picker.HasNewWeapon);

            _paint.Begin();
            Draw();
            _paint.End();
        }

        private void Enter()
        {
            if (_root == null) Make();
            _root.gameObject.SetActive(true);
            _root.position = new Vector3(choice.Floor.x, choice.Floor.y, 0f);
            _root.localScale = Vector3.one * choice.Pixel;
            _flights.Clear(); _puffs.Clear(); _stars.Clear(); _places.Clear(); _names.Clear();
            _big = _swing = _wolfX = _wolfTurn = default;
            _nextThrow = After(3f); _hop = _bump = 0f; _onRugKind = -1; _doneFor = -1;
            var kinds = new List<StoneFacts>();
            foreach (var entry in choice.Picker.Entries) if (entry.Facts != null) kinds.Add(entry.Facts);
            foreach (var stat in Stats) _most[(int)stat] = StoneFacts.MostOf(stat, kinds);
        }

        private void Leave()
        {
            if (_root != null) _root.gameObject.SetActive(false);
            if (rug != null) rug.Show(true);
        }

        private void Make()
        {
            _root = new GameObject("Stone choice (made at play)").transform;
            _root.SetParent(transform, worldPositionStays: false);
            if (wordMaterial != null)
            {
                _words = new Material(wordMaterial) { name = "Stone choice words" };
                _words.SetFloat("_OutlineWidth", wordOutline);
                _words.SetFloat("_FaceDilate", wordOutline);
            }
            else Debug.LogWarning("StoneChoiceView: no Word Material, so the letters have no outline. Run Piglings > UI > 3. Set the game's font everywhere.", this);
            int layer = SortingLayer.NameToID(sortingLayer);
            _paint = new StagePainter(_root, material, _words, layer);
            MakePig(layer);
        }

        // The room's own pig again: he breathes, and he is sharp up close.
        private void MakePig(int layer)
        {
            if (roomPig == null || !BarnBounds.TryOf(roomPig, out var b) || b.size.y <= 0f) return;
            float own = Mathf.Max(1e-4f, Mathf.Abs(roomPig.lossyScale.y));
            _pig = Instantiate(roomPig.gameObject, _root);
            _pig.name = "Pig beside the piles";
            _pig.transform.localRotation = Quaternion.identity;
            _pigScale = PigHeight / (b.size.y / own);
            _pigFeet = new Vector2(b.center.x - roomPig.position.x, b.min.y - roomPig.position.y) / own;
            _pigOrder = _pig.TryGetComponent(out SortingGroup group) ? group : _pig.AddComponent<SortingGroup>();
            _pigOrder.sortingLayerID = layer;
            _pigOrder.sortingOrder = firstOrder + 10;      // between the light (drawn first) and the piles
        }

        // ---------- what happens ----------

        private void OnOpened() { _big.Speed += 1.5f; if (choice.Open <= 0f) _swing.Speed = 0.25f; }
        private void OnTroughTapped() { _nextThrow = 0f; }
        private float After(float seconds) => throwEvery > 0f ? seconds : float.MaxValue;

        // The old throw goes back to its pile, one of the new pile hops onto his head.
        private void OnTaken(int had, int now)
        {
            if (!_drawing) return;
            var facts = FactsOf(now);
            if (facts == null) return;
            var p = StoneStage.Pile(now, choice.Row.At, 1f, 0f);
            var places = PlacesOf(now, facts);
            var top = places.Count > 0 ? places[places.Count - 1] : default;
            var head = HeadAt(now, facts);
            _flights.Clear();
            if (FactsOf(had) != null)
            {
                var home = StoneStage.Pile(had, choice.Row.Goal, 1f, 0f);
                _flights.Add(new Flight { Kind = had, From = HeadAt(had, FactsOf(had)), To = new Vector2(home.X, StoneStage.FloorY - 120f), Up = 70f, Seconds = 0.5f, SizeFrom = 0.96f, SizeTo = 0.5f, Turns = 5f });
            }
            _flights.Add(new Flight { Kind = now, From = new Vector2(p.X + top.X, p.Y - top.Up), To = head, Up = 90f, Seconds = 0.6f, SizeFrom = 0.96f, SizeTo = 0.96f, Turns = Mathf.PI * 2f, ToHead = true });
            DustAt(p.X - 170f, p.Y);
            DustAt(p.X + 170f, p.Y);
            _nextThrow = After(1.7f);
        }

        private void Throw()
        {
            var head = _open > 0.5f ? new Vector2(LineNow.From - 30f, StoneStage.TroughY - 130f) : HeadAt(_on, _facts);
            float x = FrontOfTrough() + 14f, side = x < head.x ? -1f : 1f;
            _hop = 1f;
            _flights.Add(new Flight { Kind = _on, From = head, To = new Vector2(x - side * 24f, StoneStage.TroughY - 66f), Up = 60f, Seconds = 0.55f, SizeFrom = 0.9f, SizeTo = 0.5f, Turns = 5f, AtWolf = true });
        }

        private void DustAt(float x, float y)
        {
            for (int i = 0; i < 8; i++)
                _puffs.Add(new Puff { At = new Vector2(x + Random.Range(-20f, 20f), y), Speed = new Vector2(Random.Range(-90f, 90f), Random.Range(-80f, 0f)),
                                      Life = 1f, Fade = Random.Range(1.6f, 2.6f), Size = Random.Range(5f, 10f) });
        }

        private void Step(float dt)
        {
            _t += dt;
            _big.Step(choice.WantsOpen ? 1f : 0f, 130f, 11f, dt);
            if (_big.At < 0f) _big.At = 0f;
            // A passing hand pushes the boards.
            if (choice.Hovered.Thing == StoneThing.Stat) _swing.Speed -= Mathf.Clamp(choice.Pointer.x - _lastPointerX, -30f, 30f) * 0.0009f;
            _lastPointerX = choice.Pointer.x;
            _swing.Step(Mathf.Sin(_t * 1.1f) * 0.003f, 30f, 2.4f, dt);
            _wolfX.Step(0f, 90f, 7f, dt);
            _wolfTurn.Step(Mathf.Sin(_t * 2f) * 0.03f, 70f, 4f, dt);
            _bump = Mathf.Max(0f, _bump - dt * 3f);
            _hop = Mathf.Max(0f, _hop - dt * 2.6f);

            if (choice.Ready && !choice.Dragging && _facts.Hits < _facts.To)
            {
                _nextThrow -= dt;
                if (_nextThrow <= 0f && _flights.Count == 0) { _nextThrow = After(throwEvery); Throw(); }
            }
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                var f = _flights[i];
                f.T += dt / f.Seconds;
                if (f.T < 1f) continue;
                _flights.RemoveAt(i);
                if (f.ToHead) _hop = 1f;
                if (!f.AtWolf) continue;
                _stars.Add(new Vector3(f.To.x + (f.To.x > f.From.x ? 2f : -2f), f.To.y, 0f));
                _wolfX.Speed = 120f; _wolfTurn.Speed = 3.2f; _bump = 1f;
            }
            for (int i = _stars.Count - 1; i >= 0; i--) { var s = _stars[i]; s.z += dt / 0.3f; if (s.z >= 1f) _stars.RemoveAt(i); else _stars[i] = s; }
            for (int i = _puffs.Count - 1; i >= 0; i--)
            {
                var p = _puffs[i];
                p.Life -= dt * p.Fade; p.At += p.Speed * dt; p.Speed.y += 190f * dt;
                if (p.Life <= 0f) _puffs.RemoveAt(i); else _puffs[i] = p;
            }
        }

        // ---------- the picture, back to front ----------

        private void Draw()
        {
            // Behind the pig (his order is between these and the rest): the floor up close, the dark corners, the light.
            _paint.StartAt(firstOrder);
            _paint.Alpha = StoneStage.Part(_zoom, 0.35f, 0.8f);
            _paint.Prop(ground, StoneStage.MiddleX, StoneStage.Height / 2f - 125f);
            _paint.Alpha = _in;
            float seen = 1f + (1f - _zoom) * 0.8f;      // the corners of the picture, not of the floor
            _paint.Picture(corners, StoneStage.MiddleX, StoneStage.Height / 2f, 1500f * seen, 844f * seen);
            // The light moves with the pile in it.
            var lit = StoneStage.Pile(0, 0f, _zoom, _open);
            _paint.Prop(lightCone, lit.X, lit.Y - 218f);
            DrawPig(lit);

            _paint.StartAt(firstOrder + 20);
            _paint.Alpha = 1f;
            DrawPiles();
            DrawTrough();
            if (_open > 0.01f) DrawOpened();
            DrawBack();
            _paint.Alpha = 1f;
            foreach (var f in _flights) DrawFlight(f);
            foreach (var s in _stars) _paint.Prop(hitStar, s.x, s.y, 0f, 0.8f + s.z, new Color(1f, 1f, 1f, 1f - s.z * s.z));
            foreach (var p in _puffs) { float d = 2f * p.Size * (1.4f - p.Life * 0.5f); var c = Dust; c.a = Mathf.Min(0.8f, p.Life); _paint.Picture(disc, p.At.x, p.At.y, d, d, 0f, c); }
        }

        // ---------- stones ----------

        private StoneFacts FactsOf(int kind) => kind >= 0 && kind < choice.Picker.Count ? choice.Picker.Entries[kind].Facts : null;
        private ThrowableDefinition WeaponOf(int kind) => choice.Picker.Entries[kind].Weapon;

        private enum Look { Real, Shape, Rim }

        // One stone, as wide as it is (diameter in stage pixels).
        private void Stone(int kind, int evolution, int variant, float x, float y, float diameter, float turn, Look look, float grow = 0f)
        {
            var sprite = WeaponOf(kind).SpriteFor(evolution + 1, variant);
            if (sprite == null) return;
            bool known = _art.TryGetValue(sprite, out var art);
            float d = diameter * ArtMargin + grow * 2f;
            if (look == Look.Real) _paint.Picture(known && art.large != null ? art.large : sprite, x, y, d, d, turn, Color.white);
            // Without its shape a dark one is only tinted: black, so nothing of it can be read.
            else _paint.Picture(known && art.shape != null ? art.shape : sprite, x, y, d, d, turn, look == Look.Rim ? RimGold : known && art.shape != null ? Dark : Color.black);
        }

        private float DiameterOf(StoneFacts facts, int evolution, float unit) => 2f * facts.Radius(evolution) * unit;

        // One throw: a stone or a handful. was = the evolution it is compared with: what it adds has a gold rim. -1 = none.
        private void OneThrow(int kind, int evolution, float x, float y, float unit, float turn, Look look = Look.Real, int was = -1, float tight = 0.92f)
        {
            var facts = FactsOf(kind);
            int pieces = facts.Pieces(evolution);
            float d = DiameterOf(facts, evolution, unit);
            if (pieces == 1)
            {
                Stone(kind, evolution, 0, x, y, d, turn, look);
                if (was < 0 || was == evolution) return;
                // How much bigger it is: a dashed ring round it, and the one now inside.
                Ring(dashes, dashesLarge, x, y, d + 8f, 1f);
                Ring(ring, ringLarge, x, y, DiameterOf(facts, was, unit), 0.45f);
                return;
            }
            int before = was >= 0 ? facts.Pieces(was) : pieces;
            for (int i = 0; i < pieces; i++)
            {
                StoneHeap.InHand(pieces, i, out float a, out float up);
                float sx = x + a * d * tight, sy = y - up * d * tight;
                if (i >= before) _paint.Picture(disc, sx, sy, d + 8f, d + 8f, 0f, Gold);
                Stone(kind, evolution, i, sx, sy, d, turn + i * 1.3f, look);
            }
        }

        private void Ring(Sprite small, Sprite large, float x, float y, float diameter, float alpha)
        {
            var c = Gold; c.a = alpha;
            _paint.Picture(diameter > 130f ? large : small, x, y, diameter * RingRoom, diameter * RingRoom, 0f, c);
        }

        private List<HeapPlace> PlacesOf(int kind, StoneFacts facts)
        {
            if (_places.TryGetValue(kind, out var places)) return places;
            return _places[kind] = StoneHeap.Places(facts.Stones, facts.Pieces(facts.Evolution), DiameterOf(facts, facts.Evolution, StoneStage.Unit), StoneStage.Unit);
        }

        // ---------- the row of piles ----------

        private void DrawPiles()
        {
            var row = choice.Row;
            _stands.Clear(); _drawOrder.Clear();
            for (int i = 0; i < row.Count; i++) { _stands.Add(StoneStage.Pile(i, row.At, _zoom, _open)); if (_stands[i].Away < 3.4f) _drawOrder.Add(i); }
            _paint.Alpha = StoneStage.Part(_zoom, 0.6f, 0.9f);
            if (_open < 0.3f)
                for (int i = 0; i + 1 < row.Count; i++)
                {
                    PileStand p = _stands[i], q = _stands[i + 1];
                    if (p.Away < 3.4f && q.Away < 3.4f)
                        _paint.Rope(rope, p.X + StoneStage.Unit * 0.52f * p.Size, p.Y - 4f, q.X - StoneStage.Unit * 0.52f * q.Size, q.Y - 4f, 26f);
                }
            _drawOrder.Sort((a, b) => _stands[b].Away.CompareTo(_stands[a].Away));      // the one in the light last
            foreach (int i in _drawOrder)
            {
                var p = _stands[i];
                bool middle = p.Away < 0.5f;
                float shake = row.Rattle(i), s = p.Size;
                // The held kind is on the rug from the start; the others come with the floor.
                _paint.Alpha = i != _on ? StoneStage.Part(_zoom, 0.35f, 0.8f) : choice.Picker.HasNewWeapon ? 1f : Mathf.Clamp01(_zoom / 0.15f);
                if (FactsOf(i) != null) DrawPile(i, p, shake, middle && _zoom > 0.9f && choice.Hovered.Thing == StoneThing.Pile);
                else
                {
                    _paint.Picture(cloth, p.X, p.Y - 5f * s, StoneStage.Unit * 1.05f * s, StoneStage.Unit * 0.14f * s);
                    _paint.Prop(sack, p.X, p.Y - 66f * s, Mathf.Sin(_t * 38f) * 0.04f * shake, 1.9f * s);
                    _paint.Prop(padlock, p.X, p.Y - 112f * s, Mathf.Sin(_t * 44f) * 0.3f * shake, 1.45f * s);
                }
                _paint.Alpha = StoneStage.Part(_zoom, 0.75f, 1f) * (middle ? 1f - _open : 1f);
                _paint.Prop(sign, p.X, p.Y + 56f * s, 0f, 1.12f * s);
                _paint.Words(NameOf(i), p.X, p.Y + 57f * s, 44f * s, Cream);
                _paint.Alpha = 1f;
            }
        }

        private string NameOf(int kind)
        {
            if (_names.TryGetValue(kind, out var name)) return name;
            var weapon = WeaponOf(kind);
            return _names[kind] = weapon != null ? weapon.DisplayName.ToUpperInvariant() : session.Texts.stoneLocked;
        }

        private void DrawPile(int kind, PileStand p, float shake, bool hovered)
        {
            var facts = FactsOf(kind);
            float s = p.Size, unit = StoneStage.Unit * s, w = unit * 1.18f, h = w * 0.135f, base_ = p.Y - h * 0.16f;
            // The kind the pig holds grows out of its place on the rug: every stone goes from where it lies there to its place here.
            bool fromRug = kind == _on && _zoom < 0.999f;
            if (fromRug && _onRugKind != kind) LayOnRug(kind, facts);
            float cx = p.X, cy = p.Y - h * 0.1f, cw = w, ch = h;
            if (fromRug && rugCloth != null && rugCloth.sprite != null)
            {
                // The room's picture of the same cloth has a little more air over it.
                var b = rugCloth.bounds;
                var at = choice.ToStage(b.center);
                float bw = b.size.x / choice.Pixel, bh = b.size.y / choice.Pixel;
                cx = Mathf.Lerp(at.x, cx, _zoom); cy = Mathf.Lerp(at.y + bh * 0.05f, cy, _zoom); cw = Mathf.Lerp(bw, cw, _zoom); ch = Mathf.Lerp(bh * 0.9f, ch, _zoom);
            }

            int pieces = facts.Pieces(facts.Evolution);
            float d = DiameterOf(facts, facts.Evolution, unit);
            var places = PlacesOf(kind, facts);
            for (int pass = hovered ? 0 : 1; pass < 2; pass++)
            {
                bool rim = pass == 0;
                if (rim) _paint.Picture(clothShape, cx, cy, cw + 10f, ch + 10f, 0f, RimGold);
                else _paint.Picture(cloth, cx, cy, cw, ch);
                for (int k = 0; k < places.Count; k++)
                {
                    // Handfuls leave holes between them: the rim goes round the pile, not round every hole.
                    if (!rim && hovered && pieces > 1 && HasOneOver(places, k, out float gap))
                        _paint.Picture(disc, cx + gap * s, base_ - places[k].Up * s - d * 0.45f, d * 1.25f, d * 1.35f, 0f, Hole);
                    var place = places[k];
                    float r = shake * unit * 0.012f * Mathf.Sin(_t * 40f + k * 2.1f) * (1f + place.Row * 0.6f);
                    float x = cx + place.X * s + r * 0.5f, y = base_ - place.Up * s - Mathf.Abs(r) * 0.8f, turn = place.Turn + r * 0.02f;
                    for (int i = 0; i < pieces; i++)
                    {
                        StoneHeap.InHand(pieces, i, out float a, out float up);
                        float sx = x + a * d * 0.8f, sy = y - up * d * 0.8f, st = turn + i * 1.3f, sd = d;
                        int n = k * pieces + i;
                        if (fromRug && n < _onRug.Count)
                        {
                            var was = _onRug[n];
                            sx = Mathf.Lerp(was.X, sx, _zoom); sy = Mathf.Lerp(was.Y, sy, _zoom); sd = Mathf.Lerp(was.Diameter, sd, _zoom); st = Mathf.Lerp(was.Turn, st, _zoom);
                        }
                        Stone(kind, facts.Evolution, pieces > 1 ? i : k, sx, sy, sd, st, rim ? Look.Rim : Look.Real, rim ? 5f : 0f);
                    }
                }
            }
        }

        // Is there a throw over the gap between place k and the next one? Its middle.
        private static bool HasOneOver(List<HeapPlace> places, int k, out float gap)
        {
            gap = 0f;
            if (k + 1 >= places.Count || places[k + 1].Row != places[k].Row) return false;
            gap = (places[k].X + places[k + 1].X) / 2f;
            float near = (places[k + 1].X - places[k].X) / 3f;
            for (int i = k + 2; i < places.Count && places[i].Row <= places[k].Row + 1; i++)
                if (places[i].Row > places[k].Row && Mathf.Abs(places[i].X - gap) < near) return true;
            return false;
        }

        private void LayOnRug(int kind, StoneFacts facts)
        {
            _onRugKind = kind;
            _onRug = new List<RugStone>();
            // The rug's sizes are the drawing's own width; here it is the stone's, and the drawing has a margin.
            foreach (var stone in rug.Lay(WeaponOf(kind), facts.Stones, facts.Evolution + 1))
            {
                var at = choice.ToStage(stone.At);
                _onRug.Add(new RugStone { X = at.x, Y = at.y, Diameter = stone.Diameter / choice.Pixel / ArtMargin, Turn = -stone.Turn * Mathf.Deg2Rad });
            }
        }

        // ---------- the pig ----------

        // The ground under his feet.
        private Vector2 PigAt(PileStand lit)
        {
            float gone = 1f - _in;
            return new Vector2(lit.X + Mathf.Lerp(-236f, -640f, _open) - gone * 700f,
                               lit.Y - 40f - Mathf.Abs(Mathf.Sin(gone * Mathf.PI * 3f)) * 40f - Mathf.Abs(Mathf.Sin(_hop * Mathf.PI)) * 34f);
        }

        private Vector2 HeadAt(int kind, StoneFacts facts)
        {
            var pig = PigAt(StoneStage.Pile(0, 0f, _zoom, _open));
            float d = DiameterOf(facts, facts.Evolution, StoneStage.Unit);
            return new Vector2(pig.x - PigHeight * 0.035f, pig.y - PigHeight * 0.93f - d * (facts.Pieces(facts.Evolution) > 1 ? 0.72f : 0.4f));
        }

        private void DrawPig(PileStand lit)
        {
            var at = PigAt(lit);
            bool there = _in > 0f && _open < 0.98f;
            if (_pig != null)
            {
                if (_pig.activeSelf != there) _pig.SetActive(there);
                _pig.transform.localScale = Vector3.one * _pigScale;
                _pig.transform.localPosition = new Vector3(at.x - StoneStage.MiddleX - _pigFeet.x * _pigScale, StoneStage.FloorY - at.y - _pigFeet.y * _pigScale, 0f);
            }
            if (!there) return;
            _paint.Alpha = 1f;
            _paint.Picture(disc, at.x, lit.Y - 40f, 210f, 26f, 0f, new Color(0.16f, 0.08f, 0.1f, 0.28f));
            foreach (var f in _flights) if (f.ToHead) return;      // it is still on its way
            var head = HeadAt(_on, _facts);
            _paint.StartAt(firstOrder + 12);
            OneThrow(_on, _facts.Evolution, head.x, head.y, StoneStage.Unit * 0.96f, 0f);
        }

        // ---------- the trough ----------

        private StoneStage.Line LineNow => new StoneStage.Line(_facts.Evolution, _facts.Evolutions);
        private float FrontOfTrough() { var line = LineNow; return Mathf.Clamp(line.Along(_facts.Fill), line.From + 20f, line.To - 30f); }

        private void DrawTrough()
        {
            float a = StoneStage.Part(_zoom, 0.75f, 1f);
            if (a <= 0f) return;
            const float unit = 300f;
            var line = LineNow;
            int now = _facts.Evolution;
            float y = StoneStage.TroughY + (1f - a) * 260f, fill = line.Along(_facts.Fill), middle = (line.From + line.To) / 2f;

            _paint.Rope(rope, line.X(0), y, Mathf.Max(line.X(_facts.Evolutions - 1), line.To), y);
            _paint.Bar(troughInside, line.From + 5f, y + 0.5f, line.To - line.From - 10f, Color.white);
            _paint.Bar(troughFill, line.From + 6f, y + 0.5f, Mathf.Max(0f, fill - line.From - 6f), Color.white);
            // The hits so far, a row of stones behind the wolfbot.
            const float d = 32f;
            for (int i = 0; ; i++)
            {
                float x = fill - d * 0.55f - i * d * 0.98f;
                if (x < line.From + 8f + d * 0.3f) break;
                Stone(_on, now, i, x, y + 1f, d * 0.9f, (fill - i * d) * 0.07f, Look.Real);
            }
            _paint.Bar(trough, line.From - 3f, y, line.To - line.From + 6f, Color.white);
            // Each notch is one more on the pile.
            foreach (int t in _facts.Notches) if (t < _facts.To) _paint.Prop(notch, line.Along(_facts.Along(t)), y + 23f);
            if (_facts.Next > 0 && _facts.Next < _facts.To)
            {
                float x = Mathf.Clamp(line.Along(_facts.Along(_facts.Next)), line.From + 40f, line.To - 110f);
                _paint.Words(_paint.Gain(1f), x - 4f, y + 52f, 28f, Gold, 1);
                OneThrow(_on, now, x + 20f, y + 52f, 150f, 0f, Look.Real, -1, 0.8f);
            }
            if (_facts.Fill < 1f) _paint.Picture(wolf, FrontOfTrough() + 14f + _wolfX.At, y - 14f - 52f, 104f, 104f, _wolfTurn.At, Color.white);

            if (_done == null || _doneFor != _facts.Done || _doneOf != _facts.Needed) { _doneFor = _facts.Done; _doneOf = _facts.Needed; _done = $"{_doneFor}/{_doneOf}"; }
            _paint.Words(_done, middle, y + 1f, 34f * (1f + 0.22f * _bump), Cream);

            int peeked = choice.Peek;      // the later evolution he touched; what it adds is shown only then (Yam, build 8)
            for (int j = 0; j < _facts.Evolutions; j++)
            {
                float x = line.X(j);
                if (j == now) Halo(x, y, 100f, 0.34f);
                else if (j > now && _open > 0.5f && peeked == j) Halo(x, y, 96f + Mathf.Sin(_t * 4f) * 4f, 0.5f);
                _paint.Alpha = j < now ? 0.8f : 1f;
                OneThrow(_on, j, x, y, unit * (j == now || j == now + 1 ? 1f : 0.8f), 0f, j > now ? Look.Shape : Look.Real, j == peeked ? now : -1);
                _paint.Alpha = 1f;
            }
            if (_facts.Last)
            {
                Icon(StoneStat.Pile, line.To + 60f, y, 0.9f);
                _paint.Words(_paint.Number(_facts.MostStones), line.To + 60f, y + 46f, 30f, Gold);
                return;
            }
            // Only what the touched one adds.
            if (peeked <= now) return;
            int next = peeked, count = 0;
            foreach (var stat in Adds) if (_facts.Gain(stat, next) > 0f) count++;
            const float step = 104f;
            float at = Mathf.Min(line.X(next), StoneStage.Width - 14f - count * step / 2f) - (count - 1) / 2f * step;
            foreach (var stat in Adds)
            {
                float gain = _facts.Gain(stat, next);
                if (gain <= 0f) continue;
                Icon(stat, at - 20f, y + 70f, 0.46f);
                _paint.Words(_paint.Gain(gain), at - 2f, y + 71f, 30f, Gold, -1);
                at += step;
            }
        }

        private static readonly StoneStat[] Adds = { StoneStat.Pieces, StoneStat.Points, StoneStat.PerHour };

        private void Halo(float x, float y, float diameter, float alpha) { var c = Gold; c.a = alpha; _paint.Picture(disc, x, y, diameter, diameter, 0f, c); }

        private void Icon(StoneStat stat, float x, float y, float scale)
        {
            switch (stat)
            {
                case StoneStat.Points: _paint.Prop(points, x, y, 0f, 0.85f * scale); return;
                case StoneStat.Size: _paint.Prop(size, x, y, 0f, scale); return;
                case StoneStat.Weight: _paint.Prop(weight, x, y, 0f, 0.85f * scale); return;
                case StoneStat.PerHour: _paint.Prop(clock, x, y, 0f, 0.8f * scale); return;
                case StoneStat.Pieces:
                    // A handful: of this kind if it comes in handfuls, else of one that does.
                    int hand = _on;
                    for (int i = 0; i < choice.Picker.Owned && FactsOf(hand).Pieces(FactsOf(hand).Evolution) < 2; i++) hand = i;
                    OneThrow(hand, FactsOf(hand).Evolution, x, y, 260f * scale, 0f, Look.Real, -1, 0.9f);
                    return;
                default:
                    _paint.Picture(cloth, x, y + 27f * scale, 88f * scale, 13f * scale);
                    for (int i = 0; i < 3; i++) Stone(_on, _facts.Evolution, i, x + (i == 0 ? -16f : i == 1 ? 16f : 0f) * scale, y + (i == 2 ? -16f : 8f) * scale, 32.5f * scale, 0f, Look.Real);
                    return;
            }
        }

        // ---------- opened: one throw large, and the six bars ----------

        private void DrawOpened()
        {
            int now = _facts.Evolution, compared = choice.Peek >= 0 ? choice.Peek : now, shown = choice.Peek >= 0 ? choice.Peek : now;
            _paint.Alpha = Mathf.Clamp01(_open);
            _paint.Picture(glow, StoneStage.BigX, StoneStage.BigY, 440f, 440f, 0f, new Color(1f, 0.88f, 0.55f, 0.55f));
            _paint.Alpha = 1f;
            float unit = StoneStage.BigUnit * _big.At;
            if (unit > 5f)
                OneThrow(_on, shown, StoneStage.BigX, StoneStage.BigY + Mathf.Sin(_t * 1.8f) * 5f, unit, Mathf.Sin(_t * 0.9f) * 0.06f,
                         shown > now ? Look.Shape : Look.Real, shown > now ? now : -1, 1f + 0.12f * (1f - _big.At));

            // The boards come down on their ropes, and swing a little.
            const float left = StoneStage.BoardX, wide = StoneStage.BoardWidth, first = StoneStage.BoardY, step = StoneStage.BoardStep;
            _paint.Hang(left + wide / 2f, -30f, _swing.At, -(1f - _open) * (first + step * 6f + 80f));
            for (int side = 0; side < 2; side++) { float x = side == 0 ? left + 20f : left + wide - 20f; _paint.Rope(rope, x, -40f, x, first + step * 5f); }
            int other = OtherKind();
            var others = other >= 0 ? FactsOf(other) : null;
            var trail = TrailOf(_on, now);
            float barLeft = left + 18f, barWide = wide - 36f;
            for (int i = 0; i < Stats.Length; i++)
            {
                var stat = Stats[i];
                float y = first + i * step, barY = y + StoneStage.BoardHeight / 2f - 16.5f, most = _most[i], was = _facts.Value(stat, now), gain = _facts.Gain(stat, compared);
                _paint.Prop(board, left + wide / 2f, y);
                Icon(stat, left - 58f, y, 1f);
                _paint.Words(TextOf(stat), left + 20f, y - 11f, 31f, Cream, -1);
                float x = left + wide - 20f;
                if (gain > 0f) { string more = _paint.Gain(gain); _paint.Words(more, x, y - 11f, 34f, Gold, 1); x -= _paint.WidthOf(more, 34f) + 16f; }
                _paint.Words(_paint.Number(was), x, y - 11f, 34f, Cream, 1);
                float grow = StoneStage.Part(choice.Open, 0.5f + i * 0.05f, 0.75f + i * 0.05f), full = barWide * Mathf.Min(1f, was / most) * grow, then = barWide * Mathf.Min(1f, (was + gain) / most) * grow;
                if (gain > 0f)
                {
                    _paint.Bar(bar, barLeft, barY, Mathf.Max(16f, then), Gold);
                    _paint.Bar(bar, barLeft, barY, Mathf.Max(16f, then), new Color(1f, 1f, 1f, Mathf.Max(0f, 0.2f + 0.2f * Mathf.Sin(_t * 4f + i * 0.4f))));
                }
                if (gain > 0f) _paint.Bar(bar, barLeft, barY, Mathf.Max(16f, full) + 5f, Ink);      // a dark seam: a yellow stone's bar beside the gold
                _paint.Bar(bar, barLeft, barY, Mathf.Max(16f, full), trail);
                if (others == null) continue;
                // The other kind, on the same scale.
                float mark = barLeft + Mathf.Clamp(barWide * others.Value(stat, others.Evolution) / most, 10f, barWide - 10f);
                _paint.Picture(disc, mark, barY, 32f, 32f, 0f, Ink);
                Stone(other, others.Evolution, 0, mark, barY, 25f, 0f, Look.Real);
            }
            _paint.Straight();
        }

        // The owned kind beside this one.
        private int OtherKind() => choice.Picker.Owned < 2 ? -1 : _on > 0 ? _on - 1 : 1;

        // The bar has the stone's own colour, unless that is gold: gold is what the next one adds.
        private Color TrailOf(int kind, int evolution)
        {
            var c = WeaponOf(kind).TrailColourFor(evolution + 1);
            c.a = 1f;
            return c.r > 0.85f && c.g > 0.65f && c.b < 0.6f ? PaleGold : c;
        }

        private string TextOf(StoneStat stat)
        {
            var texts = session.Texts;
            switch (stat)
            {
                case StoneStat.Pieces: return texts.stonePieces;
                case StoneStat.Points: return texts.stonePoints;
                case StoneStat.Size: return texts.stoneSize;
                case StoneStat.Weight: return texts.stoneWeight;
                case StoneStat.Pile: return texts.stonePile;
                default: return texts.stonePerHour;
            }
        }

        // ---------- the rest ----------

        private void DrawBack()
        {
            float a = StoneStage.Part(_zoom, 0.75f, 1f);
            if (a <= 0f) return;
            float y = StoneStage.BackY - (1f - a) * 160f;
            foreach (float d in RopesOfBack) _paint.Rope(rope, StoneStage.BackX + d, -140f, StoneStage.BackX + d, y - 20f);
            _paint.Prop(back, StoneStage.BackX, y, Mathf.Sin(_t * 1.3f) * 0.02f + (choice.Hovered.Thing == StoneThing.Back ? -0.06f : 0f), 1.02f);
        }

        private static readonly float[] RopesOfBack = { -26f, 44f };

        private void DrawFlight(Flight f)
        {
            var facts = FactsOf(f.Kind);
            float d = DiameterOf(facts, facts.Evolution, StoneStage.Unit);
            var trail = TrailOf(f.Kind, facts.Evolution);
            for (int j = 12; j > 0; j--)
            {
                var q = At(f, Mathf.Max(0f, f.T - j * 0.017f));
                trail.a = 0.5f * (1f - j / 13f);
                float w = d * 0.5f * (1f - j / 15f);
                _paint.Picture(disc, q.x, q.y, w, w, 0f, trail);
            }
            var at = At(f, f.T);
            OneThrow(f.Kind, facts.Evolution, at.x, at.y, StoneStage.Unit * Mathf.Lerp(f.SizeFrom, f.SizeTo, f.T), f.T * f.Turns);
        }

        private static Vector2 At(Flight f, float t) => Vector2.Lerp(f.From, f.To, t) - new Vector2(0f, Mathf.Sin(t * Mathf.PI) * f.Up);
    }
}
