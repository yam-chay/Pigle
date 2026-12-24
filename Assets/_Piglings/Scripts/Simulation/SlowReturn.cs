using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// The way back from a big freeze (a bomb, #98): instead of snapping to full speed, game time starts slow and eases up
    /// to normal over a few tenths of a second, so you see the blast throw things before the night runs on.
    ///
    /// It only says what share of the normal speed applies right now; ThrowController, the owner of the time scale,
    /// multiplies it in. Real seconds, like HitStopTimer: it slows game time, so it can't be measured in it.
    /// Engine-free so Tools/CoreCheck can check the curve.
    /// </summary>
    public sealed class SlowReturn
    {
        private float _seconds, _from = 1f;

        /// <summary>Real seconds left until normal speed. 0 = not returning.</summary>
        public float Remaining { get; private set; }

        public bool IsReturning => Remaining > 0f;

        /// <summary>
        /// The share of normal speed right now: From at the start, 1 at the end and whenever nothing is returning. Eases in
        /// (the share of the way, squared), so most of the time is spent slow, while the pieces are still near the blast.
        /// </summary>
        public float Scale
        {
            get
            {
                if (!IsReturning) return 1f;
                float t = 1f - Remaining / _seconds;
                return _from + (1f - _from) * t * t;
            }
        }

        /// <summary>Starts over, from <paramref name="from"/> (a share of normal speed). 0 seconds = snap back, no slow part.</summary>
        public void Start(float seconds, float from)
        {
            _seconds = Remaining = seconds > 0f ? seconds : 0f;
            // Never 0: that would be more freeze, not a return.
            _from = Math.Max(0.02f, Math.Min(from, 1f));
        }

        /// <summary>Counts down by real seconds the return was in force (not while a stop holds, or the F2 panel is open).</summary>
        public void Advance(float realSeconds)
        {
            if (realSeconds > 0f) Remaining = Math.Max(0f, Remaining - realSeconds);
        }
    }
}
