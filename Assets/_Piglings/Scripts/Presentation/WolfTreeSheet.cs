namespace Piglings.Presentation
{
    /// <summary>A piece of the wolf's tree's sheet.</summary>
    public enum TowerPiece { Tower, Head, Arm_low_left, Arm_palm, Arm_high_right, Arm_high_left, Gear_brass, Gear_steel, Gear_rust, Cage_back, Cage_front, Seat_side, Seat_top, Tyre, Tyre_gold, Tyre_front, Tyre_dash, Flag, Bot_basic, Lead_basic, Rim_basic, Bot_jumper, Lead_jumper, Rim_jumper, Bot_dodger, Lead_dodger, Rim_dodger, Bot_plungers, Lead_plungers, Rim_plungers, Bot_pathfinder, Lead_pathfinder, Rim_pathfinder }

    /// <summary>
    /// Where each piece is in wolftree_sheet.png (#164). Written by Tools/Art/wolftree_sheet.py together with the picture, never by hand. Pixels from the top
    /// left, how many pixels one unit of the sketch is, and from the point it stands on or hangs from to its middle (units). Engine-free.
    /// </summary>
    public static class WolfTreeSheet
    {
        public const int Wide = 2048, High = 1024;

        // x, y, width, height, pixels a unit, its middle from its point
        private static readonly float[] Rects =
        {
            10f, 10f, 352f, 604f, 1.6f, 0.00f, -175.00f,   // Tower
            374f, 10f, 228f, 336f, 2f, 0.50f, -32.00f,   // Head
            1406f, 10f, 304f, 200f, 1.6f, -111.88f, -192.50f,   // Arm_low_left
            614f, 10f, 332f, 248f, 1.6f, 126.88f, -122.50f,   // Arm_palm
            1722f, 548f, 316f, 104f, 1.6f, 109.38f, -346.88f,   // Arm_high_right
            518f, 442f, 316f, 124f, 1.6f, -108.12f, -354.38f,   // Arm_high_left
            1182f, 504f, 80f, 80f, 2f, 0.00f, 0.00f,   // Gear_brass
            954f, 536f, 88f, 88f, 2f, 0.00f, 0.00f,   // Gear_steel
            1182f, 410f, 84f, 84f, 2f, 0.00f, 0.00f,   // Gear_rust
            1422f, 402f, 160f, 144f, 1.6f, 0.00f, 0.00f,   // Cage_back
            1722f, 402f, 152f, 136f, 1.6f, 0.62f, 0.00f,   // Cage_front
            1638f, 552f, 72f, 28f, 2f, 0.50f, 0.00f,   // Seat_side
            1054f, 536f, 116f, 32f, 2f, 0.00f, 5.00f,   // Seat_top
            958f, 10f, 212f, 212f, 2.4f, 0.00f, 0.00f,   // Tyre
            1182f, 10f, 212f, 212f, 2.4f, 0.00f, 0.00f,   // Tyre_gold
            1422f, 556f, 204f, 76f, 2.4f, 0.42f, 28.75f,   // Tyre_front
            1722f, 10f, 196f, 196f, 2f, 0.00f, 0.00f,   // Tyre_dash
            1594f, 402f, 116f, 140f, 2.4f, 18.33f, -22.50f,   // Flag
            374f, 356f, 132f, 164f, 2.6f, 0.00f, 0.38f,   // Bot_basic
            1278f, 402f, 132f, 164f, 2.6f, 0.00f, 0.38f,   // Lead_basic
            846f, 442f, 96f, 112f, 1.6f, 0.62f, 0.62f,   // Rim_basic
            1406f, 220f, 132f, 172f, 2.6f, 0.00f, 1.92f,   // Bot_jumper
            1550f, 220f, 132f, 172f, 2.6f, 0.00f, 1.92f,   // Lead_jumper
            1074f, 410f, 96f, 116f, 1.6f, 0.62f, 1.88f,   // Rim_jumper
            614f, 268f, 160f, 164f, 2.6f, -4.62f, 0.38f,   // Bot_dodger
            786f, 268f, 160f, 164f, 2.6f, -4.62f, 0.38f,   // Lead_dodger
            374f, 530f, 112f, 112f, 1.6f, -4.38f, 0.62f,   // Rim_dodger
            958f, 232f, 148f, 168f, 2.6f, 0.00f, -0.77f,   // Bot_plungers
            1118f, 232f, 148f, 168f, 2.6f, 0.00f, -0.77f,   // Lead_plungers
            958f, 410f, 104f, 116f, 1.6f, 0.00f, -0.62f,   // Rim_plungers
            1722f, 216f, 132f, 176f, 2.6f, 0.00f, -1.15f,   // Bot_pathfinder
            1866f, 216f, 132f, 176f, 2.6f, 0.00f, -1.15f,   // Lead_pathfinder
            1886f, 402f, 96f, 120f, 1.6f, 0.62f, -1.88f,   // Rim_pathfinder
        };

        public static int Count => Rects.Length / 7;
        public static (float x, float y, float wide, float high) RectOf(TowerPiece piece)
        {
            int i = (int)piece * 7;
            return (Rects[i], Rects[i + 1], Rects[i + 2], Rects[i + 3]);
        }
        /// <summary>A piece's own size, in the stage's units.</summary>
        public static float WideOf(TowerPiece piece) => Rects[(int)piece * 7 + 2] / Rects[(int)piece * 7 + 4];
        public static float HighOf(TowerPiece piece) => Rects[(int)piece * 7 + 3] / Rects[(int)piece * 7 + 4];
        /// <summary>From the point it is put by to its middle (units).</summary>
        public static float MiddleX(TowerPiece piece) => Rects[(int)piece * 7 + 5];
        public static float MiddleY(TowerPiece piece) => Rects[(int)piece * 7 + 6];
    }
}
