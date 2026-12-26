using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The dawn after a won night (#148): a violet sky that turns gold at the ground, with hills, over the game's patterned night. It comes up as the
    /// night is won and goes as the camera goes down to the doors, where it's day. The sky fills the picture wherever the camera is; the hills
    /// and the ground stand in the world. A lost night's summary (#154) is far enough back to need them too: there they come in the night's colours.
    /// Reads only.
    /// </summary>
    public sealed class DawnSkyView : MonoBehaviour
    {
        [SerializeField] private NightFlow flow;
        [SerializeField] private Camera cam;
        [Tooltip("Sprite-Unlit-Default, so the night's lights never dim it. Empty = the default.")]
        [SerializeField] private Material material;

        [Header("Colours")]
        [SerializeField] private Color top = new Color(0.365f, 0.353f, 0.620f);
        [SerializeField] private Color middle = new Color(0.898f, 0.541f, 0.486f);
        [SerializeField] private Color bottom = new Color(1f, 0.816f, 0.541f);
        [Tooltip("Where the middle colour is, up from the picture's bottom.")]
        [SerializeField, Range(0.05f, 0.95f)] private float middleAt = 0.42f;
        [SerializeField] private Color farHills = new Color(0.659f, 0.384f, 0.431f);
        [SerializeField] private Color nearHills = new Color(0.486f, 0.275f, 0.376f);
        [SerializeField] private Color ground = new Color(0.341f, 0.196f, 0.302f);

        [Header("The same under a lost night's summary (#154)")]
        [SerializeField] private Color nightTop = new Color(0.102f, 0.082f, 0.212f);
        [SerializeField] private Color nightBottom = new Color(0.290f, 0.227f, 0.420f);
        [SerializeField] private Color nightFar = new Color(0.141f, 0.106f, 0.251f);
        [SerializeField] private Color nightNear = new Color(0.102f, 0.078f, 0.188f);
        [SerializeField] private Color nightGround = new Color(0.071f, 0.051f, 0.125f);

        [Header("Places (world units)")]
        [SerializeField] private float groundY = -0.05f;
        [SerializeField, Min(1f)] private float hillsWidth = 34f;
        [SerializeField, Min(0f)] private float hillsHeight = 2.2f;

        [Header("Sorting (the default layer: over the background at -99, behind the barn at -50)")]
        [SerializeField] private int sortingOrder = -92;

        private ShapeArt _art;
        private Transform _root;
        private SpriteRenderer _sky, _far, _near, _ground;

        private void Awake() => _art = new ShapeArt();
        private void OnDestroy() => _art?.Dispose();

        private void LateUpdate()
        {
            bool night = flow != null && flow.Lost;
            float shown = flow == null || cam == null ? 0f : night ? Mathf.Clamp01(flow.SummaryShown * 1.5f) : flow.Dawn;
            if (shown <= 0.002f) { if (_root != null && _root.gameObject.activeSelf) _root.gameObject.SetActive(false); return; }
            if (_root == null) Make(night);
            if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);

            // A little bigger than the picture, for the camera's shake.
            Vector3 eye = cam.transform.position;
            float tall = cam.orthographicSize * 2.1f;
            Shape(_sky, new Vector2(eye.x, eye.y), new Vector2(tall * cam.aspect, tall));
            // The summary's picture is wider than the hills: they stretch with it.
            float hillsWidth = Mathf.Lerp(this.hillsWidth, Mathf.Max(this.hillsWidth, tall * cam.aspect), flow.SummaryShown);
            Shape(_far, new Vector2(0f, groundY + hillsHeight * 0.55f), new Vector2(hillsWidth, hillsHeight * 1.3f));
            Shape(_near, new Vector2(0f, groundY + hillsHeight * 0.2f), new Vector2(hillsWidth, hillsHeight * 0.9f));
            Shape(_ground, new Vector2(0f, groundY - 10f), new Vector2(hillsWidth * 2f, 20f));
            Tint(_sky, Color.white, shown);
            Tint(_far, night ? nightFar : farHills, shown);
            Tint(_near, night ? nightNear : nearHills, shown);
            Tint(_ground, night ? nightGround : ground, shown);
        }

        private void Make(bool night)
        {
            _root = new GameObject("Dawn").transform;
            _root.SetParent(transform, worldPositionStays: false);
            _sky = Put("Sky", _art.MakeColour(128, night ? (System.Func<float, float, Color>)((x, y) => Color.Lerp(nightBottom, nightTop, (y + 1f) / 2f)) : SkyAt), 0);
            _far = Put("Far hills", _art.Make(256, (x, y) => ShapeArt.Edge(Mathf.Sin((x + 1f) * 5.2f + 2.7f) * 0.4f - y, 128f)), 7);
            _near = Put("Near hills", _art.Make(256, (x, y) => ShapeArt.Edge(Mathf.Sin((x + 1f) * 7f + 4.4f) * 0.4f - y, 128f)), 8);
            _ground = Put("Ground", _art.Square, 9);
        }

        private Color SkyAt(float x, float y)
        {
            float up = (y + 1f) / 2f;
            return up < middleAt ? Color.Lerp(bottom, middle, up / middleAt) : Color.Lerp(middle, top, (up - middleAt) / (1f - middleAt));
        }

        private SpriteRenderer Put(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, worldPositionStays: false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (material != null) sr.sharedMaterial = material;
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder + order;
            return sr;
        }

        private static void Shape(SpriteRenderer sr, Vector2 at, Vector2 scale)
        {
            sr.transform.position = new Vector3(at.x, at.y, 0f);
            sr.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        }

        private static void Tint(SpriteRenderer sr, Color c, float alpha) => sr.color = new Color(c.r, c.g, c.b, c.a * alpha);
    }
}
