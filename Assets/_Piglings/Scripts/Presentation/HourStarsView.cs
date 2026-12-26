using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The night's sky over the barn (#139): a star per hour on one line, and the moon that goes from star to star as the score rises. It
    /// follows the board's clock (NightScoreboard.Clock), so the two always say the same. In the last hour the moon goes down on the right,
    /// and at dawn it fades there: the sunrise is the board's (LadderSun), not the end of this line.
    /// It is painted to the Night frame, behind the barn and in front of the background, and stays there while the camera comes and goes.
    /// It shows with the board, and comes as the night map's own sky goes (NightFlow.SkyShown). There is one moon: the map's comes to its place here
    /// (TryMoon, NightMoonView) as the night falls, and this one shows once that sky is gone.
    /// Places, sizes and colours: Definitions/NightStars.asset. Reads only.
    /// </summary>
    public sealed class HourStarsView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private CameraDirector director;
        [SerializeField] private Camera cam;
        [SerializeField] private NightScoreboard board;
        [Tooltip("The board's own fade: the sky comes and goes with it. Empty = always there in the night.")]
        [SerializeField] private CanvasGroup boardFade;
        [Tooltip("Empty = the approved sketch's places.")]
        [SerializeField] private NightStarsDefinition places;

        [Header("Art")]
        [SerializeField] private Sprite moonSprite;     // sky_moon
        [SerializeField] private Sprite haloSprite;     // sky_moon_glow
        [Tooltip("Sprite-Unlit-Default, so the night's lights never dim it. Empty = the default.")]
        [SerializeField] private Material material;

        [Header("Sorting (the default layer: the background is at -99 and below, the barn at -50 and above)")]
        [SerializeField] private int sortingOrder = -90;

        private const int Pieces = 12;      // of the line, per hour: it turns gold behind the moon, and the last hour's is bent

        private ShapeArt _art;
        private Transform _root;
        private SpriteRenderer _moon, _halo;
        private readonly List<SpriteRenderer> _stars = new List<SpriteRenderer>(), _glows = new List<SpriteRenderer>(), _line = new List<SpriteRenderer>();
        private float[] _points = new float[0];
        private CameraPose _frame;
        private float _aspect;

        private void Awake()
        {
            _art = new ShapeArt();
            if (places == null) places = ScriptableObject.CreateInstance<NightStarsDefinition>();
        }

        private void OnDestroy() => _art?.Dispose();

        private void LateUpdate()
        {
            float shown = Shown();
            if (shown <= 0.003f)
            {
                if (_root != null && _root.gameObject.activeSelf) _root.gameObject.SetActive(false);
                return;
            }
            if (_root == null) Make();
            if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);
            var stars = Aim();
            Fit(_line, stars * Pieces, "Line", _art.Square, 0);
            Fit(_glows, stars, "Glow", haloSprite, 1);
            Fit(_stars, stars, "Star", _art.Star, 2);
            Draw(board.Clock, shown);
        }

        private float Shown()
        {
            if (session == null || director == null || cam == null || board == null || session.State == null || session.ThresholdCount < 1) return 0f;
            float shown = boardFade != null ? boardFade.alpha : 1f;
            if (flow != null)
            {
                shown = Mathf.Min(shown, Mathf.Min(1f - flow.Daylight, 1f - flow.SkyShown));
            }
            return shown * (board.Clock.Dawn ? 1f - Mathf.Clamp01(board.Clock.DawnSeconds / places.DawnFadeSeconds) : 1f);
        }

        // ---------- building ----------

        private void Make()
        {
            _root = new GameObject("Sky").transform;
            _root.SetParent(transform, worldPositionStays: false);
            _halo = Put("Halo", haloSprite, 3);
            _moon = Put("Moon", moonSprite, 4);
        }

        // The night's picture and its stars' places. Read again every frame: they can be tuned in Play mode, and the night can change in the
        // day phase. Returns how many stars there are.
        private int Aim()
        {
            _frame = director.PoseOf(CameraFrame.Night);
            _aspect = cam.aspect;
            var stars = places.StarsFor(session.ThresholdCount);
            if (_points.Length != stars.Length * 2) _points = new float[stars.Length * 2];
            for (int i = 0; i < stars.Length; i++) { _points[i * 2] = stars[i].x; _points[i * 2 + 1] = stars[i].y; }
            return stars.Length;
        }

        /// <summary>Where the night's moon is (world), and its radius, whether it shows yet or not. False = no night to show.</summary>
        public bool TryMoon(out Vector2 at, out float radius)
        {
            at = default; radius = 0f;
            if (session == null || director == null || cam == null || board == null || session.State == null || session.ThresholdCount < 1) return false;
            Aim();
            at = Way(board.Clock.Hour, board.Clock.Fill);
            radius = Units(places.MoonRadius);
            return true;
        }

        private void Fit(List<SpriteRenderer> list, int count, string name, Sprite sprite, int order)
        {
            while (list.Count < count) list.Add(Put(name, sprite, order));
            while (list.Count > count) { Destroy(list[list.Count - 1].gameObject); list.RemoveAt(list.Count - 1); }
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

        // ---------- drawing ----------

        private void Draw(HourClock clock, float shown)
        {
            int count = _stars.Count;
            for (int i = 0; i < _line.Count; i++)
            {
                int hour = i / Pieces + 1, piece = i % Pieces;
                Vector2 a = Way(hour, piece / (float)Pieces), b = Way(hour, (piece + 1f) / Pieces);
                float done = hour < clock.Hour ? 1f : hour > clock.Hour ? 0f : Mathf.Clamp01(clock.Fill * Pieces - piece);
                var way = b - a;
                Shape(_line[i], (a + b) / 2f, new Vector2(way.magnitude, Units(places.LineWidth)), Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                Tint(_line[i], Color.Lerp(places.LineAhead, places.Passed, done), shown);
            }
            for (int i = 0; i < count; i++)
            {
                int hour = i + 1;
                bool passed = hour <= clock.Hour || (clock.Turning && hour == clock.Hour + 1), next = hour == clock.Hour + 1;
                float radius = next ? places.NextStarRadius + 1.5f * Mathf.Sin(Time.time * 4f) : places.StarRadius;
                var at = Way(hour, 0f);
                Shape(_stars[i], at, Vector2.one * Units(radius * 2f), 0f);
                Tint(_stars[i], passed ? places.Passed : next ? places.Next : places.Ahead, shown);
                Size(_glows[i], at, places.StarRadius * 4f);
                Tint(_glows[i], new Color(1f, 1f, 1f, passed ? 0.35f : 0f), shown);
            }
            var moon = Way(clock.Hour, clock.Fill);
            Size(_moon, moon, places.MoonRadius * 2f);
            Size(_halo, moon, places.HaloSize + places.HaloGrows * Mathf.Sin(clock.Turn * Mathf.PI));
            // While the map's sky is still going, its moon is the moon.
            Tint(_moon, Color.white, flow != null && flow.SkyShown > 0f ? 0f : shown);
            Tint(_halo, new Color(1f, 1f, 1f, places.HaloStrength), shown);
        }

        // A place on the moon's way, in the world.
        private Vector2 Way(int hour, float along)
        {
            var bend = places.MoonSetsBy;
            var end = places.MoonSetsAt;
            var (x, y) = NightSkyLayout.Way(_points, hour, along, bend.x, bend.y, end.x, end.y);
            var (wx, wy) = NightSkyLayout.World(x, y, _frame, director.HomeX, _aspect);
            return new Vector2(wx, wy);
        }

        // Picture points to world units: sizes stay the same on screen, however far the camera is.
        private float Units(float points) => points / StarPlaces.Height * 2f * _frame.Size;

        private void Size(SpriteRenderer sr, Vector2 at, float points)
        {
            float own = sr.sprite != null ? Mathf.Max(0.01f, sr.sprite.bounds.size.x) : 1f;
            Shape(sr, at, Vector2.one * (Units(points) / own), 0f);
        }

        private static void Shape(SpriteRenderer sr, Vector2 at, Vector2 scale, float turn)
        {
            // World places, wherever this object stands.
            sr.transform.SetPositionAndRotation(new Vector3(at.x, at.y, 0f), Quaternion.Euler(0f, 0f, turn));
            sr.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        }

        private static void Tint(SpriteRenderer sr, Color colour, float shown) => sr.color = new Color(colour.r, colour.g, colour.b, colour.a * shown);
    }
}
