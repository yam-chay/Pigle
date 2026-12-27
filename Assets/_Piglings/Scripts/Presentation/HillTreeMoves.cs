using System;

namespace Piglings.Presentation
{
    /// <summary>
    /// How the robotic tree's arms move (#170). In the tree's own units, y up. Engine-free (CoreCheck).
    /// </summary>
    public static class HillTreeMoves
    {
        /// <summary>The arm's picture (Tools/Art/wolf_hill.js): from its shoulder to its hand.</summary>
        public const float ArmLong = 80f;
        /// <summary>An arm that let one go is still again after this long (seconds).</summary>
        public const float GiveSeconds = 1.2f;

        /// <summary>One just dropped: the arm springs up without its weight, and settles as the next one hangs. Degrees, up.</summary>
        public static float Give(float since) =>
            since <= 0f || since >= GiveSeconds ? 0f : 17f * (float)(Math.Exp(-4.5f * since) * Math.Sin(11f * since)) * (1f - since / GiveSeconds);

        /// <summary>Where the hand is with the arm this many degrees up from its rest at the hook.</summary>
        public static (float x, float y) Hand(float shoulderX, float shoulderY, float hookX, float hookY, float up)
        {
            float dx = hookX - shoulderX, dy = hookY - shoulderY;
            double r = up * Math.PI / 180d * (dx < 0f ? -1d : 1d);
            float cos = (float)Math.Cos(r), sin = (float)Math.Sin(r);
            return (shoulderX + dx * cos - dy * sin, shoulderY + dx * sin + dy * cos);
        }

        /// <summary>How to lay the picture from the shoulder to the hand: how big, and how far it turns. An arm to the left is the picture turned over.</summary>
        public static (float size, float degrees, bool left) Lay(float shoulderX, float shoulderY, float handX, float handY)
        {
            float dx = handX - shoulderX, dy = handY - shoulderY;
            bool left = dx < 0f;
            double turn = left ? Math.Atan2(-dy, -dx) : Math.Atan2(dy, dx);
            return ((float)Math.Sqrt(dx * dx + dy * dy) / ArmLong, (float)(turn * 180d / Math.PI), left);
        }
    }
}
