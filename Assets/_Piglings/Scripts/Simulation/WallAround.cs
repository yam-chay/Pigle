using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Events;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// What a climbing wolfbot may know of the wall: the others, the stones in the air, the holds with their pegs, and how far to the sides it
    /// may go. One for all of them, made and kept up to date by RobotSpawner; they only read it.
    /// </summary>
    public sealed class WallAround
    {
        public readonly List<RobotController> Others = new List<RobotController>();
        public readonly List<Throwable> Stones = new List<Throwable>();
        public readonly PegMap Pegs = new PegMap();
        public float Left, Right;
        private readonly Crowd _crowd = new Crowd();

        // A springy ball's material (#164), one for each bounciness, with the plain ball's friction. As PegBoard does for a Bouncy peg.
        private readonly Dictionary<float, PhysicsMaterial2D> _bouncy = new Dictionary<float, PhysicsMaterial2D>();
        public PhysicsMaterial2D Bouncy(PhysicsMaterial2D plain, float bounciness)
        {
            if (_bouncy.TryGetValue(bounciness, out var made) && made != null) return made;
            made = new PhysicsMaterial2D($"BallBouncy {bounciness:0.##}") { bounciness = bounciness, friction = plain != null ? plain.friction : 0.4f };
            return _bouncy[bounciness] = made;
        }

        /// <summary>Reads the holds and their pegs again: another tower, or a peg went on or off. Every type but Plain is special.</summary>
        public void ReadPegs(NightSession session)
        {
            var board = session.Board;
            int count = board != null ? board.SocketCount : 0;
            var sockets = session.State.Sockets;
            Pegs.Resize(count);
            for (int i = 0; i < count; i++)
            {
                var at = board.Position(i);
                var peg = i < sockets.Length && !sockets[i].IsEmpty ? session.FindPeg(sockets[i].PegId) : null;
                Pegs.Set(i, at.x, at.y, peg != null && peg.Effect != PegEffect.Plain);
            }
        }

        /// <summary>Does a stone come straight from the pig at someone who stands here? One that has touched anything he doesn't see.</summary>
        public bool StoneComesAt(Vector2 at, float sees, float near)
        {
            for (int i = 0; i < Stones.Count; i++)
            {
                var stone = Stones[i];
                if (stone == null || !stone.InFlight || !stone.Untouched) continue;
                Vector2 to = at - stone.Position, speed = stone.Velocity;
                if (HopDodge.Comes(to.x, to.y, speed.x, speed.y, sees, near)) return true;
            }
            return false;
        }

        /// <summary>
        /// Does a wolfbot fall from above at someone who stands here? That is how a chain goes on. <paramref name="away"/>: the side away from
        /// its way down (-1 left, 1 right).
        /// </summary>
        public bool WolfbotFallsAt(Vector2 at, float sees, float near, out int away)
        {
            away = 1;
            for (int i = 0; i < Others.Count; i++)
            {
                var other = Others[i];
                if (other == null || other.State != RobotState.Falling) continue;
                Vector2 to = at - other.Position, speed = other.Velocity;
                if (to.y >= 0f || !HopDodge.Comes(to.x, to.y, speed.x, speed.y, sees, near)) continue;
                away = to.x - speed.x * SideAfter < 0f ? -1 : 1;
                return true;
            }
            return false;
        }
        private const float SideAfter = 0.2f;   // the side is the one it is on about when it gets there (seconds)

        /// <summary>All who climb now, but for this one.</summary>
        public Crowd ClimbersBut(RobotController one)
        {
            _crowd.Clear();
            for (int i = 0; i < Others.Count; i++)
            {
                var other = Others[i];
                if (other == null || other == one || !other.CanLoseGrip) continue;
                _crowd.Add(other.Position.x, other.Position.y);
            }
            return _crowd;
        }
    }
}
