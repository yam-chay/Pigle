using System;
using Piglings.Simulation;

namespace Piglings.Presentation
{
    /// <summary>
    /// Who gets which part of the sky beside the barn (#139, #168): the moon's way along the stars, and the place of a chain's result, right of
    /// the roof's shoulder and left of the moon's column. Picture points are on 1920×1080 from the top left (StarPlaces); world points are
    /// the night frame's. Engine-free, so CoreCheck can hold them apart on every barn.
    /// </summary>
    public static class NightSkyLayout
    {
        // Barn_Top's outline on the narrow barn, from the middle and from the tower's top (world units). Measured from the art; a wider roof
        // moves both points out by its Grow (Tools/Art/wide_barn.py).
        public const float ShoulderX = 1.35f, ShoulderY = 2.36f, EaveX = 2.6f, EaveY = 1.09f;

        /// <summary>
        /// The moon's place, <paramref name="along"/> (0..1) hour <paramref name="hour"/>: straight to the next star; in the last hour
        /// down to where it sets, bent toward a point. <paramref name="stars"/> = x, y pairs.
        /// </summary>
        public static (float x, float y) Way(float[] stars, int hour, float along, float bendX, float bendY, float setX, float setY)
        {
            int count = stars.Length / 2;
            int i = Math.Max(0, Math.Min(hour - 1, count - 1));
            float u = along < 0f ? 0f : along > 1f ? 1f : along, x = stars[i * 2], y = stars[i * 2 + 1];
            if (i < count - 1) return (x + (stars[i * 2 + 2] - x) * u, y + (stars[i * 2 + 3] - y) * u);
            float v = 1f - u;
            return (v * v * x + 2f * v * u * bendX + u * u * setX, v * v * y + 2f * v * u * bendY + u * u * setY);
        }

        /// <summary>
        /// The stars' column with a hill under it (#170): a point of the column moved so that where the moon sets is (<paramref name="footX"/>,
        /// <paramref name="footY"/>). The first star stays, the rest close up evenly, bending in toward the foot.
        /// </summary>
        public static (float x, float y) OverHill(float x, float y, float topY, float setX, float setY, float footX, float footY)
        {
            float v = Math.Max(0f, (y - topY) / Math.Max(1f, setY - topY));
            return (x + (footX - setX) * v * v, topY + (footY - topY) * v);
        }

        /// <summary>
        /// How much of the column's height its stars use when a tree stands under it (#183): 1 = all of it. Less = the last star would stand lower
        /// than <paramref name="limitY"/>, so they all close up evenly and that one stands there. Multiply a star's way from the top with it, before OverHill.
        /// </summary>
        public static float AboveTree(float topY, float lastY, float limitY) =>
            lastY <= limitY || lastY - topY < 1f ? 1f : Math.Max(0.2f, (limitY - topY) / (lastY - topY));

        /// <summary>How much of the line shows this far down: it ends over the tree's top, and the moon goes on behind the tree without it.</summary>
        public static float LineAt(float y, float treeTopY, float fades) => Math.Max(0f, Math.Min(1f, (treeTopY - y) / Math.Max(1f, fades)));

        /// <summary>A picture point in the world, in this frame.</summary>
        public static (float x, float y) World(float x, float y, CameraPose frame, float homeX, float aspect) =>
            (homeX + frame.X + (x / 1920f - 0.5f) * 2f * frame.Size * aspect, frame.Y + frame.Size - y / 1080f * 2f * frame.Size);

        /// <summary>
        /// The chain's result: from the roof's edge to <paramref name="right"/>. It drifts up by <paramref name="rise"/> and ends with its
        /// middle at <paramref name="endY"/>, so it starts that much lower, where the roof is wider. All in world units.
        /// </summary>
        /// <returns>Its left edge, its width (never below 0) and the y it starts at.</returns>
        public static (float left, float width, float y) Result(float centreX, float topY, float grow, float endY, float rise, float halfHeight, float gap, float right)
        {
            float y = endY - Math.Max(0f, rise);
            float low = y - halfHeight - topY;                                   // the text's foot, from the tower's top
            float u = Math.Max(0f, Math.Min(1f, (ShoulderY - low) / (ShoulderY - EaveY)));
            float left = centreX + grow + ShoulderX + (EaveX - ShoulderX) * u + gap;
            return (left, Math.Max(0f, right - left), y);
        }
    }
}
