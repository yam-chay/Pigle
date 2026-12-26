using System;
using System.Collections.Generic;

namespace Piglings.Definitions
{
    /// <summary>
    /// How wide the barn is (#129), as plain numbers: the one truth for the tower, its holds, the walls, the roof, the danger line,
    /// the spawns, the slice picker, the camera and the lights. Everything asks the TowerBuilder for it (TowerBuilder.Width).
    ///
    /// The barn grows by whole hold columns, the same distance to both sides, so the space between holds, and with it how balls
    /// bounce, never changes. default = the narrow barn, exactly as it was. Engine-free (CoreCheck).
    /// </summary>
    public readonly struct BarnWidth
    {
        /// <summary>The narrow barn: from wall to wall (world units). The scene is built for it.</summary>
        public const float Narrow = 4.4f;
        /// <summary>The narrow barn's roof, from eave to eave: the widest thing on it. A wider barn adds 2 × Grow.</summary>
        public const float NarrowRoof = 5.2f;
        /// <summary>The roof: past this far from the middle it moves out as it is, inside it it gets longer. The art does the same (Tools/Art/wide_barn.py).</summary>
        public const float RoofKnee = 1.35f;

        /// <summary>Hold columns more than the narrow barn.</summary>
        public readonly int Extra;
        /// <summary>The space between two columns (world units).</summary>
        public readonly float Column;

        public BarnWidth(int extra, float column) { Extra = Math.Max(0, extra); Column = Math.Max(0f, column); }

        /// <summary>How far each side is further out than on the narrow barn.</summary>
        public float Grow => Extra * Column / 2f;
        /// <summary>From eave to eave.</summary>
        public float Eaves => NarrowRoof + 2f * Grow;
        /// <summary>From wall to wall.</summary>
        public float Wall => Narrow + 2f * Grow;

        /// <summary>One column more for every floor above <paramref name="narrowFloors"/>, up to <paramref name="most"/>.</summary>
        public static int ExtraFor(int floors, int narrowFloors, int most) => Math.Max(0, Math.Min(floors - narrowFloors, most));

        /// <summary>Where a point of the roof goes (x from the barn's middle).</summary>
        public float Roof(float x) => Math.Abs(x) < RoofKnee ? x * (RoofKnee + Grow) / RoofKnee : x + (x > 0f ? Grow : -Grow);

        /// <summary>
        /// A slice's holds on this width. Each row (points at one height, left to right) gets Extra more: its ends keep their distance
        /// from the walls, the rest stand one Column apart around the middle. Rows stay in their order, so sockets still count left
        /// to right, row by row.
        /// </summary>
        public void Holds(IReadOnlyList<float> xs, IReadOnlyList<float> ys, List<float> outX, List<float> outY)
        {
            outX.Clear(); outY.Clear();
            for (int from = 0; from < xs.Count;)
            {
                int to = from + 1;
                while (to < xs.Count && ys[to] == ys[from]) to++;
                if (Extra == 0) for (int i = from; i < to; i++) { outX.Add(xs[i]); outY.Add(ys[i]); }
                else
                {
                    int count = to - from + Extra;
                    float middle = (xs[from] + xs[to - 1]) / 2f;
                    bool ends = to - from > 1;   // a single hold has no ends: its row grows around it
                    for (int j = 0; j < count; j++)
                    {
                        float x = middle + (j - (count - 1) / 2f) * Column;
                        if (ends && j == 0) x = xs[from] - Grow;
                        else if (ends && j == count - 1) x = xs[to - 1] + Grow;
                        outX.Add(x); outY.Add(ys[from]);
                    }
                }
                from = to;
            }
        }
    }
}
