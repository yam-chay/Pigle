using System;
using System.Collections.Generic;
using Piglings.Definitions;

namespace Piglings.Simulation
{
    /// <summary>Where one peg hangs on the drum.</summary>
    public readonly struct DrumSpot
    {
        public readonly int Group;         // which side of the drum
        public readonly float Angle;       // degrees round the drum; 0 = facing the player before any roll, + = above
        public readonly float X;           // along the drum, from its middle

        public DrumSpot(int group, float angle, float x) { Group = group; Angle = angle; X = x; }
    }

    /// <summary>
    /// How the peg types share the drum (#125; Yam picked it from the sketches, 2026-12-25). Engine-free (CoreCheck).
    ///
    /// Three sides, one per family, always the same three, each a third of the drum. A peg of two families hangs on the side of the two
    /// that has fewer pegs: so with the game's first four pegs no side is bare (the gold peg is the Score side). A side with no
    /// pegs at all is only wood, and the drum never stops on it (DrumRoll).
    /// Pegs hang in the drum's own holes: rows 30 degrees apart, a side's first row in its middle.
    /// </summary>
    public sealed class DrumLayout
    {
        /// <summary>Degrees between two rows of holes, and how many rows go round.</summary>
        public const float RowStep = 30f;
        public const int Rows = 12;
        private const int RowsOfSide = 3;                                  // the fourth row lies on the seam between two sides
        private static readonly float[] RowAngles = { 0f, RowStep, -RowStep };

        private static readonly PegFamily[] Families = { PegFamily.Score, PegFamily.Manipulation, PegFamily.Environmental };

        private readonly int[] _pegsOn = new int[3];
        private readonly int[] _inRow = new int[Rows];

        /// <summary>The sides, in order round the drum: the family of each.</summary>
        public IReadOnlyList<PegFamily> Groups => Families;
        /// <summary>Degrees one side takes.</summary>
        public float Sector => 120f;
        /// <summary>One per peg, in the order the families were given.</summary>
        public IReadOnlyList<DrumSpot> Spots { get; private set; }
        /// <summary>A peg's diameter (the same units as the drum's width).</summary>
        public float PegSize { get; private set; }
        /// <summary>Between two holes of a row.</summary>
        public float Step { get; private set; }
        private int _columns;

        private DrumLayout() { }

        /// <summary>The angle of a side's middle.</summary>
        public float AngleOf(int group) => group * Sector;

        /// <summary>The side at an angle round the drum (before any roll).</summary>
        public int GroupAt(float angle) => (int)Math.Floor(Wrap(angle + Sector / 2f) / Sector) % 3;

        /// <summary>Does this side have any peg? The drum only stops on a side that does.</summary>
        public bool HasPegs(int group) => group >= 0 && group < 3 && _pegsOn[group] > 0;

        /// <summary>Holes in a row (0 to 11, RowStep apart). One fewer where an odd number of pegs hangs, so a centred peg covers a hole and never sits between two.</summary>
        public int HolesIn(int row) => _inRow[row] > 0 && (_columns - _inRow[row]) % 2 != 0 ? _columns - 1 : _columns;

        /// <param name="families">One per peg type, in campaign order.</param>
        /// <param name="width">The drum's usable width, <paramref name="radius"/> its radius, <paramref name="maxSize"/> the biggest a peg may be.</param>
        /// <param name="holes">Holes in a row; more when a side has more pegs than its rows hold.</param>
        public static DrumLayout For(IReadOnlyList<PegFamily> families, float width, float radius, float maxSize, int holes)
        {
            var layout = new DrumLayout();
            var members = new[] { new List<int>(), new List<int>(), new List<int>() };
            for (int i = 0; i < families.Count; i++)
            {
                int only = Array.IndexOf(Families, families[i]);
                if (only >= 0) members[only].Add(i);
            }
            // Then the pegs of two families (or none, or all three), each to the emptiest side it may hang on.
            for (int i = 0; i < families.Count; i++)
            {
                if (Array.IndexOf(Families, families[i]) >= 0) continue;
                int best = -1;
                for (int g = 0; g < 3; g++)
                    if ((families[i] == PegFamily.None || (families[i] & Families[g]) != 0) && (best < 0 || members[g].Count < members[best].Count)) best = g;
                members[best].Add(i);
            }

            int most = 0;
            foreach (var m in members) most = Math.Max(most, m.Count);
            layout._columns = Math.Max(Math.Max(1, holes), (most + RowsOfSide - 1) / RowsOfSide);
            layout.Step = width / layout._columns;
            // Two rows next to each other must not touch either.
            layout.PegSize = Math.Min(maxSize, Math.Min(layout.Step * 0.86f, radius * 2f * (float)Math.Sin(RowStep / 2f * Math.PI / 180.0) * 0.96f));

            var spots = new DrumSpot[families.Count];
            for (int g = 0; g < 3; g++)
            {
                var m = members[g];
                m.Sort();                                                  // campaign order, whoever came first
                layout._pegsOn[g] = m.Count;
                for (int k = 0; k < m.Count; k++)
                {
                    int row = k / layout._columns, inRow = Math.Min(layout._columns, m.Count - row * layout._columns);
                    float angle = g * layout.Sector + RowAngles[row];
                    layout._inRow[(int)Math.Round(Wrap(angle) / RowStep) % Rows] = inRow;
                    spots[m[k]] = new DrumSpot(g, angle, (k % layout._columns - (inRow - 1) / 2f) * layout.Step);
                }
            }
            layout.Spots = spots;
            return layout;
        }

        /// <summary>An angle as 0..360.</summary>
        public static float Wrap(float angle) { angle %= 360f; return angle < 0f ? angle + 360f : angle; }
    }
}
