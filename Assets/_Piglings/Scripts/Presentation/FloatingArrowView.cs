using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// Draws the floating arrow (#148, WorldTouch): cream wood with an ink outline and a warm light behind it. It hops toward what it points
    /// at, grows under the mouse and gives when it's pressed. It fades in and out. Reads only.
    /// </summary>
    public sealed class FloatingArrowView : MonoBehaviour
    {
        [SerializeField] private WorldTouch touch;
        [Tooltip("The small arrow (home, after a loss) instead of the main one.")]
        [SerializeField] private bool small;
        [Tooltip("Sprite-Unlit-Default, so the night's lights never dim it. Empty = the default.")]
        [SerializeField] private Material material;

        [Header("Colours")]
        [SerializeField] private Color wood = new Color(0.953f, 0.925f, 0.875f);
        [SerializeField] private Color shade = new Color(0.85f, 0.79f, 0.70f);
        [SerializeField] private Color ink = new Color(0.12f, 0.09f, 0.15f);
        [SerializeField] private Color glow = new Color(1f, 0.81f, 0.35f, 0.55f);

        [Header("Moves")]
        [Tooltip("How far it hops, × its size, and how often a second.")]
        [SerializeField, Min(0f)] private float hop = 0.2f;
        [SerializeField, Min(0f)] private float hopsPerSecond = 1.15f;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.25f;

        [Header("Sorting (over everything in the world)")]
        [SerializeField] private string sortingLayer = "PopUp";
        [SerializeField] private int sortingOrder = 120;

        private ShapeArt _art;
        private SpriteRenderer _arrow, _light;
        private float _shown, _scale = 1f;

        private void Awake() => _art = new ShapeArt();
        private void OnDestroy() => _art?.Dispose();

        // The picture is a little bigger than the arrow: room for its outline.
        private Color PictureAt(float x, float y)
        {
            float d = LoopShapes.Arrow(x, y);
            var c = Color.Lerp(ink, x > 0.06f ? shade : wood, ShapeArt.Edge(-d, 128f));
            // Two nails, as on the game's signs.
            foreach (float at in new[] { 0.52f, 0.26f })
                c = Color.Lerp(c, ink, ShapeArt.Edge(0.05f - Mathf.Sqrt((x + 0.09f) * (x + 0.09f) + (y - at) * (y - at)), 128f));
            c.a = ShapeArt.Edge(0.15f - d, 128f);
            return c;
        }

        private void LateUpdate()
        {
            if (touch == null) return;
            var way = small ? touch.SmallArrow : touch.Arrow;
            _shown = Mathf.MoveTowards(_shown, way.Shown ? 1f : 0f, Time.unscaledDeltaTime / fadeSeconds);
            if (_shown <= 0f) { if (_arrow != null) _arrow.enabled = _light.enabled = false; return; }
            if (_arrow == null)
            {
                _light = Put("Light", _art.Make(128, (x, y) => { float r = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return r * r; }), 0);
                _arrow = Put("Arrow", _art.MakeColour(256, PictureAt), 1);
            }
            _arrow.enabled = _light.enabled = true;

            float up = Mathf.Abs(Mathf.Sin(Time.unscaledTime * hopsPerSecond * Mathf.PI)), squash = up < 0.12f ? 0.05f : 0f;
            _scale = Mathf.Lerp(_scale, way.Pressed ? 0.86f : way.Hovered ? 1.12f : 1f, 1f - Mathf.Exp(-Time.unscaledDeltaTime / 0.06f));
            float size = way.Size * 1.35f * _scale * (0.7f + 0.3f * _shown);
            var at = way.At + (way.Up ? Vector2.down : Vector2.up) * (up * hop * way.Size);
            _arrow.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, way.Up ? 180f : 0f));
            _arrow.transform.localScale = new Vector3(size * (1f + squash), size * (1f - squash), 1f);
            _arrow.color = new Color(1f, 1f, 1f, _shown);
            _light.transform.position = at;
            _light.transform.localScale = Vector3.one * (size * 1.7f);
            _light.color = new Color(glow.r, glow.g, glow.b, glow.a * _shown);
        }

        private SpriteRenderer Put(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, worldPositionStays: false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (material != null) sr.sharedMaterial = material;
            sr.sprite = sprite;
            sr.sortingLayerID = SortingLayer.NameToID(sortingLayer);
            sr.sortingOrder = sortingOrder + order;
            return sr;
        }
    }
}
