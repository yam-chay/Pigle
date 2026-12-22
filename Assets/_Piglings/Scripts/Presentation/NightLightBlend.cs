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

        private static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
    }
}
