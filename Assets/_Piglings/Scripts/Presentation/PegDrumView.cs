using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Simulation;
using TMPro;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// Draws the peg drum (#125, PegDrum): the wooden drum in its families' colours, the pegs on it, its round end with every side at a
    /// glance, and the shelf under it with tonight's pegs. The only words are a peg's name, on a little tag while it's in the hand or just clicked (#127): the post-run and the dawn call it by that name. A family is a colour and a mark, copies are gold dots, a locked type is a
    /// dark shape under a lock, a new one glows. Reads only.
    /// The wood is made in code (ShapeArt) until there's art (#106). Everything is built under this object, in the drum's own units.
    /// </summary>
    public sealed class PegDrumView : MonoBehaviour
    {
        [SerializeField] private PegDrum drum;
        [Tooltip("Outside the day phase nothing here is in the picture, so nothing is drawn again. Empty = always drawn.")]
        [SerializeField] private NightFlow flow;

        [Header("Art")]
        [Tooltip("The shelf under the drum (peg_shelf).")]
        [SerializeField] private Sprite shelfSprite;
        [Tooltip("icon_lock.")]
        [SerializeField] private Sprite lockSprite;
        [Tooltip("Shown for a peg without art, tinted (peg_plain).")]
        [SerializeField] private Sprite plainPeg;
        [Tooltip("The sprites' material: the pegboard's, so the barn's light falls on it. Empty = the default.")]
        [SerializeField] private Material material;

        [Header("Colours")]
        [SerializeField] private Color score = new Color(0.90f, 0.65f, 0.18f);
        [SerializeField] private Color manipulation = new Color(0.23f, 0.64f, 0.61f);
        [SerializeField] private Color environmental = new Color(0.83f, 0.33f, 0.24f);
        [SerializeField] private Color wood = new Color(0.43f, 0.29f, 0.21f);
        [SerializeField] private Color frame = new Color(0.94f, 0.91f, 0.86f);
        [SerializeField] private Color dark = new Color(0.11f, 0.07f, 0.09f);
        [SerializeField] private Color gold = new Color(1f, 0.85f, 0.42f);
        [SerializeField] private Color lockedTint = new Color(0.15f, 0.12f, 0.12f, 0.6f);
        [Tooltip("How much of the family's colour the wood takes.")]
        [SerializeField, Range(0f, 1f)] private float paint = 0.55f;

        [Header("Sorting")]
        [SerializeField] private string sortingLayer = "Default";
        [SerializeField] private int sortingOrder = 2;
        [Tooltip("A peg in the hand, or flying, is over everything in the room, the pig too.")]
        [SerializeField] private string heldLayer = "PopUp";

        private const int Slats = 36;
        private const float PegArt = 160f / 96f;      // a peg's picture is this much wider than its ring
        private const float Bigger = 1.25f;           // in the hand

        // One peg's pieces: it hangs on the drum, or stands on the shelf, or is in the hand; its place on the drum stays marked.
        private sealed class Piece
        {
            public DrumPeg Peg;
            public Color Tint;
            public SpriteRenderer Shadow, Look, Ghost, Hole, Lock, Glow, Twin;
            public SpriteRenderer[] Dots;
            public SpriteRenderer[] Families;         // on the shelf's edge
        }

        private ShapeArt _art;
        private DrumLayout _built;
        private readonly List<List<PegFamily>> _sides = new List<List<PegFamily>>();     // each side's families, one by one
        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<Piece> _pieces = new List<Piece>();
        private readonly SpriteRenderer[] _slats = new SpriteRenderer[Slats];
        private Transform _headWheel;
        private readonly List<SpriteRenderer>[] _marks = new List<SpriteRenderer>[8];     // per side: on the head
        private readonly List<SpriteRenderer>[] _badges = new List<SpriteRenderer>[8];    // per side: on the drum's far cap
        private readonly List<SpriteRenderer>[] _paint = new List<SpriteRenderer>[8];     // per side: painted big on the wood, where the pegs leave room
        private readonly List<SpriteRenderer> _places = new List<SpriteRenderer>();
        private Transform _tag;
        private SpriteRenderer _tagPlate;
        private readonly List<SpriteRenderer> _tagMarks = new List<SpriteRenderer>();
        private DrumPeg _tagged;

        private void Awake() => _art = new ShapeArt();
        private void OnDestroy() => _art?.Dispose();

        private void LateUpdate()
        {
            if (drum == null || drum.Layout == null || (_built != null && flow != null && !flow.InDayPhase)) return;
            if (_built != drum.Layout) Build();
            DrawWood();
            DrawHead();
            foreach (var piece in _pieces) DrawPeg(piece);
            DrawPlaces();
            DrawTag();
        }

        // ---------- building ----------

        private void Build()
        {
            foreach (var go in _made) if (go != null) Destroy(go);
            _made.Clear(); _pieces.Clear(); _places.Clear(); _tagMarks.Clear();
            _built = drum.Layout;
            _sides.Clear();
            foreach (var side in _built.Groups) _sides.Add(Each(side));
            _tagged = null;
            Vector2 c = drum.DrumCentre, h = drum.HeadCentre;
            float w = drum.DrumWidth, r = drum.DrumRadius, hr = drum.HeadRadius, cap = r * 0.28f;

            // Behind: shadows and the axle from the head to the drum.
            Put("Shadow", _art.Plate, c + new Vector2(0.03f, -0.045f), new Vector2(w + cap * 2f, r * 2f), With(dark, 0.45f), 0);
            Put("Head shadow", _art.Disc, h + new Vector2(0.025f, -0.035f), Vector2.one * (hr * 2.1f), With(dark, 0.45f), 0);
            float from = h.x, to = c.x - w / 2f;
            Put("Axle", _art.Square, new Vector2((from + to) / 2f, h.y), new Vector2(to - from, r * 0.3f), Color.Lerp(wood, dark, 0.35f), 0);

            for (int i = 0; i < Slats; i++) _slats[i] = Put("Slat", _art.Square, c, Vector2.one, wood, 1);
            Put("Round", _art.Shade, c, new Vector2(w, r * 2f), dark, 5);
            foreach (float side in new[] { -1f, 1f })
            {
                float at = c.x + side * (w / 2f + cap * 0.4f), width = side < 0f ? cap * 0.55f : cap;
                Put("Cap", _art.Square, new Vector2(at, c.y), new Vector2(width, r * 2.1f), frame, 6);
                Put("Cap round", _art.Shade, new Vector2(at, c.y), new Vector2(width, r * 2.1f), dark, 8);
            }

            // The head: a wheel of wedges in a cream rim.
            _headWheel = Put("Head", _art.MakeColour(256, HeadAt), h, Vector2.one * (hr * 2f), Color.white, 6).transform;
            for (int g = 0; g < _marks.Length; g++) { _marks[g] = new List<SpriteRenderer>(); _badges[g] = new List<SpriteRenderer>(); _paint[g] = new List<SpriteRenderer>(); }
            for (int g = 0; g < _built.Groups.Count; g++)
                foreach (var family in _sides[g])
                {
                    _marks[g].Add(Put("Mark", _art.MarkOf(family), h, Vector2.one, frame, 8));
                    _badges[g].Add(Put("Badge", _art.MarkOf(family), c, Vector2.one, Of(family), 7));
                }

            // A side with few pegs says whose it is in big paint, left and right of them: no bare wood.
            for (int g = 0; g < _built.Groups.Count; g++)
            {
                float taken = 0f;
                foreach (var spot in _built.Spots) if (spot.Group == g) taken = Mathf.Max(taken, Mathf.Abs(spot.X) + _built.PegSize * 0.6f);
                if (_sides[g].Count == 0 || w / 2f - taken < r * 0.7f) continue;
                for (int i = 0; i < 2; i++)
                {
                    var family = _sides[g][Mathf.Min(i, _sides[g].Count - 1)];
                    var paint = Put("Paint", _art.MarkOf(family), new Vector2(c.x + (i == 0 ? -1f : 1f) * (w / 2f + taken) / 2f, c.y), Vector2.one, frame, 2);
                    _paint[g].Add(paint);
                }
            }

            // The shelf.
            if (shelfSprite != null)
            {
                float width = drum.ShelfGap * 3.4f, size = width / (shelfSprite.bounds.size.x * 0.947f);     // the art has a margin
                var shelf = Put("Shelf", shelfSprite, drum.PlaceAt(0), Vector2.one, Color.white, 9);
                var middle = (drum.PlaceAt(0) + drum.PlaceAt(Mathf.Max(0, drum.Places - 1))) / 2f;
                // The plank's top (20 px under the picture's) is where the pegs stand.
                shelf.transform.localPosition = middle + new Vector2(0f, -drum.ShelfPegSize * 0.5f) - (Vector2)shelf.sprite.bounds.center * size
                                                + new Vector2(0f, size * (20f / 150f - 0.5f) * shelf.sprite.bounds.size.y);
                shelf.transform.localScale = Vector3.one * size;
            }

            foreach (var peg in drum.Pegs)
            {
                var def = peg.Entry.Peg;
                var piece = new Piece { Peg = peg, Tint = def.Sprite != null ? Color.white : def.FallbackTint };
                var picture = def.Sprite != null ? def.Sprite : plainPeg;
                piece.Hole = Put("Hole", _art.Disc, c, Vector2.one, dark, 2);
                piece.Ghost = Put("Ghost", picture, c, Vector2.one, piece.Tint, 2);
                piece.Glow = Put("New", _art.Disc, c, Vector2.one, gold, 2);
                piece.Shadow = Put("Peg shadow", _art.Disc, c, Vector2.one, dark, 3);
                piece.Look = Put(def.Id, picture, c, Vector2.one, piece.Tint, 4);
                piece.Twin = Put("Twin", picture, h, Vector2.one, piece.Tint, 9);
                piece.Lock = Put("Lock", lockSprite, c, Vector2.one, Color.white, 5);
                piece.Dots = new SpriteRenderer[peg.Entry.Owned ? peg.Entry.Copies : 0];
                for (int i = 0; i < piece.Dots.Length; i++) piece.Dots[i] = Put("Copy", _art.Disc, c, Vector2.one, gold, 5);
                var marks = new List<SpriteRenderer>();
                foreach (var family in Each(def.Families)) marks.Add(Put("Family", _art.Square, c, Vector2.one, Of(family), 10));
                piece.Families = marks.ToArray();
                _pieces.Add(piece);
            }

            _tag = new GameObject("Tag").transform;
            _tag.SetParent(transform, worldPositionStays: false);
            _made.Add(_tag.gameObject);
        }

        // The head's picture: every side a wedge in its colour (two families: half and half), bare wood between, a hub, a rim.
        private Color HeadAt(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
            int side = _built.GroupAt(a);
            var colour = wood;
            if (side >= 0)
            {
                var families = _sides[side];
                float within = Mathf.DeltaAngle(_built.AngleOf(side), a) / _built.Sector + 0.5f;            // 0..1 across the wedge
                if (families.Count > 0)
                    colour = Color.Lerp(wood, Of(families[Mathf.Clamp((int)(within * families.Count), 0, families.Count - 1)]), 0.75f);
                float seam = Mathf.Min(within, 1f - within) * _built.Sector * Mathf.Deg2Rad * r;             // distance to the wedge's edge
                colour = Color.Lerp(dark, colour, Mathf.Clamp01(seam * 45f));
            }
            if (r < 0.14f) colour = Color.Lerp(wood, dark, 0.3f);
            colour = Color.Lerp(colour, frame, ShapeArt.Edge(r - 0.93f, 128f));
            colour.a = ShapeArt.Edge(0.99f - r, 128f);
            return colour;
        }

        // ---------- drawing ----------

        private void DrawWood()
        {
            float step = 360f / Slats, r = drum.DrumRadius;
            for (int i = 0; i < Slats; i++)
            {
                float a = Mathf.DeltaAngle(0f, i * step + drum.Roll);
                float low = Mathf.Clamp(a - step / 2f, -90f, 90f), high = Mathf.Clamp(a + step / 2f, -90f, 90f);
                var slat = _slats[i];
                slat.enabled = high > low;
                if (!slat.enabled) continue;
                float y0 = Mathf.Sin(low * Mathf.Deg2Rad) * r, y1 = Mathf.Sin(high * Mathf.Deg2Rad) * r;
                slat.transform.localPosition = drum.DrumCentre + new Vector2(0f, (y0 + y1) / 2f);
                slat.transform.localScale = new Vector3(drum.DrumWidth, y1 - y0 + 0.002f, 1f);
                float light = 0.3f + 0.7f * Mathf.Max(0f, Mathf.Cos(a * Mathf.Deg2Rad));
                if (i % 3 == 0) light *= 0.88f;      // boards
                slat.color = Opaque(Color.Lerp(dark, WoodAt(i, step), light));
            }
            float capX = drum.DrumCentre.x + drum.DrumWidth / 2f + r * 0.112f;
            for (int g = 0; g < _built.Groups.Count; g++)
            {
                float a = (_built.AngleOf(g) + drum.Roll) * Mathf.Deg2Rad, facing = Mathf.Cos(a);
                foreach (var paint in _paint[g])
                {
                    paint.enabled = facing > 0.05f;
                    paint.transform.localPosition = new Vector2(paint.transform.localPosition.x, drum.DrumCentre.y + drum.HeightOnDrum(a, r * 0.85f));
                    paint.transform.localScale = new Vector3(r * 0.85f, r * 0.85f * Mathf.Max(0f, facing), 1f);
                    paint.color = With(frame, 0.3f * Mathf.Clamp01(facing * 1.5f));
                }
                var marks = _badges[g];
                for (int i = 0; i < marks.Count; i++)
                {
                    marks[i].enabled = facing > 0.15f;
                    float off = (i - (marks.Count - 1) / 2f) * r * -0.34f;
                    marks[i].transform.localPosition = new Vector2(capX, drum.DrumCentre.y + drum.HeightOnDrum(a, r * 0.24f) + off * facing);
                    marks[i].transform.localScale = new Vector3(r * 0.24f, r * 0.24f * Mathf.Max(0f, facing), 1f);
                    marks[i].color = Opaque(Color.Lerp(Of(_sides[g][i]), dark, 0.25f));
                }
            }
        }

        // A board's colour: its side's family; two families take turns; bare wood where there's no side.
        private Color WoodAt(int slat, float step)
        {
            int side = _built.GroupAt(slat * step);
            if (side < 0) return wood;
            var families = _sides[side];
            return families.Count == 0 ? wood : Color.Lerp(wood, Of(families[slat / 2 % families.Count]), paint);
        }

        private void DrawHead()
        {
            _headWheel.localRotation = Quaternion.Euler(0f, 0f, drum.Roll);
            float r = drum.HeadRadius;
            for (int g = 0; g < _built.Groups.Count; g++)
            {
                float a = _built.AngleOf(g) + drum.Roll, facing = Mathf.Cos(a * Mathf.Deg2Rad);
                float size = r * Mathf.Lerp(0.2f, 0.3f, Mathf.Clamp01(facing));      // the side in front has the bigger mark
                var marks = _marks[g];
                for (int i = 0; i < marks.Count; i++)
                {
                    float at = (a + (i - (marks.Count - 1) / 2f) * _built.Sector * 0.46f) * Mathf.Deg2Rad;
                    marks[i].transform.localPosition = drum.HeadCentre + new Vector2(Mathf.Cos(at), Mathf.Sin(at)) * (r * 0.38f);
                    marks[i].transform.localScale = Vector3.one * size;
                    marks[i].color = With(frame, Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(facing)));
                }
            }
        }

        private void DrawPeg(Piece piece)
        {
            var peg = piece.Peg;
            bool owned = peg.Entry.Owned;
            var home = drum.HomeOf(peg, out float facing);
            bool onDrum = peg.State == DrumPegState.OnDrum, onShelf = peg.State == DrumPegState.OnShelf;
            bool inFront = facing > 0.1f, loose = !onDrum && !onShelf;
            float rim = Mathf.Clamp01(facing * 1.08f), fade = Mathf.Clamp01((facing - 0.1f) * 2.5f);

            // Its place on the drum while it's away.
            piece.Hole.enabled = piece.Ghost.enabled = !onDrum && inFront;
            if (piece.Hole.enabled)
            {
                At(piece.Hole, home, _built.PegSize * 0.36f, _built.PegSize * 0.36f * rim, 0f, With(dark, fade));
                Peg(piece.Ghost, home, _built.PegSize, rim, 0f, With(piece.Tint, 0.22f * fade));
            }

            // The peg itself.
            Vector2 at = onDrum ? home : onShelf ? drum.PlaceAt(peg.Place) : peg.At;
            float size = onDrum ? _built.PegSize : drum.ShelfPegSize * (peg.State == DrumPegState.Held ? Bigger : 1f), flat = onDrum ? rim : 1f;
            float turn = peg.Swing, side = 0f;
            if (peg.State == DrumPegState.Held) turn = drum.Lean * 2f;
            else { side = Mathf.Sin(turn * Mathf.Deg2Rad) * size * 1.5f; turn *= 2.2f; }      // a round thing can't show a tilt: it swings on its hook
            at += new Vector2(side, 0f);
            bool drawn = !onDrum || inFront;
            piece.Look.enabled = piece.Shadow.enabled = drawn;
            if (drawn)
            {
                float alpha = onDrum ? fade : 1f;
                int over = loose ? 100 : onShelf ? 11 : 3;
                Layer(piece.Shadow, over, loose);
                Layer(piece.Look, over + 1, loose);
                float lift = loose ? 0.28f : 0.1f;
                At(piece.Shadow, at + new Vector2(size * 0.07f, -size * lift * flat), size, size * flat, 0f, With(dark, 0.4f * alpha));
                Peg(piece.Look, at, size, flat, turn, owned ? With(piece.Tint, alpha) : With(lockedTint, lockedTint.a * alpha));
            }
            piece.Lock.enabled = !owned && onDrum && inFront && lockSprite != null;
            if (piece.Lock.enabled)
            {
                float s = size * 0.62f / lockSprite.bounds.size.y;
                At(piece.Lock, at, s, s * flat, turn, With(Color.white, fade));
            }

            // A new type glows until the player has been here.
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 0.8f * 2f * Mathf.PI);
            piece.Glow.enabled = peg.Entry.New && drawn && !loose;     // on the shelf too: that's where a dawn's peg goes while there's room
            if (piece.Glow.enabled) Layer(piece.Glow, onShelf ? 10 : 2, false);
            if (piece.Glow.enabled) At(piece.Glow, at, size * Mathf.Lerp(1.15f, 1.4f, pulse), size * Mathf.Lerp(1.15f, 1.4f, pulse) * flat, 0f, With(gold, Mathf.Lerp(0.35f, 0.8f, pulse) * (onDrum ? fade : 1f)));

            // Copies: a dot each, along its lower edge.
            for (int i = 0; i < piece.Dots.Length; i++)
            {
                var dot = piece.Dots[i];
                dot.enabled = drawn && !loose;
                if (!dot.enabled) continue;
                Layer(dot, onShelf ? 13 : 5, false);
                float a = (-90f + (i - (piece.Dots.Length - 1) / 2f) * 17f) * Mathf.Deg2Rad, d = size * 0.13f;
                At(dot, at + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * flat) * (size * 0.44f), d, d * flat, 0f, With(gold, onDrum ? fade : 1f));
            }
            for (int i = 0; i < piece.Families.Length; i++)
            {
                var mark = piece.Families[i];
                mark.enabled = onShelf;
                if (!onShelf) continue;
                float width = drum.ShelfPegSize * 0.3f;
                var under = drum.PlaceAt(peg.Place) + new Vector2((i - (piece.Families.Length - 1) / 2f) * width * 1.15f, -drum.ShelfPegSize * 0.62f);
                mark.transform.localPosition = under;
                mark.transform.localScale = new Vector3(width, width * 0.4f, 1f);
            }

            // Its small twin on the head: always there, so the player sees what the other sides hold.
            float headAt = (peg.Spot.HeadAngle + drum.Roll) * Mathf.Deg2Rad;
            var twinAt = drum.HeadCentre + new Vector2(Mathf.Cos(headAt), Mathf.Sin(headAt)) * (drum.HeadRadius * peg.Spot.HeadRadius);
            var twinTint = !owned ? lockedTint : With(piece.Tint, onDrum ? 1f : 0.3f);
            if (peg.Entry.New) twinTint = Color.Lerp(twinTint, gold, pulse * 0.6f);
            Peg(piece.Twin, twinAt, _built.HeadSize * drum.HeadRadius * (peg.Entry.New ? 1f + 0.15f * pulse : 1f), 1f, 0f, twinTint);
        }

        private void DrawPlaces()
        {
            while (_places.Count < drum.Places) _places.Add(Put("Place", _art.Ring, Vector2.zero, Vector2.one, frame, 10));
            for (int i = 0; i < _places.Count; i++)
            {
                bool there = i < drum.Places, target = i == drum.TargetPlace, empty = there;
                foreach (var peg in drum.Pegs) if (peg.State == DrumPegState.OnShelf && peg.Place == i) empty = false;
                _places[i].enabled = there && (empty || target);
                if (!_places[i].enabled) continue;
                float size = drum.ShelfPegSize * (target ? 1.35f : 0.95f);
                At(_places[i], drum.PlaceAt(i), size, size, 0f, target ? With(gold, 0.9f) : With(frame, 0.4f));
            }
        }

        // A little plate hanging from the peg in the hand, or the one just clicked: its families and its name.
        private void DrawTag()
        {
            var peg = drum.Named;
            _tag.gameObject.SetActive(peg != null);
            if (peg == null) return;
            if (_tagged != peg) BuildTag(peg, drum.ShelfPegSize * Bigger);
            bool held = peg == drum.Held;
            _tag.localPosition = held ? peg.At : peg.State == DrumPegState.OnShelf ? drum.PlaceAt(peg.Place) : drum.HomeOf(peg, out _);
            _tag.localRotation = Quaternion.Euler(0f, 0f, held ? drum.Lean * 1.6f : peg.Swing);
        }

        private void BuildTag(DrumPeg held, float size)
        {
            _tagged = held;
            for (int i = _tag.childCount - 1; i >= 0; i--) { var old = _tag.GetChild(i).gameObject; _made.Remove(old); Destroy(old); }
            var families = Each(held.Entry.Peg.Families);
            float mark = size * 0.42f, name = size * 2.2f, width = families.Count * mark * 1.15f + name + mark * 0.5f, y = -size * 1.05f;
            Hang("String", _art.Square, new Vector2(0f, -size * 0.65f), new Vector2(size * 0.05f, size * 0.5f), frame, 99);
            Hang("Plate", _art.Plate, new Vector2(0f, y), new Vector2(width, mark * 1.5f), frame, 103);
            for (int i = 0; i < families.Count; i++)
                Hang("Mark", _art.MarkOf(families[i]), new Vector2(-width / 2f + mark * (0.85f + i * 1.15f), y), Vector2.one * mark, Opaque(Color.Lerp(Of(families[i]), dark, 0.35f)), 104);
            // No font set here: a text made in code gets the game's (TMP Settings ▸ Default Font Asset, #127).
            var text = new GameObject("Name").AddComponent<TextMeshPro>();
            text.transform.SetParent(_tag, worldPositionStays: false);
            text.transform.localPosition = new Vector3(width / 2f - name / 2f - mark * 0.2f, y, 0f);
            text.rectTransform.sizeDelta = new Vector2(name, mark * 1.3f);
            text.text = held.Entry.Peg.DisplayName;
            text.enableAutoSizing = true; text.fontSizeMin = 0.1f; text.fontSizeMax = mark * 9f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = dark;
            text.sortingLayerID = SortingLayer.NameToID(heldLayer);
            text.sortingOrder = sortingOrder + 104;
        }

        private void Hang(string name, Sprite sprite, Vector2 at, Vector2 size, Color colour, int order)
        {
            var piece = Put(name, sprite, at, size, colour, order);
            piece.transform.SetParent(_tag, worldPositionStays: false);
            piece.sortingLayerID = SortingLayer.NameToID(heldLayer);
        }

        // ---------- small things ----------

        private SpriteRenderer Put(string name, Sprite sprite, Vector2 at, Vector2 size, Color colour, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, worldPositionStays: false);
            go.transform.localPosition = at;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            if (material != null) sr.sharedMaterial = material;
            sr.sprite = sprite;
            sr.color = colour;
            sr.sortingLayerID = SortingLayer.NameToID(sortingLayer);
            sr.sortingOrder = sortingOrder + order;
            _made.Add(go);
            return sr;
        }

        private void Layer(SpriteRenderer sr, int order, bool held)
        {
            sr.sortingLayerID = SortingLayer.NameToID(held ? heldLayer : sortingLayer);
            sr.sortingOrder = sortingOrder + order;
        }

        private static void At(SpriteRenderer sr, Vector2 at, float width, float height, float turn, Color colour)
        {
            sr.transform.localPosition = at;
            sr.transform.localScale = new Vector3(width, height, 1f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, turn);
            sr.color = colour;
        }

        // A peg's picture, by its ring's diameter: `flat` squashes it as it goes round the drum.
        private static void Peg(SpriteRenderer sr, Vector2 at, float diameter, float flat, float turn, Color colour)
        {
            float scale = sr.sprite != null && sr.sprite.bounds.size.x > 0f ? diameter * PegArt / sr.sprite.bounds.size.x : diameter;
            At(sr, at, scale, scale * flat, turn, colour);
        }

        private Color Of(PegFamily family) =>
            family == PegFamily.Score ? score : family == PegFamily.Manipulation ? manipulation : family == PegFamily.Environmental ? environmental : wood;

        private static readonly PegFamily[] Single = { PegFamily.Score, PegFamily.Manipulation, PegFamily.Environmental };
        private static List<PegFamily> Each(PegFamily families)
        {
            var list = new List<PegFamily>(3);
            foreach (var f in Single) if ((families & f) != 0) list.Add(f);
            // Each colour next to its own side: the drum goes score, manipulation, environmental, and round to score again.
            if (families == (PegFamily.Environmental | PegFamily.Score)) list.Reverse();
            return list;
        }

        private static Color With(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);
        private static Color Opaque(Color c) => new Color(c.r, c.g, c.b, 1f);
    }
}
