using System;

namespace Piglings.Definitions
{
    /// <summary>
    /// Where the night's stars stand before anyone tunes them. Points are on a 1920×1080 picture, from its top left corner (x right, y down).
    /// <see cref="Column"/> (#168, Yam's sketch): one star per hour in a gentle curve down the right edge, and the moon goes down it to dawn.
    /// NightStarsDefinition starts from these. <see cref="For"/> (#139): the line over the barn from before, for "back to before".
    /// Engine-free: CoreCheck holds them clear of the roof, the board and the equation on every barn.
    /// </summary>
    public static class StarPlaces
    {
        public const float Width = 1920f, Height = 1080f;

        // The column: from the first star to where the moon sets, bulging right in the middle.
        private const float ColumnTop = 110f, ColumnBottom = 1010f, ColumnSide = 1822f, ColumnBulge = 46f;
        /// <summary>Where the moon sets, at the column's foot, and the point its last way bends toward. The same for every night length.</summary>
        public const float SetsX = ColumnSide - ColumnBulge, SetsY = ColumnBottom, BendX = 1800f, BendY = 930f;

        /// <summary>The column's stars for a night of this many hours (x, y pairs), top to bottom, evenly apart.</summary>
        public static float[] Column(int hours)
        {
            hours = Math.Max(1, hours);
            var at = new float[hours * 2];
            float middle = (ColumnTop + ColumnBottom) / 2f, half = (ColumnBottom - ColumnTop) / 2f;
            for (int i = 0; i < hours; i++)
            {
                float y = ColumnTop + (ColumnBottom - ColumnTop) * i / hours, off = (y - middle) / half;
                at[i * 2] = (float)Math.Round(ColumnSide - ColumnBulge * off * off);
                at[i * 2 + 1] = (float)Math.Round(y);
            }
            return at;
        }

        private static readonly float[][] Sets =
        {
            // x, y, x, y … one row per night length.
            new[] { 512f, 152f, 1136f, 72f, 1766f, 140f },                                                                     // 3 hours
            new[] { 512f, 152f, 930f, 74f, 1348f, 100f, 1766f, 140f },                                                         // 4
            new[] { 512f, 152f, 826f, 72f, 1136f, 98f, 1452f, 64f, 1766f, 140f },                                              // 5
            new[] { 512f, 156f, 756f, 78f, 1010f, 100f, 1264f, 62f, 1514f, 104f, 1768f, 140f },                                // 6
            new[] { 512f, 156f, 716f, 82f, 926f, 104f, 1140f, 62f, 1352f, 98f, 1560f, 66f, 1768f, 142f },                      // 7
        };

        /// <summary>The line over the barn, as before #168: the places for a night of this many hours (x, y pairs). A length nobody drew is spread evenly along the same line.</summary>
        public static float[] For(int hours)
        {
            hours = Math.Max(1, hours);
            foreach (var set in Sets) if (set.Length == hours * 2) return (float[])set.Clone();
            var spread = new float[hours * 2];
            for (int i = 0; i < hours; i++)
            {
                spread[i * 2] = hours == 1 ? 512f : 512f + (1766f - 512f) * i / (hours - 1);
                spread[i * 2 + 1] = i == 0 || i == hours - 1 ? 148f : i % 2 == 1 ? 74f : 100f;
            }
            return spread;
        }
    }
}
