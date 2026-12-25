using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Simulation;
using TMPro;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// Draws the peg drum (#125, PegDrum) as in the approved sketch: a wooden drum with a plain side per family and rows of peg holes, two
    /// round cream ends with the family's plaque, a small lamp over it, and the shelf under it with tonight's pegs. In the close-up the
    /// lamp's light darkens the corners. The only words are a peg's name, on a little tag while it's in the hand or just clicked (#127):
    /// the post-run and the dawn call it by that name. Copies are small gold dots, in the close-up only; a locked type is a dark shape
    /// under a lock, a new one glows. Reads only.
    /// The wood is made in code (ShapeArt) until there's art (#106). Everything is built under this object, in the drum's own units.
    /// Every size is the PegDrumDefinition's, or a share of it: the sketch's own shares.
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
        [SerializeField] private Color post = new Color(0.54f, 0.35f, 0.23f);
        [SerializeField] private Color lamp = new Color(1f, 0.81f, 0.49f);
        [SerializeField] private Color night = new Color(0.063f, 0.031f, 0.11f);
        [SerializeField] private Color frame = new Color(0.94f, 0.91f, 0.86f);
        [SerializeField] private Color dark = new Color(0.11f, 0.07f, 0.09f);
        [SerializeField] private Color gold = new Color(1f, 0.85f, 0.42f);
        [SerializeField] private Color lockedTint = new Color(0.15f, 0.12f, 0.12f, 0.6f);
        [Tooltip("How much of the family's colour the wood takes.")]
        [SerializeField, Range(0f, 1f)] private float paint = 0.5f;

        [Header("Sorting")]
        [SerializeField] private string sortingLayer = "Default";
        [SerializeField] private int sortingOrder = 2;
        [Tooltip("A peg in the hand, or flying, is over everything in the room, the pig too.")]
        [SerializeField] private string heldLayer = "PopUp";

        private const int Slats = 36;
        private const float PegArt = 160f / 96f;      // a peg's picture is this much wider than its ring
        private const float Bigger = 1.28f;           // in the hand

        // One peg's pieces: it hangs on the drum, or stands on the shelf, or is in the hand; its place on the drum stays marked.
        private sealed class Piece
        {
            public DrumPeg Peg;
            public Color Tint;
            public SpriteRenderer Shadow, Look, Ghost, Lock, Glow, Home;
            public SpriteRenderer[] Dots;
            public SpriteRenderer[] Families;         // on the shelf's edge
        }

        private ShapeArt _art;
        private DrumLayout _built;
        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<Piece> _pieces = new List<Piece>();
        private readonly SpriteRenderer[] _slats = new SpriteRenderer[Slats];
        private readonly SpriteRenderer[] _seams = new SpriteRenderer[DrumLayout.Rows];
        private readonly List<SpriteRenderer>[] _holes = new List<SpriteRenderer>[DrumLayout.Rows];
        private readonly SpriteRenderer[,] _plaques = new SpriteRenderer[2, 3], _marks = new SpriteRenderer[2, 3];     // on both ends, per side
        private SpriteRenderer _corners;                          // the lamp's light, over the whole close-up
        private float _open;                                      // 0..1: the player is at the drum
        private PegDrumDefinition _sizes;
        private readonly List<SpriteRenderer> _places = new List<SpriteRenderer>();
        private Transform _tag;
        private DrumPeg _tagged;
        private SpriteRenderer _string;

        private void Awake() => _art = new ShapeArt();
        private void OnDestroy() { _art?.Dispose(); if (_corners != null) Destroy(_corners.gameObject); }

        private void LateUpdate()
        {
            if (drum == null || drum.Layout == null || (_built != null && flow != null && !flow.InDayPhase)) return;
            if (_built != drum.Layout) Build();
            _open = Mathf.MoveTowards(_open, drum.Open ? 1f : 0f, Time.deltaTime / 0.35f);
            _corners.enabled = _open > 0f;
            _corners.color = new Color(1f, 1f, 1f, _open);
            DrawWood();
            DrawEnds();
            foreach (var piece in _pieces) DrawPeg(piece);
            DrawPlaces();
            DrawTag();
        }

        // ---------- building ----------

        private void Build()
        {
            foreach (var go in _made) if (go != null) Destroy(go);
            _made.Clear(); _pieces.Clear(); _places.Clear();
            _built = drum.Layout;
            _sizes = drum.Sizes;
            _tagged = null;
            Vector2 c = _sizes.DrumCentre;
            float w = _sizes.DrumWidth, r = _sizes.DrumRadius, cap = _sizes.CapWidth, end = w / 2f + cap * 0.41f;

            // Behind: the shadow on the wall, and the two posts it hangs on.
            Put("Shadow", _art.Plate, c + new Vector2(0.015f, -0.055f), new Vector2(w + cap * 1.1f, r * 2f), With(dark, 0.5f), 0);
            foreach (float side in new[] { -1f, 1f })
                Put("Post", _art.Square, c + new Vector2(side * end, -r * 0.05f), new Vector2(cap * 0.46f, r * 2.24f), post, 1);

            for (int i = 0; i < Slats; i++) _slats[i] = Put("Slat", _art.Square, c, Vector2.one, wood, 1);
            for (int i = 0; i < _seams.Length; i++)
            {
                _seams[i] = Put("Seam", _art.Square, c, Vector2.one, With(dark, 0.4f), 2);
                _holes[i] = new List<SpriteRenderer>();
                for (int k = 0; k < _built.HolesIn(i); k++) _holes[i].Add(Put("Hole", _art.Disc, c, Vector2.one, dark, 2));
            }
            // The light on the round wood: dark over and under, a warm band just above the middle. Over the pegs too, they are on it.
            Put("Round", _art.MakeColour(128, (x, y) => RoundAt((1f - y) / 2f)), c, new Vector2(w, r * 2f), Color.white, 6);
            var capArt = _art.MakeColour(256, CapAt);
            var capShade = _art.MakeColour(256, CapShadeAt);
            for (int e = 0; e < 2; e++)
            {
                var at = c + new Vector2((e == 0 ? -1f : 1f) * end, 0f);
                var size = new Vector2(cap, r * 2.06f);
                Put("End", capArt, at, size, Color.white, 6);
                for (int g = 0; g < 3; g++)
                {
                    _plaques[e, g] = Put("Plaque", _art.Plate, at, Vector2.one, Of(_built.Groups[g]), 7);
                    _marks[e, g] = Put("Mark", _art.MarkOf(_built.Groups[g]), at, Vector2.one, frame, 8);
                }
                Put("End round", capShade, at, size, Color.white, 9);
            }

            // The lamp over it.
            float top = c.y + r * 1.03f;
            Put("Lamp cord", _art.Square, new Vector2(c.x, top + 0.1f), new Vector2(0.008f, 0.03f), dark, 0);
            Put("Lamp bulb", _art.Plate, new Vector2(c.x, top + 0.043f), new Vector2(0.042f, 0.04f), lamp, 1);
            Put("Lamp", _art.Plate, new Vector2(c.x, top + 0.075f), new Vector2(0.096f, 0.03f), dark, 1);
            if (_corners == null)
            {
                // Its own object, not under the drum: the camera frames what is drawn under the drum.
                _corners = new GameObject("Drum lamp light").AddComponent<SpriteRenderer>();
                if (material != null) _corners.sharedMaterial = material;
                _corners.sprite = _art.MakeColour(256, CornersAt);
                _corners.sortingLayerID = SortingLayer.NameToID(sortingLayer);
                _corners.sortingOrder = sortingOrder + 10;
                _corners.transform.localScale = Vector3.one * CornersSize;
                _corners.enabled = false;
            }
            _corners.transform.position = transform.TransformPoint(c + new Vector2(0f, -0.12f));

            // The shelf.
            if (shelfSprite != null)
            {
                float width = _sizes.ShelfGap * 3.47f, size = width / (shelfSprite.bounds.size.x * 0.947f);     // the art has a margin
                var shelf = Put("Shelf", shelfSprite, drum.PlaceAt(0), Vector2.one, Color.white, 11);
                var middle = (drum.PlaceAt(0) + drum.PlaceAt(Mathf.Max(0, drum.Places - 1))) / 2f;
                // The plank's top (20 px under the picture's) is where the pegs stand.
                shelf.transform.localPosition = middle + new Vector2(0f, -_sizes.ShelfPegSize * 0.5f) - (Vector2)shelf.sprite.bounds.center * size
                                                + new Vector2(0f, size * (20f / 150f - 0.5f) * shelf.sprite.bounds.size.y);
                shelf.transform.localScale = Vector3.one * size;
            }

            foreach (var peg in drum.Pegs)
            {
                var def = peg.Entry.Peg;
                var piece = new Piece { Peg = peg, Tint = def.Sprite != null ? Color.white : def.FallbackTint };
                var picture = def.Sprite != null ? def.Sprite : plainPeg;
                piece.Ghost = Put("Ghost", picture, c, Vector2.one, piece.Tint, 3);
                piece.Home = Put("Home", _art.Ring, c, Vector2.one, gold, 7);
                piece.Glow = Put("New", _art.Disc, c, Vector2.one, gold, 3);
                piece.Shadow = Put("Peg shadow", _art.Disc, c, Vector2.one, dark, 3);
                piece.Look = Put(def.Id, picture, c, Vector2.one, piece.Tint, 4);
                piece.Lock = Put("Lock", lockSprite, c, Vector2.one, Color.white, 5);
                piece.Dots = new SpriteRenderer[peg.Entry.Owned ? peg.Entry.Copies : 0];
                for (int i = 0; i < piece.Dots.Length; i++) piece.Dots[i] = Put("Copy", _art.Disc, c, Vector2.one, gold, 5);
                var marks = new List<SpriteRenderer>();
                foreach (var family in Each(def.Families)) marks.Add(Put("Family", _art.Square, c, Vector2.one, Of(family), 12));
                piece.Families = marks.ToArray();
                _pieces.Add(piece);
            }

            _tag = new GameObject("Tag").transform;
            _tag.SetParent(transform, worldPositionStays: false);
            _made.Add(_tag.gameObject);
        }

        // The sketch's gradient down the drum (0 = top, 1 = bottom).
        private Color RoundAt(float t) =>
            t < 0.28f ? With(dark, 0.8f * (1f - t / 0.28f)) : t < 0.42f ? With(lamp, 0.12f * (t - 0.28f) / 0.14f)
            : t < 0.6f ? With(lamp, 0.12f * (0.6f - t) / 0.18f) : With(dark, 0.85f * (t - 0.6f) / 0.4f);

        // An end, seen from the side: cream with round corners, its outer third in shade.
        private Color CapAt(float x, float y)
        {
            var colour = Color.Lerp(frame, dark, x > 0.6f ? 0.12f : 0f);
            colour.a = CapInside(x, y);
            return colour;
        }

        private Color CapShadeAt(float x, float y)
        {
            float t = (1f - y) / 2f, shade = t < 0.35f ? 0.75f * (1f - t / 0.35f) : t > 0.65f ? 0.8f * (t - 0.65f) / 0.35f : 0f;
            return With(night, shade * CapInside(x, y));
        }

        // Round corners in world units: the picture is stretched to a tall end.
        private float CapInside(float x, float y)
        {
            const float corner = 0.026f;
            float hw = _sizes.CapWidth / 2f, hh = _sizes.DrumRadius * 1.03f;
            float dx = Mathf.Max(0f, Mathf.Abs(x) * hw - (hw - corner)), dy = Mathf.Max(0f, Mathf.Abs(y) * hh - (hh - corner));
            return Mathf.Clamp01((corner - Mathf.Sqrt(dx * dx + dy * dy)) * 300f);
        }

        private const float CornersSize = 8f;      // world units: past the close-up's picture in any window
        private Color CornersAt(float x, float y)
        {
            float t = Mathf.Clamp01(Mathf.Sqrt(x * x + y * y) * CornersSize / 2f / 1.6f);
            // Warm by the lamp, nothing halfway, night in the corners.
            return t < 0.45f ? With(lamp, 0.16f * (1f - t / 0.45f)) : With(night, _sizes.CornerShade * (t - 0.45f) / 0.55f);
        }

        // ---------- drawing ----------

        private void DrawWood()
        {
            float step = 360f / Slats, r = _sizes.DrumRadius, w = _sizes.DrumWidth;
            Vector2 c = _sizes.DrumCentre;
            for (int i = 0; i < Slats; i++)
            {
                float a = Mathf.DeltaAngle(0f, (i + 0.5f) * step + drum.Roll);
                float low = Mathf.Clamp(a - step / 2f, -90f, 90f), high = Mathf.Clamp(a + step / 2f, -90f, 90f);
                var slat = _slats[i];
                slat.enabled = high > low;
                if (!slat.enabled) continue;
                float y0 = Mathf.Sin(low * Mathf.Deg2Rad) * r, y1 = Mathf.Sin(high * Mathf.Deg2Rad) * r;
                slat.transform.localPosition = c + new Vector2(0f, (y0 + y1) / 2f);
                slat.transform.localScale = new Vector3(w, y1 - y0 + 0.002f, 1f);
                int side = _built.GroupAt((i + 0.5f) * step);
                var colour = _built.HasPegs(side) ? Color.Lerp(wood, Of(_built.Groups[side]), paint) : wood;
                slat.color = Opaque(Color.Lerp(dark, colour, 0.28f + 0.72f * Mathf.Max(0f, Mathf.Cos(a * Mathf.Deg2Rad))));
            }
            // Boards 30 degrees wide, a row of holes in the middle of each.
            for (int i = 0; i < _seams.Length; i++)
            {
                float seam = ((i + 0.5f) * DrumLayout.RowStep + drum.Roll) * Mathf.Deg2Rad;
                _seams[i].enabled = Mathf.Cos(seam) > 0f;
                _seams[i].transform.localPosition = c + new Vector2(0f, Mathf.Sin(seam) * r);
                _seams[i].transform.localScale = new Vector3(w, 0.005f, 1f);
                float a = (i * DrumLayout.RowStep + drum.Roll) * Mathf.Deg2Rad, facing = Mathf.Cos(a), size = Mathf.Min(0.042f, _built.PegSize * 0.4f);
                for (int k = 0; k < _holes[i].Count; k++)
                {
                    var hole = _holes[i][k];
                    hole.enabled = facing > 0.12f;
                    if (hole.enabled) At(hole, c + new Vector2((k - (_holes[i].Count - 1) / 2f) * _built.Step, drum.HeightOnDrum(a, size)), size, size * facing, 0f, With(dark, 0.9f));
                }
            }
        }

        // The plaques of the three sides go round with the drum, on both ends.
        private void DrawEnds()
        {
            float r = _sizes.DrumRadius, cap = _sizes.CapWidth;
            for (int g = 0; g < 3; g++)
            {
                float a = (_built.AngleOf(g) + drum.Roll) * Mathf.Deg2Rad, facing = Mathf.Cos(a);
                for (int e = 0; e < 2; e++)
                {
                    var at = _sizes.DrumCentre + new Vector2((e == 0 ? -1f : 1f) * (_sizes.DrumWidth / 2f + cap * 0.41f), drum.HeightOnDrum(a, cap * 1.13f));
                    _plaques[e, g].enabled = _marks[e, g].enabled = facing > 0.12f && _built.HasPegs(g);
                    if (!_plaques[e, g].enabled) continue;
                    At(_plaques[e, g], at, cap * 0.84f, cap * 1.13f * facing, 0f, Of(_built.Groups[g]));
                    At(_marks[e, g], at, cap * 0.6f, cap * 0.6f * facing, 0f, frame);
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
            piece.Ghost.enabled = !onDrum && inFront;
            if (piece.Ghost.enabled) Peg(piece.Ghost, home, _built.PegSize, rim, 0f, With(piece.Tint, 0.28f * fade));
            // Let go now, it comes off the shelf: this is where it goes.
            piece.Home.enabled = peg == drum.Held && drum.Leaving && inFront;
            if (piece.Home.enabled) At(piece.Home, home, _built.PegSize * 1.35f, _built.PegSize * 1.35f * rim, 0f, With(gold, 0.95f * fade));

            // The peg itself.
            Vector2 at = onDrum ? home : onShelf ? drum.PlaceAt(peg.Place) : peg.At;
            float size = onDrum ? _built.PegSize : _sizes.ShelfPegSize * (peg.State == DrumPegState.Held ? Bigger : 1f), flat = onDrum ? rim : 1f;
            float turn = peg.Swing, side = 0f;
            if (peg.State == DrumPegState.Held) turn = drum.Lean * 2f;
            else { side = Mathf.Sin(turn * Mathf.Deg2Rad) * size * 1.5f; turn *= 2.2f; }      // a round thing can't show a tilt: it swings on its hook
            at += new Vector2(side, 0f);
            bool drawn = !onDrum || inFront;
            piece.Look.enabled = piece.Shadow.enabled = drawn;
            if (drawn)
            {
                float alpha = onDrum ? fade : 1f;
                int over = loose ? 100 : onShelf ? 13 : 3;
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
            if (piece.Glow.enabled) Layer(piece.Glow, onShelf ? 12 : 3, false);
            if (piece.Glow.enabled) At(piece.Glow, at, size * Mathf.Lerp(1.15f, 1.4f, pulse), size * Mathf.Lerp(1.15f, 1.4f, pulse) * flat, 0f, With(gold, Mathf.Lerp(0.35f, 0.8f, pulse) * (onDrum ? fade : 1f)));

            // Copies: a dot each, along its lower edge.
            for (int i = 0; i < piece.Dots.Length; i++)
            {
                var dot = piece.Dots[i];
                dot.enabled = drawn && !loose && _open > 0f;      // from across the room they would only be specks
                if (!dot.enabled) continue;
                Layer(dot, onShelf ? 15 : 5, false);
                float a = (-90f + (i - (piece.Dots.Length - 1) / 2f) * 14f) * Mathf.Deg2Rad, d = size * 0.085f;
                At(dot, at + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * flat) * (size * 0.5f), d, d * flat, 0f, With(gold, _open * (onDrum ? fade : 1f)));
            }
            for (int i = 0; i < piece.Families.Length; i++)
            {
                var mark = piece.Families[i];
                mark.enabled = onShelf;
                if (!onShelf) continue;
                float width = _sizes.ShelfPegSize * 0.3f;
                var under = drum.PlaceAt(peg.Place) + new Vector2((i - (piece.Families.Length - 1) / 2f) * width * 1.15f, -_sizes.ShelfPegSize * 0.62f);
                mark.transform.localPosition = under;
                mark.transform.localScale = new Vector3(width, width * 0.4f, 1f);
            }

        }

        private void DrawPlaces()
        {
            while (_places.Count < drum.Places) _places.Add(Put("Place", _art.Ring, Vector2.zero, Vector2.one, frame, 12));
            for (int i = 0; i < _places.Count; i++)
            {
                bool there = i < drum.Places, target = i == drum.TargetPlace, empty = there;
                foreach (var peg in drum.Pegs) if (peg.State == DrumPegState.OnShelf && peg.Place == i) empty = false;
                _places[i].enabled = there && (empty || target);
                if (!_places[i].enabled) continue;
                float size = _sizes.ShelfPegSize * (target ? 1.35f : 0.95f);
                At(_places[i], drum.PlaceAt(i), size, size, 0f, target ? With(gold, 0.9f) : With(frame, 0.4f));
            }
        }

        // A little plate hanging from the peg in the hand, or the one just clicked: its families and its name.
        private void DrawTag()
        {
            var peg = drum.Named;
            _tag.gameObject.SetActive(peg != null);
            if (peg == null) return;
            if (_tagged != peg) BuildTag(peg, _sizes.ShelfPegSize * Bigger);
            bool held = peg == drum.Held;
            bool onShelf = peg.State == DrumPegState.OnShelf;
            // Hangs under it; a peg standing on the shelf has the plank there, so its tag is over it.
            _tag.localPosition = held ? peg.At : onShelf ? drum.PlaceAt(peg.Place) + new Vector2(0f, _sizes.ShelfPegSize * Bigger * 2.1f) : drum.HomeOf(peg, out _);
            _string.enabled = !onShelf || held;
            _tag.localRotation = Quaternion.Euler(0f, 0f, held ? drum.Lean * 1.6f : peg.Swing);
        }

        private void BuildTag(DrumPeg held, float size)
        {
            _tagged = held;
            for (int i = _tag.childCount - 1; i >= 0; i--) { var old = _tag.GetChild(i).gameObject; _made.Remove(old); Destroy(old); }
            var families = Each(held.Entry.Peg.Families);
            float mark = size * 0.42f, name = size * 2.2f, width = families.Count * mark * 1.15f + name + mark * 0.5f, y = -size * 1.05f;
            _string = Hang("String", _art.Square, new Vector2(0f, -size * 0.65f), new Vector2(size * 0.05f, size * 0.5f), frame, 99);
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

        private SpriteRenderer Hang(string name, Sprite sprite, Vector2 at, Vector2 size, Color colour, int order)
        {
            var piece = Put(name, sprite, at, size, colour, order);
            piece.transform.SetParent(_tag, worldPositionStays: false);
            piece.sortingLayerID = SortingLayer.NameToID(heldLayer);
            return piece;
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
