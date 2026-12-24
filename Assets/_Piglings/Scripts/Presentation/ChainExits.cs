using System;
using System.Collections.Generic;
using Piglings.Events;

namespace Piglings.Presentation
{
    /// <summary>
    /// Where each open chain last left the screen (#110, Yam 2026-12-24: "the last thing in the chain to leave the screen
    /// triggers the effect"). Fed by ChainBodyLeft, asked once at ChainClosed. Engine-free so CoreCheck can test it.
    ///
    /// The rule:
    ///  1. The last body that fell out of the bottom, ball or stone: the x where it crossed the screen's bottom edge.
    ///  2. A body that ended ON screen (a ball stuck on a hold, a stone whose time ran out) never replaces a real exit: the
    ///     player saw the earlier one drop out, and nothing dropped where the stuck one vanished.
    ///  3. If nothing in the chain ever fell out: straight below the last body that ended.
    /// </summary>
    public sealed class ChainExits
    {
        private readonly struct Exit
        {
            public readonly float X; public readonly bool FellOut;
            public Exit(float x, bool fellOut) { X = x; FellOut = fellOut; }
        }

        private readonly Dictionary<GameId, Exit> _last = new Dictionary<GameId, Exit>();   // by chain id

        /// <param name="bottomY">The screen's bottom edge now (world y).</param>
        public void Note(ChainBodyLeft e, float bottomY)
        {
            if (e.Chain.IsNone) return;
            bool fellOut = e.Landed || e.Y < bottomY;
            if (!fellOut && _last.TryGetValue(e.Chain.Id, out var before) && before.FellOut) return;
            _last[e.Chain.Id] = new Exit(EdgeX(e, bottomY), fellOut);
        }

        /// <summary>The chain is over: its exit's x (false = none known), and forget it.</summary>
        public bool Take(ChainId chain, out float x)
        {
            bool known = _last.TryGetValue(chain.Id, out var exit);
            x = exit.X;
            _last.Remove(chain.Id);
            return known;
        }

        /// <summary>
        /// The ground is a little below the screen, so a body is removed a moment after it was last seen: go back along its
        /// velocity to the bottom edge. A straight line is close enough over that short drop; capped at half a second.
        /// </summary>
        public static float EdgeX(ChainBodyLeft e, float bottomY)
        {
            float below = bottomY - e.Y;
            if (below <= 0f || e.VelocityY >= -0.01f) return e.X;
            return e.X - e.VelocityX * Math.Min(0.5f, below / -e.VelocityY);
        }
    }
}
