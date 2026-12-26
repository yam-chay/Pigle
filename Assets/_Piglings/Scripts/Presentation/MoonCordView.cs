using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The cord with the small moon that hangs in the barn (#148): pull it, and you're out under the night's sky. It hangs on the left, over
    /// the pig, so the wall right of the drum stays free (Yam: a new weapon goes there). It sways a little, grows under the mouse, gives when
    /// it's pulled, and rattles when a press hit nothing. The light around it is beside this object, not under it: what's under it is what
    /// can be touched (BarnInteraction ▸ Cord). Reads only.
    /// </summary>
    public sealed class MoonCordView : MonoBehaviour
    {
        [SerializeField] private BarnInteraction interaction;
        [SerializeField] private Sprite moonSprite;     // sky_moon
        [Tooltip("Sprite-Unlit-Default: the small moon shines by itself. Empty = the default.")]
        [SerializeField] private Material material;

        [Header("Sizes (world units; this object is where the cord is tied)")]
        [SerializeField, Min(0.05f)] private float cordLength = 0.72f;
        [SerializeField, Min(0.02f)] private float moonSize = 0.25f;
        [SerializeField, Min(0.005f)] private float cordWidth = 0.02f;
        [Tooltip("How far it comes down when it's pulled.")]
        [SerializeField, Min(0f)] private float pull = 0.16f;
        [SerializeField, Min(0.01f)] private float pullSeconds = 0.5f;

        [Header("Colours")]
        [SerializeField] private Color rope = new Color(0.79f, 0.64f, 0.42f);
        [SerializeField] private Color ink = new Color(0.12f, 0.09f, 0.15f);
        [SerializeField] private Color shine = new Color(1f, 0.93f, 0.74f, 0.55f);

        [Header("Sorting (in the room: over the drum's wall, behind the closed doors)")]
        [SerializeField] private string sortingLayer = "Default";
        [SerializeField] private int sortingOrder = 7;

        private ShapeArt _art;
        private Transform _lightRoot;
        private SpriteRenderer _edge, _rope, _ring, _moon, _light;
        private float _hover, _pulledAt = float.NegativeInfinity, _rattledAt = float.NegativeInfinity;

        private void Awake()
        {
            _art = new ShapeArt();
            _edge = Put(transform, "Rope edge", _art.Square, ink, 0);
            _rope = Put(transform, "Rope", _art.Square, rope, 1);
            _ring = Put(transform, "Ring", _art.Disc, ink, 1);
            _moon = Put(transform, "Moon", moonSprite, Color.white, 2);
            _lightRoot = new GameObject("Moon cord light").transform;
            _lightRoot.SetParent(transform.parent, worldPositionStays: false);
            _light = Put(_lightRoot, "Light", _art.Make(128, (x, y) => { float r = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return r * r; }), shine, -1);
            Draw(0f, 0f);
        }

        private void OnDestroy()
        {
            _art?.Dispose();
            if (_lightRoot != null) Destroy(_lightRoot.gameObject);
        }

        private void OnEnable()
        {
            if (interaction == null) return;
            interaction.Touched += OnTouched;
            interaction.EmptyTouched += OnEmpty;
        }

        private void OnDisable()
        {
            if (interaction == null) return;
            interaction.Touched -= OnTouched;
            interaction.EmptyTouched -= OnEmpty;
        }

        private void OnTouched(BarnSpot spot) { if (spot == BarnSpot.Cord) _pulledAt = Time.time; }
        private void OnEmpty() => _rattledAt = Time.time;

        private void LateUpdate()
        {
            bool hovered = interaction != null && interaction.Hovered == BarnSpot.Cord;
            _hover = Mathf.Lerp(_hover, hovered ? 1f : 0f, 1f - Mathf.Exp(-Time.deltaTime / 0.08f));
            float pulled = Mathf.Clamp01((Time.time - _pulledAt) / pullSeconds), rattled = Mathf.Clamp01(1f - (Time.time - _rattledAt) / 0.45f);
            float turn = Mathf.Sin(Time.time * 1.7f) * 2f + SliceDrag.Jiggle(Time.time, 6f, 6f) * rattled * rattled + SliceDrag.Jiggle(Time.time, 1.5f, 4f) * _hover;
            Draw(Mathf.Sin(pulled * Mathf.PI) * pull, turn);
        }

        private void Draw(float down, float turn)
        {
            transform.localRotation = Quaternion.Euler(0f, 0f, turn);
            float length = cordLength + down, size = moonSize * (1f + 0.12f * _hover);
            Shape(_edge, new Vector2(0f, -length / 2f), new Vector2(cordWidth * 1.9f, length));
            Shape(_rope, new Vector2(0f, -length / 2f), new Vector2(cordWidth, length));
            Shape(_ring, new Vector2(0f, -length), Vector2.one * (size * 1.16f));
            if (moonSprite != null) Shape(_moon, new Vector2(0f, -length), Vector2.one * (size / Mathf.Max(0.01f, moonSprite.bounds.size.x)));
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.6f);
            _lightRoot.position = transform.TransformPoint(new Vector3(0f, -length, 0f));
            Shape(_light, Vector2.zero, Vector2.one * (size * (2.4f + 0.5f * beat + 0.8f * _hover)));
            _light.color = new Color(shine.r, shine.g, shine.b, shine.a * (0.7f + 0.3f * beat));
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
            return sr;
        }

        private static void Shape(SpriteRenderer sr, Vector2 at, Vector2 scale)
        {
            sr.transform.localPosition = at;
            sr.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        }
    }
}
