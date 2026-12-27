using System;
using Piglings.Events;

namespace Piglings.Runtime
{
    /// <summary>
    /// How big one chain is for the night it falls in (#185): its step, and the same thing as a number for whatever grows smoothly.
    /// ChainSizes (Rules) decides it; sound, light, the freeze, the shake and the wolf only read it. Nobody else says what "big" is.
    /// </summary>
    public readonly struct ChainSize
    {
        /// <summary>Where the steps lie on Size. A record is always 1.</summary>
        public const float AtGood = 0.25f, AtBig = 0.5f;

        public readonly ChainStep Step;
        /// <summary>0..1: a good chain starts at 0.25, a big one at 0.5, and 1 is twice a big one, or the night's record.</summary>
        public readonly float Size;
        /// <summary>The points it would bring if it closed now, and the points a big chain brings in the hour it was thrown in.</summary>
        public readonly int Worth, Big;

        public ChainSize(ChainStep step, int worth, int good, int big)
        {
            Step = step; Worth = worth; Big = big;
            // From the step, not only from the points, so the number can never disagree with the name.
            switch (step)
            {
                case ChainStep.Record: Size = 1f; break;
                case ChainStep.Big: Size = AtBig + (1f - AtBig) * Way(worth, big, 2f * big); break;
                case ChainStep.Good: Size = AtGood + (AtBig - AtGood) * Way(worth, good, big); break;
                default: Size = AtGood * Way(worth, 0f, good); break;
            }
        }

        private static float Way(float at, float from, float to) => to <= from ? 0f : Math.Max(0f, Math.Min(1f, (at - from) / (to - from)));
    }
}
