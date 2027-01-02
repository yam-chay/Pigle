using System;
using System.Collections.Generic;
using Piglings.Events;
using Piglings.Runtime;

namespace Piglings.Rules
{
    /// <summary>The numbers of "how big is a big chain" (#185). They live on the Visuals asset; these are the calibrated ones.</summary>
    public sealed class ChainSizeRule
    {
        /// <summary>A big chain brings this much of its hour (1 = a whole one).</summary>
        public readonly float Share;
        /// <summary>1 = only the hour's own points count, 0 = only the night's average hour.</summary>
        public readonly float HourWeight;
        /// <summary>Nights whose average hour takes more points than this ask for less of it…</summary>
        public readonly float LongHour;
        /// <summary>…by this power (0 = not at all, 0.5 = four times the points: half the share).</summary>
        public readonly float LongHourEase;
        /// <summary>A good chain, as a part of a big one.</summary>
        public readonly float Good;
        /// <summary>A big chain never brings less than this, however small the night's hours are (#190). 0 = no floor.</summary>
        public readonly int Least;

        public ChainSizeRule(float share = 1f, float hourWeight = 0.8f, float longHour = 7000f, float longHourEase = 0.5f, float good = 0.5f, int least = 0)
        {
            Share = Math.Max(0.01f, share);
            HourWeight = Math.Max(0f, Math.Min(1f, hourWeight));
            LongHour = Math.Max(1f, longHour);
            LongHourEase = Math.Max(0f, Math.Min(1f, longHourEase));
            Good = Math.Max(0.01f, Math.Min(1f, good));
            Least = Math.Max(0, least);
        }

        /// <summary>
        /// The points that make a chain big in this hour: the points the hour takes, drawn a little toward the night's average hour (so the
        /// first hour isn't all big ones and the last still has some), and less of it on the nights with the very long hours. Only the
        /// night's goals go in, never how the player does, so it can't move while the night is played. The first nights ask for so few points that an
        /// ordinary throw is an hour; the floor keeps the big moment for a chain that is one.
        /// </summary>
        public int Big(NightGoal goal, int hour)
        {
            double average = Math.Max(1.0, goal.ScoreAtThreshold(goal.ThresholdCount) / (double)goal.ThresholdCount);
            double points = Share * Math.Pow(goal.HourGap(hour), HourWeight) * Math.Pow(average, 1.0 - HourWeight);
            if (average > LongHour) points *= Math.Pow(LongHour / average, LongHourEase);
            return points >= int.MaxValue ? int.MaxValue : Math.Max(Math.Max(1, Least), (int)Math.Round(points));
        }
    }

    /// <summary>
    /// The one place that says how big a chain is (#185, Yam 2026-12-27: big is big for this night and its score). It weighs what a chain would
    /// bring if it closed now against tonight's own bar for the hour it was thrown in. While a chain falls it can only climb the steps, and it
    /// says so once per step (ChainStepReached). Subscribe order: after ChainTracker, before every view, so a view hearing ChainClosed can still ask.
    /// </summary>
    public sealed class ChainSizes
    {
        private sealed class Falling
        {
            public int Worth, Hour;
            public bool Hit;           // it knocked a wolfbot loose; without one it is never more than ordinary
            public ChainStep Told;
        }

        private readonly EventBus _bus;
        private readonly ChainTracker _chains;
        private readonly Dictionary<GameId, Falling> _falling = new Dictionary<GameId, Falling>();
        private int[] _big;
        private float _good;
        private double _best;          // the biggest closed chain tonight, as a part of its own hour's big one

        public ChainSizes(EventBus bus, ChainTracker chains, NightGoal goal, ChainSizeRule rule)
        {
            _bus = bus; _chains = chains;
            Prepare(goal, rule);
            _bus.Subscribe<ChainGained>(OnGained);
            _bus.Subscribe<ChainScored>(OnScored);
        }

        public void Dispose()
        {
            _bus.Unsubscribe<ChainGained>(OnGained);
            _bus.Unsubscribe<ChainScored>(OnScored);
        }

        /// <summary>Another night, before it begins: its own bars, and no record yet.</summary>
        public void Prepare(NightGoal goal, ChainSizeRule rule)
        {
            _big = new int[goal.ThresholdCount];
            for (int h = 0; h < _big.Length; h++) _big[h] = rule.Big(goal, h + 1);
            _good = rule.Good;
            _best = 0.0;
            _falling.Clear();
        }

        /// <summary>The points of a big chain thrown in this hour, tonight.</summary>
        public int BigAt(int hour) => _big[Math.Max(1, Math.Min(_big.Length, hour)) - 1];
        /// <summary>The points of a good one.</summary>
        public int GoodAt(int hour) => Math.Max(1, (int)Math.Round(BigAt(hour) * (double)_good));

        /// <summary>How big this chain is now. It still answers inside ChainClosed; an unknown one is ordinary.</summary>
        public ChainSize Of(ChainId chain)
        {
            if (chain.IsNone || !_falling.TryGetValue(chain.Id, out var c)) return default;
            int good = GoodAt(c.Hour), big = BigAt(c.Hour);
            var step = !c.Hit || c.Worth < good ? ChainStep.Ordinary
                : c.Worth < big ? ChainStep.Good
                : c.Worth / (double)big > _best ? ChainStep.Record : ChainStep.Big;
            return new ChainSize(step, c.Worth, good, big);
        }

        /// <summary>The debug panel's pretend chain: worth this many times a big one of this hour. Forget it when it is over.</summary>
        public void Pretend(ChainId chain, float share, int hour) =>
            _falling[chain.Id] = new Falling { Hit = true, Hour = hour, Worth = (int)Math.Ceiling(BigAt(hour) * (double)Math.Max(0f, share)) };
        public void Forget(ChainId chain) => _falling.Remove(chain.Id);

        private void OnGained(ChainGained e)
        {
            if (!_falling.TryGetValue(e.Chain.Id, out var c)) _falling[e.Chain.Id] = c = new Falling { Hour = e.Hour };
            c.Worth = Math.Max(c.Worth, _chains.Curve.Result(e.Score, e.Mult, e.HourMultiplier));
            c.Hit |= e.Cause == ChainGainCause.Wolf;
            var step = Of(e.Chain).Step;
            if (step <= c.Told) return;
            c.Told = step;
            _bus.Publish(new ChainStepReached(e.Chain, step));
        }

        private void OnScored(ChainScored e)
        {
            _falling.Remove(e.Chain.Id);
            if (e.RobotsDropped > 0) _best = Math.Max(_best, e.Total / (double)BigAt(e.Hour));
        }
    }
}
