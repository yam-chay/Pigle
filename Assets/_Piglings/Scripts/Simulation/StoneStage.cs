using System;

namespace Piglings.Simulation
{
    /// <summary>What can be under the hand in the stone choice.</summary>
    public enum StoneThing { None, Back, Pile, OtherPile, Evolution, Trough, Stat, Big }

    /// <summary>A thing in the stone choice, and which one of its sort: the kind, the evolution (from 0) or the StoneStat. This is what a tooltip asks for.</summary>
    public readonly struct StoneSpot : IEquatable<StoneSpot>
    {
        public readonly StoneThing Thing;
        public readonly int Index;
        public StoneSpot(StoneThing thing, int index = 0) { Thing = thing; Index = index; }
        public bool Equals(StoneSpot other) => Thing == other.Thing && Index == other.Index;
        public override bool Equals(object other) => other is StoneSpot spot && Equals(spot);
        public override int GetHashCode() => (int)Thing * 100 + Index;
    }

    /// <summary>Where a pile stands on the stage, how big, and how many piles from the light.</summary>
    public readonly struct PileStand
    {
        public readonly float X, Y, Size, Away;
        public PileStand(float x, float y, float size, float away) { X = x; Y = y; Size = size; Away = away; }
    }

    /// <summary>
    /// Where everything in the stone choice is (#159), engine-free (CoreCheck). In the approved sketch's own pixels: 1310 × 812 from the top
    /// left, y down. The middle pile stands exactly on the barn's rug pile and at its size, so going in is only a camera move: that decides
    /// how many world units a pixel is (StoneChoice), and the camera's frame.
    /// </summary>
    public static class StoneStage
    {
        public const float Width = 1310f, Height = 812f;
        /// <summary>The middle pile's place: the ground under it.</summary>
        public const float MiddleX = 655f, FloorY = 472f;
        /// <summary>Pixels for one world unit of a stone on the rug at full size; a pile is at most this wide.</summary>
        public const float Unit = 440f;
        /// <summary>From one pile to the next.</summary>
        public const float Gap = 420f;
        public const float TroughY = 684f;
        // The six bars: the first one's middle, and the step down.
        public const float BoardX = 672f, BoardWidth = 560f, BoardY = 66f, BoardStep = 90f, BoardHeight = 75f;
        public const float BigX = 293f, BigY = 238f, BigUnit = 1150f;
        public const float BackX = 100f, BackY = 66f;

        public static float Ease(float t) { t = t < 0f ? 0f : t > 1f ? 1f : t; return t * t * (3f - 2f * t); }
        /// <summary>0..1, eased, while t goes from a to b.</summary>
        public static float Part(float t, float a, float b) => Ease((t - a) / (b - a));

        /// <summary>The camera on the stage: the pile's ground at (floorX, floorY), a pixel this many world units.</summary>
        public static CameraPose Frame(float floorX, float floorY, float pixel, float aspect, float homeX)
        {
            float half = Height / 2f;
            if (aspect > 0f) half = Math.Max(half, Width / 2f / aspect);
            return new CameraPose(floorY + (FloorY - Height / 2f) * pixel, half * pixel, floorX + (Width / 2f - MiddleX) * pixel - homeX);
        }

        /// <summary>How far the camera is in, 0 (the barn room) .. 1 (the stage), by how big things look.</summary>
        public static float Zoom(float size, float roomSize, float stageSize)
        {
            if (size <= 0f || roomSize <= stageSize || stageSize <= 0f) return 1f;
            double z = Math.Log(roomSize / size) / Math.Log(roomSize / stageSize);
            return (float)Math.Max(0.0, Math.Min(1.0, z));
        }

        /// <summary>Where pile i stands. <paramref name="at"/> = StoneRow.At, <paramref name="zoom"/> 0..1, <paramref name="open"/> 0..1 (the middle one opened).</summary>
        public static PileStand Pile(int i, float at, float zoom, float open)
        {
            float d = i - at, away = Math.Abs(d), near = Math.Min(1f, away), side = d < 0f ? -1f : 1f;
            float far = away < 1f ? away : 1f + (away - 1f) * 0.62f;
            float size = away < 1f ? 1f + (0.56f - 1f) * Ease(away) : 0.56f + (0.42f - 0.56f) * Math.Min(1f, away - 1f);
            float x = MiddleX + side * (Gap * far + (1f - Part(zoom, 0.45f, 1f)) * 500f * near);
            x += -362f * open + side * open * 900f * Math.Min(1f, away * 2f);
            return new PileStand(x, FloorY - 42f * Math.Min(away, 1.6f), size, away);
        }

        /// <summary>The evolutions and the trough between the one now and the next.</summary>
        public readonly struct Line
        {
            private readonly int _evolution, _count;
            private readonly float _now;
            /// <summary>The trough's ends.</summary>
            public readonly float From, To;

            public Line(int evolution, int count)
            {
                _evolution = evolution; _count = count;
                _now = 170f + (evolution > 0 ? 82f * (evolution - 1) + 96f : 0f);
                From = _now + 64f;
                To = evolution >= count - 1 ? 1010f : 1090f - (count - 2 - evolution) * 104f - 64f;
            }

            /// <summary>Where evolution i stands.</summary>
            public float X(int i) => i == _evolution ? _now : i < _evolution ? _now - 96f - 82f * (_evolution - 1 - i) : 1090f - (_count - 1 - i) * 104f;
            /// <summary>A share of the trough (0..1) as a place.</summary>
            public float Along(float share) => From + 8f + (To - From - 16f) * share;
        }

        /// <summary>What is at a point of the stage.</summary>
        public static StoneSpot At(float x, float y, StoneRow row, StoneFacts facts, bool open)
        {
            if (x < 195f && y < 118f) return new StoneSpot(StoneThing.Back);
            if (facts != null && Math.Abs(y - TroughY) < 52f)
            {
                var line = new Line(facts.Evolution, facts.Evolutions);
                for (int i = 0; i < facts.Evolutions; i++) if (Math.Abs(x - line.X(i)) < (i < facts.Evolution ? 41f : 46f)) return new StoneSpot(StoneThing.Evolution, i);
                if (x > line.From && x < line.To) return new StoneSpot(StoneThing.Trough);
            }
            if (open)
            {
                float dx = x - BigX, dy = y - BigY;
                if (dx * dx + dy * dy < 140f * 140f) return new StoneSpot(StoneThing.Big);
                if (x <= BoardX - 90f || x > BoardX + BoardWidth + 20f || y <= BoardY - 50f || y >= BoardY + 5.5f * BoardStep) return default;
                return new StoneSpot(StoneThing.Stat, Math.Max(0, Math.Min(5, (int)Math.Floor((y - BoardY) / BoardStep + 0.5f))));
            }
            // The one in the light is in front of its neighbours.
            int middle = Math.Max(0, Math.Min(row.Count - 1, (int)Math.Floor(row.At + 0.5f)));
            if (OnPile(x, y, middle, row.At)) return new StoneSpot(StoneThing.Pile, middle);
            for (int i = 0; i < row.Count; i++) if (i != middle && OnPile(x, y, i, row.At)) return new StoneSpot(StoneThing.OtherPile, i);
            return default;
        }

        private static bool OnPile(float x, float y, int i, float at)
        {
            var p = Pile(i, at, 1f, 0f);
            return Math.Abs(x - p.X) < 215f * p.Size && y > p.Y - 300f * p.Size && y < p.Y + 90f * p.Size;
        }

        /// <summary>The middle of a thing on the stage: where a tooltip points.</summary>
        public static void MiddleOf(StoneSpot spot, StoneRow row, StoneFacts facts, float open, out float x, out float y)
        {
            x = MiddleX; y = FloorY;
            switch (spot.Thing)
            {
                case StoneThing.Back: x = BackX; y = BackY; break;
                case StoneThing.Big: x = BigX; y = BigY; break;
                case StoneThing.Stat: x = BoardX + BoardWidth / 2f; y = BoardY + spot.Index * BoardStep; break;
                case StoneThing.Pile: case StoneThing.OtherPile:
                    var p = Pile(spot.Index, row.At, 1f, open);
                    x = p.X; y = p.Y - 130f * p.Size;
                    break;
                case StoneThing.Evolution: case StoneThing.Trough:
                    if (facts == null) break;
                    var line = new Line(facts.Evolution, facts.Evolutions);
                    x = spot.Thing == StoneThing.Trough ? line.Along(facts.Fill) : line.X(spot.Index);
                    y = TroughY;
                    break;
            }
        }
    }
}
