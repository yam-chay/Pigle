using System;
using System.Collections.Generic;
using Piglings.Meta;

namespace Piglings.Simulation
{
    /// <summary>What the stone choice compares (#159), in the order the bars hang.</summary>
    public enum StoneStat { Pieces, Points, Size, Weight, Pile, PerHour }

    /// <summary>
    /// One kind of stone, in the numbers the stone choice shows (#159): where its saved hits stand between two evolutions, and what every
    /// evolution is worth. Engine-free (CoreCheck). Evolutions here count from 0. The rule itself is Meta's StoneProgression.
    /// </summary>
    public sealed class StoneFacts
    {
        private readonly StoneProgression _rule;
        private readonly int[] _pieces;
        private readonly float[] _radius;
        private readonly List<int> _notches = new List<int>();

        public int Hits { get; }
        public int Evolution { get; }
        /// <summary>How many throws lie on the pile now.</summary>
        public int Stones { get; }
        public int Evolutions => _rule.Evolutions.Count;
        public bool Last => Evolution >= Evolutions - 1;
        /// <summary>The trough: total hits where it starts and where it is full (the next evolution; after the last one, the biggest pile).</summary>
        public int From { get; }
        public int To { get; }
        /// <summary>Total hits that add a stone to the pile, inside this trough. The last one is its end.</summary>
        public IReadOnlyList<int> Notches => _notches;
        /// <summary>Total hits for the next stone; -1 = the pile can't grow any more.</summary>
        public int Next { get; }
        public float Weight { get; }
        public int MostStones => _rule.MaxStones;

        /// <param name="pieces">Stones in one throw, per evolution.</param>
        /// <param name="radius">World radius, per evolution.</param>
        public StoneFacts(StoneProgression rule, int hits, int[] pieces, float[] radius, float weight)
        {
            _rule = rule; _pieces = pieces; _radius = radius; Weight = weight;
            Hits = Math.Max(0, hits);
            var status = rule.For(Hits);
            Evolution = status.Level - 1;
            Stones = status.Stones;
            Next = status.NextThreshold;
            From = Evolution > 0 ? HitsFor(Evolution) : 0;
            int end = rule.Thresholds.Count > 0 ? rule.Thresholds[rule.Thresholds.Count - 1] : 0;
            To = Math.Max(From + 1, Last ? end : HitsFor(Evolution + 1));
            foreach (int t in rule.Thresholds) if (t > From && t <= To) _notches.Add(t);
        }

        /// <summary>Total hits that open an evolution.</summary>
        public int HitsFor(int evolution)
        {
            int n = _rule.Thresholds.Count, i = _rule.Evolutions[evolution].AtLevel - 2;
            return i < 0 || n == 0 ? 0 : _rule.Thresholds[Math.Min(i, n - 1)];
        }

        /// <summary>0..1 along the trough.</summary>
        public float Along(int hits) => Math.Max(0f, Math.Min(1f, (hits - From) / (float)(To - From)));
        public float Fill => Along(Hits);
        /// <summary>The trough's own numbers: 70 of 115.</summary>
        public int Done => Math.Min(Hits, To) - From;
        public int Needed => To - From;

        public int Pieces(int evolution) => _pieces[Math.Min(evolution, _pieces.Length - 1)];
        public float Radius(int evolution) => _radius[Math.Min(evolution, _radius.Length - 1)];

        public float Value(StoneStat stat, int evolution)
        {
            switch (stat)
            {
                case StoneStat.Pieces: return Pieces(evolution);
                case StoneStat.Points: return _rule.Evolutions[evolution].BaseScore;
                case StoneStat.Size: return (float)Math.Round(Radius(evolution) * 1000.0) / 10f;
                case StoneStat.Weight: return Weight;
                // The pile only grows: an evolution ahead comes with at least the stones that open it.
                case StoneStat.Pile: return Math.Max(Stones, _rule.StonesForEvolution(evolution + 1));
                default: return _rule.Evolutions[evolution].Refill;
            }
        }

        /// <summary>What a later evolution adds (0 = nothing), rounded to what is written.</summary>
        public float Gain(StoneStat stat, int evolution) =>
            (float)Math.Round((Value(stat, evolution) - Value(stat, Evolution)) * 10.0) / 10f;

        /// <summary>The most any of the kinds ever reaches: one scale for all of them, so two bars can be compared.</summary>
        public static float MostOf(StoneStat stat, IEnumerable<StoneFacts> kinds)
        {
            float most = 0f;
            foreach (var kind in kinds)
            {
                if (stat == StoneStat.Pile) { most = Math.Max(most, kind.MostStones); continue; }
                for (int e = 0; e < kind.Evolutions; e++) most = Math.Max(most, kind.Value(stat, e));
            }
            return most > 0f ? most : 1f;
        }
    }
}
