using System.Collections.Generic;
using Piglings.Events;

namespace Piglings.Presentation
{
    /// <summary>
    /// When and where each open chain leaves the screen (#110). Yam, 2026-12-25: the effect comes at the bottom of the barn,
    /// where the chain's last link leaves the screen, exactly when it leaves. Bodies Join as they start to fall, See is
    /// given their place every frame, and Gone turns true on the frame nothing of the chain is left on screen: no waiting
    /// for the ground, which is a little further down. Engine-free so CoreCheck can test it.
    ///
    /// The rule:
    ///  1. A body is out when all of it is under the screen's bottom edge. The last one to go gives the x, whatever order
    ///     they reach the ground in.
    ///  2. If the last link ENDS on screen (a ball stuck on a hold, a stone whose time ran out), the chain is gone at that
    ///     moment, at the x of the last link that did fall out: nothing dropped where the stuck one vanished.
    ///  3. If nothing in the chain ever fell out: straight below the last body that ended.
    /// </summary>
    public sealed class ChainExits
    {
        private sealed class Body { public GameId Id; public float Radius, X, Y; public bool Seen, Out; }

        private sealed class Track
        {
            public readonly List<Body> Bodies = new List<Body>();
            public float ExitX, EndX;
            public bool HasExit, HasEnd;
        }

        private readonly Dictionary<GameId, Track> _chains = new Dictionary<GameId, Track>();   // by chain id

        /// <summary>A stone was thrown or split off, or a robot was knocked loose. <paramref name="radius"/>: world units.</summary>
        public void Join(ChainId chain, GameId body, float radius)
        {
            if (!chain.IsNone) Open(chain).Bodies.Add(new Body { Id = body, Radius = radius });
        }

        /// <summary>Where a body is this frame. <paramref name="bottomY"/>: the screen's bottom edge (world y).</summary>
        public void See(ChainId chain, GameId body, float x, float y, float bottomY)
        {
            if (!_chains.TryGetValue(chain.Id, out var c)) return;
            var b = Find(c, body);
            if (b == null) return;
            float edge = bottomY - b.Radius;   // its centre when the last of it goes under
            bool isOut = y < edge;
            // Never seen on screen (a climber hit below the edge) = it can't leave it.
            if (isOut && b.Seen && !b.Out)
            {
                float t = b.Y > y ? Clamp01((b.Y - edge) / (b.Y - y)) : 1f;   // where between the two frames it crossed
                Exit(c, b.X + (x - b.X) * t);
            }
            b.Out = isOut;
            b.Seen |= !isOut;
            b.X = x; b.Y = y;
        }

        /// <summary>A body left play. It only gives an x if it wasn't already seen leaving the screen.</summary>
        public void Note(ChainBodyLeft e, float bottomY)
        {
            if (e.Chain.IsNone) return;
            var c = Open(e.Chain);   // the F2 panel's pretend chain never Joined
            var b = Find(c, e.Body);
            if (b != null) c.Bodies.Remove(b);
            if (b != null && b.Out) { c.EndX = e.X; c.HasEnd = true; return; }
            if (e.Landed || e.Y < bottomY) Exit(c, EdgeX(e, bottomY));   // crossed and landed between two frames
            else { c.EndX = e.X; c.HasEnd = true; }
        }

        /// <summary>Nothing of this chain is on screen any more. <paramref name="x"/>: where its last link left.</summary>
        public bool Gone(ChainId chain, out float x)
        {
            x = 0f;
            if (!_chains.TryGetValue(chain.Id, out var c)) return false;
            foreach (var b in c.Bodies) if (!b.Out) return false;
            if (!c.HasExit && !c.HasEnd) return false;
            x = c.HasExit ? c.ExitX : c.EndX;
            return true;
        }

        /// <summary>The chain is closed: forget it.</summary>
        public void Forget(ChainId chain) => _chains.Remove(chain.Id);

        /// <summary>
        /// The ground is a little below the screen, so a body is removed a moment after it was last seen: go back along its
        /// velocity to the bottom edge. A straight line is close enough over that short drop; capped at half a second.
        /// </summary>
        public static float EdgeX(ChainBodyLeft e, float bottomY)
        {
            float below = bottomY - e.Y;
            if (below <= 0f || e.VelocityY >= -0.01f) return e.X;
            return e.X - e.VelocityX * System.Math.Min(0.5f, below / -e.VelocityY);
        }

        private Track Open(ChainId chain)
        {
            if (!_chains.TryGetValue(chain.Id, out var c)) _chains[chain.Id] = c = new Track();
            return c;
        }

        private static Body Find(Track c, GameId id)
        {
            foreach (var b in c.Bodies) if (b.Id.Equals(id)) return b;
            return null;
        }

        private static void Exit(Track c, float x) { c.ExitX = x; c.HasExit = true; }
        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
