namespace Piglings.Presentation
{
    /// <summary>A piece of the oak's sheet.</summary>
    public enum OakPiece { Crown_aim0, Crown_aim1, Crown_build0, Crown_build1, Crown_dare0, Crown_dare1, Trunk_ink, Trunk, Limb_ink, Limb, Gon, Disc, Square, Glow, Ring, Flower_aim, Dull_aim, Flower_build, Dull_build, Flower_dare, Dull_dare, Flower_rim, Apple, Apple_rim, Apple_small, Apple_bare, Icon_goggles, Icon_windup, Icon_onemore, Icon_bag, Icon_wind, Icon_peg2, Icon_peg3, Icon_grease, Icon_thief, Icon_slide, Icon_none, Basket_back, Basket, Mound, Leaf_bit, Star, Wall, Peg_plain, Peg_bouncy, Peg_bomb, Peg_splitter, Peg_gravity, Stone, Bot_a, Bot_b, Bot_ball }

    /// <summary>
    /// Where each piece is in oak_sheet.png (#164). Written by Tools/Art/oak_sheet.py together with the picture, never by hand. Pixels from the top
    /// left, and how many pixels one unit of the oak's stage (OakStage) is. Engine-free.
    /// </summary>
    public static class OakSheet
    {
        public const int Wide = 2048, High = 1024;

        // x, y, width, height, pixels a unit
        private static readonly float[] Rects =
        {
            766f, 10f, 300f, 300f, 1.2f,   // Crown_aim0
            1078f, 10f, 300f, 300f, 1.2f,   // Crown_aim1
            1390f, 10f, 300f, 300f, 1.2f,   // Crown_build0
            1702f, 10f, 300f, 300f, 1.2f,   // Crown_build1
            422f, 188f, 300f, 300f, 1.2f,   // Crown_dare0
            10f, 320f, 300f, 300f, 1.2f,   // Crown_dare1
            734f, 320f, 296f, 204f, 1.5f,   // Trunk_ink
            1042f, 320f, 296f, 204f, 1.5f,   // Trunk
            1650f, 418f, 208f, 96f, 1.6f,   // Limb_ink
            1350f, 450f, 208f, 96f, 1.6f,   // Limb
            190f, 688f, 160f, 160f, 1.6f,   // Gon
            1542f, 702f, 132f, 132f, 1.8f,   // Disc
            1966f, 682f, 16f, 16f, 2f,   // Square
            518f, 712f, 128f, 128f, 1f,   // Glow
            362f, 688f, 144f, 144f, 1f,   // Ring
            1570f, 524f, 168f, 168f, 1.6f,   // Flower_aim
            642f, 534f, 168f, 168f, 1.6f,   // Dull_aim
            822f, 534f, 168f, 168f, 1.6f,   // Flower_build
            1002f, 534f, 168f, 168f, 1.6f,   // Dull_build
            1182f, 556f, 168f, 168f, 1.6f,   // Flower_dare
            1362f, 556f, 168f, 168f, 1.6f,   // Dull_dare
            10f, 630f, 168f, 168f, 1.4f,   // Flower_rim
            1870f, 418f, 168f, 208f, 1.6f,   // Apple
            1750f, 636f, 164f, 164f, 1.4f,   // Apple_rim
            1498f, 844f, 104f, 120f, 3f,   // Apple_small
            502f, 850f, 104f, 120f, 3f,   // Apple_bare
            658f, 712f, 128f, 128f, 2.2f,   // Icon_goggles
            798f, 712f, 128f, 128f, 2.2f,   // Icon_windup
            938f, 712f, 128f, 128f, 2.2f,   // Icon_onemore
            1078f, 734f, 128f, 128f, 2.2f,   // Icon_bag
            1218f, 734f, 128f, 128f, 2.2f,   // Icon_wind
            1358f, 734f, 128f, 128f, 2.2f,   // Icon_peg2
            10f, 808f, 128f, 128f, 2.2f,   // Icon_peg3
            1686f, 810f, 128f, 128f, 2.2f,   // Icon_grease
            1826f, 810f, 128f, 128f, 2.2f,   // Icon_thief
            362f, 842f, 128f, 128f, 2.2f,   // Icon_slide
            1286f, 872f, 84f, 84f, 1.4f,   // Icon_none
            1350f, 320f, 288f, 120f, 1.3f,   // Basket_back
            422f, 10f, 332f, 168f, 1.5f,   // Basket
            1650f, 320f, 232f, 88f, 1.8f,   // Mound
            1966f, 636f, 64f, 36f, 2f,   // Leaf_bit
            870f, 850f, 104f, 104f, 1.6f,   // Star
            10f, 10f, 400f, 300f, 1.25f,   // Wall
            150f, 858f, 88f, 88f, 2f,   // Peg_plain
            250f, 858f, 88f, 88f, 2f,   // Peg_bouncy
            986f, 872f, 88f, 88f, 2f,   // Peg_bomb
            1086f, 872f, 88f, 88f, 2f,   // Peg_splitter
            1186f, 872f, 88f, 88f, 2f,   // Peg_gravity
            750f, 850f, 108f, 108f, 2.4f,   // Stone
            322f, 498f, 148f, 180f, 2f,   // Bot_a
            482f, 498f, 148f, 180f, 2f,   // Bot_b
            618f, 850f, 120f, 120f, 2f,   // Bot_ball
        };

        public static int Count => Rects.Length / 5;
        public static (float x, float y, float wide, float high) RectOf(OakPiece piece)
        {
            int i = (int)piece * 5;
            return (Rects[i], Rects[i + 1], Rects[i + 2], Rects[i + 3]);
        }
        /// <summary>A piece's own size, in the stage's units.</summary>
        public static float WideOf(OakPiece piece) => Rects[(int)piece * 5 + 2] / Rects[(int)piece * 5 + 4];
        public static float HighOf(OakPiece piece) => Rects[(int)piece * 5 + 3] / Rects[(int)piece * 5 + 4];
    }
}
