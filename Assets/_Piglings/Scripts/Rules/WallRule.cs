using Piglings.Events;

namespace Piglings.Rules
{
    /// <summary>What Rules need to know about the wall behind a socket: plain values from WallSliceDefinition (Rules can't read it).</summary>
    public readonly struct WallRule
    {
        public readonly WallEffect Effect;
        /// <summary>Splinters a touch, bricks a lift. The fire has none.</summary>
        public readonly int Pieces;
        /// <summary>Splinters: how many touches of one needle throw them in one chain. 0 = no limit. (Bricks follow the peg's own lifts.)</summary>
        public readonly int TouchesPerChain;

        public WallRule(WallEffect effect, int pieces = 0, int touchesPerChain = 0)
        {
            Effect = effect;
            Pieces = pieces < 0 ? 0 : pieces;
            TouchesPerChain = touchesPerChain < 0 ? 0 : touchesPerChain;
        }
    }
}
