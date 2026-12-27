using System;

namespace Piglings.Definitions
{
    /// <summary>
    /// The hill at the right of the night's picture before anyone tunes it (#170), and the board's place beside it. Points are on a 1920×1080
    /// picture, from its top left corner. WolfHillDefinition starts from these. Engine-free: CoreCheck holds the wolf, the tree, the moon, the board
    /// and the roof apart with them on every barn.
    /// </summary>
    public static class HillPlaces
    {
        // The two ends: the lowest barn and the tallest. Between them it is even. A tall barn towers over a lower hill and a smaller wolf.
        public const int FewestFloors = 2, MostFloors = 5;
        public const float CrestFewest = 768f, CrestMost = 859f;
        public const float WolfFewest = 0.864f, WolfMost = 0.70f;
        public const float FarFewest = 924f, FarMost = 986f;

        /// <summary>From the picture's right edge, on the lowest barn. A narrower wall makes the hill wider, and these with it.</summary>
        public const float WolfFromRight = 306f, TreeFromRight = 122f, MoonFromRight = 222f;
        public const float TreeScale = 0.95f;
        /// <summary>The moon's middle ends this far under the hill's top (below 0 = over it: half the moon still shows), and it is this many times as big by then.</summary>
        public const float MoonUnder = -6f, MoonGrows = 1.6f;

        // The robotic tree, in its own units: 0, 0 = its foot, y up. A hook is x, y and how long its cable is: the lead's first, then the guests. The first
        // three are the hands of arms, over the wolf's tail or to its right; the other two are inside the tower.
        public static readonly float[] Hooks = { 84f, 146f, 4f, -84f, 224f, 4f, 88f, 228f, 4f, 0f, 150f, 2f, 0f, 76f, 2f };
        /// <summary>Where each arm turns, for the hooks that have one.</summary>
        public static readonly float[] Shoulders = { 32f, 108f, -22f, 178f, 22f, 178f };
        public static readonly float[] Eyes = { -18.4f, 238.7f, 18.4f, 238.7f }, EarLamps = { -36f, 300f, 36f, 300f };
        /// <summary>The top of its ears' lamps.</summary>
        public const float TreeTall = 312f;
        // The stand-in tree's, so an asset that still has them moves on (WolfHillTool).
        public static readonly float[] HooksBefore = { 48f, 156f, 6f, 94f, 156f, 10f, -40f, 134f, 6f, -78f, 134f, 22f, 96f, 156f, 72f };
        public static readonly float[] LampsBefore = { -84f, 190f, -16f, 250f, 92f, 218f };

        // The board and the barn's part of the picture (Yam: the board a little to the right, so everything wraps the barn).
        public const float BoardXBefore = 44f, BoardX = 84f, BoardWide = 392f;
        public const float FreeFromBefore = 0.25f, FreeFrom = 0.27f, FreeToBefore = 0.84f, FreeTo = 0.83f;

        /// <summary>A value between its two ends for a barn this tall.</summary>
        public static float For(int floors, float fewest, float most)
        {
            float t = (floors - FewestFloors) / (float)(MostFloors - FewestFloors);
            return fewest + (most - fewest) * Math.Max(0f, Math.Min(1f, t));
        }
    }
}
