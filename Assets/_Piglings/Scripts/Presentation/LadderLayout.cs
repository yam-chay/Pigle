using System;

namespace Piglings.Presentation
{
    /// <summary>
    /// The hour ladder's places (#139): hour 1 at the foot, dawn at the top, and the hour being played is the tall rung. While an hour
    /// turns, the tall rung moves up to the next one. y counts down from the board's top, like the approved sketch. Engine-free, for CoreCheck.
    /// </summary>
    public static class LadderLayout
    {
        /// <summary>A small rung's height: what the tall one leaves, but on a short night never more than <paramref name="mostSmall"/> (the tall one takes the rest).</summary>
        public static float Small(int hours, float top, float bottom, float tall, float mostSmall) =>
            hours <= 1 ? 0f : Math.Max(0f, Math.Min(mostSmall, (bottom - top - tall) / (hours - 1)));

        /// <summary>The y of rung <paramref name="rung"/>'s foot (1-based; hours + 1 = the top, dawn).</summary>
        public static float Foot(int rung, int hours, int hour, float turn, float top, float bottom, float tall, float mostSmall)
        {
            float small = Small(hours, top, bottom, tall, mostSmall), big = bottom - top - small * Math.Max(0, hours - 1);
            float now = FootAt(rung, hour, bottom, small, big), then = FootAt(rung, Math.Min(hour + 1, hours), bottom, small, big);
            float t = turn < 0f ? 0f : turn > 1f ? 1f : turn;
            return now + (then - now) * t * t * (3f - 2f * t);
        }

        /// <summary>
        /// The same rung while the ladder turns into the night's result (#148): every hour the same height, under the score, which takes the top.
        /// <paramref name="result"/> 0 = the night's ladder, 1 = the result's.
        /// </summary>
        public static float ResultFoot(float foot, int rung, int hours, float result, float resultTop, float bottom)
        {
            float r = result < 0f ? 0f : result > 1f ? 1f : result;
            float even = bottom - (rung - 1) * (bottom - resultTop) / Math.Max(1, hours);
            return foot + (even - foot) * r * r * (3f - 2f * r);
        }

        private static float FootAt(int rung, int tallRung, float bottom, float small, float big) =>
            bottom - (rung - 1) * small - (rung > tallRung ? big - small : 0f);
    }
}
