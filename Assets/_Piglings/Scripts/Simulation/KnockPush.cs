using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// The knock-loose push (#83): a robot that was knocked loose starts its fall carrying the hit — it leaves the wall
    /// away from what hit it, instead of dropping straight down.
    ///
    ///   push speed = Knock Min Speed + Knock Share × the hitter's speed at contact, capped at Knock Max Speed
    ///   direction  = the hitter's travel, turned so it always points from the hitter into the robot
    ///
    /// The settings live on RobotDefinition. With Knock Share and Knock Min Speed at 0 (the defaults) there is no push
    /// at all, so the game plays exactly as before until the values are set in the asset.
    ///
    /// Physics only: the push never touches attribution, chains or score — who knocked whom is decided before this runs.
    /// Engine-free (plain floats, no UnityEngine) so Tools/CoreCheck can check it. RobotController applies it.
    /// </summary>
    public static class KnockPush
    {
        private const float Epsilon = 1e-6f;
        private const float RadToDeg = 57.29578f;

        /// <summary>
        /// Which way the robot is pushed, as a unit vector. <paramref name="vx"/>/<paramref name="vy"/>: the contact's
        /// relative velocity (its sign convention doesn't matter here); <paramref name="awayX"/>/<paramref name="awayY"/>:
        /// from the hitter to the robot. The hitter's travel is kept when it points into the robot and flipped when it
        /// points out, so the robot never flies back toward what hit it. No usable velocity → straight away from the
        /// hitter. Nothing usable at all → false (no push).
        /// </summary>
        public static bool Direction(float vx, float vy, float awayX, float awayY, out float dx, out float dy)
        {
            if (vx * awayX + vy * awayY < 0f) { vx = -vx; vy = -vy; }
            if (Normalize(vx, vy, out dx, out dy)) return true;
            return Normalize(awayX, awayY, out dx, out dy);
        }

        /// <summary>How fast the robot starts its fall (units/s). 0 = no push (today's behaviour).</summary>
        public static float Speed(float hitterSpeed, float share, float minSpeed, float maxSpeed)
        {
            // A bad input (NaN, negative) counts as no hit speed, never as a wild push.
            if (!(hitterSpeed > 0f)) hitterSpeed = 0f;
            if (!(share > 0f)) share = 0f;
            if (!(minSpeed > 0f)) minSpeed = 0f;
            if (!(maxSpeed > 0f)) return 0f;
            return Math.Min(minSpeed + share * hitterSpeed, maxSpeed);
        }

        /// <summary>
        /// The spin that matches the push when the random spin is off: a ball pushed right turns clockwise (negative in
        /// Unity 2D), as if it rolled off the wall. Degrees per second, from the ball's radius.
        /// </summary>
        public static float RollSpin(float pushX, float ballRadius) =>
            ballRadius > Epsilon ? -pushX / ballRadius * RadToDeg : 0f;

        private static bool Normalize(float x, float y, out float nx, out float ny)
        {
            float len = MathF.Sqrt(x * x + y * y);
            if (!(len > Epsilon)) { nx = 0f; ny = 0f; return false; }
            nx = x / len; ny = y / len;
            return true;
        }
    }
}
