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
        /// The edge glow's alpha at a point of its texture, 0..1: (u, v) are -1..1 from the centre. The distance is a
        /// superellipse (Shape 2 = oval, higher = the screen's rectangle); 0 inside Inner, rising to 1 at the edge, ramped
        /// by Softness. The centre is always 0: the glow never covers the middle of the screen.
        /// </summary>
        public static float EdgeGlow(float u, float v, float inner, float shape, float softness)
        {
            double p = Math.Max(2f, shape);
            float r = (float)Math.Pow(Math.Pow(Math.Abs(u), p) + Math.Pow(Math.Abs(v), p), 1.0 / p);
            if (r <= inner) return 0f;
            float x = Clamp01((r - inner) / Math.Max(0.0001f, 1f - inner));
            return (float)Math.Pow(x, Math.Max(0.01f, softness));
        }

        /// <summary>
        /// The impact wave ring's alpha at radius <paramref name="r"/> of its texture (0 = centre, 1 = the texture's edge):
        /// a hollow line of width Thickness whose outer soft edge ends at 1, with Softness of fade on each side.
        /// Everything inside the line is 0 — a ring, never a filled burst like the bomb's.
        /// </summary>
        public static float RingAlpha(float r, float thickness, float softness)
        {
            float soft = Math.Max(0.0001f, softness);
            float half = Math.Max(0f, thickness) * 0.5f;
            float centre = 1f - soft - half;
            float d = Math.Abs(r - centre) - half;
            if (d <= 0f) return 1f;
            float x = Clamp01(1f - d / soft);
            return x * x * (3f - 2f * x);
        }

        private static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
    }
}
