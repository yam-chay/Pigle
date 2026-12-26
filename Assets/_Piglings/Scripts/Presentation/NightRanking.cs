using System.Collections.Generic;
using Piglings.Meta;
using Piglings.Runtime;

namespace Piglings.Presentation
{
    /// <summary>What stands out in the night's result (#148). Engine-free (CoreCheck).</summary>
    public static class NightRanking
    {
        /// <summary>The hour (1-based) of the night's best throw. The first one keeps it on a tie, as in the night. 0 = nothing scored.</summary>
        public static int BestHour(IReadOnlyList<HourStats> hours)
        {
            int best = 0, most = 0;
            for (int i = 0; hours != null && i < hours.Count; i++)
                if (hours[i] != null && hours[i].BestThrow > most) { most = hours[i].BestThrow; best = i + 1; }
            return best;
        }

        /// <summary>An hour's best throw; 0 if there was none, or the hour was never played.</summary>
        public static int BestOf(IReadOnlyList<HourStats> hours, int hour) =>
            hours != null && hour >= 1 && hour <= hours.Count && hours[hour - 1] != null ? hours[hour - 1].BestThrow : 0;

        /// <summary>
        /// NEW BEST EVER: only for what the board shows (the score, the best throw, the longest chain), so the player can see what it's about.
        /// </summary>
        public static bool IsBestEver(RecordsBroken broken) => broken.BestNightScore || broken.BestThrow || broken.LongestChain;

        /// <summary>What was missing to the hour being played when the night was lost.</summary>
        public static int Missing(int target, int score) => target > score ? target - score : 0;
    }
}
