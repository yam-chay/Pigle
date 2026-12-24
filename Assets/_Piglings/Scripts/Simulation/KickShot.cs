using System;
using Piglings.Definitions;

namespace Piglings.Simulation
{
    /// <summary>
    /// A Kicker's shot: which side it throws to, and how fast. Engine-free so Tools/CoreCheck can check it.
    /// The side belongs to the peg (its place on the wall), so the player can read it before anything falls; how the hitter
    /// came in only shapes the shot (P-gameplay-001: a harder hit flies faster, a hit on top flies higher).
    /// </summary>
    public static class KickShot
    {
        // Holds sit at x = 0 in every slice: closer to the middle than this, neither wall is the nearer one.
        private const float Middle = 0.01f;

        /// <summary>+1 = right, -1 = left. <paramref name="fromCentre"/>: the peg's x minus the tower's middle.</summary>
        public static int Side(KickSide side, float fromCentre)
        {
            if (side == KickSide.AlwaysLeft) return -1;
            if (side == KickSide.AlwaysRight) return 1;
            int away = fromCentre > Middle ? -1 : 1;   // the middle counts as left: it kicks right
            return side == KickSide.TowardNearerWall ? -away : away;
        }

        /// <summary>
        /// The hitter's velocity after the kick. <paramref name="contactHeight"/>: where it touched the peg, from -1 (right
        /// under it) to 1 (right on top). <paramref name="impactSpeed"/>: how fast it came in.
        /// </summary>
        public static void Velocity(int side, float kickSpeed, float impactShare, float impactSpeed,
                                    float liftDegrees, float contactTiltDegrees, float contactHeight, out float vx, out float vy)
        {
            float speed = Math.Max(0f, kickSpeed) + Math.Max(0f, impactShare) * Math.Max(0f, impactSpeed);
            // Never past 80 degrees: whatever the numbers, a kick stays a sideways one.
            float degrees = Math.Max(-80f, Math.Min(80f, liftDegrees + contactTiltDegrees * contactHeight));
            double angle = degrees * Math.PI / 180.0;
            vx = side * speed * (float)Math.Cos(angle);
            vy = speed * (float)Math.Sin(angle);
        }
    }
}
