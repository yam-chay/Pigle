using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Piglings.Presentation
{
    /// <summary>
    /// The sun at the top of the hour ladder (#139). It waits there all night, a little brighter as dawn gets near. At dawn it is the night's
    /// prize (Yam): it leaves the ladder, grows, and comes to the middle of the picture (#154); its rays turn, a ring goes out and sparkles fly.
    /// NightScoreboard drives it. From there DawnSunView takes it to its place in the sky.
    /// </summary>
    public sealed class LadderSun : MonoBehaviour
    {
        [SerializeField] private Image sun;
        [SerializeField] private Image halo;
        [Tooltip("Its picture is made in code (a burst of rays).")]
        [SerializeField] private Image rays;
        [SerializeField] private Image ring;
        [Tooltip("Cloned Sparkles times at dawn.")]
        [SerializeField] private Image sparkle;

        [Header("Dawn")]
        [Tooltip("How far over the picture's middle it stops (canvas units), how much bigger it gets, how long the way takes and how high it arcs.")]
        [SerializeField] private float overMiddle = 120f;
        [SerializeField, Min(1f)] private float middleScale = 6.2f;
        [SerializeField, Min(0.01f)] private float middleSeconds = 1.4f;
        [SerializeField] private float middleArc = 130f;
        [Tooltip("How far past its size it swells before it settles (0.25 = 25%).")]
        [SerializeField, Min(0f)] private float overshoot = 0.25f;
        [SerializeField] private float raysDegreesPerSecond = 14f;
        [SerializeField, Min(0.01f)] private float ringSeconds = 0.8f;
        [SerializeField, Min(1f)] private float ringScale = 9f;
        [SerializeField, Min(0)] private int sparkles = 14;
        [SerializeField, Min(0f)] private float sparkleReach = 330f;
        [SerializeField, Min(0.01f)] private float sparkleSeconds = 1.1f;

        private readonly List<Image> _sparkles = new List<Image>();
        private ShapeArt _art;
        private Vector2 _home;

        private RectTransform Rect => (RectTransform)transform;

        private void Awake()
        {
            _home = Rect.anchoredPosition;
            _art = new ShapeArt();
            if (rays != null) rays.sprite = _art.Make(256, RayAt);
            if (sparkle != null) sparkle.gameObject.SetActive(false);
        }

        private void OnDestroy() => _art?.Dispose();

        /// <summary>It has left for the sky (DawnSunView): nothing is drawn here any more.</summary>
        public bool Gone { get; set; }

        /// <summary>Its middle and a point on its edge, in the canvas's world space.</summary>
        public void Place(out Vector3 middle, out Vector3 edge)
        {
            var disc = sun != null ? sun.rectTransform : Rect;
            middle = disc.TransformPoint(disc.rect.center);
            edge = disc.TransformPoint(disc.rect.center + Vector2.up * (disc.rect.height / 2f));
        }

        // The ladder's area is the whole 16:9 picture (GameFrameRect); this stands on its board.
        private Vector2 Middle()
        {
            if (Rect.parent == null || !(Rect.parent.parent is RectTransform picture)) return _home;
            Vector2 at = Rect.parent.InverseTransformPoint(picture.TransformPoint(picture.rect.center + Vector2.up * overMiddle));
            return Rect.anchoredPosition + at - (Vector2)Rect.localPosition;
        }

        /// <param name="near">0..1: how much of the night has passed.</param>
        /// <param name="dawn">Seconds since dawn; below 0 = still night.</param>
        /// <param name="staying">0..1: it goes to 0 as the sun is about to leave for the sky, and the rays with it.</param>
        public void Show(float near, float dawn, float staying = 1f)
        {
            if (Gone)
            {
                foreach (var part in new[] { sun, halo, rays, ring }) if (part != null) part.enabled = false;
                Fly(-1f, 1f);
                return;
            }
            float t = dawn < 0f ? 0f : Mathf.Clamp01(dawn / middleSeconds);
            float up = t * t * (3f - 2f * t);
            float swell = Mathf.Sin(Mathf.Clamp01((t - 0.6f) / 0.4f) * Mathf.PI) * overshoot * 0.3f;
            Rect.anchoredPosition = up <= 0f ? _home : Vector2.Lerp(_home, Middle(), up) + Vector2.up * (middleArc * Mathf.Sin(up * Mathf.PI));
            Rect.localScale = Vector3.one * (Mathf.Lerp(1f, middleScale, up) + swell * middleScale);
            Tint(sun, Mathf.Lerp(0.6f + 0.3f * near, 1f, up));
            Tint(halo, Mathf.Lerp(0.15f + 0.25f * near, 0.6f, up));
            Tint(rays, 0.55f * up * staying);
            if (rays != null) rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Time.time * raysDegreesPerSecond);

            float r = dawn < 0f ? 1f : Mathf.Clamp01(dawn / ringSeconds);
            Tint(ring, r < 1f ? 0.9f * (1f - r) : 0f);
            // The ring and the sparkles have their own sizes: the sun's swelling doesn't stretch them.
            float undo = 1f / Mathf.Max(0.01f, Rect.localScale.x);
            if (ring != null) ring.rectTransform.localScale = Vector3.one * (Mathf.Lerp(1f, ringScale, 1f - (1f - r) * (1f - r)) * undo);
            Fly(dawn, undo);
        }

        private void Fly(float dawn, float undo)
        {
            float t = dawn < 0f ? 1f : dawn / sparkleSeconds;
            if (t >= 1f || sparkle == null)
            {
                foreach (var s in _sparkles) if (s != null) Destroy(s.gameObject);
                _sparkles.Clear();
                return;
            }
            while (_sparkles.Count < sparkles)
            {
                var one = Instantiate(sparkle, sparkle.transform.parent);
                one.gameObject.SetActive(true);
                _sparkles.Add(one);
            }
            for (int i = 0; i < _sparkles.Count; i++)
            {
                float angle = (i + 0.5f * (i % 3)) / _sparkles.Count * Mathf.PI * 2f, far = sparkleReach * (0.6f + 0.4f * (i % 4) / 3f);
                float spread = 1f - (1f - t) * (1f - t);
                var rect = _sparkles[i].rectTransform;
                rect.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (far * spread * undo);
                rect.localScale = Vector3.one * ((1f - t * 0.6f) * undo);
                rect.localRotation = Quaternion.Euler(0f, 0f, t * 200f + i * 40f);
                Tint(_sparkles[i], 1f - t * t);
            }
        }

        private static void Tint(Graphic g, float alpha)
        {
            if (g == null) return;
            var c = g.color;
            g.color = new Color(c.r, c.g, c.b, alpha);
            g.enabled = alpha > 0.003f;
        }

        // Twelve soft rays, gone at the picture's edge.
        private static float RayAt(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float ray = Mathf.Clamp01(Mathf.Cos(Mathf.Atan2(y, x) * 12f) * 1.6f);
            return ray * Mathf.Clamp01((1f - r) * 1.5f) * Mathf.Clamp01((r - 0.15f) * 6f);
        }
    }
}
