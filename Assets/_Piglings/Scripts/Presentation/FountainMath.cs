using System;

namespace Piglings.Presentation
{
    /// <summary>What one fountain piece looks like. Drawn at runtime from FountainMath.Paint.</summary>
    public enum FountainShape { Cog, Bolt, Spark, Star, Glow }

    /// <summary>
    /// The chain-end fountain's maths (#110), engine-free so CoreCheck can test it: how a piece flies, the swallow beat
    /// before the burst, and the pieces' shapes.
    /// </summary>
    public static class FountainMath
    {
        /// <summary>
        /// How many pieces a chain of this many robots throws (Yam, 2026-12-25: the density follows the combo). Pieces per
        /// robot run evenly from the first milestone's value to the top one's and stay there, so every extra robot shows,
        /// until <paramref name="most"/>. 0 below the first milestone.
        /// </summary>
        public static int Count(int robots, int[] milestones, float perRobotFirst, float perRobotTop, int most)
        {
            float t = NightLightBlend.ComboCloseRamp(robots, milestones, 1f);
            if (t < 0f) return 0;
            return Math.Max(1, Math.Min(most, (int)Math.Round(robots * (perRobotFirst + (perRobotTop - perRobotFirst) * t))));
        }

        /// <summary>
        /// The pieces a burst really gets when another is still in the air: what is left of the budget, but never less than
        /// a third of what it asked for (those are taken from the oldest pieces, already falling).
        /// </summary>
        public static int Share(int wanted, int free) => Math.Min(wanted, Math.Max(free, (wanted + 2) / 3));

        /// <summary>One piece's flight from the screen's bottom edge: its start velocity and the seconds until it falls back to that edge.</summary>
        public readonly struct Flight
        {
            public readonly float VelocityX, VelocityY, Seconds;
            public Flight(float vx, float vy, float seconds) { VelocityX = vx; VelocityY = vy; Seconds = seconds; }
        }

        /// <summary>
        /// Piece <paramref name="side"/> (-1 = the far left of the fan, 0 = the middle, 1 = the far right). The middle goes
        /// highest and the sides half as high, so the burst reads as a fountain and not as a ring. It lands side × spread
        /// away. <paramref name="reach"/> (0..1) is that piece's share of its height, so they don't move as one sheet.
        /// </summary>
        public static Flight Launch(float side, float reach, float height, float spread, float gravity)
        {
            float s = Math.Max(-1f, Math.Min(1f, side)), g = Math.Max(0.01f, gravity);
            float h = Math.Max(0f, height) * (1f - 0.5f * Math.Abs(s)) * Math.Max(0.05f, Math.Min(1f, reach));
            float vy = (float)Math.Sqrt(2f * g * h);
            float seconds = 2f * vy / g;
            return new Flight(seconds > 0f ? s * Math.Max(0f, spread) / seconds : 0f, vy, seconds);
        }

        /// <summary>How far from its start a piece is, <paramref name="t"/> seconds into its flight: up, over, and back down.</summary>
        public static void At(Flight f, float gravity, float t, out float x, out float y)
        {
            x = f.VelocityX * t;
            y = f.VelocityY * t - 0.5f * Math.Max(0.01f, gravity) * t * t;
        }

        /// <summary>
        /// The glow at the exit point: over the swallow it closes in from wide to narrow while it lights up (something goes
        /// in), then over <paramref name="release"/> it opens and fades (the burst comes out). Width and alpha are 0..1
        /// shares of their full values. Alpha 0 outside.
        /// </summary>
        public static void Swallow(float t, float swallow, float release, out float width, out float alpha)
        {
            const float narrow = 0.35f;
            width = narrow; alpha = 0f;
            if (t < 0f) return;
            if (t < swallow)
            {
                float k = t / swallow;
                width = 1f - (1f - narrow) * k * k;
                alpha = k;
                return;
            }
            float r = release <= 0f ? 1f : (t - Math.Max(0f, swallow)) / release;
            if (r >= 1f) return;
            float open = 1f - (1f - r) * (1f - r);
            width = narrow + (1f - narrow) * open;
            alpha = (1f - r) * (1f - r);
        }

        /// <summary>
        /// A shape's alpha and shade (1 = full colour, less = its darker second tone, as in the game's two-tone art) at a
        /// point of its square, u and v in -1..1. <paramref name="soft"/> = the width of its smooth edge.
        /// </summary>
        public static void Paint(FountainShape shape, float u, float v, float soft, out float alpha, out float shade)
        {
            float r = (float)Math.Sqrt(u * u + v * v), angle = (float)Math.Atan2(v, u);
            shade = 1f;
            switch (shape)
            {
                case FountainShape.Cog:
                {
                    float tooth = Math.Max(-1f, Math.Min(1f, (float)Math.Cos(8f * angle) * 4f));
                    alpha = Math.Min(Inside(r - (0.79f + 0.1f * tooth), soft), Inside(0.24f - r, soft));
                    if (r < 0.42f) shade = 0.72f;
                    return;
                }
                case FountainShape.Bolt:
                {
                    float head = Math.Max(Math.Abs(u) - 0.52f, Math.Abs(v - 0.58f) - 0.28f);
                    float shaft = Math.Max(Math.Abs(u) - 0.25f, Math.Abs(v + 0.25f) - 0.6f);
                    alpha = Inside(Math.Min(head, shaft), soft);
                    // The thread: slanted darker bands on the shaft.
                    float turn = (v + 0.35f * u) * 4f;
                    if (v < 0.3f && turn - (float)Math.Floor(turn) < 0.45f) shade = 0.72f;
                    return;
                }
                case FountainShape.Spark:
                {
                    float k = (float)(Math.Sqrt(Math.Abs(u)) + Math.Sqrt(Math.Abs(v)));
                    alpha = Inside(k * k - 0.92f, soft * 2f);
                    return;
                }
                case FountainShape.Star:
                {
                    // Five points, one up: the edge runs straight from a tip (0.92) to a notch (0.42).
                    const double step = Math.PI / 5.0;
                    double a = Math.Abs(Math.IEEERemainder(angle - Math.PI / 2.0, 2.0 * step));
                    double nx = 0.42 * Math.Cos(step), ny = 0.42 * Math.Sin(step);
                    double edge = 0.92 * ny / (ny * Math.Cos(a) + (0.92 - nx) * Math.Sin(a));
                    alpha = Inside(r - (float)edge, soft);
                    if (r < 0.34f) shade = 0.85f;
                    return;
                }
                default:   // Glow: soft, nothing at the square's edge
                {
                    float k = Math.Max(0f, 1f - r);
                    alpha = k * k;
                    return;
                }
            }
        }

        private static float Inside(float distance, float soft) =>
            Math.Max(0f, Math.Min(1f, 0.5f - distance / Math.Max(0.0001f, soft)));
    }
}
