using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// Where the wolf's tree's things stand (#164), engine-free (CoreCheck): the oak's stage (OakStage) in a mirror. The same units, 880 × 495 from the
    /// top left, y down; the tower stands on the right of the barn as far as the oak stands on the left, and the words are on its far side.
    /// </summary>
    public static class WolfStage
    {
        /// <summary>The tower's foot.</summary>
        public const float TreeX = OakStage.Width - OakStage.TreeX, GroundY = OakStage.GroundY;
        /// <summary>The tower is drawn in the sketch's units, this much smaller.</summary>
        public const float Size = 0.72f;
        /// <summary>Under the wolf's head, where the first tyre hangs from (the sketch's units, from the foot).</summary>
        public const float ChainY = -344f, HeadY = -400f;
        public const float DemoX = 690f, DemoWide = OakStage.DemoWide, DemoBottom = OakStage.DemoBottom, DemoTall = OakStage.DemoTall;
        public const float LampX = 851f, LampTop = DemoBottom - DemoTall + 16f, LampStep = 34f, LampR = 13f;
        private const float FromBarn = 306f;      // as the oak's

        /// <summary>One place on the tower: what sits there, and where (the sketch's units, from the foot).</summary>
        public readonly struct Spot
        {
            public readonly string Place; public readonly float X, Y;
            public Spot(string place, float x, float y) { Place = place; X = x; Y = y; }
        }

        /// <summary>
        /// Every place, in the order they fill up: four hands, two sides, the head, the cage. The last two are the ground beside the feet, for a kind
        /// that finds no place of its own. WolfPicture knows each one's arm by its index.
        /// </summary>
        public static readonly Spot[] Spots =
        {
            new Spot("hand", -187f, -112f), new Spot("hand", 187f, -96f), new Spot("hand", 187f, -322f), new Spot("hand", -187f, -336f),
            new Spot("side", -95f, -214f), new Spot("side", 94f, -222f), new Spot("head", 0f, -487f), new Spot("inside", 0f, -74f),
            new Spot("", -165f, -30f), new Spot("", 165f, -30f),
        };

        /// <summary>The foot's place in the world, for the widest barn that may stand there: <paramref name="eaves"/> = from eave to eave.</summary>
        public static float TrunkX(float barnX, float eaves) => barnX + eaves / 2f + FromBarn * OakStage.Pixel;

        /// <summary>The camera at the wolf's tree.</summary>
        public static CameraPose Frame(float trunkX, float groundY, float aspect, float homeX)
        {
            float half = OakStage.Height / 2f;
            if (aspect > 0f) half = Math.Max(half, OakStage.Width / 2f / aspect);
            return new CameraPose(groundY + (GroundY - OakStage.Height / 2f) * OakStage.Pixel, half * OakStage.Pixel,
                                  trunkX + (OakStage.Width / 2f - TreeX) * OakStage.Pixel - homeX);
        }
    }
}
