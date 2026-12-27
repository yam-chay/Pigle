using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The sun after a won night (#154): it takes over from the ladder's sun (LadderSun) in the middle of the picture, exactly where and as big as that
    /// one was, and goes to its place in the sky over the barn. For the night's summary it sinks behind the roof, so the hours have the sky.
    /// NightFlow (SunInTheSky, SummaryShown) says when. Reads only.
    /// </summary>
    public sealed class DawnSunView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private Camera cam;
        [SerializeField] private LadderSun ladderSun;
        [SerializeField] private Sprite sunSprite;      // icon_sun_512
        [SerializeField] private Sprite haloSprite;     // sky_moon_glow
        [Tooltip("Sprite-Unlit-Default, so the night's lights never dim it. Empty = the default.")]
        [SerializeField] private Material material;

        [Header("Its place in the sky (world units over the tower's top), and its size")]
        [SerializeField] private float overRoof = 4.1f;
        [SerializeField, Min(0.1f)] private float size = 1.7f;
        [Tooltip("The same in the night's summary: behind the roof.")]
        [SerializeField] private float overRoofInSummary = 2.2f;
        [SerializeField, Min(0.1f)] private float sizeInSummary = 3.4f;
        [Tooltip("While the camera is still on the night's picture and the place over the roof is out of it (#168): here instead, right of the roof (shares " +
                 "of the picture). It goes on over the roof with the camera.")]
        [SerializeField] private Vector2 besideRoof = new Vector2(0.87f, 0.82f);
        [SerializeField, Min(0.01f)] private float flySeconds = 0.75f;
        [SerializeField] private float degreesPerSecond = 8f;
        [SerializeField] private Color halo = new Color(1f, 0.86f, 0.5f, 0.6f);

        [Header("Sorting (in front of all on its way; then behind the barn at -50, over the dawn's hills)")]
        [SerializeField] private string frontLayer = "PopUp";
        [SerializeField] private int frontOrder = 80;
        [SerializeField] private int skyOrder = -60;

        private SpriteRenderer _sun, _halo;
        private Vector2 _from;          // shares of the picture
        private float _fromSize;        // a share of its height
        private float _leftAt = -1f, _sunk, _beside;

        private void LateUpdate()
        {
            if (flow == null || cam == null || session == null || session.Tower == null || sunSprite == null) return;
            bool shown = flow.SunInTheSky || (_leftAt >= 0f && flow.Dawn > 0f);
            if (!shown) { if (_sun != null) _sun.enabled = _halo.enabled = false; return; }
            if (_leftAt < 0f) TakeOver();

            float t = Mathf.Clamp01((Time.time - _leftAt) / flySeconds), way = t * t * (3f - 2f * t);
            _sunk = Mathf.Max(_sunk, Mathf.SmoothStep(0f, 1f, flow.SummaryShown));      // on the way down to the doors it stays where it was
            var place = new Vector2(session.Tower.CentreX, session.Tower.TopY + Mathf.Lerp(overRoof, overRoofInSummary, _sunk));
            float tall = cam.orthographicSize * 2f, big = Mathf.Lerp(size, sizeInSummary, _sunk);
            // The night's picture has no sky over the roof any more. The moon's column is empty by now.
            bool night = flow.State == FlowState.PostRun || flow.State == FlowState.WhatOpened;
            if (night && place.y + big / 2f > cam.transform.position.y + tall / 2f) _beside = 1f;
            else if (!night) _beside = Mathf.MoveTowards(_beside, 0f, Time.deltaTime / flySeconds);
            if (_beside > 0f) place = Vector2.Lerp(place, cam.ViewportToWorldPoint(new Vector3(besideRoof.x, besideRoof.y, -cam.transform.position.z)), Mathf.SmoothStep(0f, 1f, _beside));
            Vector2 at = Vector2.Lerp(cam.ViewportToWorldPoint(new Vector3(_from.x, _from.y, -cam.transform.position.z)), place, way);
            float across = Mathf.Lerp(_fromSize * tall, big, way);

            bool front = t < 1f;
            Draw(_halo, at, across * 2.7f, 0f, halo, front ? frontOrder : skyOrder, front);
            Draw(_sun, at, across, (Time.time - _leftAt) * degreesPerSecond, Color.white, (front ? frontOrder : skyOrder) + 1, front);
        }

        private void TakeOver()
        {
            _leftAt = Time.time;
            _from = new Vector2(0.5f, 0.61f);
            _fromSize = 0.41f;
            if (ladderSun != null)
            {
                // Its canvas lies over the window, so its points are window pixels.
                ladderSun.Place(out var middle, out var edge);
                var canvas = ladderSun.GetComponentInParent<Canvas>();
                var eye = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
                Vector2 a = cam.ScreenToViewportPoint(RectTransformUtility.WorldToScreenPoint(eye, middle)), b = cam.ScreenToViewportPoint(RectTransformUtility.WorldToScreenPoint(eye, edge));
                _from = a;
                _fromSize = Mathf.Abs(b.y - a.y) * 2f;
                ladderSun.Gone = true;
            }
            if (_sun != null) return;
            _halo = Make("Halo", haloSprite);
            _sun = Make("Sun", sunSprite);
        }

        private SpriteRenderer Make(string name, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, worldPositionStays: false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (material != null) sr.sharedMaterial = material;
            sr.sprite = sprite;
            return sr;
        }

        private void Draw(SpriteRenderer sr, Vector2 at, float across, float turn, Color colour, int order, bool front)
        {
            sr.enabled = sr.sprite != null;
            if (!sr.enabled) return;
            sr.sortingLayerID = front ? SortingLayer.NameToID(frontLayer) : 0;     // 0 = the default layer
            sr.sortingOrder = order;
            sr.transform.SetPositionAndRotation(new Vector3(at.x, at.y, 0f), Quaternion.Euler(0f, 0f, turn));
            sr.transform.localScale = Vector3.one * (across / Mathf.Max(0.01f, sr.sprite.bounds.size.x));
            sr.color = new Color(colour.r, colour.g, colour.b, colour.a * flow.Dawn);
        }
    }
}
