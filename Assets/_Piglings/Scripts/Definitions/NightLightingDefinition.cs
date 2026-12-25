using System;
using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// One light of the night rig (#92, option B): its look at night, how much of it is left at dawn, and where it sits
    /// relative to what it follows. Shared by the moon, the pig's hole, the yard fire and the danger line.
    /// </summary>
    [Serializable]
    public sealed class NightLightSettings
    {
        public Color colour = Color.white;
        [Min(0f)] public float intensity = 1f;
        [Tooltip("Point lights: full strength inside this radius (world units). Ignored by the danger line.")]
        [Min(0f)] public float innerRadius = 0.5f;
        [Tooltip("Point lights: no light past this radius (world units). Ignored by the danger line.")]
        [Min(0f)] public float outerRadius = 3f;
        [Tooltip("How far above the sprites the light sits for the normal maps (Light2D ▸ Normal Map ▸ Distance). " +
                 "Lower = more grazing = more relief. Written into the scene by Piglings ▸ Lighting ▸ 3: run it again after a change.")]
        [Min(0.01f)] public float normalMapDistance = 1f;
        [Tooltip("Share of the night intensity left at the end of the dawn fade (0 = gone, 1 = unchanged). The descent to " +
                 "the barn then takes it to 0.")]
        [Range(0f, 1f)] public float atDawn = 0.3f;
        [Tooltip("Where the light sits relative to what it follows (world units).")]
        public Vector2 offset;
    }

    /// <summary>
    /// The night lighting (#92, option B of the #81 spike): every value the night's lights use, in one place, so Yam
    /// tunes them here and not in code. NightLighting (Presentation) applies them; Piglings ▸ Lighting (editor) builds
    /// the lights and the normal maps from them.
    ///
    /// Two global lights, not one: the spike lit everything with one blue global light and the wolfbots went blue-grey
    /// and dim against the wall. The world (barn, sky, placed pegs) gets the dark night tone; the actors' sorting layers
    /// get their own, closer to white, so they read at least as clearly as before the lighting. The wolfbot, pig and stone
    /// prefabs all sit in a SortingGroup on the `Pig` layer, so `Pig` lifts the wolfbots and broken wolfbots, and also the
    /// pig, the stones and the shelf pegs. (Only the robots: move WolfBot's SortingGroup to `Wolf` and list `Wolf` here —
    /// that also changes draw order, Wolf draws under Pig.)
    ///
    /// Three moments: night → dawn (DawnReached, over Dawn Seconds, so the dawn sweep plays in dawn colours) → day
    /// (NightFlow.Daylight, the descent to the barn). Day is plain white at 1, exactly the unlit look.
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Night Lighting", fileName = "NightLighting")]
    public sealed class NightLightingDefinition : ScriptableObject
    {
        [Header("World global light (barn, sky, pegs, stones)")]
        [SerializeField] private Color worldNightColour = new Color(0.40f, 0.45f, 0.72f);
        [Tooltip("The softer darkness (#92): between A's 0.85 and the spike B's 0.5. Yam sets the final value on the capture.")]
        [SerializeField, Min(0f)] private float worldNightIntensity = 0.65f;
        [SerializeField] private Color worldDawnColour = new Color(1f, 0.80f, 0.66f);
        [SerializeField, Min(0f)] private float worldDawnIntensity = 0.9f;

        [Header("Actors global light (the sorting layers in Actor Layers)")]
        [Tooltip("Sorting layers lit by the actors' own global light instead of the world's. `Pig` = the wolfbots (their " +
                 "SortingGroup is on Pig), the pig, the stones and the shelf pegs.")]
        [SerializeField] private string[] actorLayers = { "Pig" };
        [SerializeField] private Color actorNightColour = new Color(0.82f, 0.86f, 1f);
        [SerializeField, Min(0f)] private float actorNightIntensity = 0.9f;
        [SerializeField] private Color actorDawnColour = new Color(1f, 0.92f, 0.84f);
        [SerializeField, Min(0f)] private float actorDawnIntensity = 1f;

        [Header("Dawn")]
        [Tooltip("Seconds from DawnReached (the last threshold) to the full dawn look.")]
        [SerializeField, Min(0.01f)] private float dawnSeconds = 2.5f;
        [Tooltip("The fade's shape over Dawn Seconds (0..1 in, 0..1 out).")]
        [SerializeField] private AnimationCurve dawnCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("The four lights (spike B values; the normal-mapped lights need ~1.7× the flat ones)")]
        [SerializeField] private NightLightSettings moon = new NightLightSettings
        {
            colour = new Color(0.62f, 0.76f, 1f), intensity = 2.1f, innerRadius = 3f, outerRadius = 17f,
            normalMapDistance = 3.2f, atDawn = 0.2f, offset = new Vector2(-6f, 5.4f),
        };
        [SerializeField] private NightLightSettings pigHole = new NightLightSettings
        {
            colour = new Color(1f, 0.74f, 0.42f), intensity = 1.6f, innerRadius = 0.4f, outerRadius = 2.6f,
            normalMapDistance = 1.6f, atDawn = 0.4f,
        };
        [SerializeField] private NightLightSettings yardFire = new NightLightSettings
        {
            colour = new Color(1f, 0.62f, 0.34f), intensity = 1.0f, innerRadius = 0.5f, outerRadius = 6.5f,
            normalMapDistance = 2.6f, atDawn = 0.3f, offset = new Vector2(0f, -5.6f),
        };
        [SerializeField] private NightLightSettings dangerLine = new NightLightSettings
        {
            colour = new Color(1f, 0.5f, 0.2f), intensity = 1.3f, normalMapDistance = 1f, atDawn = 0.3f,
        };
        [Tooltip("The danger line's light: a flat rectangle (world units). Written into the scene by Piglings ▸ Lighting ▸ 3: run it again after a change.")]
        [SerializeField] private Vector2 dangerLineSize = new Vector2(4.6f, 0.16f);
        [SerializeField, Min(0f)] private float dangerLineFalloff = 0.8f;

        [Header("Danger line warning: off, and lit while a wolfbot touches it or is past it (Yam, 2026-12-25, #143)")]
        [Tooltip("The danger line is dark until a climbing wolfbot touches it; then its light comes on, redder and pulsing, " +
                 "until none is past it. Off here = no warning: it always glows like the floor lines.")]
        [SerializeField] private bool dangerWarningOn = true;
        [Tooltip("How far below the danger line (world units) a wolfbot starts to quiet the combo flash and the chain's end " +
                 "(Chain End Danger Dimming); full at the line. The line itself only lights at a touch. 1.6 = one slice.")]
        [SerializeField, Min(0.01f)] private float dangerWarningStartDistance = 2.4f;
        [Tooltip("The light's colour when the line is lit.")]
        [SerializeField] private Color dangerWarningColour = new Color(1f, 0.16f, 0.1f);
        [Tooltip("Extra intensity when lit, on top of the danger line's: 1.2 = up to 2.2×.")]
        [SerializeField, Min(0f)] private float dangerWarningMaxBoost = 1.2f;
        [Tooltip("Pulses per second.")]
        [SerializeField, Min(0f)] private float dangerWarningPulseSpeed = 2.5f;
        [Tooltip("How far the pulse dips (0 = a steady glow, 1 = down to the resting light).")]
        [SerializeField, Range(0f, 1f)] private float dangerWarningPulseDepth = 0.5f;
        [Tooltip("The light left when the line is off, as a share of the danger line's own: 0 = no light, 1 = like a floor line.")]
        [SerializeField, Range(0f, 1f)] private float lineOffShare = 0f;
        [Tooltip("Seconds to come on at the first touch.")]
        [SerializeField, Min(0f)] private float lineOnSeconds = 0.08f;
        [Tooltip("Seconds to go out once no wolfbot is past the line.")]
        [SerializeField, Min(0f)] private float lineOffSeconds = 0.35f;
        [Tooltip("The line's own picture when it's off: a dull strip, still there so the player knows where the line is.")]
        [SerializeField] private Color lineOffColour = new Color(0.50f, 0.36f, 0.20f, 0.55f);
        [Tooltip("The line's own picture when it's lit.")]
        [SerializeField] private Color lineLitColour = new Color(1f, 0.30f, 0.12f, 0.95f);
        [Tooltip("The bright core inside the lit line, like a tube of light. Not dimmed by the night. Alpha 0 = no core.")]
        [SerializeField] private Color lineCoreColour = new Color(1f, 0.86f, 0.62f, 1f);
        [Tooltip("The core's height, as a share of the line's.")]
        [SerializeField, Range(0.1f, 1f)] private float lineCoreHeight = 0.4f;

        [Header("Danger line flare: a wolfbot knocked off past the line paid its bonus (#143)")]
        [Tooltip("The flare runs out along the line from above or below the hit. The colour is dawn's gold, as the bonus popup.")]
        [SerializeField, Min(0f)] private float lineFlareSeconds = 0.45f;
        [Tooltip("Extra light at the flare's peak, × the danger line's own intensity.")]
        [SerializeField, Min(0f)] private float lineFlareBoost = 2.2f;
        [Tooltip("The flare's strength for a wolfbot hit right at the line; it grows to 1 at the roof, like the bonus.")]
        [SerializeField, Range(0f, 1f)] private float lineFlareAtLine = 0.5f;
        [Tooltip("Shortest time between two flares, seconds (photosensitivity: at most 3 a second). A bonus inside it joins the flare already burning.")]
        [SerializeField, Min(0.34f)] private float lineFlareMinGap = 0.4f;

        [Header("Combo flash (Yam's director, 2026-12-22: a flash of light at 5 and 10 wolves in a row)")]
        [Tooltip("A quick warm flash of the world light when one chain reaches a milestone count of knocked-loose wolfbots. Night only.")]
        [SerializeField] private bool comboFlashOn = true;
        [Tooltip("Robots knocked loose in ONE chain. The flash plays once, when the chain closes: below the first milestone " +
                 "nothing, at the first a gentle flash, rising to the big one at the last (#110). Same count the chain popups use; " +
                 "the big combo freeze (ThrowController) still reads these mid-chain.")]
        [SerializeField] private int[] comboMilestones = { 5, 10 };
        [Tooltip("Strength of each milestone's flash, 0..1 of the boosts below (same order as Combo Milestones; missing = 1).")]
        [SerializeField] private float[] comboTierStrength = { 0.5f, 1f };
        [Tooltip("Past the last milestone, the last flash again every this many more (15, 20…). 0 = never.")]
        [SerializeField, Min(0)] private int comboRepeatEvery = 5;
        [SerializeField] private Color comboFlashColour = new Color(1f, 0.86f, 0.62f);
        [Tooltip("Added to the WORLD light's intensity at full strength. The actors' light is never flashed, so the wolfbots keep their contrast.")]
        [SerializeField, Min(0f)] private float comboWorldBoost = 0.45f;
        [Tooltip("Floor lines' extra intensity at full strength (1 = double). The danger line is never flashed.")]
        [SerializeField, Min(0f)] private float comboFloorLineBoost = 1f;
        [Tooltip("Seconds to full flash (fast).")]
        [SerializeField, Min(0f)] private float comboAttack = 0.06f;
        [Tooltip("Seconds to fade out after the peak (ease-out).")]
        [SerializeField, Min(0f)] private float comboDecay = 0.45f;

        [Header("Big combo (Yam's director, 2026-12-22: the 10-chain flash must be strong, \"loud\")")]
        [Tooltip("Peak alpha of a full-screen warm-white flash, per tier (same order as Combo Milestones): 0 = none. " +
                 "The 5-chain stays gentle (no overlay); the 10-chain pops the whole screen.")]
        [SerializeField] private float[] comboScreenFlashAlpha = { 0f, 0.6f };
        [SerializeField] private Color comboScreenFlashColour = new Color(1f, 0.95f, 0.82f);
        [Tooltip("Seconds the screen flash holds at its peak (keep it short so the wolfbots stay readable).")]
        [SerializeField, Min(0f)] private float comboScreenFlashHold = 0.08f;
        [Tooltip("Seconds the screen flash fades out after the hold (ease-out).")]
        [SerializeField, Min(0f)] private float comboScreenFlashDecay = 0.5f;
        [Tooltip("Extra world-light intensity per tier, on top of Combo World Boost (fades with the combo flash).")]
        [SerializeField] private float[] comboExtraWorldBoost = { 0f, 1f };
        [Tooltip("Extra floor-line flare per tier, on top of Combo Floor Line Boost (2 = +200%).")]
        [SerializeField] private float[] comboExtraFloorLineBoost = { 0f, 2f };
        [Tooltip("The overlay's sorting layer and order: over the world and the robots, under the score popups.")]
        [SerializeField] private string comboScreenFlashLayer = "PopUp";
        [SerializeField] private int comboScreenFlashOrder = -100;

        [Header("Chain end style (#110, Yam 2026-12-24: once, when a big chain ends)")]
        [Tooltip("What a big chain's end shows. Switch it live in Play mode; F2 > CHAIN END plays one on demand.\n" +
                 "Edge And Fountain (default) = a warm glow closes in from the screen's edges, and pieces burst up from where the chain's last body fell out.\n" +
                 "Fountain / Edge Boost = only one of the two.\n" +
                 "Impact Wave / Edge And Wave = the older ring from the last wolfbot knocked loose.\n" +
                 "Full Screen Flash = the #105 flash (whole screen goes warm white), kept for comparison.\n" +
                 "All but the last never use the full-screen overlay and use only a share of the world boost (below).")]
        // A new field on purpose (it was comboFlashStyle), as are the new edge values below: an asset saved with the old
        // ones must get the new defaults.
        [SerializeField] private ComboFlashStyle chainEndStyle = ComboFlashStyle.EdgeAndFountain;
        [Tooltip("How much a full danger warning dims the edge glow and the fountain: 0 = not at all, 1 = hides them. " +
                 "On a short tower (night 1) the fountain of a 10+ chain reaches the danger line for a moment: lower the top " +
                 "Fountain Height to keep it below. The world light, the floor lines and the full-screen flash " +
                 "still give way completely.")]
        [SerializeField, Range(0f, 1f)] private float chainEndDangerDimming = 0.25f;
        [Tooltip("On: the chain that wins the night gets its edge glow and fountain too, although dawn has begun when it ends.")]
        [SerializeField] private bool chainEndAtDawn = true;
        [Tooltip("Photosensitivity: real seconds from one combo pulse to the next, whatever the style. A milestone inside this " +
                 "window starts no new pulse (a higher tier takes over the running one without restarting it). " +
                 "Never below 1/3 s (code floor: at most 3 pulses a second).")]
        [SerializeField, Min(0.34f)] private float comboPulseMinGap = 0.5f;
        [Tooltip("Subtle styles: share of the world-light boost (Combo World Boost) they keep. The big tier's Extra World Boost " +
                 "is not used: lifting the whole world light is itself a full-screen brightness jump.")]
        [SerializeField, Range(0f, 1f)] private float subtleWorldBoostShare = 0.25f;
        [Tooltip("Subtle styles: share of the floor-line flare (Combo Floor Line Boost) they keep; the Extra Floor Line Boost is not used.")]
        [SerializeField, Range(0f, 1f)] private float subtleFloorLineShare = 0.5f;

        [Header("Combo flash at the chain's close (Yam, 2026-12-24: once per chain, when it ends, only if it was big)")]
        [Tooltip("How the flash grows from the first milestone (gentle: the per-tier values' first entry) to the top one " +
                 "(the last entry): 1 = evenly, 2 = slow at first then faster, like the camera shake's trauma².")]
        [SerializeField, Range(0.5f, 4f)] private float comboCloseRisePower = 2f;
        [Tooltip("Past the top milestone the flash keeps growing slowly, up to this many times its top values (1 = no growth). " +
                 "The edge glow's alpha never grows past its top value (screen-area safety).")]
        [SerializeField, Min(1f)] private float comboCloseGrowthCap = 1.3f;
        [Tooltip("Robots past the top milestone to get about two thirds of the way to the cap (bigger = slower growth).")]
        [SerializeField, Min(0.5f)] private float comboCloseGrowthRobots = 10f;

        [Header("Combo style ▸ Edge Boost (a warm glow closes in from the edges, then opens)")]
        [Tooltip("Warm gold: yellower and paler than the bomb's orange (1, 0.55, 0.15).")]
        [SerializeField] private Color comboEdgeColour = new Color(1f, 0.80f, 0.40f);
        [Tooltip("Peak alpha at the screen's very edge: at the first milestone, at the top one. The centre stays at 0. " +
                 "Together with Edge Band, the area that brightens noticeably stays under a quarter of the screen (WCAG's " +
                 "\"general flash\" area): raise one and lower the other.")]
        [SerializeField] private float[] chainEndEdgeAlpha = { 0.32f, 0.42f };
        [Tooltip("How far the glow reaches in, as a share of half the screen's SHORT side: the same thickness on every edge in " +
                 "either orientation.")]
        [SerializeField, Range(0.05f, 1f)] private float chainEndEdgeBand = 0.25f;
        [Tooltip("The corners: 2 = round, higher = sharper (closer to the screen's rectangle).")]
        [SerializeField, Range(2f, 12f)] private float comboEdgeShape = 5f;
        [Tooltip("How the glow ramps toward the edge: 1 = linear, higher = more of it hugs the edge.")]
        [SerializeField, Range(0.5f, 4f)] private float comboEdgeSoftness = 1.6f;
        [Tooltip("The glow's size when it starts and when it ends, as a multiple of the screen: above 1 its glow is past the " +
                 "edges (open). It closes in to 1 at the peak, then opens back out.")]
        [SerializeField, Min(1f)] private float comboEdgeOpenScale = 1.4f;
        [Tooltip("Seconds to close in (smooth).")]
        [SerializeField, Min(0f)] private float comboEdgeAttack = 0.22f;
        [Tooltip("Seconds it stays closed at the peak.")]
        [SerializeField, Min(0f)] private float comboEdgeHold = 0.12f;
        [Tooltip("Seconds to open and fade (ease-out).")]
        [SerializeField, Min(0f)] private float comboEdgeRelease = 0.7f;
        [SerializeField] private int comboEdgeOrder = -101;

        [Header("Chain end ▸ Fountain (pieces burst up from where the chain's last body fell out)")]
        [Tooltip("Wolfbot Parts = cogs, bolts and sparks. Stars = stars and sparks. Sparks = sparks only.")]
        [SerializeField] private ChainEndPieces fountainPieces = ChainEndPieces.WolfbotParts;
        [Tooltip("Each piece takes one of these. Gold, pale gold and steel: not the bomb's orange (1, 0.55, 0.15).")]
        [SerializeField] private Color[] fountainColours =
        {
            new Color(1f, 0.84f, 0.42f), new Color(1f, 0.95f, 0.78f), new Color(0.72f, 0.85f, 0.98f),
        };
        // New names on purpose (they were fountainCount, fountainSpread, fountainPieceSize and fountainSwallowSeconds): an asset saved with
        // the old ones must get the new defaults.
        [Tooltip("Pieces per wolfbot in the chain: at the first milestone, at the top one and beyond. 3 and 5 = 18 pieces for 6, " +
                 "50 for 10, 75 for 15. The spray widens with the chain too, so keep the second well above the first or a big " +
                 "chain looks thinner.")]
        [SerializeField] private float[] fountainPiecesPerRobot = { 3f, 5f };
        [Tooltip("The most pieces in the air at once, all bursts together (the WebGL budget: one small sprite each). The biggest " +
                 "chains stop here. Made when the scene starts: a change takes effect on the next Play.")]
        [SerializeField, Range(1, 200)] private int fountainMaxPieces = 100;
        [Tooltip("How high the middle pieces fly, as a share of the visible height (first milestone, top one).")]
        [SerializeField] private float[] fountainHeight = { 0.34f, 0.52f };
        [Tooltip("How far to each side the outer pieces land, as a share of the visible height (first milestone, top one). " +
                 "A wider top spray thins the pieces out: at 0.44 a 10-chain looked sparser than a 6-chain.")]
        [SerializeField] private float[] fountainSideReach = { 0.2f, 0.25f };
        [Tooltip("A piece's size as a share of the visible height (first milestone, top one). Bigger chains go a little past it, up to " +
                 "Combo Close Growth Cap. A wolfbot ball is about 0.05 on night 1. Same number twice = one size for every chain.")]
        [SerializeField] private float[] fountainPieceScale = { 0.034f, 0.05f };
        [Tooltip("How hard the pieces are pulled back down (visible heights per second²). Higher = a snappier, shorter burst.")]
        [SerializeField, Min(0.1f)] private float fountainGravity = 2.2f;
        [Tooltip("Real seconds between the last link leaving the screen and the burst. 0 = the same moment (Yam, 2026-12-25). " +
                 "Above 0, a glow closes in on the spot first.")]
        [SerializeField, Min(0f)] private float fountainBurstDelay = 0f;
        [Tooltip("The pieces leave over this long, not all in one frame.")]
        [SerializeField, Min(0f)] private float fountainStagger = 0.12f;
        [Tooltip("The fastest tumble, degrees a second.")]
        [SerializeField, Min(0f)] private float fountainSpin = 420f;
        [Tooltip("The small glow at the exit point: it closes in on the swallow and opens on the burst. Alpha = its peak.")]
        [SerializeField] private Color fountainGlowColour = new Color(1f, 0.88f, 0.55f, 0.85f);
        [Tooltip("The glow's width as a share of the visible height (first milestone, top one).")]
        [SerializeField] private float[] fountainGlowWidth = { 0.2f, 0.32f };
        [Tooltip("Seconds the glow takes to open and fade after the burst.")]
        [SerializeField, Min(0f)] private float fountainGlowRelease = 0.35f;
        [Tooltip("On Combo Screen Flash Layer: over the robots, under the score popups. The pieces are one above the glow.")]
        [SerializeField] private int fountainOrder = -98;

        [Header("Combo style ▸ Impact Wave (a thin light ring from the last wolfbot knocked loose)")]
        [Tooltip("Pale gold, not the bomb's orange (1, 0.55, 0.15).")]
        [SerializeField] private Color comboWaveColour = new Color(1f, 0.92f, 0.66f);
        [Tooltip("Peak alpha of the ring, per tier (same order as Combo Milestones).")]
        [SerializeField] private float[] comboWaveAlpha = { 0.55f, 0.8f };
        [Tooltip("The ring's radius when it starts (world units).")]
        [SerializeField, Min(0f)] private float comboWaveStartRadius = 0.3f;
        [Tooltip("The ring's radius at the end, per tier (world units). Bigger than the bomb's blast, so it reads as a wave, not a hit.")]
        [SerializeField] private float[] comboWaveEndRadius = { 2.8f, 4.5f };
        [Tooltip("Seconds the ring spreads (ease-out, slow at the end). The bomb's ring takes 0.45 s; this is deliberately slower.")]
        [SerializeField, Min(0.05f)] private float comboWaveSeconds = 1.0f;
        [Tooltip("Seconds the ring takes to fade in (no pop).")]
        [SerializeField, Min(0f)] private float comboWaveRise = 0.08f;
        [Tooltip("The line's full width when the ring starts (world units): a shockwave starts thick…")]
        [SerializeField, Min(0f)] private float comboWaveWidthStart = 0.3f;
        [Tooltip("…and ends thin (world units).")]
        [SerializeField, Min(0f)] private float comboWaveWidthEnd = 0.05f;
        [Tooltip("Soft fade on each side of the line, as a share of its width (0 = hard edge).")]
        [SerializeField, Range(0f, 2f)] private float comboWaveSoftness = 0.6f;
        [SerializeField] private int comboWaveOrder = -99;
        [Tooltip("How the ring is drawn. Mesh = a runtime ring mesh (smooth thick-to-thin). Sprite = a fallback if the mesh " +
                 "doesn't show with the sprite material: a few runtime ring textures of different widths, swapped as it spreads.")]
        [SerializeField] private ComboWaveRenderer comboWaveRenderer = ComboWaveRenderer.Mesh;
        [Tooltip("Sprite fallback only: the line widths drawn as textures, each a share of the ring's radius (thick to thin). " +
                 "The closest one to the current width is shown. Drawn in Start.")]
        [SerializeField] private float[] comboWaveSpriteWidths = { 0.4f, 0.2f, 0.1f, 0.04f };
        [Tooltip("When the chain's last wolfbot was knocked loose by a BOMB, its ring would start where the bomb's orange ring was. " +
                 "Skip = no wave (the edge glow still plays), Delay = start it Bomb Delay later, Same = no change.")]
        [SerializeField] private ComboWaveBombRule comboWaveWhenBombCaused = ComboWaveBombRule.Delay;
        [Tooltip("Real seconds the wave waits when Combo Wave When Bomb Caused = Delay.")]
        [SerializeField, Min(0f)] private float comboWaveBombDelay = 0.25f;
        [Tooltip("Real seconds a bigger chain takes to take over a pulse still running (two chains closing within the gap): " +
                 "its alpha and the ring's end radius blend over this instead of jumping.")]
        [SerializeField, Min(0f)] private float comboTierBlendSeconds = 0.2f;

        [Header("Big combo freeze (Yam's director, 2026-12-22: a short \"rage\" beat while the big light bursts, not a long stop)")]
        [Tooltip("The game freezes for a beat at a combo milestone, then eases back. Read by ThrowController (the time scale's " +
                 "owner) at the same milestones as the flash above. Only in the night's Running phase, never at dawn or in menus.")]
        [SerializeField] private bool comboFreezeOn = true;
        [Tooltip("Real seconds of freeze per tier (same order as Combo Milestones): 0 = no freeze. The 5-chain has none.")]
        [SerializeField] private float[] comboFreezeSeconds = { 0f, 0.35f };
        [Tooltip("Game speed during the freeze: 0 = stopped dead, 0.05 = a crawl.")]
        [SerializeField, Range(0f, 1f)] private float comboFreezeTimeScale = 0f;
        [Tooltip("Real seconds to ease back to full speed after the freeze (0 = snap back).")]
        [SerializeField, Min(0f)] private float comboFreezeEaseSeconds = 0.15f;
        [Tooltip("Real seconds from one freeze's start before another may start, so chains of 15 / 20 don't stutter " +
                 "(their light still flashes).")]
        [SerializeField, Min(0f)] private float comboFreezeMinGap = 1.5f;

        [Header("Floor lines (Yam, 2026-12-22: the danger line's glow on every line of the tower)")]
        [Tooltip("One warm line light on the trim at the bottom of every built slice (the white line between floors). " +
                 "The line under the top floor is the danger line's own light, so it gets none.")]
        [SerializeField] private bool floorLinesOn = true;
        [Tooltip("On (Yam's director, 2026-12-22): every floor line gets exactly the danger line's light — colour, intensity, " +
                 "dawn fade, size and falloff, copied every frame. The floor values below are used only when this is off.")]
        [SerializeField] private bool floorLinesMatchDangerLine = true;
        [Tooltip("Warmer-yellow than the danger line's orange-red, so the danger line stays the one that reads as a warning.")]
        [SerializeField] private Color floorLineColour = new Color(1f, 0.68f, 0.38f);
        [Tooltip("A floor line's night intensity as a share of the danger line's (Danger Line ▸ Intensity). Capped at 0.8 " +
                 "in code: the danger line carries gameplay meaning and must stay clearly the strongest.")]
        [SerializeField, Range(0f, 0.8f)] private float floorLineShare = 0.45f;
        [Tooltip("Share of the night intensity left at the end of the dawn fade (as the other lights' At Dawn).")]
        [SerializeField, Range(0f, 1f)] private float floorLineAtDawn = 0.3f;
        [Tooltip("The light's centre above the slice's bottom edge (world units). 0.09 = the middle of the slice art's " +
                 "bottom trim (72 px at 400 ppu). Applied when the tower is (re)built.")]
        [SerializeField] private float floorLineHeight = 0.09f;
        [Tooltip("A flat rectangle (world units): the trim is 4.4 × 0.18. Written into the scene by Piglings ▸ Lighting ▸ 3: run it again after a change.")]
        [SerializeField] private Vector2 floorLineSize = new Vector2(4.4f, 0.18f);
        [Tooltip("How far the glow spreads past the rectangle. Smaller than the danger line's, so its halo is the biggest.")]
        [SerializeField, Min(0f)] private float floorLineFalloff = 0.55f;
        [Tooltip("Light2D ▸ Normal Map ▸ Distance. Written into the scene by Piglings ▸ Lighting ▸ 3: run it again after a change.")]
        [SerializeField, Min(0.01f)] private float floorLineNormalMapDistance = 1f;

        [Header("Wall shadows (#128, Yam 2026-12-25: everything on the wall stands off it)")]
        [Tooltip("Off = no shadows from robots, balls, stones and holds. (The roof's and the shelves' are drawn into the art.)")]
        [SerializeField] private bool wallShadowsOn = true;
        [Tooltip("Nearly black; the alpha is the strength. The project blends in linear light, so 0.7 looks a bit over 40% darker. " +
                 "Keep it equal to SHADOW_ALPHA in Tools/Art/polish_art.py, which draws the fixed parts' shadows.")]
        [SerializeField] private Color wallShadowColour = new Color(0.02f, 0.015f, 0.03f, 0.7f);
        [Tooltip("Where the shadow falls from something holding the wall (world units): right and down, the moon is upper left.")]
        [SerializeField] private Vector2 wallShadowOffset = new Vector2(0.045f, -0.075f);
        [Tooltip("The same for a falling ball or a flying stone: further, because it's off the wall.")]
        [SerializeField] private Vector2 wallShadowAirOffset = new Vector2(0.065f, -0.11f);
        [Tooltip("Seconds a robot that lets go takes to move from the first offset to the second.")]
        [SerializeField, Min(0f)] private float wallShadowLiftSeconds = 0.15f;
        [Tooltip("A hold's shadow: the radius of its dark ring (world units), and its offset as a share of Wall Shadow Offset.")]
        [SerializeField, Min(0f)] private float wallShadowPegRadius = 0.113f;
        [SerializeField, Range(0f, 1f)] private float wallShadowPegShare = 0.6f;
        [Tooltip("Strength left while a peg is being placed (the robots fade then too).")]
        [SerializeField, Range(0f, 1f)] private float wallShadowInPlacement = 0.4f;
        [Tooltip("Over the slices and the barn top (-10), under the perch's sign (-2), the perch (-1) and the holds (0).")]
        [SerializeField] private string wallShadowLayer = "Default";
        [SerializeField] private int wallShadowOrder = -9;

        [Header("Robot face (drawn at runtime; when it changes is in the robot's own asset)")]
        [Tooltip("The brows and the open mouth: the game's outline colour.")]
        [SerializeField] private Color faceDark = new Color(0.161f, 0.129f, 0.184f);
        [SerializeField] private Color faceTeeth = new Color(0.941f, 0.910f, 0.863f);

        [Header("Normal maps (generated from the sprites' silhouettes; Piglings ▸ Lighting ▸ Generate normal maps)")]
        [Tooltip("Each sprite texture (or .psb) that gets a generated normal map. The art itself is never edited: the map " +
                 "is a new file, attached to the sprite as its _NormalMap secondary texture.")]
        [SerializeField] private NormalMapSource[] normalMaps = Array.Empty<NormalMapSource>();

        public bool WallShadowsOn => wallShadowsOn;
        public Color WallShadowColour => wallShadowColour;
        public Vector2 WallShadowOffset => wallShadowOffset;
        public Vector2 WallShadowAirOffset => wallShadowAirOffset;
        public float WallShadowLiftSeconds => wallShadowLiftSeconds;
        public float WallShadowPegRadius => wallShadowPegRadius;
        public float WallShadowPegShare => wallShadowPegShare;
        public float WallShadowInPlacement => wallShadowInPlacement;
        public string WallShadowLayer => wallShadowLayer;
        public int WallShadowOrder => wallShadowOrder;
        public Color FaceDark => faceDark;
        public Color FaceTeeth => faceTeeth;
        public Color WorldNightColour => worldNightColour;
        public float WorldNightIntensity => worldNightIntensity;
        public Color WorldDawnColour => worldDawnColour;
        public float WorldDawnIntensity => worldDawnIntensity;
        public string[] ActorLayers => actorLayers;
        public Color ActorNightColour => actorNightColour;
        public float ActorNightIntensity => actorNightIntensity;
        public Color ActorDawnColour => actorDawnColour;
        public float ActorDawnIntensity => actorDawnIntensity;
        public float DawnSeconds => dawnSeconds;
        public AnimationCurve DawnCurve => dawnCurve;
        public NightLightSettings Moon => moon;
        public NightLightSettings PigHole => pigHole;
        public NightLightSettings YardFire => yardFire;
        public NightLightSettings DangerLine => dangerLine;
        public Vector2 DangerLineSize => dangerLineSize;
        public float DangerLineFalloff => dangerLineFalloff;
        public bool ComboFlashOn => comboFlashOn;
        public int[] ComboMilestones => comboMilestones;
        public int ComboRepeatEvery => comboRepeatEvery;
        // These lists run from the first milestone (first entry) to the top one (last entry), however many milestones there are.
        public float[] ComboTierStrength => comboTierStrength;
        public Color ComboFlashColour => comboFlashColour;
        public float ComboWorldBoost => comboWorldBoost;
        public float ComboFloorLineBoost => comboFloorLineBoost;
        public float ComboAttack => comboAttack;
        public float ComboDecay => comboDecay;
        public float[] ComboScreenFlashAlpha => comboScreenFlashAlpha;
        public Color ComboScreenFlashColour => comboScreenFlashColour;
        public float ComboScreenFlashHold => comboScreenFlashHold;
        public float ComboScreenFlashDecay => comboScreenFlashDecay;
        public float[] ComboExtraWorldBoost => comboExtraWorldBoost;
        public float[] ComboExtraFloorLineBoost => comboExtraFloorLineBoost;
        public string ComboScreenFlashLayer => comboScreenFlashLayer;
        public int ComboScreenFlashOrder => comboScreenFlashOrder;
        public ComboFlashStyle ChainEndStyle => chainEndStyle;
        public float ChainEndDangerDimming => chainEndDangerDimming;
        public bool ChainEndAtDawn => chainEndAtDawn;
        /// <summary>
        /// Real seconds a sound that starts on ChainClosed should wait. Always 0 now: the fountain bursts when the last link
        /// leaves the screen, a moment BEFORE ChainClosed (it still has to reach the ground), so there is nothing to wait for.
        /// </summary>
        public float ChainEndBurstDelay => 0f;
        public bool HasFountain => chainEndStyle == ComboFlashStyle.Fountain || chainEndStyle == ComboFlashStyle.EdgeAndFountain;
        public bool HasEdge => chainEndStyle == ComboFlashStyle.EdgeBoost || chainEndStyle == ComboFlashStyle.EdgeAndWave
                               || chainEndStyle == ComboFlashStyle.EdgeAndFountain;
        public bool HasWave => chainEndStyle == ComboFlashStyle.ImpactWave || chainEndStyle == ComboFlashStyle.EdgeAndWave;
        public ChainEndPieces FountainPieces => fountainPieces;
        /// <summary>One of the piece colours (any non-negative number; white if there are none).</summary>
        public Color FountainColour(int any) =>
            fountainColours != null && fountainColours.Length > 0 ? fountainColours[any % fountainColours.Length] : Color.white;
        // Each pair: 0 = at the first milestone, 1 = at the top one.
        public float FountainPiecesPerRobot(int end) => TierValue(fountainPiecesPerRobot, end);
        public int FountainMaxPieces => fountainMaxPieces;
        public float FountainHeight(int end) => TierValue(fountainHeight, end);
        public float FountainSpread(int end) => TierValue(fountainSideReach, end);
        public float FountainPieceSize(int end) => TierValue(fountainPieceScale, end);
        public float FountainGlowWidth(int end) => TierValue(fountainGlowWidth, end);
        public float FountainGravity => fountainGravity;
        public float FountainBurstDelay => fountainBurstDelay;
        public float FountainStagger => fountainStagger;
        public float FountainSpin => fountainSpin;
        public Color FountainGlowColour => fountainGlowColour;
        public float FountainGlowRelease => fountainGlowRelease;
        public int FountainOrder => fountainOrder;
        public float ComboCloseRisePower => comboCloseRisePower;
        public float ComboCloseGrowthCap => comboCloseGrowthCap;
        public float ComboCloseGrowthRobots => comboCloseGrowthRobots;
        public float ComboPulseMinGap => comboPulseMinGap;
        public float SubtleWorldBoostShare => subtleWorldBoostShare;
        public float SubtleFloorLineShare => subtleFloorLineShare;
        public Color ComboEdgeColour => comboEdgeColour;
        public float[] ChainEndEdgeAlpha => chainEndEdgeAlpha;
        public float ChainEndEdgeBand => chainEndEdgeBand;
        public float ComboEdgeShape => comboEdgeShape;
        public float ComboEdgeSoftness => comboEdgeSoftness;
        public float ComboEdgeOpenScale => comboEdgeOpenScale;
        public float ComboEdgeAttack => comboEdgeAttack;
        public float ComboEdgeHold => comboEdgeHold;
        public float ComboEdgeRelease => comboEdgeRelease;
        public int ComboEdgeOrder => comboEdgeOrder;
        public Color ComboWaveColour => comboWaveColour;
        public float[] ComboWaveAlpha => comboWaveAlpha;
        public float ComboWaveStartRadius => comboWaveStartRadius;
        public float[] ComboWaveEndRadius => comboWaveEndRadius;
        public float ComboWaveSeconds => comboWaveSeconds;
        public float ComboWaveRise => comboWaveRise;
        public float ComboWaveWidthStart => comboWaveWidthStart;
        public float ComboWaveWidthEnd => comboWaveWidthEnd;
        public float ComboWaveSoftness => comboWaveSoftness;
        public int ComboWaveOrder => comboWaveOrder;
        public ComboWaveRenderer ComboWaveRenderer => comboWaveRenderer;
        public float[] ComboWaveSpriteWidths => comboWaveSpriteWidths;
        public ComboWaveBombRule ComboWaveWhenBombCaused => comboWaveWhenBombCaused;
        public float ComboWaveBombDelay => comboWaveBombDelay;
        public float ComboTierBlendSeconds => comboTierBlendSeconds;
        public bool ComboFreezeOn => comboFreezeOn;
        public float ComboFreezeSeconds(int tier) => TierValue(comboFreezeSeconds, tier);
        public float ComboFreezeTimeScale => comboFreezeTimeScale;
        public float ComboFreezeEaseSeconds => comboFreezeEaseSeconds;
        public float ComboFreezeMinGap => comboFreezeMinGap;
        // A tier's entry; a missing one = 0 (no extra).
        private static float TierValue(float[] values, int tier) =>
            values != null && tier >= 0 && tier < values.Length ? values[tier] : 0f;
        public bool DangerWarningOn => dangerWarningOn;
        public float DangerWarningStartDistance => dangerWarningStartDistance;
        public Color DangerWarningColour => dangerWarningColour;
        public float DangerWarningMaxBoost => dangerWarningMaxBoost;
        public float DangerWarningPulseSpeed => dangerWarningPulseSpeed;
        public float DangerWarningPulseDepth => dangerWarningPulseDepth;
        public float LineOffShare => lineOffShare;
        public float LineOnSeconds => lineOnSeconds;
        public float LineOffSeconds => lineOffSeconds;
        public Color LineOffColour => lineOffColour;
        public Color LineLitColour => lineLitColour;
        public Color LineCoreColour => lineCoreColour;
        public float LineCoreHeight => lineCoreHeight;
        public float LineFlareSeconds => lineFlareSeconds;
        public float LineFlareBoost => lineFlareBoost;
        public float LineFlareAtLine => lineFlareAtLine;
        public float LineFlareMinGap => lineFlareMinGap;
        public bool FloorLinesOn => floorLinesOn;
        public bool FloorLinesMatchDangerLine => floorLinesMatchDangerLine;
        public Color FloorLineColour => floorLineColour;
        public float FloorLineShare => floorLineShare;
        public float FloorLineAtDawn => floorLineAtDawn;
        public float FloorLineHeight => floorLineHeight;
        public Vector2 FloorLineSize => floorLineSize;
        public float FloorLineFalloff => floorLineFalloff;
        public float FloorLineNormalMapDistance => floorLineNormalMapDistance;
        public NormalMapSource[] NormalMaps => normalMaps;

        /// <summary>Editor seeding only (Piglings ▸ Lighting ▸ Create night lighting asset).</summary>
        public void SetNormalMaps(NormalMapSource[] sources) => normalMaps = sources;
    }

    /// <summary>How a big chain's end shows (#110). Full Screen Flash is the #105 look, kept for comparison.</summary>
    public enum ComboFlashStyle
    {
        FullScreenFlash = 0,
        EdgeBoost = 1,
        ImpactWave = 2,
        EdgeAndWave = 3,
        Fountain = 4,
        EdgeAndFountain = 5,
    }

    /// <summary>What the chain-end fountain throws up (#110).</summary>
    public enum ChainEndPieces
    {
        WolfbotParts = 0,
        Stars = 1,
        Sparks = 2,
    }

    /// <summary>How the impact wave ring is drawn (#110 review): a mesh, or ring textures on a sprite as a fallback.</summary>
    public enum ComboWaveRenderer
    {
        Mesh = 0,
        Sprite = 1,
    }

    /// <summary>What the impact wave does when its wolfbot was knocked loose by a bomb (#110 review: the rings would overlap).</summary>
    public enum ComboWaveBombRule
    {
        Skip = 0,
        Delay = 1,
        Same = 2,
    }

    /// <summary>One sprite texture the generator makes a normal map for, with the spike's per-family shape values.</summary>
    [Serializable]
    public sealed class NormalMapSource
    {
        [Tooltip("The sprite's texture (.png) or rig (.psb).")]
        public UnityEngine.Object source;
        [Tooltip("Map size as a share of the texture's size. Rounded UP to a multiple of 4 so the map compresses.")]
        [Range(0.1f, 1f)] public float scale = 1f;
        [Tooltip("How far in from the silhouette the edge rounds off (map pixels). Bigger = a softer, wider bevel.")]
        [Min(1f)] public float bevel = 14f;
        [Tooltip("How much the flat inner tones count as height (0 = silhouette only).")]
        [Range(0f, 1f)] public float tones = 0.3f;
    }
}
