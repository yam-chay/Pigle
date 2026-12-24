using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Events;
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
        [Tooltip("The robot spawner: its highest climbing robot drives the danger line's warning. Empty = no warning.")]
        [SerializeField] private RobotSpawner spawner;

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
        private Vector2 _linesShape = new Vector2(float.NaN, float.NaN);   // the rectangle the clones were given last

        private float _dawnAt = -1f;   // Time.time of DawnReached; -1 = not yet
        private float _flashAt = float.NegativeInfinity;   // unscaled time of the last combo flash (plays through hit-stop)
        private float _flashStrength;
        private int _flashTier = -1;
        private SpriteRenderer _screenFlash;   // the big combo's full-screen overlay, made once in Start
        private Camera _camera;
        private float _warning;   // the danger warning this frame, 0..1: the danger warning wins over a combo flash

        public bool LightingOn { get => lightingOn; set => lightingOn = value; }

        // Start, not Awake: NightSession creates the bus in its Awake.
        private void Start()
        {
            MakePolish();
            MakeScreenFlash();
            if (session == null) return;
            session.Bus.Subscribe<DawnReached>(OnDawn);
            session.Bus.Subscribe<ChainGained>(OnChainGained);
        }

        private void OnDestroy()
        {
            DisposePolish();
            if (session == null || session.Bus == null) return;
            session.Bus.Unsubscribe<DawnReached>(OnDawn);
            session.Bus.Unsubscribe<ChainGained>(OnChainGained);
        }

        // A wolfbot knocked loose in a chain: read the chain's own running count (ChainTracker, via the session) — no
        // counter of our own.
        private void OnChainGained(ChainGained e)
        {
            if (e.Cause != ChainGainCause.Wolf || definition == null || !definition.ComboFlashOn) return;
            int tier = NightLightBlend.ComboTier(session.ChainDropped(e.Chain), definition.ComboMilestones, definition.ComboRepeatEvery);
            if (tier < 0) return;
            _flashAt = Time.unscaledTime;
            _flashStrength = definition.ComboTierStrength(tier);
            _flashTier = tier;
        }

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
                ApplyScreenFlash(0f);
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

            Apply(moon, definition.Moon, w, cameraTransform, true);
            Apply(pigHole, definition.PigHole, w, pigHoleTarget, true);
            Apply(yardFire, definition.YardFire, w, cameraTransform, true);
            Apply(dangerLine, definition.DangerLine, w, dangerLineTarget, false);
            if (dangerLine != null) dangerLine.shapeLightFalloffSize = definition.DangerLineFalloff;
            ApplyDangerWarning();

            // Combo flash: night only (× the night weight), on the world light only (the actors keep their contrast, the
            // danger line is never flashed), and the danger warning wins: the closer a robot is to the line, the less flash.
            // The big tier adds the extra world boost, the extra floor flare and the full-screen flash (new fields, so an
            // existing asset gets them without edits).
            float since = Time.unscaledTime - _flashAt;
            float env = w.Night * (1f - _warning)
                        * NightLightBlend.FlashEnvelope(since, definition.ComboAttack, definition.ComboDecay);
            if (env > 0f && worldGlobal != null)
            {
                worldGlobal.intensity += (definition.ComboWorldBoost * _flashStrength + definition.ComboExtraWorldBoost(_flashTier)) * env;
                worldGlobal.color = Color.Lerp(worldGlobal.color, definition.ComboFlashColour, Mathf.Clamp01(env * _flashStrength));
            }
            float floorFlare = 1f + (definition.ComboFloorLineBoost * _flashStrength + definition.ComboExtraFloorLineBoost(_flashTier)) * env;
            ApplyScreenFlash(definition.ComboScreenFlashAlpha(_flashTier) * w.Night * (1f - _warning)
                             * NightLightBlend.ScreenFlash(since, definition.ComboScreenFlashHold, definition.ComboScreenFlashDecay));

            ApplyFloorLines(w, floorFlare);
        }

        // On top of Apply: as the highest climbing robot nears the line, only the danger line's light brightens, pulses and
        // turns redder. The floor lines read the definition, not this light, so they stay at the resting look.
        private void ApplyDangerWarning()
        {
            _warning = 0f;
            if (dangerLine == null || spawner == null || dangerLineTarget == null || !definition.DangerWarningOn) return;
            float warning = NightLightBlend.DangerWarning(dangerLineTarget.position.y, spawner.HighestClimbingY,
                definition.DangerWarningStartDistance);
            _warning = warning;
            if (warning <= 0f) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * definition.DangerWarningPulseSpeed * 2f * Mathf.PI);
            dangerLine.intensity *= NightLightBlend.DangerBoost(warning, definition.DangerWarningMaxBoost, pulse,
                definition.DangerWarningPulseDepth);
            dangerLine.color = Color.Lerp(dangerLine.color, definition.DangerWarningColour, warning);
        }

        // One light per slice, re-placed only when the tower changes shape (the day phase can rebuild it); the per-frame
        // part is only the colour and the night/dawn/day strength, as for the danger line.
        private void ApplyFloorLines(NightLightBlend.Weights w, float flare)
        {
            if (floorLineTemplate == null || tower == null) return;
            if (tower.SliceCount != _linesForSlices || tower.TopY != _linesForTop) PlaceFloorLines();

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
            var shape = match ? definition.DangerLineSize : definition.FloorLineSize;
            if (shape != _linesShape)
            {
                _linesShape = shape;
                var h = shape * 0.5f;
                var path = new[] { new Vector3(-h.x, -h.y), new Vector3(h.x, -h.y), new Vector3(h.x, h.y), new Vector3(-h.x, h.y) };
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

        private void PlaceFloorLines()
        {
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
