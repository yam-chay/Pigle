using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The night's sky beside the barn (#139, #168): a star per hour on one line down the right edge, and the moon that goes down it from star to
    /// star as the score rises. It follows the board's clock (NightScoreboard.Clock), so the two always say the same. In the last hour the moon
    /// goes to the line's foot, and at dawn it fades there: the sunrise is the board's (LadderSun), not the end of this line.
    /// It is painted to the Night frame, behind the barn and in front of the background, and stays there while the camera comes and goes.
    /// It shows with the board, and comes as the night map's own sky goes (NightFlow.SkyShown). There is one moon: the map's comes to its place here
    /// (TryMoon, NightMoonView) as the night falls, and this one shows once that sky is gone.
    /// In a lost night's summary (#154) the line makes room and the moon goes to the picture's corner, where it still tries again.
    /// Places, sizes and colours: Definitions/NightStars.asset. Reads only.
    /// </summary>
    public sealed class HourStarsView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private CameraDirector director;
        [SerializeField] private Camera cam;
        [SerializeField] private NightScoreboard board;
        [Tooltip("After a loss the moon here is what's touched to try again (#148).")]
        [SerializeField] private WorldTouch touch;
        [Tooltip("The board's own fade: the sky comes and goes with it. Empty = always there in the night.")]
        [SerializeField] private CanvasGroup boardFade;
        [Tooltip("Empty = the approved sketch's places.")]
        [SerializeField] private NightStarsDefinition places;
        [Tooltip("The hill the moon goes down behind (#170). Empty = it sets where the places say.")]
        [SerializeField] private WolfHillView hill;

        [Tooltip("The moon's place in a lost night's summary (shares of the picture, 0, 0 = the bottom left).")]
        [SerializeField] private Vector2 moonInSummary = new Vector2(0.94f, 0.86f);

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
        private float _aspect, _grows = 1f;
        private Vector2 _bend, _sets;           // where the last hour goes
        private float _treeTop = float.MaxValue;    // down the picture; the line ends there

        private void Awake()
        {
            _art = new ShapeArt();
            if (places == null) places = ScriptableObject.CreateInstance<NightStarsDefinition>();
        }

        private void OnEnable() { if (touch != null) touch.NightMoon = MoonNow; }
        private void OnDisable() { if (touch != null && touch.NightMoon == MoonNow) touch.NightMoon = null; }
        private void OnDestroy() => _art?.Dispose();

        private Vector3 MoonNow() => TryMoon(out var at, out float radius) ? new Vector3(at.x, at.y, radius) : new Vector3(0f, float.MaxValue, 0f);

        // Where on its way the moon is: the board's clock, and rolling back from there when the night is tried again.
        private void Now(out int hour, out float fill)
        {
            hour = board.Clock.Hour;
            fill = board.Clock.Fill;
            if (flow == null || flow.Rewind <= 0f) return;
            float along = (board.Clock.Hour - 1 + board.Clock.Fill) * (1f - Mathf.SmoothStep(0f, 1f, flow.Rewind));
            hour = Mathf.Clamp(Mathf.FloorToInt(along) + 1, 1, Mathf.Max(1, session.ThresholdCount));
            fill = along - (hour - 1);
        }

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
            // The board goes for the summary, the moon doesn't.
            bool own = flow != null && (flow.State == FlowState.Summary || flow.SummaryShown > 0f || flow.Retrying);
            float shown = boardFade != null && !own ? boardFade.alpha : 1f;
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
            _bend = places.MoonSetsBy;
            _sets = places.MoonSetsAt;
            _grows = 1f;
            _treeTop = float.MaxValue;
            if (hill != null && stars.Length > 0 && hill.MoonFoot(out var foot, out _grows))
            {
                // The column closes up to end behind the hill, on every barn. Read from the places as they are, so what was tuned there stays.
                // And they end over his tree: a star between its ears or on its arm can't be read (#183).
                float top = stars[0].y, last = NightSkyLayout.OverHill(0f, stars[stars.Length - 1].y, top, _sets.x, _sets.y, foot.x, foot.y).y;
                _treeTop = hill.TreeTop;
                float close = NightSkyLayout.AboveTree(top, last, _treeTop - places.OverTree);
                for (int i = 0; i < stars.Length; i++)
                    (_points[i * 2], _points[i * 2 + 1]) = NightSkyLayout.OverHill(stars[i].x, top + (stars[i].y - top) * close, top, _sets.x, _sets.y, foot.x, foot.y);
                (_bend.x, _bend.y) = NightSkyLayout.OverHill(_bend.x, _bend.y, top, _sets.x, _sets.y, foot.x, foot.y);
                _sets = foot;
            }
            return stars.Length;
        }

        // In the last hour, a little bigger all the way down.
        private float Low(int hour, float along) => hour < _points.Length / 2 ? 1f : Mathf.Lerp(1f, _grows, along * along);

        /// <summary>Where the night's moon is (world), and its radius, whether it shows yet or not. False = no night to show.</summary>
        public bool TryMoon(out Vector2 at, out float radius)
        {
            at = default; radius = 0f;
            if (session == null || director == null || cam == null || board == null || session.State == null || session.ThresholdCount < 1) return false;
            Aim();
            Now(out int hour, out float fill);
            at = Moon(hour, fill);
            radius = Units(places.MoonRadius) * MoonGrows * Low(hour, fill);
            return true;
        }

        /// <summary>The hour's star nearest to a point (world), while the line shows. For its tag (#162). False = none within reach.</summary>
        public bool TryStar(Vector2 point, out Vector2 at, out float radius, out int hour)
        {
            at = default; radius = 0f; hour = 0;
            if (_root == null || !_root.gameObject.activeSelf || InSummary > 0f) return false;
            float nearest = Units(places.StarRadius) * 1.8f;
            for (int i = 0; i < _stars.Count; i++)
            {
                Vector2 star = _stars[i].transform.position;
                float away = (star - point).magnitude;
                if (away > nearest) continue;
                nearest = away; at = star; hour = i + 1; radius = Units(places.StarRadius);
            }
            return hour > 0;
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
            float line = shown * (1f - Mathf.Clamp01(InSummary * 2f));
            Now(out int now, out float gone);
            for (int i = 0; i < _line.Count; i++)
            {
                int hour = i / Pieces + 1, piece = i % Pieces;
                Vector2 a = Way(hour, piece / (float)Pieces), b = Way(hour, (piece + 1f) / Pieces);
                float done = hour < now ? 1f : hour > now ? 0f : Mathf.Clamp01(gone * Pieces - piece);
                var way = b - a;
                Shape(_line[i], (a + b) / 2f, new Vector2(way.magnitude, Units(places.LineWidth)), Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                float ends = _treeTop < StarPlaces.Height ? NightSkyLayout.LineAt(PointY((a.y + b.y) / 2f), _treeTop, places.OverTree) : 1f;
                Tint(_line[i], Color.Lerp(places.LineAhead, places.Passed, done), line * ends);
            }
            for (int i = 0; i < count; i++)
            {
                int hour = i + 1;
                bool passed = hour <= now || (clock.Turning && hour == now + 1), next = hour == now + 1;
                float radius = next ? places.NextStarRadius + 1.5f * Mathf.Sin(Time.time * 4f) : places.StarRadius;
                var at = Way(hour, 0f);
                Shape(_stars[i], at, Vector2.one * Units(radius * 2f), 0f);
                Tint(_stars[i], passed ? places.Passed : next ? places.Next : places.Ahead, line);
                Size(_glows[i], at, places.StarRadius * 4f);
                Tint(_glows[i], new Color(1f, 1f, 1f, passed ? 0.35f : 0f), line);
            }
            var moon = Moon(now, gone);
            // After a loss it asks to be touched, and answers the hand.
            bool asks = flow != null && flow.Lost && (flow.State == FlowState.PostRun || flow.State == FlowState.Summary);
            float beat = asks ? 0.5f + 0.5f * Mathf.Sin(Time.time * 3.4f) : 0f, grow = 1f + 0.05f * beat + (touch != null && touch.OnNightMoon ? 0.12f : 0f);
            float low = Mathf.Lerp(Low(now, gone), 1f, InSummary);
            grow *= MoonGrows * low;
            Size(_moon, moon, places.MoonRadius * 2f * grow);
            Size(_halo, moon, (places.HaloSize + places.HaloGrows * Mathf.Sin(clock.Turn * Mathf.PI)) * (1f + 0.35f * beat) * MoonGrows * low);
            // While the map's sky is still going, its moon is the moon.
            float own = flow != null && flow.SkyShown > 0f ? 0f : shown;
            // How far it steps back from the barn (#183, Yam decides: 0 = not at all). After a loss it asks to be touched, so there it is itself.
            float back = asks ? 0f : places.MoonStepsBack;
            Tint(_moon, Color.Lerp(Color.white, new Color(0.8f, 0.8f, 0.9f), back), own);
            Tint(_halo, new Color(1f, 1f, 1f, places.HaloStrength * Mathf.Lerp(1f, 0.58f, back)), own);
        }

        private float InSummary => flow != null ? flow.SummaryShown : 0f;
        // It keeps its size on screen while the camera pulls back from the night's picture.
        private float MoonGrows => InSummary > 0f ? Mathf.Max(1f, cam.orthographicSize / Mathf.Max(0.01f, _frame.Size)) : 1f;

        private Vector2 Moon(int hour, float along)
        {
            var at = Way(hour, along);
            if (InSummary <= 0f) return at;
            Vector2 corner = cam.ViewportToWorldPoint(new Vector3(moonInSummary.x, moonInSummary.y, -cam.transform.position.z));
            return Vector2.Lerp(at, corner, Mathf.SmoothStep(0f, 1f, InSummary));
        }

        // A place on the moon's way, in the world.
        private Vector2 Way(int hour, float along)
        {
            var (x, y) = NightSkyLayout.Way(_points, hour, along, _bend.x, _bend.y, _sets.x, _sets.y);
            var (wx, wy) = NightSkyLayout.World(x, y, _frame, director.HomeX, _aspect);
            return new Vector2(wx, wy);
        }

        // A world height, down the picture.
        private float PointY(float worldY) => (_frame.Y + _frame.Size - worldY) / Units(1f);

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
