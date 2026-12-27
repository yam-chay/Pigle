using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Piglings.Presentation
{
    /// <summary>
    /// The little wooden tag (#162, Yam's pick): a thing's name and one short sentence, tied to the thing with a cord. TipHand says when, a TipSource
    /// what and where, TipPlace where it hangs; this draws the one tag there is. It pops out swinging a little, follows its thing (a wolfbot
    /// climbs, the camera breathes) and is gone at once when the hand moves.
    /// It stands on an overlay canvas of its own with no scaler, so one unit is one pixel of the screen, and with no raycaster: it never takes a touch.
    /// Words and seconds: Definitions/Tips.asset. Reads only.
    /// </summary>
    public sealed class TipsView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private TipHand hand;
        [SerializeField] private Camera cam;
        [SerializeField] private TipsDefinition definition;

        [Header("Art")]
        [SerializeField] private Sprite board;      // tip_tag, with borders
        [SerializeField] private Sprite cord;       // tip_cord, upright
        [SerializeField] private Sprite post;       // tip_post: it stands on the thing
        [SerializeField] private Sprite pin;        // tip_pin
        [Tooltip("The title's: the game font's dark outline. Set by Piglings ▸ UI ▸ 3. Empty = plain.")]
        [SerializeField] private Material wordMaterial;

        [Header("Colours")]
        [SerializeField] private Color title = new Color(1f, 0.83f, 0.37f);
        [SerializeField] private Color words = new Color(1f, 0.965f, 0.90f);
        [SerializeField] private Color shadow = new Color(0.08f, 0.04f, 0.06f, 0.34f);

        [Header("Moves")]
        [SerializeField, Min(0.01f)] private float popSeconds = 0.24f;
        [SerializeField, Min(0.01f)] private float goSeconds = 0.09f;
        [Tooltip("How hard it swings as it comes out (degrees), hanging.")]
        [SerializeField, Range(0f, 30f)] private float swing = 7f;

        private readonly List<TipSource> _sources = new List<TipSource>();
        private readonly HashSet<string> _wordless = new HashSet<string>();
        private RectTransform _tag, _board;
        private CanvasGroup _group;
        private Image _shadowLook, _boardLook, _cordA, _cordB, _post, _pin;
        private TextMeshProUGUI _title, _line;
        private TipSpot _spot;             // under the hand the last time it was asked
        private int _key, _shown;          // its number, and the one whose tag is out
        private TipPlace _place;
        private Vector2 _size, _hand;
        private float _letters, _age, _gone = 1f, _turn, _turning;
        private Rect _area;

        public void Add(TipSource source) { if (!_sources.Contains(source)) _sources.Add(source); }
        public void Remove(TipSource source) => _sources.Remove(source);

        private void OnEnable() { if (hand != null) hand.ThingAt = ThingAt; }
        private void OnDisable()
        {
            if (hand != null && hand.ThingAt == ThingAt) hand.ThingAt = null;
            _shown = 0;
            if (_tag != null) _tag.gameObject.SetActive(false);
        }

        // ---------- what is under the hand ----------

        private int ThingAt(Vector2 screen)
        {
            _key = 0;
            var point = new TipPoint(cam, screen, hand.IsFinger);
            foreach (var source in _sources)
            {
                if (!source.TryTip(point, out var spot) || string.IsNullOrEmpty(spot.Id) || spot.Area.width <= 0f || (point.Finger && spot.MouseOnly)) continue;
                if (!TryWords(spot, out _, out _)) return 0;
                _spot = spot;
                unchecked { _key = spot.Id.GetHashCode() * 397 ^ spot.Nth; }
                if (_key == 0) _key = 1;
                return _key;
            }
            return 0;
        }

        private bool TryWords(in TipSpot spot, out string name, out string line)
        {
            name = spot.Title; line = spot.Line;
            if (!string.IsNullOrEmpty(name) || !string.IsNullOrEmpty(line)) return true;
            if (definition != null && definition.TryFind(spot.Id, out name, out line)) return true;
            if (_wordless.Add(spot.Id)) Debug.LogWarning($"tips: no words for \"{spot.Id}\" in Tips.asset, so it has no tag. Run Piglings ▸ UI ▸ Set up the tooltips.", this);
            return false;
        }

        // ---------- every frame ----------

        private void LateUpdate()
        {
            if (hand == null || cam == null || session == null) return;
            int open = hand.Open;
            if (open != _shown)
            {
                if (open != 0 && open == _key && Show()) _shown = open;
                else _shown = 0;
            }
            if (_tag == null) return;
            float dt = Time.unscaledDeltaTime;
            if (_shown == 0)
            {
                _gone = Mathf.MoveTowards(_gone, 1f, dt / goSeconds);
                if (_gone >= 1f) { if (_tag.gameObject.activeSelf) _tag.gameObject.SetActive(false); return; }
            }
            // After a finger has lifted nobody asks any more: then it stays where it was.
            else if (_key == _shown && _spot.Area != _area) Hang();

            _age += dt;
            float step = Mathf.Min(dt, 0.033f);
            _turning = (_turning - _turn * 130f * step) * Mathf.Exp(-5.5f * step);
            _turn += _turning * step;
            float u = Mathf.Clamp01(_age / popSeconds) - 1f, pop = 1f + 1.6f * u * u * u + 0.6f * u * u;
            _group.alpha = Mathf.Clamp01(_age / 0.1f) * (1f - _gone);
            _tag.localScale = Vector3.one * (Mathf.Max(0.05f, pop) * (1f - 0.12f * _gone));
            _tag.localRotation = Quaternion.Euler(0f, 0f, _turn * (_place.Side == TipSide.Below ? 1f : 0.3f));
        }

        // Writes the tag and hangs it. False = there is no room for it anywhere (then none is better than one over its thing).
        private bool Show()
        {
            if (_tag == null) Make();
            TryWords(_spot, out var name, out var line);
            var picture = cam.pixelRect;
            _hand = hand.Point;
            _tag.gameObject.SetActive(true);
            float letters = TipPlace.LetterSize(picture.width, Screen.dpi);
            for (int tries = 0; tries < 4; tries++, letters *= 0.88f)
            {
                Write(Fill(name) ?? "", Fill(line) ?? "", letters, TipPlace.MostWide(picture.width, letters));
                _place = Place();
                if (_place.Clear) break;
            }
            if (!_place.Clear) { _tag.gameObject.SetActive(false); _gone = 1f; return false; }
            Lay();
            _age = _gone = _turn = 0f;
            // It swings away from the nearer side of the picture.
            _turning = swing * 11.4f * (_place.KnotX < picture.center.x ? 1f : -1f);
            return true;
        }

        private string Fill(string text) => string.IsNullOrEmpty(text) || text.IndexOf('{') < 0 ? text : UiText.Fill(text,
            ("night", _spot.Night.ToString()), ("hour", _spot.Hour.ToString()), ("mult", Numbers.Mult(_spot.Mult)), ("name", _spot.Name ?? ""));

        private TipPlace Place()
        {
            _area = _spot.Area;
            var picture = cam.pixelRect;
            return TipPlace.For(Box(picture), Box(_area), _hand.x, _hand.y, hand.IsFinger, _spot.Row, _size.x, _size.y, _letters);
        }

        private static TipBox Box(Rect r) => new TipBox(r.x, r.y, r.width, r.height);

        // The thing moved: the tag goes with it, and only looks for another place when it would leave the picture or cover something.
        private void Hang()
        {
            var place = Place();
            if (place.Clear) _place = place;
            Lay();
        }

        // ---------- the pieces ----------

        private void Write(string name, string line, float letters, float most)
        {
            _letters = letters;
            float pad = letters * 0.85f;
            _title.fontSize = letters * 1.32f;
            _title.text = name;
            var top = _title.GetPreferredValues(name);
            _line.fontSize = letters;
            var parts = line.Split(' ');
            var widths = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++) widths[i] = _line.GetPreferredValues(parts[i]).x;
            float space = _line.GetPreferredValues("a a").x - _line.GetPreferredValues("aa").x;
            _line.text = TipPlace.Break(parts, widths, space, most);
            var under = _line.GetPreferredValues(_line.text);
            _size = new Vector2(Mathf.Ceil(Mathf.Max(top.x, under.x) + pad * 2f), Mathf.Ceil(pad * 1.5f + top.y + under.y));

            Put(_board, Vector2.zero, _size);
            Put(_title.rectTransform, new Vector2(pad, -pad * 0.7f), top + Vector2.one);
            Put(_line.rectTransform, new Vector2(pad, -pad * 0.7f - top.y), under + Vector2.one);
            // The wood's round corners grow with the letters, whatever the picture's own size.
            if (board != null) _boardLook.pixelsPerUnitMultiplier = _shadowLook.pixelsPerUnitMultiplier = Mathf.Max(0.01f, board.border.x / (letters * 0.75f));
        }

        // From the board's top left corner, y up.
        private static void Put(RectTransform rect, Vector2 at, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
        }

        // Everything hangs from the knot: it swings and grows around it.
        private void Lay()
        {
            float k = _letters / 16f;
            var knot = new Vector2(_place.KnotX, _place.KnotY);
            var box = _place.Box;
            _tag.anchoredPosition = knot;
            var corner = new Vector2(box.X, box.Top) - knot;
            _board.anchoredPosition = corner;
            Put(_shadowLook.rectTransform, corner + new Vector2(2f, -5f) * k, _size);
            float middle = Mathf.Clamp(0f, box.Y - knot.y + 14f * k, box.Top - knot.y - 14f * k), thick = 7f * k;
            _post.enabled = _place.Side == TipSide.Above;
            _cordA.enabled = !_post.enabled;
            _cordB.enabled = _place.Side == TipSide.Below;
            switch (_place.Side)
            {
                case TipSide.Below:
                    float apart = Mathf.Min(26f * k, _size.x * 0.2f);
                    Line(_cordA, Vector2.zero, new Vector2(-apart, corner.y - 5f * k), thick);
                    Line(_cordB, Vector2.zero, new Vector2(apart, corner.y - 5f * k), thick);
                    break;
                case TipSide.Above: Line(_post, Vector2.zero, new Vector2(0f, corner.y - _size.y + 4f * k), 14f * k); break;
                case TipSide.Right: Line(_cordA, Vector2.zero, new Vector2(corner.x + 7f * k, middle), thick); break;
                default: Line(_cordA, Vector2.zero, new Vector2(corner.x + _size.x - 7f * k, middle), thick); break;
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

        private void Make()
        {
            _tag = Part("Tag", transform);
            _tag.anchorMin = _tag.anchorMax = _tag.sizeDelta = Vector2.zero;      // a point: everything hangs from it
            _group = _tag.gameObject.AddComponent<CanvasGroup>();
            _group.interactable = _group.blocksRaycasts = false;
            _shadowLook = Picture("Shadow", board, _tag, shadow);
            _cordA = Picture("Cord", cord, _tag, Color.white);
            _cordB = Picture("Cord", cord, _tag, Color.white);
            _post = Picture("Post", post, _tag, Color.white);
            _boardLook = Picture("Board", board, _tag, Color.white);
            _shadowLook.type = _boardLook.type = Image.Type.Sliced;
            _board = _boardLook.rectTransform;
            _pin = Picture("Pin", pin, _tag, Color.white);
            _title = Text("Title", title);
            if (wordMaterial != null) _title.fontSharedMaterial = wordMaterial;
            _line = Text("Line", words);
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
