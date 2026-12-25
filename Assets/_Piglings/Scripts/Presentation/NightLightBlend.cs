using System;

namespace Piglings.Presentation
{
    /// <summary>
    /// The night lighting's maths (#92), engine-free so CoreCheck can test it: how much of night, dawn and day the
    /// scene shows. Dawn comes from the night (DawnReached, faded over Dawn Seconds); day comes from the flow's camera
    /// move (NightFlow.Daylight). Day always wins: the descent to the barn ends in plain daylight whatever the dawn did.
    /// </summary>
    public static class NightLightBlend
    {
        /// <summary>Weights of the three looks, each 0..1, summing to 1.</summary>
        public readonly struct Weights
        {
            public readonly float Night; public readonly float Dawn; public readonly float Day;
            public Weights(float night, float dawn, float day) { Night = night; Dawn = dawn; Day = day; }

            /// <summary>Blends three values (colour channels, intensities) by these weights.</summary>
            public float Mix(float night, float dawn, float day) => Night * night + Dawn * dawn + Day * day;
        }

        /// <param name="dawn">0 = night, 1 = full dawn (after the dawn fade).</param>
        /// <param name="daylight">NightFlow.Daylight: 0 = the night frame, 1 = the barn by day.</param>
        public static Weights Blend(float dawn, float daylight)
        {
            float d = Clamp01(dawn), day = Clamp01(daylight);
            return new Weights((1f - d) * (1f - day), d * (1f - day), day);
        }

        /// <summary>Linear progress of the dawn fade, 0..1; the definition's curve shapes it afterwards. Not started = 0.</summary>
        public static float DawnProgress(float secondsSinceDawn, float dawnSeconds)
        {
            if (secondsSinceDawn <= 0f) return 0f;
            if (dawnSeconds <= 0f) return 1f;
            return Clamp01(secondsSinceDawn / dawnSeconds);
        }

        /// <summary>
        /// A night light's strength as a share of its night intensity: all of it at night, AtDawn of it at full dawn,
        /// none by day.
        /// </summary>
        public static float LightShare(Weights w, float atDawn) => w.Night + w.Dawn * Clamp01(atDawn);

        /// <summary>
        /// The most a floor line may have of the danger line's strength when it is NOT set to match it. The danger line carries gameplay meaning (the
        /// robots must not cross it), so the floor lines (Yam, 2026-12-22: "that kind of light on all the lines") are the
        /// same family but always clearly weaker, whatever the asset says.
        /// </summary>
        public const float MaxFloorLineShare = 0.8f;

        /// <summary>A floor line's night intensity: its share of the danger line's, capped at MaxFloorLineShare.</summary>
        public static float FloorLineIntensity(float dangerLineIntensity, float share) =>
            Math.Max(0f, dangerLineIntensity) * Math.Max(0f, Math.Min(MaxFloorLineShare, share));

        /// <summary>
        /// The same, with the "match the danger line" switch (Yam's director, 2026-12-22: every line gets exactly the
        /// danger line's light). Matching = the danger line's intensity, uncapped; otherwise the capped share.
        /// </summary>
        public static float FloorLineIntensity(float dangerLineIntensity, float share, bool matchDangerLine) =>
            matchDangerLine ? Math.Max(0f, dangerLineIntensity) : FloorLineIntensity(dangerLineIntensity, share);

        /// <summary>
        /// The danger line's warning, 0..1: 0 while the highest climbing robot is Start Distance or more below the line,
        /// rising linearly to 1 at the line (and above it). No robot = -infinity = 0.
        /// </summary>
        public static float DangerWarning(float lineY, float highestRobotY, float startDistance)
        {
            if (float.IsNegativeInfinity(highestRobotY) || float.IsNaN(highestRobotY)) return 0f;
            float below = lineY - highestRobotY;
            if (below <= 0f) return 1f;
            if (startDistance <= 0f) return 0f;
            return Clamp01(1f - below / startDistance);
        }

        /// <summary>
        /// The warned danger line's intensity multiplier: 1 at rest; with a warning, up to 1 + maxBoost, pulsing.
        /// <paramref name="pulse"/> is 0..1 (a sine of time); <paramref name="pulseDepth"/> is how far the pulse dips.
        /// </summary>
        public static float DangerBoost(float warning, float maxBoost, float pulse, float pulseDepth)
        {
            float w = Clamp01(warning);
            float wave = 1f - Clamp01(pulseDepth) * (1f - Clamp01(pulse));
            return 1f + Math.Max(0f, maxBoost) * w * wave;
        }

        /// <summary>The warning line's switch (#143), one step of the frame: 0 = off, 1 = lit. On fast, off slower.</summary>
        public static float LineLit(float now, bool wolfbotOnLine, float onSeconds, float offSeconds, float deltaSeconds)
        {
            float seconds = wolfbotOnLine ? onSeconds : offSeconds;
            float step = seconds <= 0f ? 1f : Math.Max(0f, deltaSeconds) / seconds;
            return Clamp01(now + (wolfbotOnLine ? step : -step));
        }

        /// <summary>
        /// The bonus flare's strength: jumps to its peak as the bonus pays, then dies away over <paramref name="seconds"/>.
        /// The peak goes from <paramref name="atLine"/> (knocked off just past the line) to 1 (just before the roof).
        /// </summary>
        public static float LineFlare(float since, float seconds, float share, float atLine)
        {
            if (since < 0f || seconds <= 0f || since >= seconds) return 0f;
            float left = 1f - since / seconds;
            float low = Clamp01(atLine);
            return left * left * (low + (1f - low) * Clamp01(share));
        }

        /// <summary>
        /// Which combo flash a chain's running robot count earns (Yam's director, 2026-12-22): the index of the milestone it
        /// equals (5 → 0, 10 → 1), or, past the last milestone, the last tier again every <paramref name="repeatEvery"/>
        /// more (15, 20…; 0 = no repeat). -1 = no flash. Milestones are expected in rising order.
        /// </summary>
        public static int ComboTier(int dropped, int[] milestones, int repeatEvery) =>
            // One rule for the flash and the big combo's freeze (ThrowController): it lives in Simulation, which can't see us.
            Piglings.Simulation.ComboMilestones.Tier(dropped, milestones, repeatEvery);

        /// <summary>
        /// The flash's shape, 0..1, <paramref name="t"/> seconds after it started: a linear rise over Attack, then a fall
        /// (ease-out: fast at first) over Decay, then 0. Before the start = 0.
        /// </summary>
        public static float FlashEnvelope(float t, float attack, float decay)
        {
            if (t < 0f) return 0f;
            if (t < attack) return t / attack;
            float d = t - Math.Max(0f, attack);
            if (decay <= 0f || d >= decay) return 0f;
            float k = 1f - d / decay;
            return k * k;
        }

        /// <summary>
        /// The big combo's full-screen flash, 0..1: it pops to full at once, holds for <paramref name="hold"/> seconds,
        /// then falls ease-out over <paramref name="decay"/>. Before the start = 0.
        /// </summary>
        public static float ScreenFlash(float t, float hold, float decay)
        {
            if (t < 0f) return 0f;
            if (t < hold) return 1f;
            float d = t - Math.Max(0f, hold);
            if (decay <= 0f || d >= decay) return 0f;
            float k = 1f - d / decay;
            return k * k;
        }

        /// <summary>
        /// Photosensitivity floor (#110): combo pulses never come closer than this, whatever the asset says, so there are
        /// never more than 3 a second (the common guideline for flashing content).
        /// </summary>
        public const float MinComboPulseGap = 1f / 3f;

        /// <summary>Whether a new combo pulse may start now: the last one started at least the gap ago (never below the floor).</summary>
        public static bool ComboPulseAllowed(float now, float lastStart, float configuredGap) =>
            float.IsNegativeInfinity(lastStart) || now - lastStart >= Math.Max(MinComboPulseGap, configuredGap);

        /// <summary>
        /// A soft pulse, 0..1 (#110, the edge boost): a smooth rise over Attack (no pop), a hold at full, then an ease-out
        /// fall over Release. Before the start = 0.
        /// </summary>
        public static float SoftPulse(float t, float attack, float hold, float release)
        {
            if (t < 0f) return 0f;
            if (t < attack) { float x = t / attack; return x * x * (3f - 2f * x); }
            t -= Math.Max(0f, attack);
            if (t < hold) return 1f;
            t -= Math.Max(0f, hold);
            if (release <= 0f || t >= release) return 0f;
            float k = 1f - t / release;
            return k * k;
        }

        /// <summary>The impact wave's radius progress, 0..1: ease-out (fast start, slow soft end), 1 after Seconds.</summary>
        public static float WaveSpread(float t, float seconds)
        {
            if (t <= 0f) return 0f;
            if (seconds <= 0f || t >= seconds) return 1f;
            float k = 1f - t / seconds;
            return 1f - k * k * k;
        }

        /// <summary>The impact wave's strength, 0..1: fades in over Rise, then out to 0 at Seconds. 0 outside.</summary>
        public static float WaveStrength(float t, float seconds, float rise)
        {
            if (t < 0f || t >= seconds) return 0f;
            if (rise > 0f && t < rise) return t / rise;
            float span = seconds - Math.Max(0f, rise);
            if (span <= 0f) return 0f;
            float k = 1f - (t - Math.Max(0f, rise)) / span;
            return k * Math.Max(0f, k);
        }

        /// <summary>
        /// The edge glow's alpha at a point of the screen, 0..1: (u, v) are -1..1 across it, <paramref name="aspect"/> is
        /// width ÷ height. The band is measured on the screen's SHORT side — (1 − Inner) of half of it — so it is equally
        /// thick on every edge in landscape and portrait (#110 review: a stretched band covered the pig's hole in portrait).
        /// Shape rounds the corners (2 = round, higher = sharper); Softness ramps it toward the edge. The middle is always 0.
        /// </summary>
        public static float EdgeGlow(float u, float v, float aspect, float inner, float shape, float softness)
        {
            float a = aspect > 0f ? aspect : 1f;
            float hx = a >= 1f ? a : 1f, hy = a >= 1f ? 1f : 1f / a;   // half sizes, the short half = 1
            float band = Math.Max(0.0001f, 1f - Clamp01(inner));
            float ex = Clamp01(1f - (hx - Math.Abs(u) * hx) / band);
            float ey = Clamp01(1f - (hy - Math.Abs(v) * hy) / band);
            if (ex <= 0f && ey <= 0f) return 0f;
            double p = Math.Max(2f, shape);
            float r = Math.Min(1f, (float)Math.Pow(Math.Pow(ex, p) + Math.Pow(ey, p), 1.0 / p));
            return (float)Math.Pow(r, Math.Max(0.01f, softness));
        }

        /// <summary>The impact wave line's width (world units) as it spreads: thick at the start, thin at the end, like a shockwave.</summary>
        public static float WaveWidth(float spread, float widthStart, float widthEnd) =>
            Math.Max(0f, widthStart + (widthEnd - widthStart) * Clamp01(spread));

        /// <summary>The four radii of the wave's ring mesh: transparent → full → full → transparent. Never below 0.</summary>
        public readonly struct RingEdges
        {
            public readonly float InnerFade, Inner, Outer, OuterFade;
            public RingEdges(float innerFade, float inner, float outer, float outerFade)
            { InnerFade = innerFade; Inner = inner; Outer = outer; OuterFade = outerFade; }
        }

        /// <summary>
        /// The ring at <paramref name="radius"/>: a full line <paramref name="width"/> wide, fading over Softness × width on
        /// each side. It is a hollow band, so the inside is never filled (unlike the bomb's burst).
        /// </summary>
        public static RingEdges Ring(float radius, float width, float softness)
        {
            float half = Math.Max(0f, width) * 0.5f, soft = Math.Max(0f, width) * Math.Max(0f, softness);
            float r = Math.Max(0f, radius);
            return new RingEdges(Math.Max(0f, r - half - soft), Math.Max(0f, r - half), r + half, r + half + soft);
        }

        /// <summary>
        /// The ring's alpha at radius <paramref name="r"/>: 0 inside InnerFade, rising linearly to 1 at Inner, 1 to Outer,
        /// falling to 0 at OuterFade (the same profile as the mesh's vertex alphas), 0 outside.
        /// </summary>
        public static float RingAlphaAt(float r, RingEdges e)
        {
            if (r <= e.InnerFade || r >= e.OuterFade) return 0f;
            if (r < e.Inner) return (r - e.InnerFade) / Math.Max(0.0001f, e.Inner - e.InnerFade);
            if (r <= e.Outer) return 1f;
            return (e.OuterFade - r) / Math.Max(0.0001f, e.OuterFade - e.Outer);
        }

        /// <summary>
        /// The sprite fallback's ring in texture space (radius 1 = the texture's edge): a line <paramref name="widthShare"/>
        /// of its radius wide whose outer fade ends exactly at 1. Returns that ring's centre radius.
        /// </summary>
        public static float SpriteRingRadius(float widthShare, float softness) =>
            1f / (1f + Math.Max(0f, widthShare) * (0.5f + Math.Max(0f, softness)));

        /// <summary>The index of the width share closest to <paramref name="share"/> (the sprite fallback's texture to show). -1 = none.</summary>
        public static int ClosestWidth(float[] shares, float share)
        {
            if (shares == null) return -1;
            int best = -1; float bestDiff = float.MaxValue;
            for (int i = 0; i < shares.Length; i++)
            {
                if (!(shares[i] > 0f)) continue;
                float d = Math.Abs(shares[i] - share);
                if (d < bestDiff) { bestDiff = d; best = i; }
            }
            return best;
        }

        /// <summary>
        /// The chain-close flash's size (Yam, 2026-12-24: once per chain, at its close): -1 below the first milestone (no
        /// flash); 0 at the first (gentle) rising to 1 at the last (big), shaped by RisePower (2 = like the camera shake's
        /// trauma²: slow, then faster); 1 past the last. One milestone = 1 from it on. No milestones = -1.
        /// </summary>
        public static float ComboCloseRamp(int dropped, int[] milestones, float risePower)
        {
            if (milestones == null || milestones.Length == 0 || dropped < milestones[0]) return -1f;
            int first = milestones[0], top = milestones[milestones.Length - 1];
            if (top <= first || dropped >= top) return 1f;
            float t = (dropped - first) / (float)(top - first);
            return (float)Math.Pow(t, Math.Max(0.01f, risePower));
        }

        /// <summary>
        /// Past the last milestone the flash keeps growing slowly toward Cap (1 = no growth), never past it: about two
        /// thirds of the way after GrowthRobots more. 1 up to the last milestone.
        /// </summary>
        public static float ComboCloseGrowth(int dropped, int[] milestones, float cap, float growthRobots)
        {
            if (milestones == null || milestones.Length == 0 || cap <= 1f) return 1f;
            int beyond = dropped - milestones[milestones.Length - 1];
            if (beyond <= 0) return 1f;
            return 1f + (cap - 1f) * (1f - (float)Math.Exp(-beyond / Math.Max(0.5f, growthRobots)));
        }

        /// <summary>A per-tier value at this size: from the first tier's value to the top's by Ramp, times Growth.</summary>
        public static float Sized(float firstValue, float topValue, float ramp, float growth) =>
            (firstValue + (topValue - firstValue) * Clamp01(ramp)) * Math.Max(1f, growth);

        /// <summary>
        /// A list's value at this size: its FIRST entry at the first milestone, its LAST at the top one, whatever the number
        /// of milestones (reading the list by milestone number gave 0 once a third was added). Empty = <paramref name="missing"/>.
        /// </summary>
        public static float SizedEnds(float[] ends, float ramp, float growth, float missing = 0f) =>
            ends == null || ends.Length == 0 ? Sized(missing, missing, ramp, growth) : Sized(ends[0], ends[ends.Length - 1], ramp, growth);

        /// <summary>
        /// How strongly the edge glow and the fountain show, 0..1: never by day; at dawn only if allowed; a danger
        /// warning dims them by up to <paramref name="dangerDimming"/> (0 = not at all, 1 = a full warning hides them).
        /// </summary>
        public static float ChainEndStrength(float night, float day, float warning, float dangerDimming, bool atDawn) =>
            Clamp01(atDawn ? 1f - day : night) * (1f - Clamp01(warning) * Clamp01(dangerDimming));

        /// <summary>
        /// How far a higher tier has taken over a running pulse, 0..1 (smooth), <paramref name="t"/> real seconds after it
        /// came. Seconds 0 = at once.
        /// </summary>
        public static float TierBlend(float t, float seconds)
        {
            if (seconds <= 0f || t >= seconds) return 1f;
            if (t <= 0f) return 0f;
            float x = t / seconds;
            return x * x * (3f - 2f * x);
        }

        private static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
    }
}
