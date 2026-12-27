using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Piglings.Presentation
{
    /// <summary>What a little wooden tag is made of: TipsView's pictures and colours.</summary>
    public struct WoodTagLook
    {
        public Sprite Board, Cord, Post, Pin;
        public Material WordMaterial;
        public Color Title, Words, Shadow;
    }

    /// <summary>
    /// One little wooden tag on the Tooltips canvas (#162): a board with a title and a line, tied to its thing with a cord or standing on it on a
    /// post. Its owner says what is on it and where it hangs (TipsView under a hand, WayTags by itself); this draws and swings it.
    /// </summary>
    public sealed class WoodTag
    {
        private readonly WoodTagLook _look;
        private readonly RectTransform _tag, _board;
        private readonly CanvasGroup _group;
        private readonly Image _shadowLook, _boardLook, _cordA, _cordB, _post, _pin;
        private readonly TextMeshProUGUI _title, _line;
        private TipSide _side;
        private float _age, _turn, _turning;

        /// <summary>The board, in pixels, as Write left it.</summary>
        public Vector2 Size { get; private set; }
        public float Letters { get; private set; }

        public WoodTag(Transform parent, string name, in WoodTagLook look)
        {
            _look = look;
            _tag = Part(name, parent);
            _tag.anchorMin = _tag.anchorMax = _tag.sizeDelta = Vector2.zero;      // a point: everything hangs from it
            _group = _tag.gameObject.AddComponent<CanvasGroup>();
            _group.interactable = _group.blocksRaycasts = false;
            _shadowLook = Picture("Shadow", look.Board, _tag, look.Shadow);
            _cordA = Picture("Cord", look.Cord, _tag, Color.white);
            _cordB = Picture("Cord", look.Cord, _tag, Color.white);
            _post = Picture("Post", look.Post, _tag, Color.white);
            _boardLook = Picture("Board", look.Board, _tag, Color.white);
            _shadowLook.type = _boardLook.type = Image.Type.Sliced;
            _board = _boardLook.rectTransform;
            _pin = Picture("Pin", look.Pin, _tag, Color.white);
            _title = Text("Title", look.Title);
            if (look.WordMaterial != null) _title.fontSharedMaterial = look.WordMaterial;
            _line = Text("Line", look.Words);
        }

        public void Show(bool on) { if (_tag != null && _tag.gameObject.activeSelf != on) _tag.gameObject.SetActive(on); }

        /// <summary>It comes out now, swinging by so many degrees.</summary>
        public void Start(float swing)
        {
            _age = _turn = 0f;
            _turning = swing * 11.4f;
        }

        /// <param name="popSeconds">How long it takes to pop out.</param>
        /// <param name="gone">0 = there, 1 = gone.</param>
        public void Step(float dt, float popSeconds, float gone)
        {
            _age += dt;
            float step = Mathf.Min(dt, 0.033f);
            _turning = (_turning - _turn * 130f * step) * Mathf.Exp(-5.5f * step);
            _turn += _turning * step;
            float u = Mathf.Clamp01(_age / popSeconds) - 1f, pop = 1f + 1.6f * u * u * u + 0.6f * u * u;
            _group.alpha = Mathf.Clamp01(_age / 0.1f) * (1f - gone);
            _tag.localScale = Vector3.one * (Mathf.Max(0.05f, pop) * (1f - 0.12f * gone));
            _tag.localRotation = Quaternion.Euler(0f, 0f, _turn * (_side == TipSide.Below ? 1f : 0.3f));
        }

        /// <summary>The words, and the board as big as they need. Either may be empty.</summary>
        public void Write(string name, string line, float letters, float most)
        {
            Letters = letters;
            float pad = letters * 0.85f;
            _title.fontSize = letters * 1.32f;
            _title.text = name;
            var top = string.IsNullOrEmpty(name) ? Vector2.zero : _title.GetPreferredValues(name);
            _line.fontSize = letters;
            var parts = line.Split(' ');
            var widths = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++) widths[i] = _line.GetPreferredValues(parts[i]).x;
            float space = _line.GetPreferredValues("a a").x - _line.GetPreferredValues("aa").x;
            _line.text = TipPlace.Break(parts, widths, space, most);
            var under = string.IsNullOrEmpty(line) ? Vector2.zero : _line.GetPreferredValues(_line.text);
            Size = new Vector2(Mathf.Ceil(Mathf.Max(top.x, under.x) + pad * 2f), Mathf.Ceil(pad * 1.5f + top.y + under.y));

            Put(_board, Vector2.zero, Size);
            Put(_title.rectTransform, new Vector2(pad, -pad * 0.7f), top + Vector2.one);
            Put(_line.rectTransform, new Vector2(pad, -pad * 0.7f - top.y), under + Vector2.one);
            // The wood's round corners grow with the letters, whatever the picture's own size.
            if (_look.Board != null) _boardLook.pixelsPerUnitMultiplier = _shadowLook.pixelsPerUnitMultiplier = Mathf.Max(0.01f, _look.Board.border.x / (letters * 0.75f));
        }

        // From the board's top left corner, y up.
        private static void Put(RectTransform rect, Vector2 at, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
        }

        /// <summary>Everything hangs from the knot: it swings and grows around it.</summary>
        public void Lay(in TipPlace place)
        {
            _side = place.Side;
            float k = Letters / 16f;
            var knot = new Vector2(place.KnotX, place.KnotY);
            var box = place.Box;
            _tag.anchoredPosition = knot;
            var corner = new Vector2(box.X, box.Top) - knot;
            _board.anchoredPosition = corner;
            Put(_shadowLook.rectTransform, corner + new Vector2(2f, -5f) * k, Size);
            float middle = Mathf.Clamp(0f, box.Y - knot.y + 14f * k, box.Top - knot.y - 14f * k), thick = 7f * k;
            _post.enabled = place.Side == TipSide.Above;
            _cordA.enabled = !_post.enabled;
            _cordB.enabled = place.Side == TipSide.Below;
            switch (place.Side)
            {
                case TipSide.Below:
                    float apart = Mathf.Min(26f * k, Size.x * 0.2f);
                    Line(_cordA, Vector2.zero, new Vector2(-apart, corner.y - 5f * k), thick);
                    Line(_cordB, Vector2.zero, new Vector2(apart, corner.y - 5f * k), thick);
                    break;
                case TipSide.Above: Line(_post, Vector2.zero, new Vector2(0f, corner.y - Size.y + 4f * k), 14f * k); break;
                case TipSide.Right: Line(_cordA, Vector2.zero, new Vector2(corner.x + 7f * k, middle), thick); break;
                default: Line(_cordA, Vector2.zero, new Vector2(corner.x + Size.x - 7f * k, middle), thick); break;
            }
            _pin.rectTransform.sizeDelta = Vector2.one * (12f * k);
        }

        private static void Line(Image look, Vector2 a, Vector2 b, float thick)
        {
            var way = b - a;
            var rect = look.rectTransform;
            rect.anchoredPosition = (a + b) / 2f;
            rect.sizeDelta = new Vector2(thick, way.magnitude);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg - 90f);
        }

        private static RectTransform Part(string name, Transform parent)
        {
            var part = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            part.SetParent(parent, worldPositionStays: false);
            return part;
        }

        private static Image Picture(string name, Sprite sprite, Transform parent, Color colour)
        {
            var look = Part(name, parent).gameObject.AddComponent<Image>();
            look.sprite = sprite;
            look.color = colour;
            look.raycastTarget = false;
            return look;
        }

        // The game's font (TMP Settings, #127).
        private TextMeshProUGUI Text(string name, Color colour)
        {
            var text = Part(name, _board).gameObject.AddComponent<TextMeshProUGUI>();
            text.color = colour;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }
    }
}
