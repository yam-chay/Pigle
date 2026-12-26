using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Events;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The right side of the night (#170, Yam): the land around the barn, the hill, the wolf on it with his remote, and the tree his wolfbots hang on.
    /// It hears the game's events and shows them; it never changes a thing. His press is a show, except on a night whose wolfbots come in groups:
    /// there WolfSends (RobotSpawner) says when, and he presses for each group.
    /// Painted to the Night frame, behind the barn, like HourStarsView: it stays in the world while the camera comes and goes, and fades with its way.
    /// The hour's moon goes down behind this hill (HourStarsView asks MoonFoot). Places, light and temper: Definitions/WolfHill.asset. The maths:
    /// HillLayout, WolfMind, WolfActor, WolfRig (engine-free).
    /// </summary>
    public sealed class WolfHillView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private CameraDirector director;
        [SerializeField] private Camera cam;
        [Tooltip("Knows which kinds come tonight.")]
        [SerializeField] private RobotSpawner spawner;
        [SerializeField] private WolfHillDefinition definition;
        [Tooltip("Sprite-Unlit-Default, so the night's lights never touch it. Empty = the default.")]
        [SerializeField] private Material material;

        // The default layer. In front of the game's background (-99) and the night map's sky (-98 to -93): the night's own sky, the dawn's sky (-92), this
        // land, the stars and the moon (-90 to -86), the dawn's hills (-85 to -83), then the hill and all on it, the sun (-60), the barn (-50 and up).
        private const int SkyOrder = -93, LandOrder = -91, GlowOrder = -84, WolfBehindOrder = -83, HillOrder = -82, TreeOrder = -80, WolfOrder = -74, LightOrder = -62;
        private const int MostHooks = 5;
        private const float RiseSeconds = 0.9f, RiseFrom = 345f;     // he comes up from behind the hill (his units)

        // Clouds behind the roof: x, y and width in points, and points a second. The first two from 3 floors up, all of them from 5.
        private static readonly Vector4[] Clouds = { new Vector4(552f, 330f, 264f, 1.5f), new Vector4(1500f, 268f, 276f, -1f), new Vector4(520f, 250f, 156f, 2f), new Vector4(1540f, 500f, 204f, 1.5f) };

        private ShapeArt _art;
        private Transform _root;
        private SpriteRenderer _sky, _far, _dawn, _hill, _tree, _light;
        private readonly SpriteRenderer[] _clouds = new SpriteRenderer[4];
        private readonly List<SpriteRenderer> _lamps = new List<SpriteRenderer>(), _glows = new List<SpriteRenderer>();
        private readonly SpriteRenderer[] _bots = new SpriteRenderer[MostHooks], _cables = new SpriteRenderer[MostHooks];
        private WolfView _wolf;
        private WolfMind _mind;
        private float _shown, _up, _lit, _red, _byHand;
        private CameraPose _frame;
        private HillLayout _place;

        private void Awake()
        {
            _art = new ShapeArt();
            if (definition != null) _mind = new WolfMind(Temper());
        }

        // Start, not Awake: the session's bus is created in its Awake.
        private void Start()
        {
            if (session == null || session.Bus == null) return;
            session.Bus.Subscribe<ThrowReleased>(OnThrown);
            session.Bus.Subscribe<RobotLostGrip>(OnKnocked);
            session.Bus.Subscribe<ChainClosed>(OnChainClosed);
            session.Bus.Subscribe<RobotEnteredDangerZone>(OnLine);
            session.Bus.Subscribe<NightPhaseChanged>(OnPhase);
            session.Bus.Subscribe<WolfSends>(OnSends);
            session.NightChanged += OnNightChanged;
            session.DebugWolfPlays += OnPlay;
        }

        private void OnDestroy()
        {
            _wolf?.Dispose();
            _art?.Dispose();
            if (session == null) return;
            session.NightChanged -= OnNightChanged;
            session.DebugWolfPlays -= OnPlay;
            if (session.Bus == null) return;
            session.Bus.Unsubscribe<ThrowReleased>(OnThrown);
            session.Bus.Unsubscribe<RobotLostGrip>(OnKnocked);
            session.Bus.Unsubscribe<ChainClosed>(OnChainClosed);
            session.Bus.Unsubscribe<RobotEnteredDangerZone>(OnLine);
            session.Bus.Unsubscribe<NightPhaseChanged>(OnPhase);
            session.Bus.Unsubscribe<WolfSends>(OnSends);
        }

        // ---------- what he hears ----------

        private void OnThrown(ThrowReleased e) => _mind?.Thrown(e.Chain.Id.Value);
        private void OnKnocked(RobotLostGrip e) { if (!e.Chain.IsNone) _mind?.Knocked(session.ChainDropped(e.Chain)); }
        private void OnChainClosed(ChainClosed e) => _mind?.ChainEnded(e.Chain.Id.Value, e.RobotsDropped);
        private void OnLine(RobotEnteredDangerZone e)
        {
            _mind?.Line();
            if (definition != null) _red = definition.LampSeconds;
        }

        private void OnPhase(NightPhaseChanged e)
        {
            if (e.To == NightPhase.Ended) _mind?.NightOver(session.State.Result == NightResult.Won);
        }

        private void OnSends(WolfSends e)
        {
            _mind?.Sent();
            // The lamps don't wait for his thumb: he may be in the middle of something bigger.
            if (definition != null) _lit = definition.LampSeconds;
        }

        private void OnNightChanged() => _mind?.Reset();

        // From the debug panel, which holds the game still: he moves on real time for as long as the scene takes.
        private void OnPlay(WolfMood mood)
        {
            if (_mind == null) return;
            _mind.Actor.Show(mood);
            _byHand = mood == WolfMood.Runs ? WolfActor.RunSeconds + 1f : 4.5f;
            _up = 1f;
        }

        private WolfTemper Temper() => new WolfTemper
        {
            PressEvery = definition.PressEvery, FirstPress = definition.FirstPress, RageGap = definition.RageGap, GleeGap = definition.GleeGap,
            WinceAt = definition.WinceAt, WorryAt = definition.WorryAt, RageAt = definition.RageAt,
        };

        // ---------- the moon's way ----------

        /// <summary>Where the last hour's moon goes: behind the hill's top (points on the picture), and how many times as big it is by then. False = no hill.</summary>
        public bool MoonFoot(out Vector2 foot, out float grows)
        {
            foot = default; grows = 1f;
            if (!isActiveAndEnabled || definition == null || definition.Hill == null || !Aim()) return false;
            foot = new Vector2(_place.X(definition.MoonFromRight), _place.Crest + definition.MoonUnder);
            grows = definition.MoonGrows;
            return true;
        }

        // Tonight's picture. Read again every frame: the barn can change in the day phase, and the numbers can be tuned in Play mode.
        private bool Aim()
        {
            if (session == null || director == null || cam == null || session.Tower == null || session.Tower.SliceCount < 1) return false;
            _frame = director.PoseOf(CameraFrame.Night);
            float wall = session.Tower.CentreX + session.Tower.Width.Wall / 2f;
            _place = HillLayout.For(_frame, director.HomeX, cam.aspect, wall, definition.CrestFor(session.Tower.SliceCount));
            return true;
        }

        // ---------- drawing ----------

        private void LateUpdate()
        {
            if (definition == null || _mind == null || director == null) return;
            _shown = HillLayout.Shown(_shown, director.Target == CameraFrame.Night, director.Progress);
            if (_shown <= 0.003f || !Aim())
            {
                _up = 0f;
                if (_root != null && _root.gameObject.activeSelf) _root.gameObject.SetActive(false);
                return;
            }
            if (_root == null) Make();
            if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);

            float dt = Time.deltaTime;
            if (_byHand > 0f)
            {
                dt = Time.unscaledDeltaTime;
                _byHand -= dt;
                // A scene that would never end by itself: back to the night, if the night isn't really over.
                if (_byHand <= 0f && !session.State.Ended && (_mind.Actor.Gone || _mind.Actor.Mood == WolfMood.Howls)) { _mind.Actor.Reset(); _up = 0f; }
            }
            _mind.Temper = Temper();
            float since = _mind.Actor.SincePress;
            _mind.Step(dt, session.WallMoving, session.Campaign != null && session.GroupsTonight.on);
            if (_mind.Actor.SincePress < since) _lit = definition.LampSeconds;      // his thumb went down
            _lit = Mathf.Max(0f, _lit - dt);
            _red = Mathf.Max(0f, _red - dt);

            int floors = session.Tower.SliceCount;
            float dawn = flow != null ? flow.Dawn : 0f;
            DrawLand(floors, dawn);
            DrawTree(dawn);
            DrawWolf(floors, dawn, dt);
        }

        private void DrawLand(int floors, float dawn)
        {
            float tall = 2.1f * _frame.Size;     // a little more than the picture, for the camera's shake
            Put(_sky, new Vector2(960f, 540f), new Vector2(tall * cam.aspect, tall), 0f, new Color(1f, 1f, 1f, definition.SkyStrength));
            Put(_far, new Vector2(960f, definition.HorizonFor(floors)), Vector2.one * Unit, 0f, Color.white);
            Put(_hill, new Vector2(1920f, 1080f), new Vector2(_place.StretchX, _place.StretchY) * Unit, 0f, Color.white);
            int clouds = floors < 3 ? 0 : floors < 5 ? 2 : 4;
            for (int i = 0; i < _clouds.Length; i++)
            {
                _clouds[i].enabled = i < clouds && definition.Cloud != null;
                if (!_clouds[i].enabled) continue;
                var c = Clouds[i];
                float x = c.x + Mathf.Sin(Time.time * 0.05f * c.w) * 31f;
                Put(_clouds[i], new Vector2(x, c.y), Vector2.one * (Unit * c.z / Wide(definition.Cloud)), 0f, new Color(1f, 1f, 1f, 0.75f));
            }
            // The sun is the board's and DawnSunView's. Here is only its light coming up behind the hill.
            _dawn.enabled = _light.enabled = dawn > 0f;
            if (dawn <= 0f) return;
            float rise = 1f - (1f - dawn) * (1f - dawn);
            Put(_dawn, new Vector2(_place.X(definition.MoonFromRight), Mathf.Lerp(_place.Crest + 170f, _place.Crest + 20f, rise)),
                Vector2.one * (Unit * 900f / Wide(definition.Glow)), 0f, new Color(1f, 0.86f, 0.55f, dawn));
            var warm = definition.DawnLight;
            Put(_light, new Vector2(960f, 540f), new Vector2(tall * cam.aspect, tall), 0f, new Color(warm.r, warm.g, warm.b, warm.a * dawn));
        }

        private void DrawTree(float dawn)
        {
            float scale = definition.TreeScale, units = scale * Unit;
            var foot = new Vector2(_place.X(definition.TreeFromRight), _place.Ground(definition.TreeFromRight) + 8f);
            float lit = Mathf.Clamp01(Mathf.Max(_lit, _red) / 0.4f);
            var light = Color.Lerp(definition.TreeAtRest, Color.white, Mathf.Max(0.35f * lit, dawn));
            Put(_tree, foot, Vector2.one * units, 0f, light);

            var on = _red > 0f ? definition.LampLine : definition.LampSent;
            for (int i = 0; i < _lamps.Count; i++)
            {
                bool there = i < definition.Lamps.Count;
                _lamps[i].enabled = _glows[i].enabled = there;
                if (!there) continue;
                var at = foot + new Vector2(definition.Lamps[i].x, -definition.Lamps[i].y) * scale;
                Put(_lamps[i], at, Vector2.one * units, 0f, Color.Lerp(definition.LampOff, on, Mathf.Max(0.12f, lit)));
                Put(_glows[i], at, Vector2.one * (Unit * 130f * scale / Wide(definition.Glow)), 0f, new Color(on.r, on.g, on.b, 0.75f * lit));
            }

            var kinds = spawner != null ? spawner.KindsTonight : null;
            for (int i = 0; i < MostHooks; i++)
            {
                bool there = kinds != null && i < kinds.Count && i < definition.Hooks.Count;
                var picture = there ? definition.PictureOf(kinds[i].Id) : null;
                _bots[i].enabled = _cables[i].enabled = picture != null;
                if (picture == null) continue;
                var hook = definition.Hooks[i];
                var top = foot + new Vector2(hook.x, -hook.y) * scale;
                // They hang and sway a little, each in its own time; when he presses, a shiver.
                float turn = (Mathf.Sin(Time.time * 0.9f + i * 1.9f) * 2.2f + Mathf.Sin(Time.time * 21f + i) * 4f * Mathf.Clamp01(_lit - definition.LampSeconds + 0.6f)) * Mathf.Deg2Rad;
                float cable = hook.z * scale;
                var end = top + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * cable;
                Put(_cables[i], (top + end) / 2f, new Vector2(3f, cable + 6f) * Unit, turn * Mathf.Rad2Deg, new Color(0.16f, 0.13f, 0.2f));
                if (_bots[i].sprite != picture) _bots[i].sprite = picture;
                float size = i == 0 ? definition.LeadSize : definition.GuestSize;
                Put(_bots[i], end, Vector2.one * (Unit * size), turn * Mathf.Rad2Deg, Color.Lerp(light, Color.white, 0.3f));
            }
        }

        private void DrawWolf(int floors, float dawn, float dt)
        {
            var actor = _mind.Actor;
            bool there = !session.DebugHideWolf && definition.WolfSheet != null && !actor.Gone;
            if (_wolf == null && there) _wolf = new WolfView(_root, definition.WolfSheet, material);
            _wolf?.Show(there);
            if (!there) return;
            // He comes up once the picture has arrived.
            if (_shown >= 0.999f || _up > 0f) _up = Mathf.Min(1f, _up + dt / RiseSeconds);
            float down = (1f - _up) * (1f - _up);
            float unit = definition.WolfScaleFor(floors) * (1f + 0.12f * actor.Now.Light) * Unit;
            var feet = World(new Vector2(_place.X(definition.WolfFromRight), _place.Ground(definition.WolfFromRight) + 5f));
            feet.y -= down * RiseFrom * unit;
            var light = Color.Lerp(definition.WolfAtRest, Color.white, Mathf.Max(0.87f * actor.Now.Light, 0.8f * dawn));
            _wolf.Draw(actor, feet, unit, light, _shown, _up < 1f || actor.Behind ? WolfBehindOrder : WolfOrder);
        }

        // ---------- pieces ----------

        private void Make()
        {
            _root = new GameObject("Hill").transform;
            _root.SetParent(transform, worldPositionStays: false);
            Color bottom = definition.SkyBottom, top = definition.SkyTop;
            _sky = Piece("Sky", _art.MakeColour(64, (x, y) => Color.Lerp(bottom, top, (y + 1f) / 2f)), SkyOrder, 0f);
            for (int i = 0; i < _clouds.Length; i++) _clouds[i] = Piece("Cloud", definition.Cloud, LandOrder, 0.1f);
            _far = Piece("Far land", definition.FarLand, LandOrder, 0f);      // the nearer to the camera, in front of the clouds
            _dawn = Piece("Dawn", definition.Glow, GlowOrder, 0f);
            _hill = Piece("Hill", definition.Hill, HillOrder, 0f);
            _tree = Piece("Tree", definition.Tree, TreeOrder, 0f);
            for (int i = 0; i < definition.Lamps.Count; i++)
            {
                _glows.Add(Piece("Lamp's light", definition.Glow, TreeOrder + 1, 0f));
                _lamps.Add(Piece("Lamp", definition.Lamp, TreeOrder + 2, 0f));
            }
            for (int i = 0; i < MostHooks; i++)
            {
                _cables[i] = Piece("Cable", _art.Square, TreeOrder + 3, 0f);
                _bots[i] = Piece("Wolfbot", null, TreeOrder + 4, -0.01f * i);
            }
            _light = Piece("Dawn's light", _art.Square, LightOrder, 0f);
        }

        private SpriteRenderer Piece(string name, Sprite sprite, int order, float z)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, worldPositionStays: false);
            go.transform.localPosition = new Vector3(0f, 0f, z);
            var look = go.AddComponent<SpriteRenderer>();
            if (material != null) look.sharedMaterial = material;
            look.sprite = sprite;
            look.sortingOrder = order;
            return look;
        }

        /// <summary>One point of the picture, in the world.</summary>
        private float Unit => 2f * _frame.Size / StarPlaces.Height;
        private static float Wide(Sprite sprite) => sprite != null ? Mathf.Max(0.01f, sprite.bounds.size.x) : 1f;

        private Vector2 World(Vector2 point)
        {
            var (x, y) = NightSkyLayout.World(point.x, point.y, _frame, director.HomeX, cam.aspect);
            return new Vector2(x, y);
        }

        private void Put(SpriteRenderer look, Vector2 point, Vector2 scale, float degrees, Color colour)
        {
            var at = World(point);
            look.transform.SetPositionAndRotation(new Vector3(at.x, at.y, look.transform.position.z), Quaternion.Euler(0f, 0f, degrees));
            look.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            colour.a *= _shown;
            look.color = colour;
        }
    }
}
