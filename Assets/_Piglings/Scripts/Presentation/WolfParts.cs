namespace Piglings.Presentation
{
    /// <summary>One part of the wolf on his sheet.</summary>
    public enum WolfPart { RemoteOff, RemoteOn, Coat, Wave, Head, Jaw, Limb, EarFront, Leg, Tail, Collar, Mouth, EarBack, Hand, Eye, Brow, Teeth }

    /// <summary>
    /// Where each part of the wolf is on wolf_sheet.png (#170), in the wolf's own units: his feet are at 0, 0 and he is about 330 tall. The one
    /// truth for the drawing (Tools/Art/wolf_hill.py reads this table) and for the game, which cuts the sheet by it. Engine-free.
    /// </summary>
    public static class WolfParts
    {
        /// <summary>The sheet's pixels to a unit, and its size in pixels.</summary>
        public const float Pixels = 1.5f, SheetWidth = 1024f, SheetHeight = 512f;

        public readonly struct Box
        {
            /// <summary>On the sheet, from its top left.</summary>
            public readonly float SheetX, SheetY, Width, Height;
            /// <summary>The box's left and top from the point the part turns about (y down).</summary>
            public readonly float Left, Top;
            public Box(float sheetX, float sheetY, float width, float height, float left, float top)
            {
                SheetX = sheetX; SheetY = sheetY; Width = width; Height = height; Left = left; Top = top;
            }
        }

        // Even numbers only: half as much again must be whole pixels.
        // In WolfPart's order: sheet x, y, width, height, then left and top from its turning point.
        private static readonly Box[] Boxes =
        {
            new Box(2f, 2f, 88f, 186f, -52f, -140f),       // RemoteOff: its middle
            new Box(92f, 2f, 88f, 186f, -52f, -140f),      // RemoteOn
            new Box(182f, 2f, 150f, 176f, -68f, -164f),    // Coat: the hips (0, -40)
            new Box(334f, 2f, 50f, 168f, -106f, -84f),     // Wave: an arc 100 round its middle
            new Box(386f, 2f, 220f, 128f, -136f, -66f),    // Head: its own 0, 0
            new Box(386f, 132f, 96f, 46f, -74f, -16f),     // Jaw: its joint (-24, 24)
            new Box(484f, 132f, 88f, 46f, -44f, -23f),     // Limb: a white bar with round ends, 84 by 42; the sleeves and their edge
            new Box(608f, 2f, 62f, 102f, -32f, -84f),      // EarFront: its root (30, -46)
            new Box(608f, 106f, 68f, 74f, -44f, -6f),      // Leg: the hip (0, -62)
            new Box(2f, 190f, 138f, 126f, -12f, -86f),     // Tail: its root (44, -70)
            new Box(142f, 190f, 132f, 76f, -64f, -184f),   // Collar: the hips (0, -40)
            new Box(142f, 268f, 88f, 52f, -78f, -4f),      // Mouth: its corner (-22, 18), open 0.5
            new Box(276f, 190f, 56f, 86f, -22f, -72f),     // EarBack: its root (-14, -46)
            new Box(334f, 190f, 46f, 46f, -23f, -23f),     // Hand
            new Box(382f, 190f, 44f, 44f, -22f, -22f),     // Eye: 13 up and down when it is as open as it gets
            new Box(428f, 190f, 66f, 24f, -33f, -4f),      // Brow: hangs from the visor's top (-21, -37)
            new Box(496f, 190f, 72f, 24f, -36f, -12f),     // Teeth: (-60, 26)
        };

        public static int Count => Boxes.Length;
        public static Box Of(WolfPart part) => Boxes[(int)part];

        /// <summary>The bar's own length and thickness, and how much of each end of its picture stays as it is.</summary>
        public const float LimbLong = 84f, LimbThick = 42f, LimbEnd = 23f;
    }
}
