using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// The chain-close hit-stop's clock (Issue #76): how long a closed chain freezes the game, and how much freeze is left.
    ///
    /// Why it counts real seconds: the stop slows game time itself, so it can't be measured in game time. The owner of the
    /// time scale (ThrowController) feeds it Time.unscaledDeltaTime, and only while the stop is actually in force.
    ///
    /// Why the longest wins instead of adding up: a wide night can close several chains in the same moment (the dawn sweep,
    /// a bomb). Stacked, they would add up to a long dead freeze; the biggest chain's beat is the one the player should feel.
    ///
    /// Engine-free (plain floats, no UnityEngine) so Tools/CoreCheck can check the curve and the overlap rule.
    /// </summary>
    public sealed class HitStopTimer
    {
        /// <summary>Real seconds of stop left. 0 = no stop.</summary>
        public float Remaining { get; private set; }

        public bool IsStopping => Remaining > 0f;

        /// <summary>
        /// How long a chain that reached <paramref name="maxDepth"/> stops the game: nothing below <paramref name="minDepth"/>;
        /// at it, <paramref name="baseSeconds"/>; each depth past it adds <paramref name="secondsPerDepth"/>; never past
        /// <paramref name="maxSeconds"/>. A min depth below 1 counts as 1, so a chain that knocked nothing loose
        /// (MaxDepth 0) never stops the game.
        /// </summary>
        public static float DurationFor(int maxDepth, int minDepth, float baseSeconds, float secondsPerDepth, float maxSeconds)
        {
            int min = Math.Max(1, minDepth);
            if (maxDepth < min) return 0f;
            float seconds = baseSeconds + secondsPerDepth * (maxDepth - min);
            return Math.Max(0f, Math.Min(seconds, maxSeconds));
        }

        /// <summary>Starts a stop. One already running keeps going if it has more left (the longest remaining wins).</summary>
        public void Start(float seconds)
        {
            if (seconds > Remaining) Remaining = seconds;
        }

        /// <summary>Counts down by real seconds the stop was in force.</summary>
        public void Advance(float realSeconds)
        {
            if (realSeconds > 0f) Remaining = Math.Max(0f, Remaining - realSeconds);
        }

        public void Clear() => Remaining = 0f;
    }
}
