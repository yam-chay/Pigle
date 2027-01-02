using System;

namespace Piglings.Presentation
{
    /// <summary>
    /// The ghost hand of the lessons (#190), drawn once in code like the floating arrow: a mitten with one finger out, pointing up. x and y in -1..1, y up.
    /// The finger's tip is at (TipX, TipY). Engine-free (CoreCheck).
    /// </summary>
    public static class LessonShapes
    {
        public const float TipX = -0.16f, TipY = 0.80f;

        /// <summary>How far outside the hand's edge a point is (negative inside).</summary>
        public static float Hand(float x, float y)
        {
            float finger = Stick(x, y, TipX, TipY - 0.17f, -0.16f, -0.2f, 0.17f);
            float palm = Box(x - 0.1f, y + 0.36f, 0.40f, 0.34f, 0.24f);
            float thumb = Stick(x, y, -0.55f, -0.06f, -0.22f, -0.42f, 0.14f);
            return Math.Min(Math.Min(finger, palm), thumb);
        }

        /// <summary>How near a point is to the lines between the bent fingers (0 = on one).</summary>
        public static float Folds(float x, float y)
        {
            float near = float.MaxValue;
            for (int i = 0; i < 3; i++) near = Math.Min(near, Stick(x, y, 0.05f + i * 0.19f, -0.04f - i * 0.02f, 0.05f + i * 0.19f, -0.24f, 0f));
            return near;
        }

        private static float Stick(float x, float y, float ax, float ay, float bx, float by, float thick)
        {
            float ex = bx - ax, ey = by - ay, px = x - ax, py = y - ay;
            float t = Math.Max(0f, Math.Min(1f, (px * ex + py * ey) / Math.Max(1e-9f, ex * ex + ey * ey)));
            float dx = px - ex * t, dy = py - ey * t;
            return (float)Math.Sqrt(dx * dx + dy * dy) - thick;
        }

        private static float Box(float x, float y, float halfW, float halfH, float round)
        {
            float dx = Math.Abs(x) - halfW + round, dy = Math.Abs(y) - halfH + round;
            float ox = Math.Max(dx, 0f), oy = Math.Max(dy, 0f);
            return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(dx, dy), 0f) - round;
        }
    }
}
