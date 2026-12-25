using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Meta;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// Draws the night map (#125, NightMoon): the moon on its way over the barn, a star per night (gold = won, pale = open, a lock =
    /// locked), and the wooden sign that hangs from the roof and swings with it. The sign says which night, without a font: a notch
    /// per night (in fives), a dot per hour (gold once won), and what its dawn gives hanging under it (faint once it's the player's).
    /// Wolfbots wait at the barn's foot, more of them on a night that sends them faster. It all comes and goes with the night sky.
    /// Every number is the night's own (NightDefinition, the Campaign, the save). Reads only.
    /// </summary>
    public sealed class NightMoonView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightMoon moon;

        [Header("Art")]
        [SerializeField] private Sprite moonSprite;     // sky_moon
        [SerializeField] private Sprite glowSprite;     // sky_moon_glow
        [SerializeField] private Sprite lockSprite;     // icon_lock
        [SerializeField] private Sprite wolfSprite;     // icon_wolf
        [Tooltip("The sprites' material: Sprite-Unlit-Default, so the night's lights never dim the moon or the sign. Empty = the default.")]
        [SerializeField] private Material material;

        [Header("Sizes (world units)")]
        [SerializeField, Min(0.05f)] private float starSize = 0.55f;
        [Tooltip("The sign: its size, and how far under the roof's edge it hangs.")]
        [SerializeField] private Vector2 signSize = new Vector2(1.9f, 1.15f);
        [SerializeField, Min(0f)] private float signHangs = 0.3f;
        [SerializeField, Min(0.05f)] private float rewardSize = 0.6f;
        [SerializeField, Min(0.05f)] private float wolfSize = 1f;
        [Tooltip("Where the first wolfbot stands, from the barn's middle; the next ones further out.")]
        [SerializeField, Min(0f)] private float wolfFrom = 3.7f;
        [Tooltip("The ground they stand on (world y).")]
        [SerializeField] private float groundY = 0.05f;
        [Tooltip("Wolfbots shown = this × how many the night sends a second.")]
        [SerializeField, Min(0f)] private float wolvesPerRate = 2f;

        [Header("Colours")]
        [SerializeField] private Color gold = new Color(1f, 0.78f, 0.27f);
        [SerializeField] private Color pale = new Color(1f, 0.94f, 0.8f, 0.6f);
        [SerializeField] private Color board = new Color(0.94f, 0.91f, 0.86f);
        [SerializeField] private Color boardEdge = new Color(0.84f, 0.78f, 0.69f);
        [SerializeField] private Color ink = new Color(0.16f, 0.13f, 0.19f);
        [SerializeField] private Color rope = new Color(0.54f, 0.42f, 0.28f);

        [Header("The sign's swing")]
        [SerializeField, Min(0f)] private float spring = 90f;
        [SerializeField, Min(0f)] private float damping = 4.5f;
        [SerializeField, Min(0f)] private float push = 8f;
        [SerializeField, Min(0f)] private float landPush = 160f;
        [SerializeField, Range(0f, 60f)] private float mostDegrees = 22f;

        [Header("Sorting (the default layer; the barn is at 0 and below, its closed doors at 30)")]
        [SerializeField] private string sortingLayer = "PopUp";
        [SerializeField] private int sortingOrder = 0;

        private const int Mosts = 4;     // wolfbots a side

        private ShapeArt _art;
        private Transform _sky, _sign, _under, _ground;
        private SpriteRenderer _moon, _glow;
        private readonly List<SpriteRenderer> _stars = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _way = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _notches = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _hours = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _rewards = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _wolves = new List<SpriteRenderer>();
        private readonly List<(SpriteRenderer sr, Color colour)> _all = new List<(SpriteRenderer, Color)>();
        private MoonPath _built;
        private int _written = -1;
        private bool _writtenWon;
        private float _swing, _speed, _roofWas, _flip = 1f, _up;
        private bool _wasMoving, _shown;

        private void Awake() => _art = new ShapeArt();
        private void OnDestroy() => _art?.Dispose();

        private void LateUpdate()
        {
            float shown = moon != null && moon.Path != null && session != null && session.Tower != null ? moon.Shown : 0f;
            if (shown <= 0.001f)
            {
                if (_shown) { _sky.gameObject.SetActive(false); _sign.gameObject.SetActive(false); _ground.gameObject.SetActive(false); _shown = false; }
                return;
            }
            if (_sky == null) Make();
            if (!_shown) { _sky.gameObject.SetActive(true); _sign.gameObject.SetActive(true); _ground.gameObject.SetActive(true); _shown = true; _roofWas = session.Tower.RoofY; }
            if (_built != moon.Path) { _built = moon.Path; BuildNights(); _written = -1; }
            if (moon.Nights.Count == 0) return;

            DrawSky();
            DrawSign();
            DrawWolves();
            // One fade for all of it: with the sky.
            foreach (var (sr, colour) in _all) if (sr != null) sr.color = new Color(colour.r, colour.g, colour.b, colour.a * shown);
        }

        // ---------- building ----------

        private void Make()
        {
            _sky = Root("Sky"); _sign = Root("Sign"); _ground = Root("Wolfbots");
            _glow = Put(_sky, "Glow", glowSprite, new Color(1f, 1f, 1f, 0.6f), 1);
            _moon = Put(_sky, "Moon", moonSprite, Color.white, 4);
            float w = signSize.x, h = signSize.y;
            foreach (float side in new[] { -1f, 1f })
            {
                var line = Put(_sign, "Rope", _art.Square, rope, 5);
                Shape(line, new Vector2(side * w * 0.3f, -signHangs * 0.5f), new Vector2(0.06f, signHangs * 1.15f), side * -14f);
            }
            Shape(Put(_sign, "Shadow", _art.Plate, new Color(0f, 0f, 0f, 0.4f), 5), new Vector2(0.07f, -signHangs - h / 2f - 0.1f), signSize);
            Shape(Put(_sign, "Edge", _art.Plate, boardEdge, 6), new Vector2(0f, -signHangs - h / 2f - 0.05f), signSize);
            Shape(Put(_sign, "Board", _art.Plate, board, 7), new Vector2(0f, -signHangs - h / 2f), signSize);
            foreach (float side in new[] { -1f, 1f })
                Shape(Put(_sign, "Nail", _art.Disc, ink, 8), new Vector2(side * w * 0.38f, -signHangs - h * 0.14f), Vector2.one * 0.1f);
            _under = new GameObject("Under").transform;
            _under.SetParent(_sign, worldPositionStays: false);
            _under.localPosition = new Vector3(0f, -signHangs - h, 0f);
            for (int i = 0; i < Mosts * 2; i++) _wolves.Add(Put(_ground, "Wolfbot", wolfSprite, Color.white, 3));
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

        // The sign's words, in notches: written again when the moon passes to another night.
        private void Write(NightMapEntry night)
        {
            _written = night.Index;
            _writtenWon = night.Status == NightStatus.Won;
            Clear(_notches); Clear(_hours); Clear(_rewards);
            for (int i = _under.childCount - 1; i >= 0; i--) { Forget(_under.GetChild(i).GetComponent<SpriteRenderer>()); Destroy(_under.GetChild(i).gameObject); }
            float h = signSize.y, middle = -signHangs - h * 0.42f;

            // Night: notches in fives, the fifth across the four.
            int count = night.Index + 1, fives = count / 5, rest = count % 5;
            const float gap = 0.17f, groupGap = 0.24f;
            float wide = fives * (3f * gap) + (rest > 0 ? (rest - 1) * gap : 0f) + (fives + (rest > 0 ? 1 : 0) - 1) * groupGap;
            float fit = Mathf.Min(1f, signSize.x * 0.78f / Mathf.Max(0.01f, wide)), x = -wide / 2f;
            for (int g = 0; g <= fives; g++)
            {
                int here = g < fives ? 4 : rest;
                for (int i = 0; i < here; i++) Notch((x + i * gap) * fit, middle, h * 0.42f, 0f);
                if (g < fives) { Notch((x + 1.5f * gap) * fit, middle, 0.68f * fit, 62f); x += 3f * gap + groupGap; }
            }

            // Hours: a dot each.
            int hours = night.Night != null ? session.Campaign.ThresholdsOf(night.Night).Count : 0;
            float between = Mathf.Min(0.19f, signSize.x * 0.8f / Mathf.Max(1, hours));
            for (int i = 0; i < hours; i++)
            {
                var dot = Put(_sign, "Hour", _art.Disc, _writtenWon ? Color.Lerp(gold, ink, 0.12f) : new Color(ink.r, ink.g, ink.b, 0.6f), 8);
                Shape(dot, new Vector2((i - (hours - 1) / 2f) * between, -signHangs - h * 0.82f), Vector2.one * 0.115f);
                _hours.Add(dot);
            }

            // What its dawn gives, on strings under the sign.
            var gives = new List<Sprite>();
            if (night.Unlocks != null)
            {
                if (night.Unlocks.unlocksOnDawn != null && night.Unlocks.unlocksOnDawn.Sprite != null) gives.Add(night.Unlocks.unlocksOnDawn.Sprite);
                foreach (var slice in night.Unlocks.slicesOnDawn) if (slice != null && slice.Sprite != null) gives.Add(slice.Sprite);
            }
            for (int i = 0; i < gives.Count; i++)
            {
                float at = (i - (gives.Count - 1) / 2f) * rewardSize * 1.5f, a = _writtenWon ? 0.35f : 1f;
                Shape(Put(_under, "String", _art.Square, rope, 5), new Vector2(at, -0.13f), new Vector2(0.05f, 0.3f));
                var gift = Put(_under, "Gift", gives[i], new Color(1f, 1f, 1f, a), 6);
                var size = gives[i].bounds.size;
                float scale = rewardSize * 1.25f / Mathf.Max(size.x, size.y);
                gift.transform.localScale = Vector3.one * scale;
                // By its middle, whatever its pivot (a slice's is its bottom edge).
                gift.transform.localPosition = new Vector2(at, -0.24f - size.y * scale / 2f) - (Vector2)gives[i].bounds.center * scale;
                _rewards.Add(gift);
            }
        }

        private void Notch(float x, float y, float length, float turn)
        {
            var notch = Put(_sign, "Notch", _art.Plate, ink, 8);
            Shape(notch, new Vector2(x, y), new Vector2(0.09f, length), turn);
            _notches.Add(notch);
        }

        // ---------- drawing ----------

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

            var at = moon.PointAt(moon.Position);
            float r = moon.MoonRadius * (1f + 0.08f * moon.Lit);
            at.x += Mathf.Sin(moon.Swing * Mathf.Deg2Rad) * moon.MoonRadius * 1.6f;
            if (moonSprite != null) Shape(_moon, at, Vector2.one * (r * 2f / moonSprite.bounds.size.x), moon.Swing * 2f - moon.Position * 60f);   // it rolls along
            if (glowSprite != null) Shape(_glow, at, Vector2.one * (r * 6f / glowSprite.bounds.size.x));
        }

        private int NextLocked()
        {
            int last = -1;
            for (int i = 0; i < moon.Nights.Count; i++) if (moon.Nights[i].Status != NightStatus.Locked) last = i;
            return last + 1;
        }

        private void DrawSign()
        {
            var night = moon.Nights[Mathf.Clamp(moon.Night, 0, moon.Nights.Count - 1)];
            if (_written != night.Index || _writtenWon != (night.Status == NightStatus.Won))
            {
                if (_written >= 0) _flip = 0f;
                Write(night);
            }
            _flip = Mathf.MoveTowards(_flip, 1f, Time.deltaTime / 0.16f);

            // It hangs from the roof, so the roof's moves and its landing swing it.
            float dt = Mathf.Min(Time.deltaTime, 0.033f), roof = session.Tower.RoofY;
            if (dt > 0f)
            {
                _speed += Mathf.Clamp((roof - _roofWas) / dt, -6f, 6f) * push * dt * (moon.Night % 2 == 0 ? 1f : -1f) * 10f;
                if (_wasMoving && !moon.Moving) _speed += landPush;
                _speed += (-_swing * spring - _speed * damping) * dt;
                _swing = Mathf.Clamp(_swing + _speed * dt, -mostDegrees, mostDegrees);
            }
            _roofWas = roof;
            _wasMoving = moon.Moving;
            _sign.position = new Vector3(session.Tower.CentreX, roof + 0.05f, 0f);
            _sign.localRotation = Quaternion.Euler(0f, 0f, _swing);
            _under.localRotation = Quaternion.Euler(0f, 0f, _swing * 0.8f);
            foreach (var notch in _notches) { var s = notch.transform.localScale; notch.transform.localScale = new Vector3(0.09f * Mathf.Lerp(0.2f, 1f, _flip), s.y, 1f); }
        }

        private void DrawWolves()
        {
            _up = Mathf.Lerp(_up, moon.Moving ? 0f : 1f, 1f - Mathf.Exp(-Time.deltaTime / 0.09f));     // they duck while the tower moves
            var night = moon.Nights[Mathf.Clamp(moon.Night, 0, moon.Nights.Count - 1)].Night;
            int count = night != null && night.SpawnInterval > 0f ? Mathf.Clamp(Mathf.CeilToInt(wolvesPerRate / session.Campaign.SpawnIntervalOf(night) - 0.01f), 1, _wolves.Count) : 0;
            float centre = session.Tower.CentreX, from = wolfFrom + session.Tower.WidthDrawn.Grow;   // beside the barn, however wide
            for (int i = 0; i < _wolves.Count; i++)
            {
                _wolves[i].enabled = i < count && wolfSprite != null && _up > 0.02f;
                if (!_wolves[i].enabled) continue;
                float side = i % 2 == 0 ? -1f : 1f;
                int row = i / 2;
                float size = wolfSize * (1f - row * 0.08f) / wolfSprite.bounds.size.y;
                // They grow up out of the ground (no mask needed): short, then tall.
                var scale = new Vector2(size, size * _up);
                var low = wolfSprite.bounds.min.y * scale.y;
                Shape(_wolves[i], new Vector2(centre + side * (from + row * wolfSize * 0.95f), groundY - low), scale, SliceDrag.Jiggle(Time.time + i, 2f, 0.6f));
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
            foreach (var sr in list) if (sr != null) { Forget(sr); if (sr.transform.parent != _under) Destroy(sr.gameObject); }
            list.Clear();
        }

        private void Forget(SpriteRenderer sr) => _all.RemoveAll(x => x.sr == sr);
    }
}
