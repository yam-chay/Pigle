using System;
using Piglings.Events;
using Piglings.Runtime;

namespace Piglings.Simulation
{
    /// <summary>
    /// The looks and sounds of a chain's end were tuned by a count of wolfbots: gentle at 6, big at 10, all of it at 25 (Night Lighting ▸ Combo
    /// Milestones, Audio ▸ Chain End Cap Robots). Since #185 the night says how big a chain is, not the count. This puts that size back on the
    /// tuned scale: a good chain plays as the first milestone, a big one as the last, the night's record as the full thing. So only WHEN they
    /// play changed, never how they look.
    ///
    /// In Simulation because the freeze (ThrowController) reads it too, and Simulation can't reference Presentation. Engine-free (CoreCheck).
    /// </summary>
    public static class ComboMilestones
    {
        /// <summary>The count at which the biggest look is reached, where no asset says it.</summary>
        public const int Full = 25;

        /// <summary>The count of wolfbots whose look this chain gets. No milestones = 0: nothing plays.</summary>
        public static int For(ChainSize chain, int[] milestones, int full = Full)
        {
            if (milestones == null || milestones.Length == 0) return 0;
            int first = milestones[0], top = milestones[milestones.Length - 1];
            full = Math.Max(full, top);
            switch (chain.Step)
            {
                case ChainStep.Record: return full;
                case ChainStep.Big: return top + (int)((full - top) * Way(chain.Size, ChainSize.AtBig, 1f));
                // Rounding must never lift a chain to the next step.
                case ChainStep.Good: return Math.Max(first, Math.Min(top - 1, first + (int)((top - first) * Way(chain.Size, ChainSize.AtGood, ChainSize.AtBig))));
                default: return Math.Max(0, Math.Min(first - 1, (int)(first * Way(chain.Size, 0f, ChainSize.AtGood))));
            }
        }

        /// <summary>Which entry of a per-milestone list (the freeze's seconds) this step uses. -1 = none.</summary>
        public static int Tier(ChainStep step, int[] milestones) =>
            milestones == null || milestones.Length == 0 || step == ChainStep.Ordinary ? -1 : step == ChainStep.Good ? 0 : milestones.Length - 1;

        private static float Way(float at, float from, float to) => (at - from) / (to - from);
    }
}
