using System.Collections.Generic;
using Piglings.Meta;
using Piglings.Runtime;
using Piglings.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Piglings.Presentation
{
    /// <summary>
    /// The night's summary, written in the sky over the barn (#154). Every hour is a star, and the stones it cost hang from it on a string: thrown,
    /// stolen (a wolfbot on it), and what it cost the last time as an outline. All the strings start on one line, so they compare. Left of the
    /// barn: what brought the points. Right of it: how far the next stone and pegs are. Under it: one thing to try next.
    /// No buttons: NightFlow says when it is written (SummarySeconds) and WorldTouch reads the hand. What it says is NightSummary's, where and
    /// when is SummaryPage's. The texts are copies of two samples NightEndTool makes, so they have the game's font and its outline. Reads only.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class NightSummaryView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private CanvasGroup group;
        [Tooltip("Copied for every text that stands on the picture.")]
        [SerializeField] private TMP_Text sample;
        [Tooltip("The plank under the barn and the sentence on it.")]
        [SerializeField] private RectTransform plank;
        [SerializeField] private TMP_Text plankText;
        [SerializeField] private Sprite wolfSprite;     // head_basic

        [Header("Colours")]
        [SerializeField] private Color cream = new Color(0.953f, 0.925f, 0.875f);
        [SerializeField] private Color ahead = new Color(0.72f, 0.69f, 0.77f);
        [Tooltip("Fewer stones than the last time, and more.")]
        [SerializeField] private Color better = new Color(1f, 0.85f, 0.42f);
        [SerializeField] private Color worse = new Color(1f, 0.60f, 0.50f);
        [SerializeField] private Color ink = new Color(0.106f, 0.086f, 0.161f);
        [SerializeField] private Color rope = new Color(0.66f, 0.54f, 0.36f);

        private enum Way { Pop, Fade, Drop, Grow }

        private sealed class Piece
        {
            public Graphic Graphic;
            public Way Way;
            public float At, Seconds, Alpha;
            public Vector2 Place;
        }

        private readonly List<Piece> _pieces = new List<Piece>();
        private readonly List<(TMP_Text text, int percent, float at)> _counts = new List<(TMP_Text, int, float)>();
        private readonly List<(Image image, float from, float to, float at)> _fills = new List<(Image, float, float, float)>();
        private ShapeArt _art;
        private Sprite _outline;
        private bool _written;

        private void Awake()
        {
            _art = new ShapeArt();
            if (group == null) group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
            if (sample != null) sample.gameObject.SetActive(false);
            if (plank != null) plank.localScale = Vector3.zero;
        }

        private void OnDestroy() => _art?.Dispose();

        private void LateUpdate()
        {
            if (flow == null || session == null || sample == null) return;
            if (flow.State != FlowState.Summary)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.deltaTime / 0.25f);
                return;
            }
            if (flow.NightSummary == null) return;
            if (!_written) { _written = true; Write(flow.NightSummary); }
            group.alpha = 1f;
            Play(flow.SummarySeconds);
        }

        // ---------- playing ----------

        private void Play(float now)
        {
            foreach (var p in _pieces)
            {
                float t = Mathf.Clamp01((now - p.At) / p.Seconds);
                p.Graphic.enabled = t > 0f;
                if (t <= 0f) continue;
                var c = p.Graphic.color;
                c.a = p.Alpha * (p.Way == Way.Fade || p.Way == Way.Drop ? Mathf.Clamp01(t * (p.Way == Way.Drop ? 3f : 1f)) : 1f);
                p.Graphic.color = c;
                var rect = p.Graphic.rectTransform;
                if (p.Way == Way.Drop) rect.anchoredPosition = p.Place + Vector2.up * ((1f - t * t) * 110f);
                else if (p.Way == Way.Grow) rect.localScale = new Vector3(1f - (1f - t) * (1f - t), 1f, 1f);
                else if (p.Way == Way.Pop) rect.localScale = Vector3.one * Back(t);
            }
            foreach (var (text, percent, at) in _counts)
            {
                float t = Mathf.Clamp01((now - at) / 0.6f);
                text.text = Mathf.RoundToInt(percent * t * (2f - t)) + "%";
            }
            foreach (var (image, from, to, at) in _fills) image.fillAmount = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((now - at) / 0.8f)));
            if (plank != null && _plankAt >= 0f)
            {
                float t = Mathf.Clamp01((now - _plankAt) / 0.35f);
                plank.localScale = new Vector3(1f, t <= 0f ? 0f : Back(t), 1f);
            }
        }

        private float _plankAt = -1f;

        // 0 to 1 with a small jump past it.
        private static float Back(float t) => 1f + 2.7f * Mathf.Pow(t - 1f, 3f) + 1.7f * Mathf.Pow(t - 1f, 2f);

        // ---------- writing ----------

        private void Write(NightSummary s)
        {
            _outline = _art.Make(128, (x, y) =>
            {
                float r = Mathf.Sqrt(x * x + y * y);
                return ShapeArt.Edge(0.09f - Mathf.Abs(r - 0.8f), 64f) * Mathf.Clamp01(Mathf.Cos(Mathf.Atan2(y, x) * 8f) * 4f + 1.6f);
            });
            Head(s);
            Hours(s);
            Sources(s);
            Growing(s);
            Advice(s);
            Play(-1f);
        }

        // "8 STONES LEFT AT DAWN", and the last time next to it, together in the middle.
        private void Head(NightSummary s)
        {
            var texts = session.Texts;
            string head = s.Won ? UiText.Fill(s.StonesLeft == 1 ? texts.summaryOneLeft : texts.summaryLeft, ("count", Numbers.Thousands(s.StonesLeft)))
                : UiText.Fill(s.Hour < s.Hours.Count ? texts.summaryShortOfHour : texts.summaryShortOfDawn, ("count", Numbers.Thousands(s.Missing)), ("hour", (s.Hour + 1).ToString()));
            var big = Text(head, 56f, s.Won ? better : cream, 960f, 48f, 1200f, TextAlignmentOptions.Midline, 0.1f, Way.Pop);
            if (s.Last == null) return;
            string before = !s.Last.Won ? UiText.Fill(texts.summaryLastLost, ("hour", s.Last.Hour.ToString()))
                : s.Won ? UiText.Fill(texts.summaryLastLeft, ("count", Numbers.Thousands(s.Last.StonesLeft))) : texts.summaryLastWon;
            var small = Text(before, 36f, cream, 960f, 52f, 600f, TextAlignmentOptions.MidlineLeft, 0.3f, Way.Fade);
            float a = big.preferredWidth, b = small.preferredWidth, gap = 32f, from = 960f - (a + gap + b) / 2f;
            Move(big, from + a / 2f, 48f);
            Move(small, from + a + gap + 300f, 52f);
        }

        private void Hours(NightSummary s)
        {
            var texts = session.Texts;
            int n = s.Hours.Count, most = 0;
            bool anyLast = false, anyStolen = false;
            foreach (var h in s.Hours) { most = Mathf.Max(most, Mathf.Max(h.Played ? h.Cost : 0, h.Played ? h.Last : 0)); anyLast |= h.Played && h.Last >= 0; anyStolen |= h.Stolen > 0; }
            int across = SummaryPage.Across(most);
            float width = SummaryPage.HourWidth(n);
            var stone = Stone();
            for (int i = 0; i < n; i++)
            {
                var h = s.Hours[i];
                float x = SummaryPage.HourX(i, n), at = SummaryPage.HourAt(i);
                Text(UiText.Fill(texts.rungPassed, ("hour", (i + 1).ToString())), 36f, h.Played ? cream : ahead, x, 104f, width, TextAlignmentOptions.Midline, i * 0.05f, Way.Fade);
                if (h.Played)
                {
                    int shown = 0, cost = h.Cost;
                    while (shown < cost && SummaryPage.TryStone(shown, across, out _, out _)) shown++;
                    int all = Mathf.Max(cost, h.Last), rows = 0;
                    for (int k = 0; k < all && SummaryPage.TryStone(k, across, out _, out _); k++) rows = k / across + 1;
                    if (rows > 0)
                    {
                        // From the star to the middle of the last row.
                        float foot = SummaryPage.FirstStoneY + (rows - 1) * SummaryPage.StoneStepY, top = SummaryPage.StarY;
                        Picture("String edge", _art.Square, ink, x, (top + foot) / 2f, 9f, foot - top, at, Way.Fade);
                        Picture("String", _art.Square, rope, x, (top + foot) / 2f, 4f, foot - top, at, Way.Fade);
                    }
                    for (int k = cost; k < h.Last && SummaryPage.TryStone(k, across, out float dx, out float y); k++)
                    {
                        Picture("Last time", _outline, cream, x + dx, y, SummaryPage.StoneSize, SummaryPage.StoneSize, at + 0.5f, Way.Fade);
                    }
                    for (int k = 0; k < shown; k++)
                    {
                        SummaryPage.TryStone(k, across, out float dx, out float y);
                        Stone(stone, k >= h.Thrown, x + dx, y, at + k * SummaryPage.StoneApart, Way.Drop);
                    }
                    var tint = h.AgainstLast < 0 ? better : h.AgainstLast > 0 ? worse : cream;
                    Text(Numbers.Thousands(cost), 64f, tint, x, 152f, width, TextAlignmentOptions.Midline, at + 0.1f, Way.Pop);
                    if (h.Last >= 0) Text(UiText.Fill(texts.summaryHourLast, ("count", Numbers.Thousands(h.Last))), 34f, cream, x, 197f, width, TextAlignmentOptions.Midline, at + 0.3f, Way.Fade);
                }
                // Gold is an hour he got through. The one he lost in isn't (#181).
                Picture("Star edge", _art.Star, ink, x, SummaryPage.StarY, 64f, 64f, i * 0.05f, Way.Pop);
                Picture("Star", _art.Star, s.Won || i + 1 < s.Hour ? better : ahead, x, SummaryPage.StarY, 48f, 48f, i * 0.05f, Way.Pop);
            }

            // What the pictures on the strings mean: only the ones there are.
            float next = 90f;
            Key(ref next, texts.summaryThrown, x => Stone(stone, false, x, 490f, 0.4f, Way.Fade));
            if (anyStolen) Key(ref next, texts.summaryStolen, x => Stone(stone, true, x, 490f, 0.4f, Way.Fade));
            if (anyLast) Key(ref next, texts.summaryLastTime, x => Picture("Last time", _outline, cream, x, 490f, 38f, 38f, 0.4f, Way.Fade));
        }

        private void Key(ref float x, string words, System.Action<float> picture)
        {
            picture(x);
            var text = Text(words, 34f, cream, x + 30f + 150f, 490f, 300f, TextAlignmentOptions.MidlineLeft, 0.4f, Way.Fade);
            x += 30f + text.preferredWidth + 46f;
        }

        // What brought the points: the biggest first, its bar the longest.
        private void Sources(NightSummary s)
        {
            if (s.Sources.Count == 0) return;
            float start = SummaryPage.SourcesAt(s.Hours.Count);
            Text(session.Texts.summarySources, 40f, cream, 85f + 325f, 553f, 650f, TextAlignmentOptions.MidlineLeft, start - 0.15f, Way.Fade);
            for (int i = 0; i < s.Sources.Count; i++)
            {
                var source = s.Sources[i];
                float y = 616f + i * 66f, at = start + i * 0.16f, bar = Mathf.Max(8f, 230f * source.Percent / Mathf.Max(1, s.Sources[0].Percent));
                var look = LookOf(source.Id, out string name, out var tint);
                Picture(name, look, tint, 112f, y, 56f, 56f, at, Way.Pop);
                Text(name, 36f, cream, 155f + 100f, y, 200f, TextAlignmentOptions.MidlineLeft, at, Way.Fade);
                Bar("Bar edge", ink, 352f, y, bar + 8f, 34f, at);
                Bar("Bar", i == 0 ? better : cream, 356f, y, bar, 26f, at);
                var percent = Text(source.Percent + "%", 44f, i == 0 ? better : cream, 602f + 60f, y, 120f, TextAlignmentOptions.MidlineLeft, at, Way.Fade);
                _counts.Add((percent, source.Percent, at));
            }
        }

        // The next stone and the next pegs: a dim picture that fills from its foot as far as tonight brought it.
        private void Growing(NightSummary s)
        {
            if (s.Growing.Count == 0) return;
            float start = SummaryPage.GrowingAt(s.Hours.Count, s.Sources.Count);
            Text(session.Texts.summaryGrowing, 40f, cream, 1200f + 325f, 553f, 650f, TextAlignmentOptions.MidlineLeft, start - 0.15f, Way.Fade);
            for (int i = 0; i < s.Growing.Count; i++)
            {
                var g = s.Growing[i];
                float y = 616f + i * 66f, at = start + i * 0.16f;
                var look = LookOf(g.Id, out string name, out var tint);
                Picture(name + " edge", _art.Disc, new Color(ink.r, ink.g, ink.b, 0.45f), 1230f, y, 66f, 66f, at, Way.Pop);
                Picture(name + " to come", look, new Color(tint.r, tint.g, tint.b, 0.35f), 1230f, y, 58f, 58f, at, Way.Pop);
                var full = Picture(name, look, tint, 1230f, y, 58f, 58f, at, Way.Pop);
                full.type = Image.Type.Filled;
                full.fillMethod = Image.FillMethod.Vertical;
                full.fillOrigin = (int)Image.OriginVertical.Bottom;
                _fills.Add((full, g.Before, g.After, at + 0.2f));
                Text(name, 36f, cream, 1278f + 90f, y, 180f, TextAlignmentOptions.MidlineLeft, at, Way.Fade);
                if (g.Gained > 0) Text(UiText.Fill(session.Texts.summaryGained, ("count", g.Gained.ToString())), 44f, better, 1478f, y, 90f, TextAlignmentOptions.Midline, at + 0.5f, Way.Pop);
                Text(Hits(g.Left), 40f, i == 0 ? better : cream, 1530f + 170f, y, 340f, TextAlignmentOptions.MidlineLeft, at + 0.2f, Way.Fade);
            }
        }

        private string Hits(int count) => UiText.Fill(count == 1 ? session.Texts.summaryOneHit : session.Texts.summaryHits, ("count", Numbers.Thousands(count)));

        private void Advice(NightSummary s)
        {
            if (plank == null || plankText == null) return;
            var texts = session.Texts;
            var a = s.Advice;
            string words = "";
            switch (a.Kind)
            {
                case AdviceKind.StolenHour: words = UiText.Fill(texts.adviceStolen, ("count", a.Count.ToString()), ("hour", a.Hour.ToString())); break;
                case AdviceKind.CostlyHour: words = UiText.Fill(a.Count == 1 ? texts.adviceCostlyOne : texts.adviceCostly, ("count", a.Count.ToString()), ("hour", a.Hour.ToString())); break;
                case AdviceKind.NextStone: words = UiText.Fill(texts.adviceStone, ("hits", Hits(a.Count))); break;
                case AdviceKind.NextPeg:
                    LookOf(a.Id, out string name, out _);
                    words = UiText.Fill(texts.advicePeg, ("peg", name), ("hits", Hits(a.Count)));
                    break;
            }
            if (words.Length == 0) return;
            plankText.text = words;
            plank.sizeDelta = new Vector2(Mathf.Min(1840f, plankText.preferredWidth + 90f), plank.sizeDelta.y);
            _plankAt = SummaryPage.AdviceAt(s.Hours.Count, s.Sources.Count, s.Growing.Count);
        }

        // ---------- pieces ----------

        private Sprite Stone() => session.Weapon != null ? session.Weapon.SpriteFor(session.WeaponLevel) : null;

        private void Stone(Sprite look, bool stolen, float x, float y, float at, Way way)
        {
            const float size = SummaryPage.StoneSize;
            Picture("Stone", look != null ? look : _art.Disc, stolen ? new Color(1f, 1f, 1f, 0.55f) : Color.white, x, y, size, size, at, way);
            if (stolen && wolfSprite != null) Picture("Stolen", wolfSprite, Color.white, x, y - 2f, size * 1.1f, size * 1.1f, at, way);
        }

        // A weapon, a peg type, or the falling wolfbots: its picture and its name.
        private Sprite LookOf(string id, out string name, out Color tint)
        {
            tint = Color.white;
            if (id == NightState.FromWolfbots) { name = session.Texts.summaryWolfbots; return wolfSprite != null ? wolfSprite : _art.Disc; }
            if (session.Weapon != null && id == session.Weapon.Id) { name = session.Weapon.DisplayName; var stone = Stone(); return stone != null ? stone : _art.Disc; }
            var peg = session.Campaign != null ? session.Campaign.FindPeg(id) : null;
            name = peg != null ? peg.DisplayName : id;
            if (peg != null && peg.Sprite != null) return peg.Sprite;
            if (peg != null) tint = peg.FallbackTint;
            return _art.Disc;
        }

        // Places are from the page's top left corner to the thing's middle, y down (SummaryPage).
        private static void Move(Graphic g, float x, float y) => g.rectTransform.anchoredPosition = new Vector2(x, -y);

        private T Lay<T>(T g, float x, float y, float width, float height, float at, Way way) where T : Graphic
        {
            var rect = g.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.localScale = Vector3.one;
            rect.anchoredPosition = new Vector2(x, -y);
            g.raycastTarget = false;
            _pieces.Add(new Piece { Graphic = g, Way = way, At = at, Seconds = way == Way.Grow ? 0.6f : way == Way.Fade ? 0.3f : 0.25f, Alpha = g.color.a, Place = new Vector2(x, -y) });
            return g;
        }

        private Image Picture(string name, Sprite sprite, Color colour, float x, float y, float width, float height, float at, Way way)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = colour;
            image.preserveAspect = sprite != _art.Square;
            return Lay(image, x, y, width, height, at, way);
        }

        // It grows from its left end.
        private void Bar(string name, Color colour, float left, float y, float width, float height, float at)
        {
            var image = Picture(name, _art.Square, colour, left, y, width, height, at, Way.Grow);
            image.rectTransform.pivot = new Vector2(0f, 0.5f);
            image.rectTransform.anchoredPosition = new Vector2(left, -y);
        }

        private TMP_Text Text(string words, float size, Color colour, float x, float y, float width, TextAlignmentOptions align, float at, Way way)
        {
            var text = Instantiate(sample, transform);
            text.gameObject.SetActive(true);
            text.name = words;
            text.text = words;
            // A long name gets a little smaller, but never under what can be read at half size.
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = Mathf.Min(size, 32f);
            text.fontSize = size;
            text.alignment = align;
            text.color = colour;
            return Lay(text, x, y, width, size * 1.4f, at, way);
        }
    }
}
