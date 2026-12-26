using System;
using System.Collections.Generic;
using Piglings.Events;
using Piglings.Runtime;

namespace Piglings.Meta
{
    /// <summary>One hour in the night's summary: the stones it cost tonight, and the last time this night was played.</summary>
    public readonly struct SummaryHour
    {
        public readonly bool Played;
        public readonly int Thrown, Stolen;
        public readonly int Last;            // -1 = never got there, or never played
        public SummaryHour(bool played, int thrown, int stolen, int last) { Played = played; Thrown = thrown; Stolen = stolen; Last = last; }
        public int Cost => Thrown + Stolen;
        /// <summary>Below 0: cheaper than last time. 0 = the same, or nothing to compare with.</summary>
        public int AgainstLast => !Played || Last < 0 ? 0 : Cost.CompareTo(Last);
    }

    /// <summary>What brought points: its id (the weapon's, a peg type's, or NightState.FromWolfbots) and its share in percent.</summary>
    public readonly struct SummarySource
    {
        public readonly string Id;
        public readonly int Points, Percent;
        public SummarySource(string id, int points, int percent) { Id = id; Points = points; Percent = percent; }
    }

    /// <summary>The way to the next stone, or the next peg of a type.</summary>
    public readonly struct SummaryGrowth
    {
        public readonly string Id;
        public readonly bool IsStone;
        public readonly float Before, After;   // 0..1 of the way to the next one; tonight's own part is between them
        public readonly int Left;              // hits still missing
        public readonly int Gained;            // new ones earned tonight
        public SummaryGrowth(string id, bool isStone, float before, float after, int left, int gained)
        {
            Id = id; IsStone = isStone; Before = before; After = after; Left = left; Gained = gained;
        }
    }

    public enum AdviceKind { None, StolenHour, CostlyHour, NextPeg, NextStone }

    /// <summary>The one thing to try next. Count: stones or hits. Hour or Id: what it's about.</summary>
    public readonly struct SummaryAdvice
    {
        public readonly AdviceKind Kind;
        public readonly int Hour, Count;
        public readonly string Id;
        public SummaryAdvice(AdviceKind kind, int hour, int count, string id = null) { Kind = kind; Hour = hour; Count = count; Id = id; }
    }

    /// <summary>
    /// What the night's summary says (#154): where the stones went, hour by hour and against the last time; what brought the points; how far the
    /// next stone and pegs are; and one thing to try next. Only numbers that help the player choose what to do next. Built once, after the
    /// night is banked. The view words it.
    /// </summary>
    public sealed class NightSummary
    {
        public const int MostSources = 5, MostGrowing = 4;
        /// <summary>A lost night's thefts are what to talk about from this many in one hour.</summary>
        public const int ManyStolen = 2;

        public bool Won;
        public int StonesLeft;      // a won night
        public int Missing;         // a lost one: the points to the next hour (or dawn)
        public int Hour;            // the hour the night ended in
        public LastNight Last;      // null = the first time
        public readonly List<SummaryHour> Hours = new List<SummaryHour>();
        public readonly List<SummarySource> Sources = new List<SummarySource>();
        public readonly List<SummaryGrowth> Growing = new List<SummaryGrowth>();
        public SummaryAdvice Advice;

        /// <param name="hours">How many hours tonight has.</param>
        /// <param name="target">The score the hour being played needed.</param>
        /// <param name="last">This night's last result before tonight, or null.</param>
        public static NightSummary Build(NightState state, int hours, int target, string weaponId, LastNight last, PostRunReport report)
        {
            var s = new NightSummary
            {
                Won = state.Result == NightResult.Won, StonesLeft = state.StonesLeft, Missing = Math.Max(0, target - state.Score), Hour = state.Hour, Last = last,
            };
            for (int h = 1; h <= hours; h++)
            {
                var stats = h <= state.Hours.Count ? state.Hours[h - 1] : null;
                bool played = s.Won || h <= state.Hour;
                s.Hours.Add(new SummaryHour(played, stats != null ? stats.Throws : 0, stats != null ? stats.Stolen : 0,
                                            last != null && h <= last.Stones.Count ? last.Stones[h - 1] : -1));
            }
            s.AddSources(state.PointsBySource);
            s.AddGrowing(weaponId, report);
            s.Advice = s.Choose();
            return s;
        }

        private void AddSources(SortedDictionary<string, int> points)
        {
            var all = new List<KeyValuePair<string, int>>(points);
            all.RemoveAll(p => p.Value <= 0);
            all.Sort((a, b) => a.Value != b.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key));
            long sum = 0;
            foreach (var p in all) sum += p.Value;
            if (sum <= 0) return;
            // Whole percents that make 100: the ones cut the most get what's left.
            var percent = new int[all.Count];
            var order = new List<int>();
            int given = 0;
            for (int i = 0; i < all.Count; i++) { percent[i] = (int)(all[i].Value * 100L / sum); given += percent[i]; order.Add(i); }
            order.Sort((a, b) =>
            {
                long cutA = all[a].Value * 100L % sum, cutB = all[b].Value * 100L % sum;
                return cutA != cutB ? cutB.CompareTo(cutA) : a.CompareTo(b);
            });
            for (int i = 0; given < 100 && i < order.Count; i++, given++) percent[order[i]]++;
            for (int i = 0; i < all.Count && Sources.Count < MostSources; i++)
                if (percent[i] > 0) Sources.Add(new SummarySource(all[i].Key, all[i].Value, percent[i]));
        }

        // The nearest one first. What is at its most has no next one, and a type tonight's dawn opened had its own moment.
        private void AddGrowing(string weaponId, PostRunReport report)
        {
            if (report == null) return;
            var stone = report.Stone;
            if (stone != null && !stone.After.AtCap)
            {
                int gained = stone.After.Stones - stone.Before.Stones;
                Growing.Add(new SummaryGrowth(weaponId, true, gained > 0 ? 0f : stone.Before.Progress(stone.HitsBefore), stone.After.Progress(stone.HitsAfter),
                                              Math.Max(1, stone.After.NextThreshold - stone.HitsAfter), Math.Max(0, gained)));
            }
            foreach (var peg in report.Pegs)
            {
                if (peg.UnlockedTonight || peg.After.AtMax) continue;
                int gained = Math.Max(0, peg.CopiesAfter - peg.CopiesBefore);
                Growing.Add(new SummaryGrowth(peg.PegId, false, gained > 0 ? 0f : peg.Before.Progress, peg.After.Progress,
                                              Math.Max(1, (int)Math.Ceiling(peg.After.NextThreshold - peg.After.Mastery)), gained));
            }
            var order = new List<SummaryGrowth>(Growing);     // List.Sort isn't stable: ties keep the report's order
            Growing.Sort((a, b) => a.After != b.After ? b.After.CompareTo(a.After) : order.IndexOf(a).CompareTo(order.IndexOf(b)));
            if (Growing.Count > MostGrowing) Growing.RemoveRange(MostGrowing, Growing.Count - MostGrowing);
        }

        // The rule of the one sentence. Lost: the hour where the most stones were stolen, or else the one that took the most throws.
        // Won: the nearest next peg or stone, or else the hour that cost the most. A tie is the later hour's: it's the one that hurt last.
        private SummaryAdvice Choose()
        {
            if (Won && Growing.Count > 0)
                return new SummaryAdvice(Growing[0].IsStone ? AdviceKind.NextStone : AdviceKind.NextPeg, 0, Growing[0].Left, Growing[0].Id);
            int robbed = 0, costly = 0;
            for (int i = 1; i <= Hours.Count; i++)
            {
                if (Hours[i - 1].Stolen > 0 && (robbed == 0 || Hours[i - 1].Stolen >= Hours[robbed - 1].Stolen)) robbed = i;
                if (Hours[i - 1].Cost > 0 && (costly == 0 || Hours[i - 1].Cost >= Hours[costly - 1].Cost)) costly = i;
            }
            if (!Won && robbed > 0 && Hours[robbed - 1].Stolen >= ManyStolen) return new SummaryAdvice(AdviceKind.StolenHour, robbed, Hours[robbed - 1].Stolen);
            return costly > 0 ? new SummaryAdvice(AdviceKind.CostlyHour, costly, Hours[costly - 1].Cost) : default;
        }
    }
}
