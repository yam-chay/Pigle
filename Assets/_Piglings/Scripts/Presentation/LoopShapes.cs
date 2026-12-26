using System;

namespace Piglings.Presentation
{
    /// <summary>
    /// The shapes of the loop without buttons (#148), drawn once in code like the art polish's: the floating arrow. x and y in -1..1, y up.
    /// Engine-free (CoreCheck).
    /// </summary>
    public static class LoopShapes
    {
        // The sketch's arrow, pointing down: a short wide shaft and a broad head.
        private static readonly float[] ArrowCorners =
        {
            -0.26f, 0.72f, 0.26f, 0.72f, 0.26f, 0.06f, 0.70f, 0.06f, 0f, -0.68f, -0.70f, 0.06f, -0.26f, 0.06f,
        };

        /// <summary>How far outside the arrow's edge a point is (negative inside).</summary>
        public static float Arrow(float x, float y) => Outside(ArrowCorners, x, y);

        /// <summary>The distance to a closed outline (x, y pairs, any order), negative inside.</summary>
        public static float Outside(float[] corners, float x, float y)
        {
            int n = corners.Length / 2;
            float nearest = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float ax = corners[i * 2], ay = corners[i * 2 + 1], bx = corners[j * 2], by = corners[j * 2 + 1];
                float ex = bx - ax, ey = by - ay, px = x - ax, py = y - ay;
                float t = Math.Max(0f, Math.Min(1f, (px * ex + py * ey) / Math.Max(1e-9f, ex * ex + ey * ey)));
                float dx = px - ex * t, dy = py - ey * t;
                nearest = Math.Min(nearest, dx * dx + dy * dy);
                if (ay > y != by > y && x < (bx - ax) * (y - ay) / (by - ay) + ax) inside = !inside;
            }
            float d = (float)Math.Sqrt(nearest);
            return inside ? -d : d;
        }
    }
}
