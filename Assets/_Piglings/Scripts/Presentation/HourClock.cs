using System;

namespace Piglings.Presentation
{
    /// <summary>
    /// Which hour the board and the moon show, and how far through it (#139). One clock for both, so they never disagree:
    ///  - Fill glides to the score's place in the hour;
    ///  - a crossed target fills the hour up first and waits there, until the night itself turns the hour (its round starts);
    ///  - then the turn plays (Turn 0..1) and the next hour starts from empty. Several hours at once go one after the other;
    ///  - the last hour, full, is dawn. A chain that brought dawn from hours away runs through them quickly: the sunrise must not be late.
    /// It never runs backwards. Engine-free, for CoreCheck.
    /// </summary>
    public sealed class HourClock
    {
        // A leftover hour on the way to dawn: about a quarter of a second, so even seven of them are short.
        private const float RushGlide = 0.08f, RushTurn = 0.13f;

        /// <summary>The hour shown (1-based).</summary>
        public int Hour { get; private set; } = 1;
        /// <summary>0..1 through it.</summary>
        public float Fill { get; private set; }
        /// <summary>0..1 while the hour gives way to the next; 0 otherwise.</summary>
        public float Turn { get; private set; }
        public bool Dawn { get; private set; }
        /// <summary>Seconds since dawn showed.</summary>
        public float DawnSeconds { get; private set; }
        public bool Turning => Turn > 0f;

        public void Reset() { Hour = 1; Fill = 0f; Turn = 0f; Dawn = false; DawnSeconds = 0f; }

        /// <param name="nightHour">The hour the night is in (NightState.Hour).</param>
        /// <param name="hours">Tonight's hours.</param>
        /// <param name="progress">0..1: the shown score's place in <see cref="Hour"/>.</param>
        /// <param name="glideSeconds">About how long the fill takes to get there (0 = at once).</param>
        public void Step(float dt, int nightHour, int hours, float progress, bool dawn, float glideSeconds, float turnSeconds)
        {
            if (Dawn) { DawnSeconds += dt; return; }
            if (dt <= 0f || hours < 1) return;
            bool moveOn = Math.Min(nightHour, hours) > Hour || (dawn && Hour < hours);
            if (dawn && Hour < hours) { glideSeconds = Math.Min(glideSeconds, RushGlide); turnSeconds = Math.Min(turnSeconds, RushTurn); }
            if (Turning)
            {
                Turn += dt / Math.Max(0.01f, turnSeconds);
                if (Turn < 1f) return;
                Hour++;
                Fill = 0f; Turn = 0f;
                return;
            }
            float goal = moveOn || dawn ? 1f : Math.Max(Fill, Math.Min(1f, progress));
            Fill = glideSeconds > 0f ? Fill + (goal - Fill) * (1f - (float)Math.Exp(-3f * dt / glideSeconds)) : goal;
            if (goal >= 1f && Fill > 0.985f) Fill = 1f;   // a glide never quite arrives
            if (Fill < 1f) return;
            if (moveOn) Turn = 0.0001f;
            else if (dawn) Dawn = true;
        }
    }
}
