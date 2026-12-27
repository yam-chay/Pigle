using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// The oak's GOGGLES (#164): where a stone on this arc first touches something, and how it leaves it. It asks the real colliders, as they
    /// stand this frame: the holds and pegs, the climbing wolfbots, the walls. An honest guess, not the engine: no friction, no spin, and the
    /// wolfbots climb on while the stone flies. What a peg does to the stone (a split, a lift) isn't shown.
    /// </summary>
    public static class BounceSight
    {
        private const float Step = 0.02f;   // a physics step: short enough that the straight pieces follow the arc

        /// <param name="seconds">How far ahead to look.</param>
        /// <param name="at">The stone's middle at the touch; <paramref name="time"/>: when; <paramref name="after"/>: its velocity then.</param>
        /// <returns>False = nothing in the way.</returns>
        public static bool Look(Vector2 from, Vector2 velocity, float gravity, float radius, float seconds, PhysicsMaterial2D stone,
                                out Vector2 at, out float time, out Vector2 after)
        {
            int solid = LayerMask.GetMask(PhysicsLayers.Holds, PhysicsLayers.BarnWalls, PhysicsLayers.RobotClimbing);
            Vector2 here = from;
            for (float t = 0f; t < seconds; t += Step)
            {
                ThrowSolver.OffsetAt(velocity.x, velocity.y, gravity, t + Step, out float x, out float y);
                Vector2 next = from + new Vector2(x, y), way = next - here;
                float length = way.magnitude;
                if (length > 1e-5f)
                {
                    var hit = Physics2D.CircleCast(here, radius, way / length, length, solid);
                    // Moving away from what it touches (the start of the second leg, right after the bounce) isn't a hit.
                    if (hit.collider != null && Vector2.Dot(way, hit.normal) < 0f)
                    {
                        at = hit.centroid;
                        time = t + Step * hit.fraction;
                        float bounciness = Mathf.Max(Bounciness(stone), Bounciness(hit.collider.sharedMaterial));   // both materials combine by Maximum
                        ThrowSolver.Bounce(velocity.x, velocity.y - gravity * time, hit.normal.x, hit.normal.y, bounciness, out float outX, out float outY);
                        after = new Vector2(outX, outY);
                        return true;
                    }
                }
                here = next;
            }
            at = here;
            time = seconds;
            after = default;
            return false;
        }

        private static float Bounciness(PhysicsMaterial2D material) => material != null ? material.bounciness : 0f;
    }
}
