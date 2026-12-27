using System.Collections.Generic;
using System.Globalization;
using Piglings.Simulation;
using TMPro;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// Draws the stone choice (#159) and the oak (#164) the way its sketch was drawn: from the back to the front, all of it again every frame, in the stage's
    /// pixels (StoneStage: from the top left, y down). A plain class owned by StoneChoiceView. The renderers are kept and used again in the
    /// same order, so a frame makes nothing new. A picture whose Pixels Per Unit is its pixels per stage pixel has its own size here.
    /// </summary>
    public sealed class StagePainter
    {
        private readonly Transform _root;
        private readonly Material _material, _words;
        private readonly int _layer;
        private readonly float _middleX, _floorY;
        private readonly Pool _plain, _sliced, _tiled;
        private readonly List<Word> _texts = new List<Word>();
        private readonly Dictionary<(string, int), float> _widths = new Dictionary<(string, int), float>();
        private int _order, _textCount;
        private float _pivotX, _pivotY, _shiftY, _cos = 1f, _sin, _turn;

        private sealed class Pool { public readonly List<SpriteRenderer> Looks = new List<SpriteRenderer>(); public SpriteDrawMode Mode; public int Used; }
        private sealed class Word { public TextMeshPro Text; public string Says; public int Size; public TextAlignmentOptions Align; }

        /// <summary>What is drawn from now on shows only inside a SpriteMask (the oak's demo). Begin turns it off.</summary>
        public bool Masked;
        /// <summary>Everything drawn from now on is this much there.</summary>
        public float Alpha = 1f;

        /// <param name="material">Unlit: the choice has its own light.</param>
        /// <param name="words">The game font's outline; null = plain letters.</param>
        /// <param name="middleX">The stage's point the root stands on; <paramref name="floorY"/> too.</param>
        public StagePainter(Transform root, Material material, Material words, int sortingLayer, float middleX = StoneStage.MiddleX, float floorY = StoneStage.FloorY)
        {
            _middleX = middleX; _floorY = floorY;
            _root = root; _material = material; _words = words; _layer = sortingLayer;
            _plain = new Pool { Mode = SpriteDrawMode.Simple }; _sliced = new Pool { Mode = SpriteDrawMode.Sliced }; _tiled = new Pool { Mode = SpriteDrawMode.Tiled };
        }

        public void Begin()
        {
            _plain.Used = _sliced.Used = _tiled.Used = _textCount = 0;
            Alpha = 1f;
            Masked = false;
            Straight();
        }

        /// <summary>What comes next is drawn from this sorting order on (something else, the pig, stands between two layers of the picture).</summary>
        public void StartAt(int order) => _order = order;
        /// <summary>The next sorting order, for something that isn't drawn here (a pig between two layers).</summary>
        public int TakeOrder() => _order++;

        public void End()
        {
            Rest(_plain); Rest(_sliced); Rest(_tiled);
            for (int i = _textCount; i < _texts.Count; i++) if (_texts[i].Text.gameObject.activeSelf) _texts[i].Text.gameObject.SetActive(false);
        }

        private static void Rest(Pool pool) { for (int i = pool.Used; i < pool.Looks.Count; i++) if (pool.Looks[i].enabled) pool.Looks[i].enabled = false; }

        /// <summary>What comes next hangs from a point and swings round it (radians, + = clockwise), let down by <paramref name="shift"/>.</summary>
        public void Hang(float x, float y, float radians, float shift)
        {
            _pivotX = x; _pivotY = y; _turn = radians; _shiftY = shift;
            _cos = Mathf.Cos(radians); _sin = Mathf.Sin(radians);
        }

        public void Straight() => Hang(0f, 0f, 0f, 0f);

        // ---------- pictures ----------

        /// <summary>A picture by its middle, this wide and high.</summary>
        public void Picture(Sprite sprite, float x, float y, float width, float height, float radians, Color colour)
        {
            if (sprite == null || Alpha * colour.a <= 0.002f || width <= 0f || height <= 0f) return;
            var look = Next(_plain, sprite, x, y, radians, colour);
            Vector2 size = sprite.bounds.size;
            look.transform.localScale = new Vector3(width / Mathf.Max(1e-4f, size.x), height / Mathf.Max(1e-4f, size.y), 1f);
        }

        public void Picture(Sprite sprite, float x, float y, float width, float height) => Picture(sprite, x, y, width, height, 0f, Color.white);

        /// <summary>A picture at its own size × scale.</summary>
        public void Prop(Sprite sprite, float x, float y, float radians, float scale, Color colour)
        {
            if (sprite == null) return;
            Vector2 size = sprite.bounds.size;
            Picture(sprite, x, y, size.x * scale, size.y * scale, radians, colour);
        }

        public void Prop(Sprite sprite, float x, float y, float radians = 0f, float scale = 1f) => Prop(sprite, x, y, radians, scale, Color.white);

        /// <summary>A picture with borders, stretched between them. Its left end, its middle height.</summary>
        public void Bar(Sprite sprite, float left, float y, float width, Color colour)
        {
            if (sprite == null || Alpha * colour.a <= 0.002f || width <= 0f) return;
            var look = Next(_sliced, sprite, left + width / 2f, y, 0f, colour);
            look.transform.localScale = Vector3.one;
            look.size = new Vector2(width, sprite.bounds.size.y);
        }

        /// <summary>A rope from one point to another, hanging this deep in the middle.</summary>
        public void Rope(Sprite sprite, float x0, float y0, float x1, float y1, float sag = 0f)
        {
            if (sprite == null) return;
            int parts = sag == 0f ? 1 : 10;
            float px = x0, py = y0;
            for (int i = 1; i <= parts; i++)
            {
                float t = i / (float)parts, x = Mathf.Lerp(x0, x1, t), y = Mathf.Lerp(y0, y1, t) + 2f * t * (1f - t) * sag;
                float dx = x - px, dy = y - py, length = Mathf.Sqrt(dx * dx + dy * dy);
                if (length > 0.5f)
                {
                    var look = Next(_tiled, sprite, (px + x) / 2f, (py + y) / 2f, Mathf.Atan2(dy, dx), Color.white);
                    look.transform.localScale = Vector3.one;
                    look.size = new Vector2(length + (parts > 1 ? 1.5f : 0f), sprite.bounds.size.y);
                }
                px = x; py = y;
            }
        }

        private SpriteRenderer Next(Pool pool, Sprite sprite, float x, float y, float radians, Color colour)
        {
            if (pool.Used == pool.Looks.Count)
            {
                var made = new GameObject(pool.Mode.ToString()).AddComponent<SpriteRenderer>();
                made.transform.SetParent(_root, worldPositionStays: false);
                if (_material != null) made.sharedMaterial = _material;
                made.sortingLayerID = _layer;
                made.sprite = sprite;
                made.drawMode = pool.Mode;
                pool.Looks.Add(made);
            }
            var look = pool.Looks[pool.Used++];
            if (!look.enabled) look.enabled = true;
            if (look.sprite != sprite) look.sprite = sprite;
            var mask = Masked ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
            if (look.maskInteraction != mask) look.maskInteraction = mask;
            colour.a *= Alpha;
            look.color = colour;
            look.sortingOrder = _order++;
            Place(look.transform, x, y, radians);
            return look;
        }

        // The root stands on the ground under the middle pile; y goes up in the world.
        private void Place(Transform thing, float x, float y, float radians)
        {
            float dx = x - _pivotX, dy = y + _shiftY - _pivotY;
            float at = _pivotX + dx * _cos - dy * _sin, down = _pivotY + dx * _sin + dy * _cos;
            thing.localPosition = new Vector3(at - _middleX, _floorY - down, 0f);
            thing.localRotation = Quaternion.Euler(0f, 0f, -(radians + _turn) * Mathf.Rad2Deg);
        }

        // ---------- words ----------

        /// <summary>Words by their middle, their left (-1) or their right end (1). <paramref name="size"/> in stage pixels.</summary>
        public void Words(string says, float x, float y, float size, Color colour, int side = 0)
        {
            if (string.IsNullOrEmpty(says) || Alpha * colour.a <= 0.002f || size < 1f) return;
            var word = NextWord();
            var align = side < 0 ? TextAlignmentOptions.CaplineLeft : side > 0 ? TextAlignmentOptions.CaplineRight : TextAlignmentOptions.Capline;
            if (word.Align != align) { word.Align = align; word.Text.alignment = align; word.Text.rectTransform.pivot = new Vector2((side + 1) / 2f, 0.5f); }
            // Whole sizes are set, the rest is scale: a pile's sign that grows doesn't lay its letters out again every frame.
            int whole = Mathf.Max(8, Mathf.RoundToInt(size / 8f) * 8);
            if (word.Size != whole) { word.Size = whole; word.Text.fontSize = whole * PointsPerPixel; }
            if (word.Says != says) { word.Says = says; word.Text.text = says; }
            colour.a *= Alpha;
            word.Text.color = colour;
            word.Text.sortingOrder = _order++;
            Place(word.Text.transform, x, y, 0f);
            word.Text.transform.localScale = Vector3.one * (size / whole);
        }

        /// <summary>How wide words are (stage pixels).</summary>
        public float WidthOf(string says, float size)
        {
            int whole = Mathf.RoundToInt(size);
            if (_widths.TryGetValue((says, whole), out float width)) return width;
            var word = NextWord();
            word.Says = says; word.Size = whole;
            word.Text.fontSize = whole * PointsPerPixel;
            word.Text.text = says;
            width = word.Text.GetPreferredValues(says).x;
            _textCount--;      // only measured: the next words use this one
            _widths[(says, whole)] = width;
            return width;
        }

        private const float PointsPerPixel = 10f;      // a world text's point is a tenth of a unit

        private Word NextWord()
        {
            if (_textCount == _texts.Count)
            {
                // No font set here: a text made in code gets the game's (TMP Settings > Default Font Asset, #127).
                var made = new GameObject("Words").AddComponent<TextMeshPro>();
                made.transform.SetParent(_root, worldPositionStays: false);
                if (_words != null) made.fontSharedMaterial = _words;
                made.textWrappingMode = TextWrappingModes.NoWrap;
                made.overflowMode = TextOverflowModes.Overflow;
                made.enableAutoSizing = false;
                made.rectTransform.sizeDelta = new Vector2(600f, 80f);
                made.sortingLayerID = _layer;
                _texts.Add(new Word { Text = made, Align = (TextAlignmentOptions)(-1) });
            }
            var word = _texts[_textCount++];
            if (!word.Text.gameObject.activeSelf) word.Text.gameObject.SetActive(true);
            return word;
        }

        // ---------- numbers ----------

        private readonly Dictionary<float, string> _numbers = new Dictionary<float, string>(), _gains = new Dictionary<float, string>();

        /// <summary>5.5, 0.25, 13.</summary>
        public string Number(float value) => _numbers.TryGetValue(value, out var says) ? says : _numbers[value] = value.ToString("0.##", CultureInfo.InvariantCulture);
        /// <summary>+7.</summary>
        public string Gain(float value) => _gains.TryGetValue(value, out var says) ? says : _gains[value] = "+" + value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
