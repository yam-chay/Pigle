using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Events;
using Piglings.Runtime;
using Piglings.Simulation;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Piglings.Presentation
{
    /// <summary>
    /// The night's lighting (#92, option B of the #81 spike): two global lights (the world, the actors) and four lights
    /// (moon, pig's hole, yard fire, danger line), all valued from the NightLightingDefinition — plus one floor line light
    /// per built slice (Yam, 2026-12-22: the danger line's glow "on all the lines"), by default exactly the danger line's light (Match Danger Line).
    ///
    /// What it does NOT do, unlike the spike: touch any sprite. The relief comes from generated normal maps attached to
    /// the art as `_NormalMap` secondary textures (Piglings ▸ Lighting ▸ Generate normal maps), so every sprite that uses
    /// that art, spawned or swapped at any time, gets it with the default Sprite-Lit material. The only per-frame work is
    /// these lights: their blend between night, dawn and day, and following what they belong to (the tower grows, the
    /// camera moves).
    ///
    /// Night → dawn starts at DawnReached and takes Dawn Seconds, so the dawn sweep plays in dawn colours; dawn → day is
    /// the flow's Daylight (the descent to the barn). Without a flow (a scene with no campaign) it stays night / dawn.
    /// Colours, intensities, radii, offsets, the danger line's falloff and the dawn timing are re-read from the asset every
    /// frame, so tuning them in Play mode shows at once. Normal Map Distance, Normal Map Quality, the danger line's size and
    /// the target sorting layers are written into the scene by Piglings ▸ Lighting ▸ 3 — run it again after changing them.
    ///
    /// Floor lines: the tower is built at runtime (TowerBuilder, one slice per floor, 2–4 today), so step 3 can't place
    /// them. It adds one inactive template light; here it is cloned once per slice and put on that slice's bottom trim,
    /// from the TowerBuilder's own layout — only when the tower's slice count or height changes, never by scanning the
    /// scene. Their colour and strength are re-read every frame like the other lights; their height on the trim is
    /// applied when the tower is (re)built.
    /// Presentation only: it reads the night and the flow, it never changes them.
    /// </summary>
    public sealed class NightLighting : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [Tooltip("The campaign flow: its Daylight takes the lights to day in the barn. Empty = always night (then dawn).")]
        [SerializeField] private NightFlow flow;
        [SerializeField] private NightLightingDefinition definition;

        [Tooltip("Off = the unlit 'Before' look (white global lights at 1, the four lights and the floor lines off) — for Before/After captures.")]
        [SerializeField] private bool lightingOn = true;

        [Header("Global lights (one per sorting layer set: Light2D ▸ Target Sorting Layers must not overlap)")]
        [Tooltip("The scene's global light, targeting every sorting layer except the actors'.")]
        [SerializeField] private Light2D worldGlobal;
        [Tooltip("A second global light targeting only the actors' sorting layers (the definition's Actor Layers). Optional.")]
        [SerializeField] private Light2D actorsGlobal;

        [Header("The four lights and what they follow")]
        [SerializeField] private Light2D moon;
        [SerializeField] private Light2D pigHole;
        [SerializeField] private Light2D yardFire;
        [SerializeField] private Light2D dangerLine;
        [Tooltip("The moon and the yard fire stay put on screen: they follow the camera (plus their offsets).")]
        [SerializeField] private Transform cameraTransform;
        [Tooltip("The pig's hole (HoleMask): moves up as the tower grows.")]
        [SerializeField] private Transform pigHoleTarget;
        [Tooltip("The danger line (DangerLine).")]
        [SerializeField] private Transform dangerLineTarget;

        [Tooltip("An UNLIT sprite material for the big combo's full-screen flash (step 3 sets Sprite-Unlit-Default). Empty = no screen flash.")]
        [SerializeField] private Material screenFlashMaterial;
        [Tooltip("The robot spawner: a climbing robot past the danger line lights it, and the highest one quiets the combo flash. Empty = no warning.")]
        [SerializeField] private RobotSpawner spawner;

        [Tooltip("The night map's picture (#125): how quiet the barn's own lights get under the moon. Empty = as in the night.")]
        [SerializeField] private NightSkyDefinition sky;

        [Header("Floor lines (one per built slice)")]
        [Tooltip("The night's tower: says how many slices there are and where their bottom edges sit.")]
        [SerializeField] private TowerBuilder tower;
        [Tooltip("An inactive Freeform Light2D (shape, layers, normal map set by step 3), cloned once per slice. Empty = no floor lines.")]
        [SerializeField] private Light2D floorLineTemplate;

        // #128: the wall shadows and the robots' angry face. Made here so there is nothing new to wire; no light changes.
        private PolishArt _polish;
        private WallShadows _shadows;

        private readonly List<Light2D> _floorLines = new List<Light2D>();
        private int _linesForSlices = -1;   // the tower shape the floor lines were placed for
        private float _linesForTop = float.NaN;
        private int _linesForWidth = -1;   // hold columns more than the narrow barn (#129)
        private float _dangerGrow;         // the danger line's shape was written this much longer (0 = the scene's own)
        private Vector2 _linesShape = new Vector2(float.NaN, float.NaN);   // the rectangle the clones were given last

        private float _dawnAt = -1f;   // Time.time of DawnReached; -1 = not yet
        private float _flashAt = float.NegativeInfinity;   // unscaled time of the last combo flash (plays through hit-stop)
        private SpriteRenderer _screenFlash;   // the big combo's full-screen overlay, made once in Start
        private Camera _camera;
        private float _night = 1f, _day;   // this frame's weights, for the chain-end strength
        private DangerZoneView _lineView;  // the danger line's own picture, on the object its light follows
        private float _lineLit;            // the danger line's switch: 0 = off, 1 = lit (#143)
        private float _flareAt = float.NegativeInfinity;   // unscaled time the last line bonus paid
        private float _flareShare, _flareX;
        private float _warning;   // the danger warning this frame, 0..1: the danger warning wins over a combo flash

        // #110: the combo flash plays once, when a chain closes, if it knocked enough wolfbots loose (Yam, 2026-12-24). The
        // impact wave starts where that chain's LAST wolfbot was knocked loose: remembered per chain at the knock, because
        // by the close every one of its robots is gone. Positions come from the spawner (RobotLostGrip carries an id) —
        // same pattern as ScorePopupSpawner. A bomb's victim is remembered too: its wave would start on the bomb's ring.
        private readonly Dictionary<GameId, Transform> _robots = new Dictionary<GameId, Transform>();
        private readonly Dictionary<GameId, LastKnock> _lastKnock = new Dictionary<GameId, LastKnock>();   // by chain id
        private Vector3 _waveAt;
        private bool _hasWaveAt;
        private bool _waveSkipped;
        private float _waveDelay;
        private float _ramp, _growth = 1f;               // this pulse's size (NightLightBlend.ComboCloseRamp / Growth)
        private float _prevRamp, _prevGrowth = 1f;       // a bigger chain inside the gap blends in from these
        private float _sizeAt = float.NegativeInfinity;  // unscaled time a bigger chain took over; -inf = no blend

        private readonly struct LastKnock
        {
            public readonly Vector3 At; public readonly bool HasAt; public readonly bool ByBomb;
            public LastKnock(Vector3 at, bool hasAt, bool byBomb) { At = at; HasAt = hasAt; ByBomb = byBomb; }
        }

        private readonly ChainExits _exits = new ChainExits();   // when and where each open chain leaves the screen
        private readonly List<ChainBody> _bodies = new List<ChainBody>();   // every stone and ball falling in a chain now
        private readonly List<GameId> _shown = new List<GameId>();          // open chains that already had their fountain
        private float _fountainGlowAt = float.NegativeInfinity;             // unscaled time of the last glow at an exit

        private readonly struct ChainBody
        {
            public readonly GameId Id; public readonly ChainId Chain; public readonly Transform At;
            public ChainBody(GameId id, ChainId chain, Transform at) { Id = id; Chain = chain; At = at; }
        }

        private ChainEndFountain _fountain;                      // made once in Start; null = no unlit material

        private SpriteRenderer _edge;  // made once in Start, hidden until a combo
        private Texture2D _edgeTexture;
        private Sprite _edgeSprite;
        private Vector4 _edgeKey = new Vector4(float.NaN, 0f, 0f, 0f);   // inner, shape, softness, aspect it was drawn with
        private MeshRenderer _wave;    // the ring: a mesh, so its line can go from thick to thin as it spreads
        private Mesh _waveMesh;
        private Vector3[] _waveVertices;
        private Color[] _waveColours;
        private SpriteRenderer _waveSprite;   // the Sprite fallback: one of a few ring textures, thick to thin
        private readonly List<Texture2D> _ringTextures = new List<Texture2D>();
        private readonly List<Sprite> _ringSprites = new List<Sprite>();
        private float[] _ringShares;          // the width shares the ring textures were drawn for
        private float _ringSoftness = float.NaN;
        private const int RingSegments = 64;   // smooth at the ring's biggest size on screen; not a tuning value

        public bool LightingOn { get => lightingOn; set => lightingOn = value; }

        // Start, not Awake: NightSession creates the bus in its Awake.
        private void Start()
        {
            MakePolish();
            MakeScreenFlash();
            MakeComboSprites();
            if (dangerLineTarget != null) dangerLineTarget.TryGetComponent(out _lineView);
            if (session == null) return;
            session.Bus.Subscribe<LineBonusPaid>(OnLineBonus);
            session.StoneLaunched += OnStoneLaunched;
            session.Bus.Subscribe<DawnReached>(OnDawn);
            session.Bus.Subscribe<ChainBodyLeft>(OnChainBodyLeft);
            session.Bus.Subscribe<ChainClosed>(OnChainClosed);
            session.Bus.Subscribe<RobotRemoved>(OnRobotRemoved);
            session.Bus.Subscribe<RobotLostGrip>(OnLostGrip);
        }

        private void OnEnable() { if (spawner != null) spawner.Spawned += OnSpawned; }
        private void OnDisable() { if (spawner != null) spawner.Spawned -= OnSpawned; }

        private void OnDestroy()
        {
            // Textures and sprites made here must be freed here (the renderers go with this object).
            DestroyEdgeTexture();
            if (_waveMesh != null) Destroy(_waveMesh);
            DestroyRingTextures();
            _fountain?.Dispose();
            if (session != null) session.StoneLaunched -= OnStoneLaunched;
            DisposePolish();
            if (session == null || session.Bus == null) return;
            session.Bus.Unsubscribe<DawnReached>(OnDawn);
            session.Bus.Unsubscribe<LineBonusPaid>(OnLineBonus);
            session.Bus.Unsubscribe<ChainBodyLeft>(OnChainBodyLeft);
            session.Bus.Unsubscribe<ChainClosed>(OnChainClosed);
            session.Bus.Unsubscribe<RobotRemoved>(OnRobotRemoved);
            session.Bus.Unsubscribe<RobotLostGrip>(OnLostGrip);
        }

        private void OnSpawned(RobotController robot) => _robots[robot.Id] = robot.transform;

        private void OnLineBonus(LineBonusPaid e)
        {
            if (definition == null || !NightLightBlend.ComboPulseAllowed(Time.unscaledTime, _flareAt, definition.LineFlareMinGap)) return;
            _flareAt = Time.unscaledTime;
            _flareShare = e.Share;
            _flareX = e.X;
        }

        private void OnRobotRemoved(RobotRemoved e) => _robots.Remove(e.Robot);

        // Every knock in a chain overwrites the last: at the close this is the chain's last wolfbot.
        private void OnLostGrip(RobotLostGrip e)
        {
            if (e.Chain.IsNone) return;
            bool hasAt = _robots.TryGetValue(e.Robot, out var robot) && robot != null;
            _lastKnock[e.Chain.Id] = new LastKnock(hasAt ? robot.position : Vector3.zero, hasAt, e.Cause.Kind == CauseKind.Peg);
            if (hasAt) Follow(e.Robot, e.Chain, robot);
        }

        private float ScreenBottom => cameraTransform.position.y - _camera.orthographicSize;

        private void OnStoneLaunched(Throwable stone) => Follow(stone.Id, stone.Chain, stone.transform);

        // A stone or ball joins its chain. The radius comes from its own collider, so "out of the screen" fits any size.
        private void Follow(GameId id, ChainId chain, Transform body)
        {
            float radius = body.TryGetComponent(out CircleCollider2D circle) ? circle.radius * Mathf.Abs(body.lossyScale.x) : 0f;
            _exits.Join(chain, id, radius);
            _bodies.Add(new ChainBody(id, chain, body));
        }

        private void OnChainBodyLeft(ChainBodyLeft e)
        {
            for (int i = _bodies.Count - 1; i >= 0; i--) if (_bodies[i].Id == e.Body) _bodies.RemoveAt(i);
            if (_camera != null) _exits.Note(e, ScreenBottom);
        }

        // Yam, 2026-12-25: exactly when the chain's last link leaves the screen. ChainClosed is too late: it waits for the
        // ground, below the picture. Only the bodies falling right now are read (positions, no physics).
        private void WatchExits()
        {
            if (_camera == null || _bodies.Count == 0) return;
            float bottom = ScreenBottom;
            foreach (var b in _bodies)
            {
                if (b.At == null) continue;
                var p = b.At.position;
                _exits.See(b.Chain, b.Id, p.x, p.y, bottom);
            }
            foreach (var b in _bodies)
                if (_exits.Gone(b.Chain, out float x)) ShowFountain(b.Chain, x);
        }

        // Once per chain. A chain still too small isn't marked: a wolfbot it hits below the edge can still take it there.
        private void ShowFountain(ChainId chain, float exitX)
        {
            if (_fountain == null || !definition.ComboFlashOn || !definition.HasFountain || _shown.Contains(chain.Id)) return;
            int robots = LookOf(session.ChainSizeOf(chain));
            float ramp = NightLightBlend.ComboCloseRamp(robots, definition.ComboMilestones, definition.ComboCloseRisePower);
            if (ramp < 0f) return;
            _shown.Add(chain.Id);
            float growth = NightLightBlend.ComboCloseGrowth(robots, definition.ComboMilestones, definition.ComboCloseGrowthCap,
                definition.ComboCloseGrowthRobots);
            // Every big chain gets its pieces; the glow under them is a light, so it keeps the photosensitivity gap.
            bool glow = NightLightBlend.ComboPulseAllowed(Time.unscaledTime, _fountainGlowAt, definition.ComboPulseMinGap);
            if (glow) _fountainGlowAt = Time.unscaledTime;
            LaunchFountain(exitX, robots, ramp, growth, glow);
        }

        // How big it is for this night (#185), as the count of wolfbots the look was tuned by.
        private int LookOf(ChainSize size) => ComboMilestones.For(size, definition.ComboMilestones);

        // The chain is over: one flash, sized by how big the chain is for this night — nothing for an ordinary one, gentle
        // at a good one, big at a big one, then slowly a little more, capped. Like the chain-close camera shake: it scales with the chain, it never strobes mid-chain.
        private void OnChainClosed(ChainClosed e)
        {
            bool known = _lastKnock.TryGetValue(e.Chain.Id, out var last);
            _lastKnock.Remove(e.Chain.Id);
            // Normally the fountain has already burst (WatchExits). Not yet when the last link ended on screen, or fell from
            // the screen to the ground within one frame, or the chain is the F2 panel's.
            if (definition != null && _exits.Gone(e.Chain, out float exitX)) ShowFountain(e.Chain, exitX);
            _exits.Forget(e.Chain);
            _shown.Remove(e.Chain.Id);
            if (definition == null || !definition.ComboFlashOn) return;
            var milestones = definition.ComboMilestones;
            var size = session.ChainSizeOf(e.Chain);
            int robots = LookOf(size);
            float ramp = NightLightBlend.ComboCloseRamp(robots, milestones, definition.ComboCloseRisePower);
            if (ramp < 0f) return;
            float growth = NightLightBlend.ComboCloseGrowth(robots, milestones, definition.ComboCloseGrowthCap,
                definition.ComboCloseGrowthRobots);
            // Photosensitivity (#110): never more than 3 pulses a second. A chain closing inside the gap starts nothing new;
            // if it is bigger it takes over the running pulse without restarting it (blended over Combo Tier Blend Seconds).
            bool newPulse = NightLightBlend.ComboPulseAllowed(Time.unscaledTime, _flashAt, definition.ComboPulseMinGap);
            // For Yam's "did I reach it?" (#110): in the editor and Development builds, every chain big enough says so.
            if (Debug.isDebugBuild)
                Debug.Log($"[Combo] {size.Step}: a chain of {e.RobotsDropped} for {size.Worth} points, big is {size.Big} ({definition.ChainEndStyle}): danger warning {_warning:P0}, " +
                          $"edge glow and fountain at {ChainEndStrength(_night, _day):P0}{(newPulse ? "" : ", inside the pulse gap")}.");
            if (!newPulse)
            {
                if (ramp + growth <= _ramp + _growth) return;
                _prevRamp = CurrentRamp(); _prevGrowth = CurrentGrowth();
                _ramp = ramp; _growth = growth;
                _sizeAt = Time.unscaledTime;
                return;
            }
            _flashAt = Time.unscaledTime;
            _ramp = _prevRamp = ramp;
            _growth = _prevGrowth = growth;
            _sizeAt = float.NegativeInfinity;
            _hasWaveAt = known && last.HasAt;
            _waveAt = last.At;
            _waveSkipped = false;
            _waveDelay = 0f;
            if (known && last.ByBomb)
            {
                if (definition.ComboWaveWhenBombCaused == ComboWaveBombRule.Skip) _waveSkipped = true;
                else if (definition.ComboWaveWhenBombCaused == ComboWaveBombRule.Delay) _waveDelay = definition.ComboWaveBombDelay;
            }
        }

        // From where the chain's last body fell out, on the screen's bottom edge, kept inside the picture's sides.
        private void LaunchFountain(float exitX, int robots, float ramp, float growth, bool withGlow)
        {
            float halfHeight = _camera.orthographicSize, halfWidth = halfHeight * _camera.aspect * 0.97f, middle = cameraTransform.position.x;
            var at = new Vector2(Mathf.Clamp(exitX, middle - halfWidth, middle + halfWidth), ScreenBottom);
            _fountain.Launch(at, halfHeight * 2f, robots, ramp, growth, Time.unscaledTime, withGlow);
        }

        private float ChainEndStrength(float night, float day) =>
            NightLightBlend.ChainEndStrength(night, day, _warning, definition.ChainEndDangerDimming, definition.ChainEndAtDawn);

        private float SizeBlend() => NightLightBlend.TierBlend(Time.unscaledTime - _sizeAt, definition.ComboTierBlendSeconds);
        private float CurrentRamp() => Mathf.Lerp(_prevRamp, _ramp, SizeBlend());
        private float CurrentGrowth() => Mathf.Lerp(_prevGrowth, _growth, SizeBlend());

        // A list's value at this pulse's size (first entry = the first milestone, last entry = the top one). It takes the
        // list itself: this runs every frame, and passing a method here would allocate each time.
        private float Sized(float[] ends, bool grows = true, float missing = 0f) =>
            NightLightBlend.SizedEnds(ends, CurrentRamp(), grows ? CurrentGrowth() : 1f, missing);

        // One camera-sized white sprite, child of this object, unlit so the night never dims it; hidden until a big combo.
        private void MakeScreenFlash()
        {
            if (screenFlashMaterial == null || cameraTransform == null || !cameraTransform.TryGetComponent(out _camera)) return;
            var go = new GameObject("Combo screen flash");
            go.transform.SetParent(transform, false);
            _screenFlash = go.AddComponent<SpriteRenderer>();
            var white = Texture2D.whiteTexture;
            _screenFlash.sprite = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), new Vector2(0.5f, 0.5f), white.width);
            _screenFlash.sharedMaterial = screenFlashMaterial;
            if (definition != null)
            {
                _screenFlash.sortingLayerName = definition.ComboScreenFlashLayer;
                _screenFlash.sortingOrder = definition.ComboScreenFlashOrder;
            }
            _screenFlash.enabled = false;
        }

        private void ApplyScreenFlash(float alpha)
        {
            if (_screenFlash == null) return;
            bool on = alpha > 0.001f;
            if (_screenFlash.enabled != on) _screenFlash.enabled = on;
            if (!on) return;
            var c = definition.ComboScreenFlashColour; c.a = Mathf.Clamp01(alpha);
            _screenFlash.color = c;
            // Follow and fill the camera (it moves and can zoom); a 1-unit sprite scaled to the view.
            float h = _camera.orthographicSize * 2f;
            var p = cameraTransform.position;
            _screenFlash.transform.position = new Vector3(p.x, p.y, 0f);
            _screenFlash.transform.localScale = new Vector3(h * _camera.aspect * 1.05f, h * 1.05f, 1f);
        }

        // The subtle styles' two overlays (#110), made here and not at the first combo, so the hit moment never pays for
        // them (WebGL). Drawn at runtime (a cloud session can't add art assets), on the same UNLIT material as the screen
        // flash, so the night never dims them. No material = no edge glow and no ring (the world boost and the floor lines
        // still pulse).
        private void MakeComboSprites()
        {
            if (screenFlashMaterial == null || _camera == null || definition == null) return;
            var go = new GameObject("Combo edge glow");
            go.transform.SetParent(transform, false);
            _edge = go.AddComponent<SpriteRenderer>();
            _edge.sharedMaterial = screenFlashMaterial;
            _edge.sortingLayerName = definition.ComboScreenFlashLayer;
            _edge.sortingOrder = definition.ComboEdgeOrder;
            _edge.enabled = false;
            DrawEdgeIfChanged();
            MakeRing();
            _fountain = new ChainEndFountain(definition, transform, screenFlashMaterial);
        }

        // The edge texture depends on its shape values and the screen's aspect (the band is equally thick on every side),
        // so it is redrawn only when one of them changes: tuning in Play mode or a window resize, never per frame.
        private void DrawEdgeIfChanged()
        {
            var key = new Vector4(1f - definition.ChainEndEdgeBand, definition.ComboEdgeShape, definition.ComboEdgeSoftness, _camera.aspect);
            if (key == _edgeKey) return;
            _edgeKey = key;
            DestroyEdgeTexture();
            const int size = 128;
            _edgeTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Combo edge glow (runtime)",
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                float a = NightLightBlend.EdgeGlow(u, v, key.w, key.x, key.y, key.z);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
            }
            _edgeTexture.SetPixels32(pixels);
            _edgeTexture.Apply(false, true);   // no longer readable: frees the CPU copy (the FullRect sprite doesn't need it)
            _edgeSprite = Sprite.Create(_edgeTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            _edge.sprite = _edgeSprite;
        }

        private void DestroyEdgeTexture()
        {
            if (_edgeSprite != null) Destroy(_edgeSprite);
            if (_edgeTexture != null) Destroy(_edgeTexture);
            _edgeSprite = null; _edgeTexture = null;
        }

        // The edge glow: transparent in the middle, warm at the edges. alpha 0 = hidden; scale above 1 = the glow sits past
        // the screen's edges (open), 1 = closed in.
        private void ApplyEdge(float alpha, float scale)
        {
            if (_edge == null) return;
            bool on = alpha > 0.001f;
            if (_edge.enabled != on) _edge.enabled = on;
            if (!on) return;
            DrawEdgeIfChanged();
            var c = definition.ComboEdgeColour; c.a = Mathf.Clamp01(alpha);
            _edge.color = c;
            float h = _camera.orthographicSize * 2f;
            var p = cameraTransform.position;
            _edge.transform.position = new Vector3(p.x, p.y, 0f);
            _edge.transform.localScale = new Vector3(h * _camera.aspect * scale, h * scale, 1f);
        }

        // The ring is a mesh of four circles of vertices: transparent → full → full → transparent, so the line has soft
        // edges at any width and the middle is empty (never a filled burst). Its triangles are fixed; its vertices move.
        private void MakeRing()
        {
            var go = new GameObject("Combo impact wave");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _waveMesh = new Mesh { name = "Combo impact wave (runtime)" };
            _wave = go.AddComponent<MeshRenderer>();
            _wave.sharedMaterial = screenFlashMaterial;
            _wave.sortingLayerName = definition.ComboScreenFlashLayer;
            _wave.sortingOrder = definition.ComboWaveOrder;
            // The sprite shaders read per-renderer data that only a SpriteRenderer fills: the texture, its colour
            // (_RendererColor / unity_SpriteColor) and its flip (_Flip / unity_SpriteProps). Left empty, a mesh could draw
            // black or not at all, so give it neutral values: a white texture, white colour, no flip. The ring's colour
            // and alpha come from its vertex colours. If it still doesn't show, Combo Wave Renderer = Sprite.
            var block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex", Texture2D.whiteTexture);
            block.SetColor("_RendererColor", Color.white);
            block.SetColor("unity_SpriteColor", Color.white);
            block.SetVector("_Flip", new Vector4(1f, 1f, 0f, 0f));
            block.SetVector("unity_SpriteProps", new Vector4(1f, 1f, 0f, 0f));
            _wave.SetPropertyBlock(block);
            _wave.enabled = false;

            var spriteGo = new GameObject("Combo impact wave (sprite fallback)");
            spriteGo.transform.SetParent(transform, false);
            _waveSprite = spriteGo.AddComponent<SpriteRenderer>();
            _waveSprite.sharedMaterial = screenFlashMaterial;
            _waveSprite.sortingLayerName = definition.ComboScreenFlashLayer;
            _waveSprite.sortingOrder = definition.ComboWaveOrder;
            _waveSprite.enabled = false;
            if (definition.ComboWaveRenderer == ComboWaveRenderer.Sprite) DrawRingTexturesIfChanged();

            int n = RingSegments;
            _waveVertices = new Vector3[n * 4];
            _waveColours = new Color[n * 4];
            var uvs = new Vector2[n * 4];
            for (int i = 0; i < uvs.Length; i++) uvs[i] = new Vector2(0.5f, 0.5f);
            var triangles = new int[n * 3 * 6];
            int t = 0;
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                for (int band = 0; band < 3; band++)   // three strips between the four circles
                {
                    int a = band * n + i, b = band * n + next, c = (band + 1) * n + i, d = (band + 1) * n + next;
                    triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                    triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
                }
            }
            _waveMesh.vertices = _waveVertices;
            _waveMesh.uv = uvs;
            _waveMesh.colors = _waveColours;
            _waveMesh.triangles = triangles;
            _waveMesh.MarkDynamic();
        }

        // The impact wave at the last knocked wolfbot: radius and line width in world units.
        private void ApplyWave(float alpha, float radius, float width)
        {
            bool on = alpha > 0.001f && radius > 0f && width > 0f;
            bool sprite = definition.ComboWaveRenderer == ComboWaveRenderer.Sprite;
            if (_waveSprite != null && !(on && sprite) && _waveSprite.enabled) _waveSprite.enabled = false;
            if (_wave != null && !(on && !sprite) && _wave.enabled) _wave.enabled = false;
            if (!on) return;
            if (sprite) ApplyWaveSprite(alpha, radius, width);
            else ApplyWaveMesh(alpha, radius, width);
        }

        private void ApplyWaveMesh(float alpha, float radius, float width)
        {
            if (_wave == null) return;
            if (!_wave.enabled) _wave.enabled = true;
            var ring = NightLightBlend.Ring(radius, width, definition.ComboWaveSoftness);
            var full = definition.ComboWaveColour; full.a = Mathf.Clamp01(alpha);
            var clear = full; clear.a = 0f;
            int n = RingSegments;
            for (int i = 0; i < n; i++)
            {
                float angle = i * (2f * Mathf.PI / n);
                var dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                _waveVertices[i] = dir * ring.InnerFade;          _waveColours[i] = clear;
                _waveVertices[n + i] = dir * ring.Inner;          _waveColours[n + i] = full;
                _waveVertices[2 * n + i] = dir * ring.Outer;      _waveColours[2 * n + i] = full;
                _waveVertices[3 * n + i] = dir * ring.OuterFade;  _waveColours[3 * n + i] = clear;
            }
            _waveMesh.vertices = _waveVertices;
            _waveMesh.colors = _waveColours;
            _waveMesh.RecalculateBounds();
            _wave.transform.position = new Vector3(_waveAt.x, _waveAt.y, 0f);
        }

        // The fallback: the ring texture whose width (as a share of the radius) is closest to now, scaled to the radius.
        private void ApplyWaveSprite(float alpha, float radius, float width)
        {
            if (_waveSprite == null) return;
            DrawRingTexturesIfChanged();   // only does work when switched to Sprite in Play mode or the widths were tuned
            int k = NightLightBlend.ClosestWidth(_ringShares, width / radius);
            if (k < 0) { if (_waveSprite.enabled) _waveSprite.enabled = false; return; }
            if (_waveSprite.sprite != _ringSprites[k]) _waveSprite.sprite = _ringSprites[k];
            if (!_waveSprite.enabled) _waveSprite.enabled = true;
            var c = definition.ComboWaveColour; c.a = Mathf.Clamp01(alpha);
            _waveSprite.color = c;
            // The texture's ring sits at SpriteRingRadius of its half-size; a 1-unit sprite has a half-size of 0.5.
            float textureRadius = NightLightBlend.SpriteRingRadius(_ringShares[k], definition.ComboWaveSoftness);
            _waveSprite.transform.position = new Vector3(_waveAt.x, _waveAt.y, 0f);
            _waveSprite.transform.localScale = Vector3.one * (2f * radius / textureRadius);
        }

        private void DrawRingTexturesIfChanged()
        {
            var shares = definition.ComboWaveSpriteWidths;
            float soft = definition.ComboWaveSoftness;
            if (_ringShares != null && shares != null && soft == _ringSoftness && SameValues(_ringShares, shares)) return;
            DestroyRingTextures();
            _ringSoftness = soft;
            _ringShares = shares != null ? (float[])shares.Clone() : new float[0];
            const int size = 256;
            foreach (float share in _ringShares)
            {
                float r = NightLightBlend.SpriteRingRadius(share, soft);
                var edges = NightLightBlend.Ring(r, Mathf.Max(0f, share) * r, soft);
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Combo wave ring (runtime)",
                };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    float a = NightLightBlend.RingAlphaAt(Mathf.Sqrt(u * u + v * v), edges);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
                tex.SetPixels32(pixels);
                tex.Apply(false, true);
                _ringTextures.Add(tex);
                _ringSprites.Add(Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect));
            }
        }

        private static bool SameValues(float[] a, float[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private void DestroyRingTextures()
        {
            foreach (var sp in _ringSprites) if (sp != null) Destroy(sp);
            foreach (var t in _ringTextures) if (t != null) Destroy(t);
            _ringSprites.Clear();
            _ringTextures.Clear();
            _ringShares = null;
            if (_waveSprite != null) _waveSprite.sprite = null;
        }

        private void OnDawn(DawnReached e) { if (_dawnAt < 0f) _dawnAt = Time.time; }

        private void LateUpdate()
        {
            if (definition == null) return;
            _shadows?.Update();

            if (!lightingOn)
            {
                SetGlobal(worldGlobal, Color.white, 1f);
                SetGlobal(actorsGlobal, Color.white, 1f);
                SetActive(false);
                if (_lineView != null) _lineView.Release();
                ApplyScreenFlash(0f);
                ApplyEdge(0f, 1f);
                ApplyWave(0f, 0f, 0f);
                _fountain?.Update(Time.unscaledTime, 0f);
                return;
            }
            SetActive(true);

            float dawn = _dawnAt < 0f ? 0f
                : definition.DawnCurve.Evaluate(NightLightBlend.DawnProgress(Time.time - _dawnAt, definition.DawnSeconds));
            float daylight = flow != null ? flow.Daylight : 0f;
            var w = NightLightBlend.Blend(dawn, daylight);

            SetGlobal(worldGlobal, Mix(w, definition.WorldNightColour, definition.WorldDawnColour),
                w.Mix(definition.WorldNightIntensity, definition.WorldDawnIntensity, 1f));
            SetGlobal(actorsGlobal, Mix(w, definition.ActorNightColour, definition.ActorDawnColour),
                w.Mix(definition.ActorNightIntensity, definition.ActorDawnIntensity, 1f));

            Apply(moon, definition.Moon, w, cameraTransform, true); OnTheBarn(moon, definition.Moon);
            Apply(pigHole, definition.PigHole, w, pigHoleTarget, true);
            Apply(yardFire, definition.YardFire, w, cameraTransform, true); OnTheBarn(yardFire, definition.YardFire);
            Apply(dangerLine, definition.DangerLine, w, dangerLineTarget, false);
            if (dangerLine != null) { dangerLine.shapeLightFalloffSize = definition.DangerLineFalloff; FitDangerLine(); }
            // Under the moon of the night map the barn stands quietly: no fight, so none of its lines glow.
            float barnLights = sky != null && flow != null ? Mathf.Lerp(1f, sky.BarnLights, flow.SkyShown) : 1f;
            if (yardFire != null) yardFire.intensity *= barnLights;
            if (dangerLine != null) dangerLine.intensity *= barnLights;
            ApplyDangerLine();

            // Combo flash (at a chain's close, sized by the chain): night only (× the night weight), on the world light only
            // (the actors keep their contrast, the danger line is never flashed), and the danger warning wins: the closer a
            // robot is to the line, the less flash. Per-tier values run from their first entry (first milestone) to their
            // last (top milestone) with the chain's size.
            _night = w.Night; _day = w.Day;
            float since = Time.unscaledTime - _flashAt;
            float gate = w.Night * (1f - _warning);
            float env = gate * NightLightBlend.FlashEnvelope(since, definition.ComboAttack, definition.ComboDecay);
            float strength = Sized(definition.ComboTierStrength, missing: 1f);
            bool full = definition.ChainEndStyle == ComboFlashStyle.FullScreenFlash;
            // The subtle styles (#110) keep only a share of the world boost and none of the big tier's extras: raising the
            // whole world light is itself a full-screen brightness jump, the thing Yam found too much.
            float worldBoost = full
                ? definition.ComboWorldBoost * strength + Sized(definition.ComboExtraWorldBoost)
                : definition.ComboWorldBoost * strength * definition.SubtleWorldBoostShare;
            float floorBoost = full
                ? definition.ComboFloorLineBoost * strength + Sized(definition.ComboExtraFloorLineBoost)
                : definition.ComboFloorLineBoost * strength * definition.SubtleFloorLineShare;
            if (env > 0f && worldGlobal != null)
            {
                worldGlobal.intensity += worldBoost * env;
                float tint = full ? 1f : definition.SubtleWorldBoostShare;
                worldGlobal.color = Color.Lerp(worldGlobal.color, definition.ComboFlashColour, Mathf.Clamp01(env * strength * tint));
            }
            float floorFlare = 1f + floorBoost * env;
            ApplyScreenFlash(full
                ? Sized(definition.ComboScreenFlashAlpha, grows: false) * gate
                  * NightLightBlend.ScreenFlash(since, definition.ComboScreenFlashHold, definition.ComboScreenFlashDecay)
                : 0f);

            // A warning only dims the edge glow and the fountain: a big chain needs a crowded wall, so some robot is often near
            // the line when it ends, and the full gate would hide its moment. The edge glow stays clear of the line (16:9);
            // on a short tower (night 1) the fountain's highest pieces reach it from about 10 robots up, for a moment.
            float chainEnd = ChainEndStrength(w.Night, w.Day);
            float pulse = NightLightBlend.SoftPulse(since, definition.ComboEdgeAttack, definition.ComboEdgeHold, definition.ComboEdgeRelease);
            ApplyEdge(definition.HasEdge ? Sized(definition.ChainEndEdgeAlpha, grows: false) * chainEnd * pulse : 0f,
                      Mathf.Lerp(definition.ComboEdgeOpenScale, 1f, pulse));
            float waveSince = since - _waveDelay;
            float spread = NightLightBlend.WaveSpread(waveSince, definition.ComboWaveSeconds);
            ApplyWave(definition.HasWave && _hasWaveAt && !_waveSkipped
                          ? Sized(definition.ComboWaveAlpha) * gate
                            * NightLightBlend.WaveStrength(waveSince, definition.ComboWaveSeconds, definition.ComboWaveRise)
                          : 0f,
                      Mathf.Lerp(definition.ComboWaveStartRadius, Sized(definition.ComboWaveEndRadius), spread),
                      NightLightBlend.WaveWidth(spread, definition.ComboWaveWidthStart, definition.ComboWaveWidthEnd));

            WatchExits();
            _fountain?.Update(Time.unscaledTime, chainEnd);

            ApplyFloorLines(w, floorFlare * barnLights);
        }

        // On top of Apply (#143, Yam 2026-12-25): the line is off, and lit while a climbing robot touches it or is past it. Its
        // light and its picture share one switch. The floor lines read the definition, not this light, so they never change.
        // Unscaled time: an impact freeze must not hold the flare back.
        private void ApplyDangerLine()
        {
            _warning = 0f;
            if (dangerLine == null || spawner == null || dangerLineTarget == null || !definition.DangerWarningOn)
            {
                if (_lineView != null) _lineView.Release();
                return;
            }
            // Only for the combo flash and the chain's end, which still give way as a robot gets near.
            _warning = NightLightBlend.DangerWarning(dangerLineTarget.position.y, spawner.HighestClimbingY,
                definition.DangerWarningStartDistance);

            _lineLit = NightLightBlend.LineLit(_lineLit, spawner.AnyPastLine, definition.LineOnSeconds, definition.LineOffSeconds,
                Time.unscaledDeltaTime);
            float since = Time.unscaledTime - _flareAt;
            float flare = NightLightBlend.LineFlare(since, definition.LineFlareSeconds, _flareShare, definition.LineFlareAtLine);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * definition.DangerWarningPulseSpeed * 2f * Mathf.PI);
            float own = dangerLine.intensity;
            float lit = Mathf.Lerp(definition.LineOffShare, NightLightBlend.DangerBoost(1f, definition.DangerWarningMaxBoost, pulse,
                definition.DangerWarningPulseDepth), _lineLit);
            dangerLine.intensity = own * (lit + definition.LineFlareBoost * flare);
            var gold = session != null ? session.DawnColour : definition.LineCoreColour;
            dangerLine.color = Color.Lerp(Color.Lerp(dangerLine.color, definition.DangerWarningColour, _lineLit), gold, flare);

            if (_lineView != null)
                _lineView.Show(definition, screenFlashMaterial, _lineLit, flare, _flareX,
                               Mathf.Clamp01(since / Mathf.Max(0.01f, definition.LineFlareSeconds)), gold);
        }

        // One light per slice, re-placed only when the tower changes shape (the day phase can rebuild it); the per-frame
        // part is only the colour and the night/dawn/day strength, as for the danger line.
        private void ApplyFloorLines(NightLightBlend.Weights w, float flare)
        {
            if (floorLineTemplate == null || tower == null) return;
            if (tower.SliceCount != _linesForSlices || tower.TopY != _linesForTop || tower.Width.Extra != _linesForWidth) PlaceFloorLines();

            bool on = definition.FloorLinesOn;
            bool match = definition.FloorLinesMatchDangerLine;
            var danger = definition.DangerLine;
            float intensity = NightLightBlend.FloorLineIntensity(danger.intensity, definition.FloorLineShare, match)
                              * NightLightBlend.LightShare(w, match ? danger.atDawn : definition.FloorLineAtDawn)
                              * flare;
            var colour = match ? danger.colour : definition.FloorLineColour;
            float falloff = match ? definition.DangerLineFalloff : definition.FloorLineFalloff;

            // Size: a rectangle, so the clones' shape is rewritten here (only when it changes) — no need to re-run step 3
            // to switch between matching and not. Normal Map Distance can't be set at runtime (Light2D keeps it private):
            // step 3 writes the floor value, 1, the same as the danger line's.
            // A wider barn's lines are longer.
            var shape = (match ? definition.DangerLineSize : definition.FloorLineSize) + new Vector2(tower.LineGrow, 0f);
            if (shape != _linesShape)
            {
                _linesShape = shape;
                var path = Rectangle(shape);
                foreach (var line in _floorLines) line.SetShapePath(path);
            }
            for (int i = 0; i < _floorLines.Count; i++)
            {
                var light = _floorLines[i];
                bool used = on && i < tower.SliceCount && tower.SliceLook(i) != null;
                Enable(light, used);
                if (!used) continue;
                light.color = colour;
                light.intensity = intensity;
                light.shapeLightFalloffSize = falloff;
            }
        }

        private static Vector3[] Rectangle(Vector2 size)
        {
            var h = size * 0.5f;
            return new[] { new Vector3(-h.x, -h.y), new Vector3(h.x, -h.y), new Vector3(h.x, h.y), new Vector3(-h.x, h.y) };
        }

        // The scene holds the narrow barn's shape (step 3 writes it), so it's only written here once the barn is another width.
        private void FitDangerLine()
        {
            if (tower == null || Mathf.Approximately(tower.LineGrow, _dangerGrow)) return;
            _dangerGrow = tower.LineGrow;
            dangerLine.SetShapePath(Rectangle(definition.DangerLineSize + new Vector2(_dangerGrow, 0f)));
        }

        private void PlaceFloorLines()
        {
            _linesForWidth = tower.Width.Extra;
            _linesForSlices = tower.SliceCount;
            _linesForTop = tower.TopY;
            var parent = floorLineTemplate.transform.parent;
            while (_floorLines.Count < tower.SliceCount)
            {
                var light = Instantiate(floorLineTemplate, parent);
                light.name = $"Floor line {_floorLines.Count + 1}";
                light.gameObject.SetActive(true);
                _floorLines.Add(light);
                _linesShape = new Vector2(float.NaN, float.NaN);   // a new clone has the template's shape: rewrite them all
            }
            float z = floorLineTemplate.transform.position.z;
            for (int i = 0; i < tower.SliceCount; i++)
                _floorLines[i].transform.position = new Vector3(tower.CentreX, tower.SliceBottom(i) + definition.FloorLineHeight, z);
        }

        private void MakePolish()
        {
            if (definition == null) return;
            _polish = new PolishArt(definition.FaceDark, definition.FaceTeeth);
            if (screenFlashMaterial != null)
                _shadows = new WallShadows(definition, session, spawner, tower, _polish, screenFlashMaterial, transform);
            if (spawner != null) spawner.Spawned += GiveFace;
        }

        private void DisposePolish()
        {
            if (spawner != null) spawner.Spawned -= GiveFace;
            _shadows?.Dispose();
            _polish?.Dispose();
        }

        private void GiveFace(RobotController robot)
        {
            if (robot.TryGetComponent(out RobotView view)) view.WearAngryFace(_polish, dangerLineTarget);
        }

        private static Color Mix(NightLightBlend.Weights w, Color night, Color dawn) =>
            new Color(w.Mix(night.r, dawn.r, 1f), w.Mix(night.g, dawn.g, 1f), w.Mix(night.b, dawn.b, 1f), 1f);

        private static void SetGlobal(Light2D light, Color colour, float intensity)
        {
            if (light == null) return;
            light.color = colour;
            light.intensity = intensity;
        }

        private void SetActive(bool on)
        {
            Enable(moon, on); Enable(pigHole, on); Enable(yardFire, on); Enable(dangerLine, on);
            if (!on) foreach (var line in _floorLines) Enable(line, false);   // on: ApplyFloorLines decides per line
        }

        private static void Enable(Light2D light, bool on) { if (light != null && light.enabled != on) light.enabled = on; }

        // The moonlight and the fire go up and down with the camera, but they light the barn: when the picture has it off its middle (#168),
        // they stay on it.
        private void OnTheBarn(Light2D light, NightLightSettings s)
        {
            if (light == null || tower == null) return;
            var at = light.transform.position;
            light.transform.position = new Vector3(tower.CentreX + s.offset.x, at.y, at.z);
        }

        private static void Apply(Light2D light, NightLightSettings s, NightLightBlend.Weights w, Transform target, bool point)
        {
            if (light == null) return;
            light.color = s.colour;
            light.intensity = s.intensity * NightLightBlend.LightShare(w, s.atDawn);
            if (point)
            {
                light.pointLightInnerRadius = s.innerRadius;
                light.pointLightOuterRadius = s.outerRadius;
            }
            if (target != null)
            {
                var p = target.position;
                light.transform.position = new Vector3(p.x + s.offset.x, p.y + s.offset.y, light.transform.position.z);
            }
        }
    }
}
