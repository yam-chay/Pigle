using System;
using Piglings.Events;

namespace Piglings.Simulation
{
    /// <summary>
    /// One body's trip up after a gravity peg (#120): when it ends. The golden line ends it; a time limit and a "not moving"
    /// limit end it too, because a body pressed up against the underside of a hold would never get there, and a chain stays
    /// open as long as one of its bodies is in play. Whatever ends it, gravity is normal again.
    /// Engine-free so Tools/CoreCheck can check it; BodyLift does the physics half.
    /// </summary>
    public sealed class GravityLift
    {
        private float _left, _still, _stillSeconds, _stillSpeed;

        public bool IsActive { get; private set; }

        /// <summary>The gravity scale while lifted: the body's own, upside down, × the peg's strength (0 or less counts as 1).</summary>
        public static float FlippedScale(float normal, float strength) => -Math.Abs(normal) * (strength > 0f ? strength : 1f);

        /// <param name="maxSeconds">Game seconds before it ends on its own. 0 or less: it ends at the next step.</param>
        /// <param name="stillSeconds">Ends after hanging this long below <paramref name="stillSpeed"/>. 0 = no such limit.</param>
        public void Start(float maxSeconds, float stillSeconds, float stillSpeed)
        {
            _left = maxSeconds; _stillSeconds = stillSeconds; _stillSpeed = stillSpeed; _still = 0f;
            IsActive = true;
        }

        /// <summary>A Splitter's piece goes on with its stone's trip: same limits, the time that is left.</summary>
        public void ContinueFrom(GravityLift other)
        {
            _left = other._left; _stillSeconds = other._stillSeconds; _stillSpeed = other._stillSpeed; _still = 0f;
            IsActive = other.IsActive;
        }

        /// <summary>One physics step. True = the trip ended now, and <paramref name="reason"/> says why.</summary>
        public bool Step(float seconds, float y, float lineY, float speed, out GravityRestoreReason reason)
        {
            reason = GravityRestoreReason.ReachedLine;
            if (!IsActive) return false;
            if (y >= lineY) { IsActive = false; return true; }

            _left -= seconds;
            if (_left <= 0f) { reason = GravityRestoreReason.TimeLimit; IsActive = false; return true; }

            _still = speed < _stillSpeed ? _still + seconds : 0f;
            if (_stillSeconds > 0f && _still >= _stillSeconds) { reason = GravityRestoreReason.Stuck; IsActive = false; return true; }
            return false;
        }
    }
}
