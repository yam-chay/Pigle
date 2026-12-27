using System.Collections.Generic;
using Piglings.Events;
using Piglings.Simulation;

namespace Piglings.Presentation
{
    /// <summary>His numbers (WolfHillDefinition), as plain values.</summary>
    public struct WolfTemper
    {
        public float RageGap, GleeGap;
    }

    /// <summary>
    /// What the wolf makes of the night (#170): it hears the game's facts and picks his mood. While anything of a throw is in the air he only looks,
    /// so he never takes the eye from a chain. He presses only when he really sends some (Sent): WolfbotWalk says when, or the
    /// spawner on a night of groups. Engine-free (CoreCheck).
    /// </summary>
    public sealed class WolfMind
    {
        // How long a hop for the golden line may wait for the air to be clear; later it would be about nothing.
        private const float HopWaits = 2.5f;

        public readonly WolfActor Actor = new WolfActor();
        public WolfTemper Temper;

        private readonly HashSet<int> _open = new HashSet<int>();     // chains that are still falling
        private bool _big;
        private float _sinceRage = 999f, _sinceHop = 999f, _hopFor;
        private bool _over;

        public WolfMind(WolfTemper temper) => Temper = temper;

        /// <summary>Something of a throw is in the air.</summary>
        public bool Falling => _open.Count > 0;

        /// <summary>A good moment to press: nothing is in the air, and nothing he does would be cut.</summary>
        public bool Clear => !_over && !Falling && Actor.Free;

        public void Thrown(int chain) => _open.Add(chain);

        /// <summary>A wolfbot was knocked off: how big its chain is by now, for this night (#185).</summary>
        public void Knocked(ChainStep chainIs) { if (chainIs >= ChainStep.Good) _big = true; }

        public void ChainEnded(int chain, ChainStep was)
        {
            _open.Remove(chain);
            if (_open.Count == 0) _big = false;
            if (_over || Actor.Mood == WolfMood.Rages) return;
            if (was >= ChainStep.Big && _sinceRage >= Temper.RageGap) { _sinceRage = 0f; Actor.Set(WolfMood.Rages); }
            else if (was >= ChainStep.Good && Actor.Free) Actor.Set(WolfMood.Winces);
        }

        /// <summary>A wolfbot is over the golden line.</summary>
        public void Line() { if (_sinceHop >= Temper.GleeGap) _hopFor = HopWaits; }

        /// <summary>He really sends some: he presses, whatever is in the air. Only a bigger scene is not cut for it (the tree lights anyway).</summary>
        public void Sent()
        {
            if (!_over && Actor.Mood != WolfMood.Rages) Actor.Set(WolfMood.Presses);
        }

        public void NightOver(bool won)
        {
            _over = true;
            Actor.Set(won ? WolfMood.Runs : WolfMood.Howls);
        }

        /// <summary>Another night, before it began.</summary>
        public void Reset()
        {
            _open.Clear();
            _big = _over = false;
            _sinceRage = _sinceHop = 999f; _hopFor = 0f;
            Actor.Reset();
        }

        public void Step(float dt)
        {
            _sinceRage += dt; _sinceHop += dt;
            if (_hopFor > 0f && !_over)
            {
                _hopFor -= dt;
                if (Clear) { _hopFor = _sinceHop = 0f; Actor.Set(WolfMood.Hops); }
            }
            Actor.Step(dt, Falling, _big);
        }
    }
}
