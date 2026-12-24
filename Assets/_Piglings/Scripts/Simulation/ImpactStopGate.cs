using System;
using System.Collections.Generic;
using Piglings.Events;

namespace Piglings.Simulation
{
    /// <summary>
    /// The impact hit-stop's length and its limiter (#76 round 2, Yam: the stop should come from the hit itself).
    ///
    /// Length: a hit below Min Speed doesn't stop time; from there it grows along an ease-in curve (the share of the way
    /// from Min Speed to Full Speed, squared) up to Max Seconds at Full Speed — so a hard stone hit holds visibly longer
    /// than a medium one, and a soft ball tap is free. (Not kinetic energy: that would be v², not the share squared.)
    ///
    /// Limiter: a deep chain is many hits in a row. Without a limit every link would stop the game and the chain would
    /// stutter. So a new stop needs the last one to be over plus a cooldown, and at most Max Per Second stops start in any
    /// one second of real time. A refused hit is simply not stopped — it never queues for later.
    /// A bomb always gets its stop, whatever came before it: the stone that sets it off often stopped time on a robot a moment
    /// before, or a long chain used up the second, and the bigger moment must not be the one that is swallowed. It still
    /// counts, and no hit in its own step can take it over, so the links after it are held back.
    ///
    /// Real seconds (Time.unscaledTime): the stop slows game time itself. Engine-free so Tools/CoreCheck can check it.
    /// </summary>
    public sealed class ImpactStopGate
    {
        private readonly Queue<float> _starts = new Queue<float>();
        private float _readyAt = float.NegativeInfinity;
        private float _lastStart = float.NegativeInfinity, _lastSeconds;
        private bool _lastWasBomb;

        /// <summary>
        /// Real seconds a hit of <paramref name="impactSpeed"/> stops the game: 0 below <paramref name="minSpeed"/>; from
        /// <paramref name="minSeconds"/> there to <paramref name="maxSeconds"/> at <paramref name="fullSpeed"/> and above,
        /// along an ease-in curve (the share of the way, squared).
        /// </summary>
        public static float DurationFor(float impactSpeed, float minSpeed, float fullSpeed, float minSeconds, float maxSeconds)
        {
            if (!(impactSpeed >= minSpeed) || !(impactSpeed > 0f) || !(maxSeconds > 0f)) return 0f;
            float lo = Math.Max(0f, minSeconds), hi = Math.Max(lo, maxSeconds);
            float t = fullSpeed > minSpeed ? Math.Min(1f, (impactSpeed - minSpeed) / (fullSpeed - minSpeed)) : 1f;
            return lo + (hi - lo) * t * t;
        }

        /// <summary>
        /// Real seconds this knock asks for. A blast's victim asks for none, however hard it was thrown: the bomb already
        /// stops time once for all of them. A victim's longer stop would replace the bomb's and drop its longer cooldown,
        /// so later hits would cut up the slow return (bomb levels 2 and 3 did that).
        /// </summary>
        public static float DurationFor(in RobotKnocked e, float minSpeed, float fullSpeed, float minSeconds, float maxSeconds) =>
            e.IsBlast ? 0f : DurationFor(e.ImpactSpeed, minSpeed, fullSpeed, minSeconds, maxSeconds);

        /// <summary>
        /// Asks to start a stop of <paramref name="seconds"/> at real time <paramref name="now"/>. True = start it (and it
        /// is counted); false = too soon after the last one, or this second already had <paramref name="maxPerSecond"/>.
        /// <paramref name="bomb"/>: neither reason holds; only a second bomb in the same step is refused (one stop for both).
        /// </summary>
        public bool TryStart(float now, float seconds, float cooldown, int maxPerSecond, bool bomb = false)
        {
            if (!(seconds > 0f) || (maxPerSecond <= 0 && !bomb)) return false;

            // Several hits in the same physics step arrive at the same real time: the hardest one sets the stop, and
            // it is still one stop (not counted again).
            if (now == _lastStart)
            {
                // A bomb takes over from any hit, even a harder one (the longer stop still plays out); nothing takes over from it.
                if (_lastWasBomb || (!bomb && seconds <= _lastSeconds)) return false;
                _lastSeconds = Math.Max(seconds, _lastSeconds);
                _lastWasBomb = bomb;
                _readyAt = now + _lastSeconds + Math.Max(0f, cooldown);
                return true;
            }
            if (now < _readyAt && !bomb) return false;
            while (_starts.Count > 0 && now - _starts.Peek() >= 1f) _starts.Dequeue();
            if (_starts.Count >= maxPerSecond && !bomb) return false;

            _starts.Enqueue(now);
            _lastStart = now; _lastSeconds = seconds; _lastWasBomb = bomb;
            _readyAt = now + seconds + Math.Max(0f, cooldown);
            return true;
        }
    }
}
