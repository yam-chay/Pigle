using System;

namespace Piglings.Presentation
{
    /// <summary>The small shapes drawn once at runtime (#128): the wall shadows and the robot's angry face.</summary>
    public enum PolishShape { BallShadow, RobotShadow, Brows, Snarl }

    /// <summary>
    /// Their maths, engine-free so CoreCheck can test it. A shape lives in a square, u and v in -1..1 (v up). For the
    /// shadows and the face, 1 is <see cref="Reach"/> ball radii from the ball's centre, so one scale fits any robot size
    /// and the face needs no offset of its own.
    /// </summary>
    public static class PolishShapes
    {
        /// <summary>Half the square's side, in ball radii: far enough for the ears and the raised paws.</summary>
        public const float Reach = 2f;

        /// <summary>
        /// How angry a climbing robot is, 0..1: 0 further than <paramref name="start"/> below the danger line, 1 from
        /// <paramref name="full"/> below it and up. Smooth at both ends, so it grows on the face instead of popping.
        /// </summary>
        public static float Anger(float lineY, float robotY, float start, float full)
        {
            float below = lineY - robotY;
            if (start <= full) return below <= full ? 1f : 0f;
            float t = Clamp01((start - below) / (start - full));
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// A shape's alpha and tone (0 = its dark, 1 = its light, for the snarl's teeth) at a point. <paramref name="soft"/> =
        /// the width of its smooth edge.
        /// </summary>
        public static void Paint(PolishShape shape, float u, float v, float soft, out float alpha, out float tone)
        {
            float x = u * Reach, y = v * Reach, s = soft * Reach;
            tone = 0f;
            float d;   // distance to the shape's edge, negative inside, in ball radii
            switch (shape)
            {
                case PolishShape.BallShadow:
                    d = Length(x, y) - 1f;
                    break;
                case PolishShape.RobotShadow:
                {
                    // From wolfbot_parts.json at rest: the ball, two ears, two raised arms, two legs and the tail.
                    float ax = Math.Abs(x);
                    d = Length(x, y) - 1f;
                    d = Math.Min(d, Triangle(ax, y, 0.18f, 0.9f, 0.82f, 0.55f, 0.58f, 1.68f));
                    d = Math.Min(d, Math.Min(Limb(ax, y, 0.85f, 0.45f, 1.08f, 0.54f, 0.2f), Limb(ax, y, 1.08f, 0.54f, 1.26f, 1.02f, 0.15f)));
                    d = Math.Min(d, Limb(ax, y, 0.5f, -0.8f, 0.55f, -1.5f, 0.17f));
                    d = Math.Min(d, Limb(x, y, 0f, -0.9f, 0f, -1.58f, 0.13f));
                    break;
                }
                case PolishShape.Brows:
                {
                    // Two wedges, thick and low by the nose: they cut the top off the round eyes, which is what reads as angry.
                    float ax = Math.Abs(x);
                    d = Quad(ax, y, 0.08f, 0.36f, 0.10f, 0.72f, 0.70f, 0.98f, 0.74f, 0.80f);
                    break;
                }
                default:   // Snarl: a dark open mouth with teeth, over the smile
                {
                    float mx = x - 0.2f, my = y + 0.32f;   // the smile sits a little right of the middle and below the nose
                    d = Math.Max(Math.Abs(mx) - 0.36f + 0.25f * Math.Max(0f, -my), Math.Abs(my) - 0.15f);
                    float saw = Math.Abs(Frac(mx / 0.18f) - 0.5f) * 2f;   // 0..1..0 across each tooth
                    bool upper = my > 0.115f - 0.15f * saw, lower = my < -0.115f + 0.13f * (1f - saw);
                    if (d < -0.035f && (upper || lower)) tone = 1f;
                    break;
                }
            }
            alpha = Clamp01(0.5f - d / Math.Max(0.0001f, s));
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        private static float Length(float x, float y) => (float)Math.Sqrt(x * x + y * y);
        private static float Frac(float v) => v - (float)Math.Floor(v);

        // Distance to a rounded stick from a to b.
        private static float Limb(float x, float y, float ax, float ay, float bx, float by, float radius)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Clamp01(((x - ax) * dx + (y - ay) * dy) / Math.Max(1e-6f, dx * dx + dy * dy));
            return Length(x - ax - dx * t, y - ay - dy * t) - radius;
        }

        // How far outside a convex shape's worst side: enough for a clean edge, whichever way the corners run.
        private static float Triangle(float x, float y, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float turn = Math.Sign((bx - ax) * (cy - ay) - (by - ay) * (cx - ax));
            return Math.Max(Side(x, y, ax, ay, bx, by, turn), Math.Max(Side(x, y, bx, by, cx, cy, turn), Side(x, y, cx, cy, ax, ay, turn)));
        }

        private static float Quad(float x, float y, float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy)
        {
            float turn = Math.Sign((bx - ax) * (cy - ay) - (by - ay) * (cx - ax));
            return Math.Max(Math.Max(Side(x, y, ax, ay, bx, by, turn), Side(x, y, bx, by, cx, cy, turn)),
                            Math.Max(Side(x, y, cx, cy, dx, dy, turn), Side(x, y, dx, dy, ax, ay, turn)));
        }

        private static float Side(float x, float y, float ax, float ay, float bx, float by, float turn)
        {
            float ex = bx - ax, ey = by - ay;
            return -turn * (ex * (y - ay) - ey * (x - ax)) / Math.Max(1e-6f, Length(ex, ey));
        }
    }
}
