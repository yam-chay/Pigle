using System;
using System.Collections.Generic;

namespace Piglings.Presentation
{
    /// <summary>
    /// Who steps back for whom (#123, Docs/Audio/mix.md). Every sound effect has a tier, 0 = the most important. While a sound
    /// plays its attack, every tier below it is turned down, further for a tier further below, and comes back right after. At once, not over
    /// a few frames (#182): what starts in the same frame is loudest right then. So a frame's sounds play most important first.
    /// Sounds of the same tier never touch each other, so a chain's knocks stay a melody. The idea of an HDR mix (loud,
    /// important sounds push the rest down) without its hardware: the Web mixer does volumes only, so it is done per voice.
    /// Engine-free, checked by CoreCheck.
    /// </summary>
    public sealed class MixTiers
    {
        public const int Count = 5;
        private readonly float[] _gain = new float[Count];
        private readonly float[] _to = new float[Count];
        private readonly float[] _until = new float[Count];

        public MixTiers()
        {
            for (int i = 0; i < Count; i++) { _gain[i] = _to[i] = 1f; _until[i] = float.NegativeInfinity; }
        }

        public float Gain(int tier) => _gain[Clamp(tier)];

        /// <summary>
        /// A sound of this tier starts. Steps[0] = the share one tier below keeps, Steps[1] two below… (the last one holds for
        /// anything further). Share = how strong it is (0..1): a soft hit asks for less room. Deepen multiplies them all (a big
        /// boom clears more). A new sound never makes a deeper one's room smaller while that still holds.
        /// </summary>
        public void Play(int tier, float share, float hold, float now, float[] steps, float deepen = 1f)
        {
            if (steps == null || steps.Length == 0) return;
            tier = Clamp(tier);
            for (int t = tier + 1; t < Count; t++)
            {
                float to = AudioMath.Lerp(1f, steps[Math.Min(t - tier, steps.Length) - 1] * deepen, share);
                bool held = now < _until[t];
                if (held && _to[t] < to) continue;   // someone more important already asked for more
                _to[t] = to;
                _until[t] = now + hold;
                if (to < _gain[t]) _gain[t] = to;
            }
        }

        /// <summary>A frame on: the tiers whose hold is over come back.</summary>
        public void Step(float now, float deltaTime, float release)
        {
            for (int t = 0; t < Count; t++) _gain[t] = AudioMath.Approach(_gain[t], now < _until[t] ? _to[t] : 1f, release, deltaTime);
        }

        /// <summary>Puts a frame's sounds in order: by tier, 0 first; those of one tier stay as they came.</summary>
        public static void MostImportantFirst<T>(List<T> sounds, Func<T, int> tier)
        {
            for (int i = 1; i < sounds.Count; i++)
            {
                var one = sounds[i];
                int rank = tier(one), k = i;
                for (; k > 0 && tier(sounds[k - 1]) > rank; k--) sounds[k] = sounds[k - 1];
                sounds[k] = one;
            }
        }

        private static int Clamp(int tier) => tier < 0 ? 0 : tier >= Count ? Count - 1 : tier;
    }
}
