using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// Where the n-th item of a pile sits, as an offset from the pile's anchor: a pyramid, bottom row first.
    /// The bottom row holds bottomRow items, each row above one fewer, every row centred on the anchor.
    /// bottomRow 1 = a single column (a stack).
    ///
    /// Engine-free (plain floats) so Tools/CoreCheck can check it. Shared by every pile that mirrors a count with
    /// real objects — the stone pile today, the peg shelf and per-weapon ammo containers next.
    /// </summary>
    public static class PileLayout
    {
        public static void Pyramid(int index, int bottomRow, float spacing, float rowHeight, out float x, out float y)
        {
            int row = 0, inRow = Math.Max(1, bottomRow);
            index = Math.Max(0, index);
            while (index >= inRow)
            {
                index -= inRow;
                row++;
                inRow = Math.Max(1, bottomRow - row);
            }
            x = (index - (inRow - 1) * 0.5f) * spacing;
            y = row * rowHeight;
        }

        /// <summary>How many things a pyramid on this bottom row holds before it becomes a column.</summary>
        public static int Capacity(int bottomRow)
        {
            int row = Math.Max(1, bottomRow);
            return row * (row + 1) / 2;
        }

        /// <summary>
        /// The bottom row that makes this many stones look like a pile (#147, Yam's layout): few stones get a short row, so 6 still
        /// make a small pyramid. Never wider than <paramref name="most"/>, unless the count wouldn't fit under a peak any more.
        /// </summary>
        public static int BottomRow(int count, int most)
        {
            int row = Math.Max(3, Math.Min(Math.Max(3, most), (int)Math.Sqrt(2.6 * Math.Max(0, count))));
            while (Capacity(row) < count) row++;
            return row;
        }

        /// <summary>
        /// The same pyramid, but laid by hand: each stone a little off its place, turned, and not quite the same size (#147). A given
        /// place always gets the same stone, so nothing jumps when the count changes. Spacing, row height and offsets are in stone
        /// diameters; x and y come back in the diameter's units.
        /// </summary>
        public static PileSpot Loose(int index, int bottomRow, float spacing, float rowHeight, float diameter)
        {
            index = Math.Max(0, index);
            Pyramid(index, bottomRow, spacing, rowHeight, out float x, out float y);
            int k = index % Hand.GetLength(0);
            // The bottom row stands on the ground: only the rows above settle up or down.
            float settle = y > 0f ? Hand[k, 1] : 0f;
            return new PileSpot((x + Hand[k, 0]) * diameter, (y + settle + Hand[k, 2]) * diameter, Hand[k, 3], Hand[k, 4]);
        }

        // The approved picture's own numbers (#147), one row per place: sideways, settle (rows above the first), up, turn (degrees), size.
        private static readonly float[,] Hand =
        {
            { 0.014f, 0.011f, 0.012f, -17.7f, 1.021f },
            { 0.044f, -0.031f, -0.012f, -11.1f, 1.031f },
            { 0.015f, -0.019f, -0.011f, 9.0f, 1.038f },
            { 0.041f, -0.009f, -0.020f, 4.8f, 0.960f },
            { -0.037f, -0.007f, -0.010f, -8.2f, 1.026f },
            { 0.035f, -0.011f, 0.015f, 4.2f, 0.950f },
            { -0.049f, 0.010f, -0.019f, -10.0f, 1.029f },
            { -0.016f, -0.022f, -0.005f, 12.7f, 0.992f },
            { 0.029f, -0.016f, 0.012f, 13.5f, 0.959f },
            { 0.021f, -0.043f, 0.005f, -9.0f, 0.953f },
            { -0.022f, 0.009f, -0.013f, 6.4f, 1.027f },
            { 0.009f, -0.034f, -0.003f, 15.4f, 1.009f },
            { 0.000f, -0.043f, 0.015f, -8.0f, 0.983f },
            { -0.002f, -0.006f, -0.000f, 15.3f, 1.032f },
            { -0.004f, -0.020f, 0.020f, -2.9f, 0.973f },
            { -0.045f, -0.029f, 0.001f, -2.6f, 0.978f },
            { 0.043f, -0.005f, 0.010f, -7.8f, 0.940f },
            { 0.020f, -0.040f, -0.015f, 13.2f, 1.041f },
            { 0.029f, 0.023f, 0.019f, -14.0f, 1.025f },
            { -0.051f, 0.022f, 0.013f, 14.9f, 1.042f },
            { 0.008f, -0.039f, 0.010f, -4.2f, 1.005f },
            { -0.046f, 0.012f, 0.012f, 14.6f, 1.037f },
            { -0.036f, 0.018f, -0.002f, 2.0f, 1.017f },
            { -0.047f, -0.017f, -0.002f, -12.8f, 0.987f },
            { -0.048f, 0.007f, -0.019f, 1.3f, 1.043f },
            { -0.015f, -0.039f, 0.019f, -12.4f, 0.986f },
            { 0.020f, 0.020f, 0.017f, -4.2f, 1.014f },
            { -0.054f, 0.016f, -0.003f, 15.6f, 0.942f },
        };
    }

    /// <summary>One place in a hand-laid pile: the offset from the pile's anchor, the turn (degrees, + = left) and the size (1 = the stone's own).</summary>
    public readonly struct PileSpot
    {
        public readonly float X, Y, Turn, Size;
        public PileSpot(float x, float y, float turn, float size) { X = x; Y = y; Turn = turn; Size = size; }
    }
}
