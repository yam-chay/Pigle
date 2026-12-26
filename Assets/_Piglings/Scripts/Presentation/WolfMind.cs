using System.Collections.Generic;
using Piglings.Simulation;

namespace Piglings.Presentation
{
    /// <summary>His numbers (WolfHillDefinition), as plain values.</summary>
    public struct WolfTemper
    {
        public float PressEvery, FirstPress, RageGap, GleeGap;
        public int WinceAt, WorryAt, RageAt;
    }

    /// <summary>
    /// What the wolf makes of the night (#170): it hears the game's facts and picks his mood. While anything of a throw is in the air he only looks,
    /// so nothing on the hill moves when the player follows a chain. He presses on his own time; on a night of groups, for each group that comes
    /// (Sent). Engine-free (CoreCheck).
    /// </summary>
    public sealed class WolfMind
    {
        // How long a hop for the golden line may wait for the air to be clear; later it would be about nothing.
        private const float HopWaits = 2.5f;

        public readonly WolfActor Actor = new WolfActor();
        public WolfTemper Temper;

        private readonly HashSet<int> _open = new HashSet<int>();     // chains that are still falling
        private bool _big;
        private float _pressIn, _sinceRage = 999f, _sinceHop = 999f, _hopFor;
        private bool _over;

        public WolfMind(WolfTemper temper) { Temper = temper; _pressIn = temper.FirstPress; }

        /// <summary>Something of a throw is in the air.</summary>
        public bool Falling => _open.Count > 0;

        public void Thrown(int chain) => _open.Add(chain);

        /// <summary>A wolfbot was knocked off: so many in its chain by now.</summary>
        public void Knocked(int inChain) { if (inChain >= Temper.WorryAt) _big = true; }

        public void ChainEnded(int chain, int robots)
        {
            _open.Remove(chain);
            if (_open.Count == 0) _big = false;
            if (_over || Actor.Mood == WolfMood.Rages) return;
            if (robots >= Temper.RageAt && _sinceRage >= Temper.RageGap) { _sinceRage = 0f; Actor.Set(WolfMood.Rages); }
            else if (robots >= Temper.WinceAt && Actor.Free) Actor.Set(WolfMood.Winces);
        }

        /// <summary>A wolfbot is over the golden line.</summary>
        public void Line() { if (_sinceHop >= Temper.GleeGap) _hopFor = HopWaits; }

        /// <summary>He really sends some: he presses, whatever is in the air. Only a bigger scene is not cut for it (the tree lights anyway).</summary>
        public void Sent()
        {
            _pressIn = Temper.PressEvery;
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
            _pressIn = Temper.FirstPress; _sinceRage = _sinceHop = 999f; _hopFor = 0f;
            Actor.Reset();
        }

        /// <param name="playing">The wall is moving: he may press.</param>
        /// <param name="groups">Tonight he presses for the groups only.</param>
        public void Step(float dt, bool playing, bool groups)
        {
            _sinceRage += dt; _sinceHop += dt;
            if (!_over)
            {
                bool clear = !Falling && Actor.Free;
                if (_hopFor > 0f)
                {
                    _hopFor -= dt;
                    if (clear) { _hopFor = _sinceHop = 0f; Actor.Set(WolfMood.Hops); clear = false; }
                }
                if (playing && !groups)
                {
                    _pressIn -= dt;
                    if (_pressIn <= 0f && clear) { _pressIn = Temper.PressEvery; Actor.Set(WolfMood.Presses); }
                }
            }
            Actor.Step(dt, Falling, _big);
        }
    }
}
