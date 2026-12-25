using System;
using System.Collections.Generic;
using Piglings.Definitions;

namespace Piglings.Simulation
{
    /// <summary>Where one peg hangs: on the drum, and its small twin on the drum's head.</summary>
    public readonly struct DrumSpot
    {
        public readonly int Group;         // which side of the drum
        public readonly float Angle;       // degrees round the drum; 0 = facing the player before any roll, + = above
        public readonly float X;           // along the drum, from its middle
        public readonly float HeadAngle;   // on the head: degrees, and how far out (0 = the hub, 1 = the rim)
        public readonly float HeadRadius;

        public DrumSpot(int group, float angle, float x, float headAngle, float headRadius)
        {
            Group = group; Angle = angle; X = x; HeadAngle = headAngle; HeadRadius = headRadius;
        }
    }

    /// <summary>
    /// How the peg types share the drum (#125; Yam picked it from the sketches, 2026-12-25). Engine-free (CoreCheck).
    ///
    /// Every family that has pegs is a side of the drum, and so is every pair of families (the gold peg is Score and Manipulation:
    /// its side lies between those two). A family without pegs gets no side, so the drum never stops on bare wood: that was the
    /// sketch's weak spot with three or four pegs. Fewer pegs also hang bigger. The head (the drum's round end, turned to the
    /// player) carries every side as a wedge with small twins of its pegs, so nothing is hidden for good.
    /// </summary>
    public sealed class DrumLayout
    {
        private const float RowStep = 28f;       // degrees between two rows of one side
        private const float HeadOuter = 0.82f, HeadInner = 0.6f;

        // The order round the drum: neighbours share a family, and the last meets the first.
        private static readonly PegFamily[] Order =
        {
            PegFamily.Score, PegFamily.Score | PegFamily.Manipulation, PegFamily.Manipulation,
            PegFamily.Manipulation | PegFamily.Environmental, PegFamily.Environmental,
            PegFamily.Environmental | PegFamily.Score, PegFamily.Score | PegFamily.Manipulation | PegFamily.Environmental, PegFamily.None,
        };

        /// <summary>The sides, in order round the drum: the families of each.</summary>
        public IReadOnlyList<PegFamily> Groups { get; }
        /// <summary>Degrees one side takes. Never more than a third: with one or two sides the rest is wood, and they stay in reach.</summary>
        public float Sector { get; }
        /// <summary>One per peg, in the order the families were given.</summary>
        public IReadOnlyList<DrumSpot> Spots { get; }
        /// <summary>A peg's diameter (the same units as the drum's width).</summary>
        public float PegSize { get; }
        /// <summary>A small twin's diameter on the head, as a share of the head's radius.</summary>
        public float HeadSize { get; }

        private DrumLayout(List<PegFamily> groups, float sector, DrumSpot[] spots, float pegSize, float headSize)
        {
            Groups = groups; Sector = sector; Spots = spots; PegSize = pegSize; HeadSize = headSize;
        }

        /// <summary>The angle of a side's middle.</summary>
        public float AngleOf(int group) => group * Sector;

        /// <summary>The side at an angle round the drum (before any roll); -1 = bare wood.</summary>
        public int GroupAt(float angle)
        {
            int g = (int)Math.Floor(Wrap(angle + Sector / 2f) / Sector);
            return g < Groups.Count ? g : -1;
        }

        /// <param name="families">One per peg type, in campaign order.</param>
        /// <param name="width">The drum's usable width, <paramref name="radius"/> its radius, <paramref name="maxSize"/> the biggest a peg may be.</param>
        public static DrumLayout For(IReadOnlyList<PegFamily> families, float width, float radius, float maxSize)
        {
            var groups = new List<PegFamily>();
            var members = new List<List<int>>();
            foreach (var kind in Order)
            {
                var found = new List<int>();
                for (int i = 0; i < families.Count; i++) if (families[i] == kind) found.Add(i);
                if (found.Count == 0) continue;
                groups.Add(kind);
                members.Add(found);
            }
            float sector = 360f / Math.Max(3, groups.Count);
            int most = 1;
            foreach (var m in members) most = Math.Max(most, m.Count);

            // The columns that let the pegs be biggest; on a tie, the fewest rows.
            int maxRows = Math.Max(1, Math.Min(3, (int)((sector - 4f) / RowStep)));
            int columns = most, bestRows = int.MaxValue;
            float size = 0f;
            for (int c = 1; c <= most; c++)
            {
                int rows = Rows(most, c);
                if (rows > maxRows) continue;
                float fit = Math.Min(maxSize, Math.Min(width / c * 0.86f, rows > 1 ? radius * 2f * Sin(RowStep / 2f) * 0.92f : radius * 0.9f));
                if (fit < size - 1e-5f || (fit < size + 1e-5f && rows >= bestRows)) continue;
                size = Math.Max(size, fit); columns = c; bestRows = rows;
            }

            float headSize = HeadFit(most, sector);
            var spots = new DrumSpot[families.Count];
            float gap = width / Math.Max(3, columns);        // one or two pegs stay near the middle
            for (int g = 0; g < groups.Count; g++)
            {
                var m = members[g];
                int rows = Rows(m.Count, columns);
                int outer = Math.Min(m.Count, RingFits(HeadOuter, headSize, sector));
                for (int k = 0; k < m.Count; k++)
                {
                    int row = k / columns, inRow = Math.Min(columns, m.Count - row * columns);
                    float angle = g * sector + ((rows - 1) / 2f - row) * RowStep;
                    float x = (k % columns - (inRow - 1) / 2f) * gap;
                    bool onOuter = k < outer;
                    int place = onOuter ? k : k - outer, inRing = onOuter ? outer : m.Count - outer;
                    float ring = onOuter ? HeadOuter : HeadInner;
                    float headAngle = g * sector + ((inRing - 1) / 2f - place) * RingStep(ring, headSize);
                    spots[m[k]] = new DrumSpot(g, angle, x, headAngle, ring);
                }
            }
            return new DrumLayout(groups, sector, spots, size, headSize);
        }

        private static int Rows(int pegs, int columns) => (pegs + columns - 1) / columns;

        // The biggest small twins that still fit a wedge, in two rings.
        private static float HeadFit(int pegs, float sector)
        {
            for (float s = 0.24f; s > 0.05f; s -= 0.01f)
                if (RingFits(HeadOuter, s, sector) + (s <= 0.2f ? RingFits(HeadInner, s, sector) : 0) >= pegs) return s;
            return 0.05f;
        }

        private static float RingStep(float ring, float size) => size * 1.12f / ring * 180f / (float)Math.PI;
        private static int RingFits(float ring, float size, float sector) => Math.Max(1, (int)(sector * 0.94f / RingStep(ring, size)));

        /// <summary>An angle as 0..360.</summary>
        public static float Wrap(float angle) { angle %= 360f; return angle < 0f ? angle + 360f : angle; }
        private static float Sin(float degrees) => (float)Math.Sin(degrees * Math.PI / 180.0);
    }
}
