using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Meta;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// Draws the night map (#125, NightMoon): the moon on its way over the barn and a star per night (gold = won, pale = open, a lock = locked).
    /// The sign on the tower is NightSignBoard's (#148). Held, the moon fills up from its foot, and the small rays around it light one after the
    /// other; full, the night falls and the moon goes to its place over the barn, where HourStarsView takes it over.
    /// Behind the barn it paints the night a plain sky of its own colours, small stars, hills and ground, over the game's patterned
    /// background, as in the approved sketch; and what only matters in the fight (the danger line and its sign) is out of the picture.
    /// Wolfbots wait at the barn's foot, more of them on a night that sends them faster. It all comes and goes with the night sky.
    /// Every number is the night's own (NightDefinition, the Campaign, the save). Reads only.
    /// </summary>
    public sealed class NightMoonView : MonoBehaviour
    {
        /// <summary>A kind of wolfbot and its head (#183).</summary>
        [System.Serializable]
        public struct WolfHead
        {
            public string kind;
            public Sprite sprite;
        }

        [SerializeField] private NightSession session;
        [SerializeField] private NightMoon moon;

        [Header("Art")]
        [SerializeField] private Sprite moonSprite;     // sky_moon
        [SerializeField] private Sprite lockSprite;     // icon_lock
        [SerializeField] private Sprite wolfSprite;     // head_basic
        [Tooltip("The other kinds' heads, by the Robot Definition's id. A kind that isn't here looks like the plain one.")]
        [SerializeField] private WolfHead[] heads = new WolfHead[0];
        [Tooltip("Knows who comes on the night the barn is set to. Empty = only the kind that leads a night shows.")]
        [SerializeField] private RobotSpawner spawner;
        [Tooltip("The sprites' material: Sprite-Unlit-Default, so the night's lights never dim the moon or the sign. Empty = the default.")]
        [SerializeField] private Material material;

        [Tooltip("The night's own sky: where its moon hangs, for the moon to go there as the night falls. Empty = it fades.")]
        [SerializeField] private HourStarsView stars;
        [Tooltip("The oak left of the barn (#164): with it there the wolfbots all wait on the right. Empty = on both sides.")]
        [SerializeField] private OakGarden oak;
        [Tooltip("The wolf's tree right of the barn (#164): the wolfbots duck while the camera is there. Empty = they stay.")]
        [SerializeField] private WolfGarden wolfTree;
        [Tooltip("The sky's colours, the hills, the halo. Empty = the code's own defaults.")]
        [SerializeField] private NightSkyDefinition sky;
        [Tooltip("Not drawn on the night map: the danger line and its sign.")]
        [SerializeField] private Renderer[] hidden = new Renderer[0];

        [Header("Sizes (world units)")]
        [SerializeField, Min(0.05f)] private float starSize = 0.55f;
        [SerializeField, Min(0.05f)] private float wolfSize = 1f;
        [Tooltip("Where the first wolfbot stands, from the barn's middle; the next ones further out.")]
        [SerializeField, Min(0f)] private float wolfFrom = 3.7f;
        [Tooltip("The ground they stand on (world y).")]
        [SerializeField] private float groundY = -0.12f;
        [Tooltip("Wolfbots shown = this × how many the night sends a second.")]
        [SerializeField, Min(0f)] private float wolvesPerRate = 2f;

        [Header("Colours")]
        [SerializeField] private Color gold = new Color(1f, 0.78f, 0.27f);
        [SerializeField] private Color pale = new Color(1f, 0.94f, 0.8f, 0.6f);
        [Tooltip("What fills the moon while it's held, and the moon under it meanwhile.")]
        [SerializeField] private Color full = new Color(1f, 0.93f, 0.62f);
        [SerializeField] private Color empty = new Color(0.46f, 0.42f, 0.60f);

        [Header("Sorting (the default layer; the barn is at 0 and below, its closed doors at 30)")]
        [SerializeField] private string sortingLayer = "PopUp";
        [SerializeField] private int sortingOrder = 0;

        private const int Mosts = 4;     // wolfbots a side

        private ShapeArt _art;
        private Transform _sky, _ground, _land;
        private SpriteRenderer _top, _low, _far, _near, _soil;
        private readonly List<(SpriteRenderer sr, Vector2 at, float bright)> _dust = new List<(SpriteRenderer, Vector2, float)>();
        private const int Rays = 8;
        private SpriteRenderer _moon, _glow, _fill, _ring;
        private SpriteMask _level;
        private readonly List<SpriteRenderer> _rays = new List<SpriteRenderer>();
        private float _fellAt = float.NegativeInfinity;
        private bool _falling;
        private readonly List<SpriteRenderer> _stars = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _way = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _wolves = new List<SpriteRenderer>();
        private readonly List<(SpriteRenderer sr, Color colour)> _all = new List<(SpriteRenderer, Color)>();
        private MoonPath _built;
        private float _up;
        private bool _shown;

        private void Awake()
        {
            _art = new ShapeArt();
            if (sky == null) sky = ScriptableObject.CreateInstance<NightSkyDefinition>();
        }

        private void OnDestroy() => _art?.Dispose();

        private void LateUpdate()
        {
            float shown = moon != null && moon.Path != null && session != null && session.Tower != null ? moon.Shown : 0f;
            if (shown <= 0.001f)
            {
                if (_shown) { Show(false); _shown = false; }
                return;
            }
            if (_sky == null) Make();
            if (!_shown) { Show(true); _shown = true; }
            if (_built != moon.Path) { _built = moon.Path; BuildNights(); }
            if (moon.Nights.Count == 0) return;

            DrawLand();
            DrawSky();
            DrawWolves();
            // One fade for all of it: with the sky.
            foreach (var (sr, colour) in _all) if (sr != null) sr.color = new Color(colour.r, colour.g, colour.b, colour.a * shown);
            // The moon itself doesn't fade as the night falls: it's the same moon.
            if (moon.Falling > 0f && stars != null) { _moon.color = Color.white; _fill.color = new Color(full.r, full.g, full.b, shown); }
        }

        private void Show(bool on)
        {
            foreach (var root in new[] { _sky, _ground, _land }) root.gameObject.SetActive(on);
            foreach (var r in hidden) if (r != null) r.forceRenderingOff = on;      // not enabled: their own scripts use that
        }

        // ---------- building ----------

        private void Make()
        {
            _sky = Root("Sky"); _ground = Root("Wolfbots");
            MakeLand();
            _glow = Put(_sky, "Halo", _art.Make(256, HaloAt), new Color(1f, 0.94f, 0.78f, sky.Halo), 1);
            _moon = Put(_sky, "Moon", moonSprite, Color.white, 4);
            _fill = Put(_sky, "Full moon", moonSprite, full, 5);
            _fill.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            var level = new GameObject("Full up to here");
            level.transform.SetParent(_sky, worldPositionStays: false);
            _level = level.AddComponent<SpriteMask>();
            _level.sprite = _art.Square;
            for (int i = 0; i < Rays; i++) _rays.Add(Put(_sky, "Ray", _art.Plate, pale, 3));
            _ring = Put(_sky, "Ring", _art.Ring, full, 6);
            for (int i = 0; i < Mosts * 2; i++) _wolves.Add(Put(_ground, "Wolfbot", wolfSprite, new Color(0.72f, 0.7f, 0.8f), 3));
        }

        // Behind the barn and everything in it, in front of the game's own background (the default layer, -100 and -99).
        private void MakeLand()
        {
            _land = Root("Land");
            _top = Behind("Sky", _art.Square, Color.black, -98);
            _low = Behind("Horizon", _art.Make(128, (x, y) => (1f - y) / 2f), Color.black, -97);
            var random = new System.Random(125);
            for (int i = 0; i < sky.SmallStars; i++)
            {
                float bright = 0.5f + (float)random.NextDouble() * 0.9f;
                _dust.Add((Behind("Star", _art.Disc, Color.clear, -96), new Vector2((float)random.NextDouble(), (float)random.NextDouble()), bright));
            }
            _far = Behind("Far hills", _art.Make(256, (x, y) => ShapeArt.Edge(Mathf.Sin((x + 1f) * 2.25f + 2.7f) * 0.45f - y, 128f)), sky.FarHills, -95);
            _near = Behind("Near hills", _art.Make(256, (x, y) => ShapeArt.Edge(Mathf.Sin((x + 1f) * 4f + 4.8f) * 0.45f - y, 128f)), sky.NearHills, -94);
            _soil = Behind("Ground", _art.Square, sky.Ground, -93);
        }

        private SpriteRenderer Behind(string name, Sprite sprite, Color colour, int order)
        {
            var sr = Put(_land, name, sprite, colour, 0);
            sr.sortingLayerID = 0;
            sr.sortingOrder = order;
            return sr;
        }

        // Strongest at the moon's edge, gone at its reach. Eased at both ends: a straight fall ended in an edge that showed as a disc (#183).
        private float HaloAt(float x, float y)
        {
            float moonEdge = 0.6f / sky.HaloReach;
            float h = Mathf.Clamp01(1f - (Mathf.Sqrt(x * x + y * y) - moonEdge) / (1f - moonEdge));
            return h * h * (3f - 2f * h);
        }

        private void BuildNights()
        {
            Clear(_stars); Clear(_way);
            for (int i = 0; i < moon.Nights.Count; i++)
            {
                var night = moon.Nights[i];
                bool locked = night.Status == NightStatus.Locked;
                _stars.Add(Put(_sky, $"Night {i + 1}", locked && lockSprite != null ? lockSprite : _art.Star,
                               night.Status == NightStatus.Won ? gold : locked ? Color.white : pale, 2));
            }
            int dots = moon.Nights.Count < 2 ? 0 : 36;
            for (int i = 0; i <= dots && dots > 0; i++) _way.Add(Put(_sky, "Way", _art.Disc, new Color(pale.r, pale.g, pale.b, 0.25f), 0));
        }

        // ---------- drawing ----------

        // Painted to the night map's picture, and far past it on every side: the camera comes and goes over it.
        private void DrawLand()
        {
            var p = moon.Picture;
            float far = p.width * 3f;
            var now = sky.At(moon.Position);
            Recolour(_top, now.top);
            Recolour(_low, now.bottom);
            Shape(_top, p.center, new Vector2(far, far));
            // The sky's lower colour is full at the ground, and stays so below it.
            Shape(_low, new Vector2(p.center.x, (groundY + p.yMax) / 2f), new Vector2(far, p.yMax - groundY));
            float hill = p.height * 0.13f;
            Shape(_far, new Vector2(p.center.x, groundY + hill * 0.75f), new Vector2(p.width * 1.6f, hill * 1.5f));
            Shape(_near, new Vector2(p.center.x, groundY + hill * 0.35f), new Vector2(p.width * 1.6f, hill * 1.1f));
            Shape(_soil, new Vector2(p.center.x, groundY - far / 2f), new Vector2(far, far));
            for (int i = 0; i < _dust.Count; i++)
            {
                var (sr, at, bright) = _dust[i];
                Shape(sr, new Vector2(p.xMin + at.x * p.width, Mathf.Lerp(groundY, p.yMax, 0.2f + 0.8f * at.y)), Vector2.one * (p.height * 0.0036f * bright));
                float twinkle = 0.25f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 0.7f * bright + at.x * 20f));
                Recolour(sr, new Color(1f, 0.95f, 0.84f, twinkle * (0.3f + 0.7f * at.y)));
            }
        }

        private void Recolour(SpriteRenderer sr, Color colour)
        {
            for (int i = 0; i < _all.Count; i++) if (_all[i].sr == sr) { _all[i] = (sr, colour); return; }
        }

        private void DrawSky()
        {
            int nights = moon.Nights.Count;
            for (int i = 0; i < _way.Count; i++)
                Shape(_way[i], moon.PointAt((float)i / (_way.Count - 1) * (nights - 1)), Vector2.one * 0.055f);
            // Many nights: the stars get smaller before they touch.
            float room = nights > 1 ? (moon.PointAt(1f) - moon.PointAt(0f)).magnitude * 0.6f : starSize, size = Mathf.Min(starSize, room);
            int next = NextLocked();
            for (int i = 0; i < _stars.Count; i++)
            {
                float s = size / Mathf.Max(0.01f, _stars[i].sprite.bounds.size.y);
                float shake = i == next ? SliceDrag.Jiggle(Time.time, 14f, 6f) * moon.LockShake : 0f;
                Shape(_stars[i], moon.PointAt(i), Vector2.one * s, shake);
            }

            DrawMoon();
        }

        // The moon. Held: a bright one rises inside it from the foot up. Full: a ring goes out, and it goes to the night's first star.
        private void DrawMoon()
        {
            var at = moon.PointAt(moon.Position);
            float r = moon.MoonRadius * (1f + 0.08f * moon.Lit), filled = moon.Fill, falling = moon.Falling;
            at.x += Mathf.Sin(moon.Swing * Mathf.Deg2Rad) * moon.MoonRadius * 1.6f;
            float turnShare = 1f, strain = falling > 0f ? 0f : filled * filled;
            at.x += SliceDrag.Jiggle(Time.time, 0.035f * r, 11f) * strain;      // it trembles a little, more and more
            r *= 1f + 0.12f * filled * (1f - falling);
            if (falling > 0f && stars != null && stars.TryMoon(out var there, out float itsRadius))
            {
                float t = falling * falling * (3f - 2f * falling);
                at = Vector2.Lerp(at, there, t);
                r = Mathf.Lerp(r, itsRadius, t);
                turnShare = 1f - t;      // that one stands straight
            }
            if (falling > 0f != _falling) { _falling = falling > 0f; if (_falling) _fellAt = Time.time; }

            float turn = Mathf.DeltaAngle(0f, moon.Swing * 2f - moon.Position * 60f) * turnShare;   // it rolls along
            float beat = moon.Asks ? 0.5f + 0.5f * Mathf.Sin(Time.time * 3.4f) : 0f;
            if (moonSprite != null)
            {
                var size = Vector2.one * (r * 2f / moonSprite.bounds.size.x);
                Shape(_moon, at, size, turn);
                Shape(_fill, at, size, turn);
            }
            Recolour(_moon, Color.Lerp(Color.white, empty, Mathf.Clamp01(filled * 5f)));
            _fill.enabled = filled > 0.001f;
            _level.transform.localPosition = new Vector3(at.x, at.y - r + r * filled, 0f);
            _level.transform.localScale = new Vector3(r * 2.2f, Mathf.Max(0.001f, r * 2f * filled), 1f);
            Shape(_glow, at, Vector2.one * (r * 2f * sky.HaloReach * (1f + 0.06f * beat + 0.45f * filled * (1f - falling))));

            // The rays ask to be touched, then count the hold.
            for (int i = 0; i < _rays.Count; i++)
            {
                float a = Mathf.PI / 2f - i * 2f * Mathf.PI / _rays.Count, lit = Mathf.Clamp01(filled * _rays.Count - i);
                float far = r * (1.25f + 0.06f * beat + 0.08f * lit);
                Shape(_rays[i], at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far, new Vector2(r * (0.17f + 0.10f * lit), r * 0.075f), a * Mathf.Rad2Deg);
                float seen = moon.Moving || falling > 0f ? 0f : Mathf.Max(0.35f + 0.35f * beat, lit);
                Recolour(_rays[i], Color.Lerp(new Color(pale.r, pale.g, pale.b, seen), new Color(full.r, full.g, full.b, seen), lit));
            }
            float out_ = Mathf.Clamp01((Time.time - _fellAt) / 0.6f);
            Shape(_ring, at, Vector2.one * (r * Mathf.Lerp(2f, 6f, 1f - (1f - out_) * (1f - out_))));
            Recolour(_ring, new Color(full.r, full.g, full.b, 0.8f * (1f - out_)));
        }

        private int NextLocked()
        {
            int last = -1;
            for (int i = 0; i < moon.Nights.Count; i++) if (moon.Nights[i].Status != NightStatus.Locked) last = i;
            return last + 1;
        }

        private void DrawWolves()
        {
            _up = Mathf.Lerp(_up, moon.Moving || (wolfTree != null && wolfTree.Near) ? 0f : 1f, 1f - Mathf.Exp(-Time.deltaTime / 0.09f));     // they duck while the tower moves
            var night = moon.Nights[Mathf.Clamp(moon.Night, 0, moon.Nights.Count - 1)].Night;
            int count = night != null && night.SpawnInterval > 0f ? Mathf.Clamp(Mathf.CeilToInt(wolvesPerRate / session.Campaign.SpawnIntervalOf(night) - 0.01f), 1, _wolves.Count) : 0;
            float centre = session.Tower.CentreX, from = wolfFrom + session.Tower.WidthDrawn.Grow;   // beside the barn, however wide
            bool oneSide = oak != null && oak.Stands;
            WhoWaits(night, count);
            for (int i = 0; i < _wolves.Count; i++)
            {
                _wolves[i].enabled = i < count && wolfSprite != null && _up > 0.02f;
                if (!_wolves[i].enabled) continue;
                float side = oneSide || i % 2 != 0 ? 1f : -1f, step = oneSide ? 0.8f : 0.95f;
                int row = oneSide ? i : i / 2;
                // By the plain one's height, so every kind's head is as big and only what it wears sticks out.
                float size = wolfSize * (1f - Mathf.Min(row, 4) * 0.08f) / wolfSprite.bounds.size.y;
                // They grow up out of the ground (no mask needed): short, then tall.
                var scale = new Vector2(size, size * _up);
                var low = _wolves[i].sprite.bounds.min.y * scale.y;
                Shape(_wolves[i], new Vector2(centre + side * (from + row * wolfSize * step), groundY - low), scale, SliceDrag.Jiggle(Time.time + i, 2f, 0.6f));
            }
        }

        // The kind that leads the night stands first, then its guests, and round again. The guests are drawn by lot for the night the barn is set to;
        // on the way to another night only its lead is sure.
        private void WhoWaits(NightDefinition night, int count)
        {
            if (night == null) return;
            var kinds = spawner != null && night == session.Night ? spawner.KindsTonight : null;
            for (int i = 0; i < count; i++)
            {
                var kind = kinds != null && kinds.Count > 0 ? kinds[i % kinds.Count] : night.Lead;
                var head = wolfSprite;
                if (kind != null) foreach (var one in heads) if (one.kind == kind.Id && one.sprite != null) head = one.sprite;
                if (_wolves[i].sprite != head) _wolves[i].sprite = head;
            }
        }

        // ---------- small things ----------

        private Transform Root(string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, worldPositionStays: false);
            return root;
        }

        private SpriteRenderer Put(Transform parent, string name, Sprite sprite, Color colour, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, worldPositionStays: false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (material != null) sr.sharedMaterial = material;
            sr.sprite = sprite;
            sr.sortingLayerID = SortingLayer.NameToID(sortingLayer);
            sr.sortingOrder = sortingOrder + order;
            _all.Add((sr, colour));
            return sr;
        }

        private static void Shape(SpriteRenderer sr, Vector2 at, Vector2 scale, float turn = 0f)
        {
            sr.transform.localPosition = at;
            sr.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, turn);
        }

        private void Clear(List<SpriteRenderer> list)
        {
            foreach (var sr in list) if (sr != null) { Forget(sr); Destroy(sr.gameObject); }
            list.Clear();
        }

        private void Forget(SpriteRenderer sr) => _all.RemoveAll(x => x.sr == sr);
    }
}
