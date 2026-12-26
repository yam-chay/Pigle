using System;

namespace Piglings.Rules
{
    /// <summary>
    /// When groups of wolfbots come and how many are in one (#167). Left to itself a group is as many as the night would have sent one by one
    /// in that time, and the time is then fitted to the whole number, so a night sends exactly as many a minute as it did.
    /// </summary>
    public static class GroupSchedule
    {
        public const int Fewest = 2, Most = 16;

        /// <param name="seconds">Between two groups.</param>
        /// <param name="interval">Seconds between two wolfbots when they come one by one.</param>
        /// <param name="size">0 = as many as the night sends in that time.</param>
        public static int Size(float seconds, float interval, int size)
        {
            int n = size > 0 ? size : (int)Math.Round(seconds / Math.Max(0.01f, interval));
            return Math.Max(Fewest, Math.Min(Most, n));
        }

        /// <summary>The seconds there really are between two groups. With a size chosen by hand they are the ones asked for.</summary>
        public static float Seconds(float seconds, float interval, int size) =>
            Math.Max(1f, size > 0 ? seconds : Size(seconds, interval, 0) * interval);
    }

    /// <summary>
    /// How a group climbs: a wedge, one in front, then 2, 3 and rows of 4 at most, close enough to read as one bunch and just too far apart to
    /// overlap (a wolfbot is 0.35 across).
    /// </summary>
    public static class GroupShape
    {
        public const float Side = 0.42f, Row = 0.38f;
        private const int Widest = 4;

        /// <summary>Where number <paramref name="i"/> of <paramref name="size"/> climbs: to the side of the group's middle, and below the first one.</summary>
        public static void Place(int i, int size, out float side, out float below)
        {
            int row = 0, first = 0;
            while (i >= first + InRow(row)) { first += InRow(row); row++; }
            int here = Math.Min(InRow(row), size - first);   // the last row may be short: it still stands in the middle
            side = (i - first - (here - 1) / 2f) * Side;
            below = row * Row;
        }

        /// <summary>From the group's middle to its outermost wolfbot's.</summary>
        public static float HalfWidth(int size)
        {
            float half = 0f;
            for (int i = 0; i < size; i++) { Place(i, size, out float side, out _); half = Math.Max(half, Math.Abs(side)); }
            return half;
        }

        private static int InRow(int row) => Math.Min(row + 1, Widest);

        /// <summary>
        /// The group's middle when it is <paramref name="half"/> wide to each side: moved in from a wall it would go through. So a group that
        /// opens beside a wall opens away from it, and nobody ends up on top of another. Too wide for the wall = the wall's middle.
        /// </summary>
        public static float Middle(float x, float half, float left, float right) =>
            right - left <= 2f * half ? (left + right) / 2f : Math.Max(left + half, Math.Min(right - half, x));
    }

    /// <summary>Where each group comes up: anywhere on the wall, but never where the last one did. The same seed gives the same places.</summary>
    public sealed class GroupPlaces
    {
        /// <summary>At least this far from the last one, or 0.4 of the wall if that is less (so there is always somewhere to go).</summary>
        public const float Apart = 1.4f;

        private readonly Random _random;
        private float _last = float.NaN;

        public GroupPlaces(int seed) => _random = new Random(seed);

        /// <summary>The next group's middle, with all of the group between left and right.</summary>
        public float Next(float left, float right, float half)
        {
            float from = left + half, to = right - half;
            if (to <= from) return _last = (left + right) / 2f;
            float apart = float.IsNaN(_last) ? 0f : Math.Min(Apart, 0.4f * (to - from));
            float roll = (float)_random.NextDouble();
            if (apart <= 0f) return _last = from + roll * (to - from);
            // The two stretches that are far enough, as one: past the end of the first, on into the second.
            float before = Math.Max(0f, Math.Min(_last - apart, to) - from), after = Math.Max(0f, to - Math.Max(_last + apart, from));
            float at = roll * (before + after);
            return _last = at < before ? from + at : to - (before + after - at);
        }
    }
}
