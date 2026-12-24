using Piglings.Events;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// Turns a physics contact into a BodyImpact (#109): how hard a flying stone or a falling ball hit, and what. Sound
    /// follows the physics (audio principle P-audio-002), so the strength comes from the contact itself, not from a fixed
    /// value per event. Stateless: the moving body calls it from its own OnCollisionEnter2D.
    /// </summary>
    public static class ImpactReport
    {
        public static void Publish(NightSession session, Collision2D c, GameId body, ChainId chain, ImpactBody kind, float mass)
        {
            if (session == null || session.Bus == null || c.contactCount == 0) return;
            var contact = c.GetContact(0);
            // Only the speed along the normal is the "hit": a ball rolling along a wall slides fast but barely touches it.
            float closing = Mathf.Abs(Vector2.Dot(c.relativeVelocity, contact.normal));
            float strength = closing * Mathf.Max(0f, mass);
            session.Bus.Publish(new BodyImpact(body, chain, kind, SurfaceOf(c.collider), strength, contact.point.x, contact.point.y));
        }

        public static ImpactSurface SurfaceOf(Collider2D other)
        {
            if (other.TryGetComponent(out RobotController robot))
                return robot.State == RobotState.Falling ? ImpactSurface.Ball : ImpactSurface.Robot;
            if (other.TryGetComponent(out Throwable _)) return ImpactSurface.Stone;
            if (other.TryGetComponent(out Hold _)) return ImpactSurface.Hold;
            string layer = LayerMask.LayerToName(other.gameObject.layer);
            if (layer == PhysicsLayers.BarnWalls) return ImpactSurface.Wall;
            if (layer == PhysicsLayers.Ground) return ImpactSurface.Ground;
            return ImpactSurface.Other;
        }
    }
}
