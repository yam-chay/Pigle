using System.Collections.Generic;
using Piglings.Simulation;
using TMPro;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The wolfbots the night brought down, in a heap by the barn (#148), with a small sign: "+63", "1,243 in all". It's there at the end of a won
    /// night, when the camera pulls back to the whole barn; the wolfbots drop in one after the other. It fades on the way down
    /// to the doors: the next scene starts there without it. The heap grows with the number, up to a
    /// few rows. Reads only.
    /// </summary>
    public sealed class WolfHeapView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private Sprite wolfSprite;     // head_down
        [Tooltip("Sprite-Unlit-Default. Empty = the default.")]
        [SerializeField] private Material material;

        [Header("The heap (world units)")]
        [Tooltip("Its middle, from the narrow barn's middle; a wider barn adds its own.")]
        [SerializeField] private float fromBarn = 4.6f;
        [SerializeField] private float groundY = -0.05f;
        [SerializeField, Min(0.05f)] private float wolfSize = 0.85f;
        [Tooltip("One wolfbot in the heap for this many brought down.")]
        [SerializeField, Min(1)] private int wolvesEach = 5;
        [SerializeField, Range(1, 28)] private int most = 15;

        [Header("The sign")]
        [SerializeField] private float signFromHeap = 2.35f;
        [SerializeField] private Vector2 signSize = new Vector2(1.7f, 1.05f);
        [SerializeField, Min(0f)] private float signFoot = 1.1f;
        [SerializeField] private Color board = new Color(0.953f, 0.925f, 0.875f);
        [SerializeField] private Color boardEdge = new Color(0.84f, 0.78f, 0.69f);
        [SerializeField] private Color ink = new Color(0.16f, 0.13f, 0.19f);
        [SerializeField] private Color small = new Color(0.36f, 0.31f, 0.43f);
        [SerializeField] private Color wood = new Color(0.54f, 0.35f, 0.23f);

        [Header("Moves")]
        [SerializeField, Min(0f)] private float from = 0.45f;
        [SerializeField, Min(0f)] private float apart = 0.05f;
        [SerializeField, Min(0.01f)] private float dropSeconds = 0.28f;

        [Header("Sorting")]
        [SerializeField] private string sortingLayer = "PopUp";
        [SerializeField] private int sortingOrder = 32;

        private ShapeArt _art;
        private Transform _root, _sign;
        private readonly List<(Transform bot, Vector2 at, float turn)> _heap = new List<(Transform, Vector2, float)>();
        private readonly List<SpriteRenderer> _parts = new List<SpriteRenderer>();
        private readonly List<TextMeshPro> _words = new List<TextMeshPro>();
        private float _seconds;

        private void Awake() => _art = new ShapeArt();
        private void OnDestroy() => _art?.Dispose();

        private void LateUpdate()
        {
            if (flow == null || session == null) return;
            bool shown = flow.Won && flow.Report != null && flow.Report.WolvesTonight > 0
                         && (flow.State == FlowState.Home || flow.State == FlowState.Summary || flow.State == FlowState.Descending);
            if (!shown) { if (_root != null && _root.gameObject.activeSelf) _root.gameObject.SetActive(false); return; }
            if (_root == null) Make();
            _seconds += Time.deltaTime;
            for (int i = 0; i < _heap.Count; i++)
            {
                var (bot, at, turn) = _heap[i];
                float t = Mathf.Clamp01((_seconds - from - i * apart) / dropSeconds);
                bot.gameObject.SetActive(t > 0f);
                bot.localPosition = at + Vector2.up * ((1f - t * t) * 2.2f);
                bot.localRotation = Quaternion.Euler(0f, 0f, turn + (1f - t) * 40f);
            }
            float seen = flow.State == FlowState.Descending ? Mathf.Clamp01(flow.Dawn * 1.5f - 0.5f) : 1f;
            foreach (var sr in _parts) { var c = sr.color; c.a = seen; sr.color = c; }
            foreach (var text in _words) text.alpha = seen;
            float up = Mathf.Clamp01((_seconds - from - _heap.Count * apart) / 0.25f);
            // Too small to read from the summary's picture (#154): it folds away.
            float stands = 1f - Mathf.Clamp01(flow.SummaryShown * 2f);
            _sign.gameObject.SetActive(up > 0f && stands > 0f && flow.State != FlowState.Descending);
            _sign.localScale = new Vector3(1f, (up + 0.12f * Mathf.Sin(up * Mathf.PI)) * stands, 1f);
        }

        /// <summary>The heap and its sign (world), once it has fallen: for its tag (#162).</summary>
        public bool TryBounds(out Bounds bounds)
        {
            bounds = default;
            return _root != null && _root.gameObject.activeSelf && _seconds > from + _heap.Count * apart + dropSeconds && BarnBounds.TryOf(_root, out bounds);
        }

        private void Make()
        {
            float centre = session.Tower != null ? session.Tower.CentreX + session.Tower.Width.Grow : 0f;
            _root = Child(transform, "Wolfbot heap");
            _root.position = new Vector3(centre + fromBarn, groundY, 0f);
            int tonight = flow.Report.WolvesTonight, count = Mathf.Clamp(Mathf.CeilToInt(tonight / (float)wolvesEach), 1, most);
            // The widest row that makes a full heap of about this many.
            int row = 1;
            while (row * (row + 1) / 2 < count) row++;
            var random = new System.Random(148);
            for (int i = 0; i < count && wolfSprite != null; i++)
            {
                PileLayout.Pyramid(i, row, wolfSize * 0.72f, wolfSize * 0.56f, out float x, out float y);
                var bot = Put(_root, "Wolfbot", wolfSprite, Color.white, i).transform;
                bot.localScale = Vector3.one * (wolfSize / Mathf.Max(0.01f, wolfSprite.bounds.size.y));
                _heap.Add((bot, new Vector2(x, y + wolfSize * 0.42f), (float)random.NextDouble() * 70f - 35f));
            }

            _sign = Child(_root, "Sign");
            _sign.localPosition = new Vector3(signFromHeap, 0f, 0f);
            float middle = signFoot + signSize.y / 2f;
            Shape(Put(_sign, "Post", _art.Square, wood, 30), new Vector2(0f, middle / 2f), new Vector2(0.14f, middle));
            Shape(Put(_sign, "Edge", _art.Plate, boardEdge, 31), new Vector2(0f, middle - 0.06f), signSize);
            Shape(Put(_sign, "Board", _art.Plate, board, 32), new Vector2(0f, middle), signSize);
            Write("Tonight", UiText.Fill(session.Texts.wolvesTonight, ("count", Numbers.Thousands(tonight))), ink, middle + signSize.y * 0.16f, signSize.y * 0.5f);
            Write("In all", UiText.Fill(session.Texts.heapTotal, ("count", Numbers.Thousands(flow.Report.WolvesTotal))), small, middle - signSize.y * 0.26f, signSize.y * 0.26f);
        }

        // The game's font (TMP Settings, #127).
        private void Write(string name, string words, Color colour, float y, float height)
        {
            var text = new GameObject(name).AddComponent<TextMeshPro>();
            text.transform.SetParent(_sign, worldPositionStays: false);
            text.transform.localPosition = new Vector3(0f, y, 0f);
            text.rectTransform.sizeDelta = new Vector2(signSize.x * 0.88f, height);
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.5f;
            text.fontSizeMax = height * 10f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.Center;
            text.color = colour;
            text.sortingLayerID = SortingLayer.NameToID(sortingLayer);
            text.sortingOrder = sortingOrder + 33;
            text.text = words;
            _words.Add(text);
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, worldPositionStays: false);
            return child;
        }

        private SpriteRenderer Put(Transform parent, string name, Sprite sprite, Color colour, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, worldPositionStays: false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (material != null) sr.sharedMaterial = material;
            sr.sprite = sprite;
            sr.color = colour;
            sr.sortingLayerID = SortingLayer.NameToID(sortingLayer);
            sr.sortingOrder = sortingOrder + order;
            _parts.Add(sr);
            return sr;
        }

        private static void Shape(SpriteRenderer sr, Vector2 at, Vector2 scale)
        {
            sr.transform.localPosition = at;
            sr.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        }
    }
}
