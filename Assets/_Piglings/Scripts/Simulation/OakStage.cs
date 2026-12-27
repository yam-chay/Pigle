using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// Where the oak's things stand (#164), engine-free (CoreCheck). In the approved sketch's own units: 880 × 495 from the top left, y down. The oak
    /// is a real thing in the night map's world, so going to it is only a camera move: near it a unit is this much of the world, and the map shows
    /// the same oak from far. On the map its basket stands by the barn's door; as the camera goes in, the basket and the pig come to it.
    /// </summary>
    public static class OakStage
    {
        public const float Width = 880f, Height = 495f;
        /// <summary>The trunk's foot.</summary>
        public const float TreeX = 590f, GroundY = 430f;
        /// <summary>One unit in the world.</summary>
        public const float Pixel = 0.0145f;
        // Beside the open oak. With a flower in focus the basket makes room for the words, and the pig goes out of the picture.
        public const float BasketX = 304f, BasketAsideX = 348f, BasketY = 440f, BasketSize = 0.54f, PigX = 140f, PigY = 436f, PigTall = 172f;
        /// <summary>A demo's wall: its middle, its bottom, how wide.</summary>
        public const float DemoX = 168f, DemoBottom = 303f, DemoWide = 268f, DemoTall = DemoWide * 0.75f;
        public const float WordsX = 164f, WordsWide = 252f, LineTop = 334f, LineStep = 26f, LineSize = 22f, ActSize = 29f, HintY = 472f;
        /// <summary>From the barn's eaves to the trunk (units): the fullest oak and a bit of air.</summary>
        private const float FromBarn = 306f;
        /// <summary>From the barn's eaves to the basket's middle by the door (units).</summary>
        private const float BasketFromBarn = 46f;

        /// <summary>The trunk's place in the world, for the widest barn that may stand there: <paramref name="eaves"/> = from eave to eave.</summary>
        public static float TrunkX(float barnX, float eaves) => barnX - eaves / 2f - FromBarn * Pixel;
        /// <summary>The basket's place by the barn (stage units), with the barn as wide as it is now.</summary>
        public static float BasketAtDoor(float trunkX, float barnX, float eaves) => TreeX + (barnX - eaves / 2f - trunkX) / Pixel - BasketFromBarn;

        /// <summary>The camera at the oak.</summary>
        public static CameraPose Frame(float trunkX, float groundY, float aspect, float homeX)
        {
            float half = Height / 2f;
            if (aspect > 0f) half = Math.Max(half, Width / 2f / aspect);
            return new CameraPose(groundY + (GroundY - Height / 2f) * Pixel, half * Pixel, trunkX + (Width / 2f - TreeX) * Pixel - homeX);
        }

        public static float Clamp(float v, float a = 0f, float b = 1f) => v < a ? a : v > b ? b : v;
        public static float Mix(float a, float b, float t) => a + (b - a) * t;
        public static float Ease(float t) { t = Clamp(t); return t * t * (3f - 2f * t); }
        /// <summary>Overshoots a little, then settles.</summary>
        public static float Back(float t) { t = Clamp(t) - 1f; return 1f + 2.7f * t * t * t + 1.7f * t * t; }
        public static float Far(float x, float y) => (float)Math.Sqrt(x * x + y * y);
        public static float Sin(float a) => (float)Math.Sin(a);
        public static float Cos(float a) => (float)Math.Cos(a);
        /// <summary>The same "random" number for the same n, 0..1.</summary>
        public static float Odd(float n) { double v = Math.Sin(n * 127.1 + 3.7) * 43758.5; return (float)(v - Math.Floor(v)); }
    }

    /// <summary>A value on a spring. It can be turned round at any moment.</summary>
    public struct OakSpring
    {
        public float At, Speed;
        public void Step(float to, float dt, float pull, float drag) { Speed += ((to - At) * pull - Speed * drag) * dt; At += Speed * dt; }
    }
}
