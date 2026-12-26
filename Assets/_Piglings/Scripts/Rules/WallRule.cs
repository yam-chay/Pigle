using Piglings.Events;

namespace Piglings.Rules
{
    /// <summary>What the Rules need to know about a wall (#149): plain values from its WallSliceDefinition. Default = a wall that adds nothing.</summary>
    public readonly struct WallRule
    {
        public readonly WallReaction Reaction;
        public readonly PegEffect Partner;   // the peg it answers
        public readonly bool AnyTouch;       // also when the peg itself does nothing (a wolfbot on a needle), once per peg per body
        public readonly int Pieces;          // ThrowPieces: how many each time
        public readonly int MaxPerChain;     // times per peg per chain; 0 = as often as the peg fires

        public WallRule(WallReaction reaction, PegEffect partner, bool anyTouch = false, int pieces = 0, int maxPerChain = 0)
        {
            Reaction = reaction; Partner = partner; AnyTouch = anyTouch; Pieces = pieces; MaxPerChain = maxPerChain;
        }

        /// <summary>A Plain peg is just a hold, so no wall answers one.</summary>
        public bool IsOn => Partner != PegEffect.Plain && (Reaction == WallReaction.Burn || (Reaction == WallReaction.ThrowPieces && Pieces > 0));
    }

    /// <summary>What the wall adds to a peg hit, for the Simulation to act on. The fact is already published (WallReacted).</summary>
    public readonly struct WallAnswer
    {
        public readonly WallReaction Reaction;
        public readonly int Pieces;
        public readonly GameId Source;       // its victims are Attribution.FromPeg(Source, VictimDepth)
        public readonly int VictimDepth;

        public WallAnswer(WallReaction reaction, int pieces, GameId source, int victimDepth)
        {
            Reaction = reaction; Pieces = pieces; Source = source; VictimDepth = victimDepth;
        }
    }
}
