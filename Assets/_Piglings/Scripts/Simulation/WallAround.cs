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
        public bool StoneComesAt(Vector2 at, DodgerTrick dodger)
        {
            for (int i = 0; i < Stones.Count; i++)
            {
                var stone = Stones[i];
                if (stone == null || !stone.InFlight || !stone.Untouched) continue;
                Vector2 to = at - stone.Position, speed = stone.Velocity;
                if (HopDodge.Comes(to.x, to.y, speed.x, speed.y, dodger.seesSeconds, dodger.near)) return true;
            }
            return false;
        }
    }
}
