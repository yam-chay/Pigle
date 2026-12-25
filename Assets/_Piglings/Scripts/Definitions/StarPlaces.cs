using System;

namespace Piglings.Definitions
{
    /// <summary>
    /// Where the night's stars stand before anyone tunes them (#139, the approved sketch): one per hour, on a line over the barn, left to
    /// right. Points are on a 1920×1080 picture, from its top left corner (x right, y down). NightStarsDefinition starts from these.
    /// The lowest a star may be is set by the roof: the camera keeps 15% of the picture (162) free over the chimney.
    /// Engine-free: CoreCheck holds them clear of the roof, the board and the equation on every barn.
    /// </summary>
    public static class StarPlaces
    {
        public const float Width = 1920f, Height = 1080f;

        private static readonly float[][] Sets =
        {
            // x, y, x, y … one row per night length.
            new[] { 512f, 152f, 1136f, 72f, 1766f, 140f },                                                                     // 3 hours
            new[] { 512f, 152f, 930f, 74f, 1348f, 100f, 1766f, 140f },                                                         // 4
            new[] { 512f, 152f, 826f, 72f, 1136f, 98f, 1452f, 64f, 1766f, 140f },                                              // 5
            new[] { 512f, 156f, 756f, 78f, 1010f, 100f, 1264f, 62f, 1514f, 104f, 1768f, 140f },                                // 6
            new[] { 512f, 156f, 716f, 82f, 926f, 104f, 1140f, 62f, 1352f, 98f, 1560f, 66f, 1768f, 142f },                      // 7
        };

        /// <summary>The places for a night of this many hours (x, y pairs). A length nobody drew is spread evenly along the same line.</summary>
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
