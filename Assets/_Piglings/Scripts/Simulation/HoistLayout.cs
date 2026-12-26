using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// Where the wall choice's hoist hangs (#153), as plain numbers (engine-free, CoreCheck): a beam under the roof sticks out of both sides
    /// of the barn; the loose slices hang one under another on the right, the crate for what came off the wall on the left.
    /// Everything has one <see cref="Scale"/>, the largest that keeps it in the picture and off the barn with the widest sway:
    /// a taller tower gets a bigger hoist, more slices to choose from a smaller one.
    /// All lengths here are for Scale 1 unless the member says otherwise.
    /// </summary>
    public readonly struct HoistLayout
    {
        /// <summary>A hanging slice's size × the tower's.</summary>
        public const float PieceSize = 0.5f;
        /// <summary>Never bigger than this: next to a tall tower a hanging slice must stay clearly smaller than a floor.</summary>
        public const float MaxScale = 1.35f;
        /// <summary>How far a slice / the crate may sway to each side.</summary>
        public const float PieceSway = 0.35f, CrateSway = 0.25f;
        /// <summary>Each slice hangs a little off the rope's line, and never exactly level: loose pieces, not a second barn.</summary>
        public const float SideStep = 0.1f;

        private const float BeamOverTop = 1.31f;      // the beam comes out under the roof's edge
        private const float FromWall = 1.87f;         // wall → rope
        private const float FirstDown = 1.47f, StepDown = 1.456f, TailDown = 0.9f, CrateDown = 2.98f;
        private const float WidestReach = 1.68f;      // rope → the crate's or a slice's far edge, swayed
        private const float FrameMargin = 0.15f;
        private const float FullSizeFrame = 4.72f;    // half the picture's height at Scale 1 (the approved sketch)

        public readonly float Scale;
        /// <summary>The ropes' distance from the barn's middle, to each side (world units).</summary>
        public readonly float HangX;
        /// <summary>The beam's height (world y).</summary>
        public readonly float BeamY;
        /// <summary>The barn's wall, from its middle (world units).</summary>
        public readonly float Wall;

        private HoistLayout(float scale, float hangX, float beamY, float wall) { Scale = scale; HangX = hangX; BeamY = beamY; Wall = wall; }

        /// <param name="topY">The tower's top (TowerBuilder.TopY).</param>
        /// <param name="wall">From the barn's middle to its wall (half BarnWidth.Wall).</param>
        /// <param name="bottomY">The picture's bottom edge (world y).</param>
        /// <param name="halfWidth">Half the picture's width.</param>
        /// <param name="halfHeight">Half the picture's height.</param>
        /// <param name="count">How many slices hang.</param>
        public static HoistLayout Fit(float topY, float wall, float bottomY, float halfWidth, float halfHeight, int count)
        {
            float beam = topY + BeamOverTop;
            float down = FirstDown + (Math.Max(1, count) - 1) * StepDown + TailDown;
            float scale = Math.Min(MaxScale, halfHeight / FullSizeFrame);
            scale = Math.Min(scale, (beam - bottomY - FrameMargin) / Math.Max(down, CrateDown + TailDown));
            scale = Math.Min(scale, (halfWidth - wall - FrameMargin) / (FromWall + WidestReach));
            scale = Math.Max(0.2f, scale);
            return new HoistLayout(scale, wall + FromWall * scale, beam, wall);
        }

        /// <summary>The middle of hanging slice i (world y), first at the top.</summary>
        public float PieceY(int i) => BeamY - (FirstDown + i * StepDown) * Scale;
        /// <summary>The crate's floor (world y).</summary>
        public float CrateY => BeamY - CrateDown * Scale;
        /// <summary>Slice i's own small step off the rope's line (world units) and its own tilt (degrees).</summary>
        public float Aside(int i) => (i % 2 == 0 ? -0.8f : 1f) * SideStep * Scale;
        public static float Tilt(int i) => (i % 4) switch { 0 => 2.6f, 1 => -2.9f, 2 => 1.7f, _ => -3.4f };
    }
}
