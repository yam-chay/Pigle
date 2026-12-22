using Piglings.Definitions;
using Piglings.Events;
using Piglings.Simulation;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Piglings.Presentation
{
    /// <summary>
    /// The night's lighting (#92, option B of the #81 spike): two global lights (the world, the actors) and four lights
    /// (moon, pig's hole, yard fire, danger line), all valued from the NightLightingDefinition.
    ///
    /// What it does NOT do, unlike the spike: touch any sprite. The relief comes from generated normal maps attached to
    /// the art as `_NormalMap` secondary textures (Piglings ▸ Lighting ▸ Generate normal maps), so every sprite that uses
    /// that art, spawned or swapped at any time, gets it with the default Sprite-Lit material. The only per-frame work is
    /// these six lights: their blend between night, dawn and day, and following what they belong to (the tower grows, the
    /// camera moves).
    ///
    /// Night → dawn starts at DawnReached and takes Dawn Seconds, so the dawn sweep plays in dawn colours; dawn → day is
    /// the flow's Daylight (the descent to the barn). Without a flow (a scene with no campaign) it stays night / dawn.
    /// Colours, intensities, radii, offsets, the danger line's falloff and the dawn timing are re-read from the asset every
    /// frame, so tuning them in Play mode shows at once. Normal Map Distance, Normal Map Quality, the danger line's size and
    /// the target sorting layers are written into the scene by Piglings ▸ Lighting ▸ 3 — run it again after changing them.
    /// Presentation only: it reads the night and the flow, it never changes them.
    /// </summary>
    public sealed class NightLighting : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [Tooltip("The campaign flow: its Daylight takes the lights to day in the barn. Empty = always night (then dawn).")]
        [SerializeField] private NightFlow flow;
        [SerializeField] private NightLightingDefinition definition;

        [Tooltip("Off = the unlit 'Before' look (white global lights at 1, the four lights off) — for Before/After captures.")]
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

        private float _dawnAt = -1f;   // Time.time of DawnReached; -1 = not yet

        public bool LightingOn { get => lightingOn; set => lightingOn = value; }

        // Start, not Awake: NightSession creates the bus in its Awake.
        private void Start() { if (session != null) session.Bus.Subscribe<DawnReached>(OnDawn); }
        private void OnDestroy() { if (session != null && session.Bus != null) session.Bus.Unsubscribe<DawnReached>(OnDawn); }

        private void OnDawn(DawnReached e) { if (_dawnAt < 0f) _dawnAt = Time.time; }

        private void LateUpdate()
        {
            if (definition == null) return;

            if (!lightingOn)
            {
                SetGlobal(worldGlobal, Color.white, 1f);
                SetGlobal(actorsGlobal, Color.white, 1f);
                SetActive(false);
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
