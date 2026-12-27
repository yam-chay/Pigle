using System.Collections.Generic;
using Piglings.Meta;
using Piglings.Simulation;
using TMPro;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The night's sign (#148): one plank that says which night it is, with a star per hour (gold once that night was won). By day it hangs over
    /// the barn's lintel, with "7 hours till dawn" under the stars. Under the sky it is lifted onto the tower's wall, on ropes from the
    /// roof's edge, turns over as the moon passes from night to night, swings with the tower, and shows what that night's dawn gives. After a won
    /// night it hangs there too, its stars gold, and turns to the next night on the way down to the doors.
    /// Reads only.
    /// </summary>
    public sealed class NightSignBoard : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private NightMoon moon;
        [Tooltip("Sprite-Unlit-Default, so the night's lights never dim it. Empty = the default.")]
        [SerializeField] private Material material;

        [Header("Over the door (world units)")]
        [Tooltip("The middle of the plank over the lintel, from the barn's middle on the ground, and its size there × its size on the tower.")]
        [SerializeField] private Vector2 overDoor = new Vector2(0f, 2.77f);
        [SerializeField, Range(0.1f, 1f)] private float sizeOverDoor = 0.54f;

        [Header("On the tower")]
        [SerializeField] private Vector2 size = new Vector2(2f, 0.8f);
        [Tooltip("How far under the roof's edge it hangs.")]
        [SerializeField, Min(0f)] private float hangs = 0.3f;
        [SerializeField, Min(0.05f)] private float rewardSize = 0.6f;
        [Tooltip("Being lifted there, or let down again (seconds).")]
        [SerializeField, Min(0.01f)] private float liftSeconds = 0.8f;
        [Tooltip("It turns over to another night (seconds).")]
        [SerializeField, Min(0.01f)] private float turnSeconds = 0.32f;

        [Header("Colours")]
        [SerializeField] private Color board = new Color(0.953f, 0.925f, 0.875f);
        [SerializeField] private Color boardEdge = new Color(0.84f, 0.78f, 0.69f);
        [SerializeField] private Color ink = new Color(0.16f, 0.13f, 0.19f);
        [SerializeField] private Color small = new Color(0.36f, 0.31f, 0.43f);
        [SerializeField] private Color rope = new Color(0.54f, 0.42f, 0.28f);
        [SerializeField] private Color wonStar = new Color(0.93f, 0.65f, 0.12f);
        [SerializeField] private Color star = new Color(0.56f, 0.52f, 0.59f);

        [Header("The swing on the tower")]
        [SerializeField, Min(0f)] private float spring = 90f;
        [SerializeField, Min(0f)] private float damping = 4.5f;
        [SerializeField, Min(0f)] private float push = 8f;
        [SerializeField, Min(0f)] private float landPush = 160f;
        [SerializeField, Range(0f, 60f)] private float mostDegrees = 22f;

        [Header("Sorting (over the closed doors, which are at 30)")]
        [SerializeField] private string sortingLayer = "PopUp";
        [SerializeField] private int sortingOrder = 40;

        private ShapeArt _art;
        private Transform _root, _plank, _under;
        private TextMeshPro _night, _hoursText;
        private readonly List<SpriteRenderer> _ropes = new List<SpriteRenderer>(), _stars = new List<SpriteRenderer>();
        private readonly List<(SpriteRenderer sr, Color colour)> _all = new List<(SpriteRenderer, Color)>(), _gifts = new List<(SpriteRenderer, Color)>();
        private int _written = -1, _hours;
        private bool _writtenWon;
        private float _turn = 1f, _up, _swing, _speed, _roofWas;
        private bool _wasMoving, _started;

        private void Awake() => _art = new ShapeArt();
        private void OnDestroy() => _art?.Dispose();

        // What it shows, and whether it's in the picture at all.
        private bool Lifted => flow.State == FlowState.NightMap || flow.State == FlowState.Oak || flow.State == FlowState.WolfTree || flow.State == FlowState.ChangingNight || flow.State == FlowState.Rising || flow.State == FlowState.Home
                               || flow.State == FlowState.Summary;

        private float Shown
        {
            get
            {
                switch (flow.State)
                {
                    case FlowState.Rising: return flow.UnderNightSky ? flow.SkyShown : 0f;
                    case FlowState.Home: return Mathf.Clamp01(flow.StateSeconds / 0.4f);
                    // Too small to read in the summary's picture (#154): it goes as the camera pulls back, and is over the door again on the way in.
                    case FlowState.Summary: return flow.Won ? Mathf.Clamp01(1f - flow.SummaryShown * 2.5f) : 0f;
                    case FlowState.Descending: return Mathf.Clamp01(flow.StateSeconds / 0.4f);
                    case FlowState.Leaving: return flow.Retrying ? 0f : 1f;
                    default: return flow.InDayPhase || flow.UnderNightSky ? 1f : 0f;
                }
            }
        }

        // On the way down to the doors it turns to the night the barn will be getting ready for.
        private int Night
        {
            get
            {
                if (flow.UnderNightSky && moon != null && moon.Path != null) return moon.Night;
                bool leaving = (flow.State == FlowState.Descending && flow.StateSeconds > 0.5f) || flow.State == FlowState.Leaving;
                return leaving && !flow.Retrying ? flow.LeavingTo : session.NightIndex;
            }
        }

        private void LateUpdate()
        {
            if (session == null || flow == null || session.Plan == null || session.Tower == null) return;
            float shown = Shown;
            if (shown <= 0.001f) { if (_root != null) _root.gameObject.SetActive(false); _started = false; return; }
            if (_root == null) Make();
            if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);

            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            if (!_started) { _started = true; _up = Lifted ? 1f : 0f; _roofWas = session.Tower.RoofY; _swing = _speed = 0f; }
            _up = Mathf.MoveTowards(_up, Lifted ? 1f : 0f, dt / liftSeconds);

            // Another night: it turns over, and the words change while its edge is to us.
            bool won = session.Plan.StatusOf(session.Profile, Night) == NightStatus.Won;
            if (_written < 0) Write(Night, won);
            else if ((Night != _written || won != _writtenWon) && _turn >= 1f) _turn = 0f;
            if (_turn < 1f)
            {
                float was = _turn;
                _turn = Mathf.Min(1f, _turn + dt / turnSeconds);
                if (was < 0.5f && _turn >= 0.5f) Write(Night, won);
            }

            Swing(dt);
            Place();
            Paint(shown);
        }

        // ---------- what a tag points at (#162) ----------

        /// <summary>The night on it, counted from 1.</summary>
        public int NightShown => _written + 1;

        /// <summary>The plank, its stars and what the dawn gives, as they hang now (world). False = it isn't in the picture, or it is turning over.</summary>
        public bool TryPlaces(out Bounds plank, out Bounds stars, out Bounds gifts, out bool hasGifts)
        {
            plank = stars = gifts = default;
            hasGifts = false;
            if (_root == null || !_root.gameObject.activeSelf || _stars.Count == 0 || _turn < 1f || Shown < 1f) return false;
            plank = new Bounds(_plank.position, size * _root.lossyScale.x);
            stars = _stars[0].bounds;
            foreach (var one in _stars) stars.Encapsulate(one.bounds);
            foreach (var (sr, _) in _gifts)
            {
                if (sr == null || sr.name != "Gift" || _up < 1f) continue;
                if (hasGifts) gifts.Encapsulate(sr.bounds); else { gifts = sr.bounds; hasGifts = true; }
            }
            return true;
        }

        // ---------- building ----------

        private void Make()
        {
            _root = Root(transform, "Night sign");
            foreach (float side in new[] { -1f, 1f })
            {
                var line = Put(_root, "Rope", _art.Square, rope, 0);
                Shape(line, new Vector2(side * size.x * 0.3f, -hangs * 0.5f), new Vector2(0.06f, hangs * 1.15f), side * -14f);
                _ropes.Add(line);
            }
            _under = Root(_root, "Under");
            _under.localPosition = new Vector3(0f, -hangs - size.y, 0f);
            _plank = Root(_root, "Plank");
            _plank.localPosition = new Vector3(0f, -hangs - size.y / 2f, 0f);
            // A long plank with the same round corners as a short one: two ends and a middle.
            Shape(Put(_plank, "Shadow", _art.Plate, new Color(0f, 0f, 0f, 0.35f), 1), new Vector2(0.06f, -0.1f), size);
            Plank("Edge", new Vector2(0f, -0.045f), boardEdge, 2);
            Plank("Board", Vector2.zero, board, 3);
            foreach (float x in new[] { -1f, 1f })
                foreach (float y in new[] { -1f, 1f })
                    Shape(Put(_plank, "Nail", _art.Disc, ink, 4), new Vector2(x * (size.x / 2f - 0.09f), y * (size.y / 2f - 0.09f)), Vector2.one * 0.055f);
            _night = Text("Night", ink);
            _hoursText = Text("Hours", small);
        }

        private void Plank(string name, Vector2 at, Color colour, int order)
        {
            float end = size.y * 0.5f;      // the plate's corner is a fifth of its half: small on a small plate
            foreach (float side in new[] { -1f, 1f })
                foreach (float half in new[] { -1f, 1f })
                    Shape(Put(_plank, name, _art.Plate, colour, order), at + new Vector2(side * (size.x - end) / 2f, half * (size.y - end) / 2f), Vector2.one * end);
            Shape(Put(_plank, name, _art.Square, colour, order), at, new Vector2(size.x - end, size.y * 0.98f));
            Shape(Put(_plank, name, _art.Square, colour, order), at, new Vector2(size.x * 0.99f, size.y - end));
        }

        // The game's font (TMP Settings, #127).
        private TextMeshPro Text(string name, Color colour)
        {
            var text = new GameObject(name).AddComponent<TextMeshPro>();
            text.transform.SetParent(_plank, worldPositionStays: false);
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.5f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.Center;
            text.color = colour;
            text.sortingLayerID = SortingLayer.NameToID(sortingLayer);
            text.sortingOrder = sortingOrder + 5;
            return text;
        }

        // ---------- writing ----------

        private void Write(int index, bool won)
        {
            _written = index;
            _writtenWon = won;
            var entry = index >= 0 && index < session.Campaign.Nights.Count ? session.Campaign.Nights[index] : null;
            _hours = entry != null && entry.night != null ? session.Campaign.ThresholdsOf(entry.night).Count : session.ThresholdCount;
            _night.text = UiText.Fill(session.Texts.signNight, ("night", (index + 1).ToString()));
            _hoursText.text = UiText.Fill(session.Texts.signHours, ("hours", _hours.ToString()));

            while (_stars.Count < _hours) _stars.Add(Put(_plank, "Hour", _art.Star, star, 5));
            while (_stars.Count > _hours)
            {
                var last = _stars[_stars.Count - 1];
                _stars.RemoveAt(_stars.Count - 1);
                _all.RemoveAll(x => x.sr == last);
                Destroy(last.gameObject);
            }
            for (int i = 0; i < _all.Count; i++) if (_stars.Contains(_all[i].sr)) _all[i] = (_all[i].sr, won ? wonStar : star);
            Gifts(entry, won);
        }

        // What its dawn gives, on strings under the sign. Faint once it's the player's.
        private void Gifts(Definitions.CampaignNight entry, bool won)
        {
            foreach (var (sr, _) in _gifts) if (sr != null) Destroy(sr.gameObject);
            _gifts.Clear();
            if (entry == null) return;
            var gives = new List<Sprite>();
            if (entry.unlocksOnDawn != null && entry.unlocksOnDawn.Sprite != null) gives.Add(entry.unlocksOnDawn.Sprite);
            foreach (var slice in entry.slicesOnDawn) if (slice != null && slice.Sprite != null) gives.Add(slice.Sprite);
            for (int i = 0; i < gives.Count; i++)
            {
                float at = (i - (gives.Count - 1) / 2f) * rewardSize * 1.5f;
                _gifts.Add((Put(_under, "String", _art.Square, rope, 0, false), rope));
                Shape(_gifts[_gifts.Count - 1].sr, new Vector2(at, -0.13f), new Vector2(0.05f, 0.3f));
                var gift = Put(_under, "Gift", gives[i], Color.white, 1, false);
                var own = gives[i].bounds;
                float scale = rewardSize * 1.25f / Mathf.Max(own.size.x, own.size.y);
                // By its middle, whatever its pivot (a slice's is its bottom edge).
                Shape(gift, new Vector2(at, -0.24f - own.size.y * scale / 2f) - (Vector2)own.center * scale, Vector2.one * scale);
                _gifts.Add((gift, new Color(1f, 1f, 1f, won ? 0.35f : 1f)));
            }
        }

        // ---------- every frame ----------

        // It hangs from the roof, so the roof's moves and its landing swing it. Over the door it's nailed.
        private void Swing(float dt)
        {
            float roof = session.Tower.RoofY;
            bool moving = moon != null && moon.Moving && Lifted;
            if (dt > 0f)
            {
                _speed += Mathf.Clamp((roof - _roofWas) / dt, -6f, 6f) * push * dt * (Night % 2 == 0 ? 1f : -1f) * 10f;
                if (_wasMoving && !moving) _speed += landPush;
                _speed += (-_swing * spring - _speed * damping) * dt;
                _swing = Mathf.Clamp(_swing + _speed * dt, -mostDegrees, mostDegrees);
            }
            _roofWas = roof;
            _wasMoving = moving;
        }

        private void Place()
        {
            float up = _up * _up * (3f - 2f * _up), scale = Mathf.Lerp(sizeOverDoor, 1f, up);
            float middle = -hangs - size.y / 2f;       // the plank's middle, from where the ropes are tied
            float centre = session.Tower.CentreX;
            Vector2 door = new Vector2(centre + overDoor.x, overDoor.y - middle * sizeOverDoor), tower = new Vector2(centre, session.Tower.RoofY + 0.05f);
            _root.position = Vector2.Lerp(door, tower, up);
            _root.localScale = Vector3.one * scale;
            _root.localRotation = Quaternion.Euler(0f, 0f, _swing * up);
            _under.localRotation = Quaternion.Euler(0f, 0f, _swing * 0.8f * up);
            float flat = Mathf.Abs(Mathf.Cos(Mathf.Clamp01(_turn) * Mathf.PI));
            _plank.localScale = new Vector3(1f, _turn < 1f ? Mathf.Max(0.06f, flat) : 1f, 1f);

            // Three lines over the door; on the tower the hours are only the stars, and the name has more room.
            float h = size.y, w = size.x;
            Line(_night, Mathf.Lerp(0.20f, 0.13f, up) * h, w * 0.86f, Mathf.Lerp(0.46f, 0.60f, up) * h);
            Line(_hoursText, -0.33f * h, w * 0.86f, 0.25f * h);
            float starSize = Mathf.Min(0.24f * h, w * 0.86f / Mathf.Max(1, _hours)), starY = Mathf.Lerp(-0.12f, -0.28f, up) * h;
            for (int i = 0; i < _stars.Count; i++) Shape(_stars[i], new Vector2((i - (_stars.Count - 1) / 2f) * starSize * 1.12f, starY), Vector2.one * starSize);
        }

        private static void Line(TextMeshPro text, float y, float width, float height)
        {
            text.transform.localPosition = new Vector3(0f, y, 0f);
            text.rectTransform.sizeDelta = new Vector2(width, height);
            text.fontSizeMax = height * 10f;      // a world text's point is a tenth of a unit
        }

        private void Paint(float shown)
        {
            foreach (var (sr, colour) in _all) sr.color = With(colour, colour.a * shown);
            foreach (var line in _ropes) line.color = With(rope, shown * _up);
            foreach (var (sr, colour) in _gifts) if (sr != null) sr.color = With(colour, colour.a * shown * Mathf.Clamp01(_up * 2f - 1f));
            _night.color = With(ink, shown);
            _hoursText.color = With(small, shown * Mathf.Clamp01(1f - _up * 3f));
        }

        // ---------- small things ----------

        private static Color With(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);

        private static Transform Root(Transform parent, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, worldPositionStays: false);
            return root;
        }

        private SpriteRenderer Put(Transform parent, string name, Sprite sprite, Color colour, int order, bool keep = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, worldPositionStays: false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (material != null) sr.sharedMaterial = material;
            sr.sprite = sprite;
            sr.sortingLayerID = SortingLayer.NameToID(sortingLayer);
            sr.sortingOrder = sortingOrder + order;
            if (keep) _all.Add((sr, colour));
            return sr;
        }

        private static void Shape(SpriteRenderer sr, Vector2 at, Vector2 scale, float turn = 0f)
        {
            sr.transform.localPosition = at;
            sr.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, turn);
        }
    }
}
