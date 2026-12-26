namespace Piglings.Events
{
    /// <summary>
    /// What a wall adds when its own peg fires on it (#149). Without that peg every wall is exactly the red one. Saved by number in the
    /// slice assets: add new ones at the end.
    /// </summary>
    public enum WallEffect
    {
        None,        // the red wall
        Burns,       // straw + bomb: the whole floor catches fire and everyone on it falls
        Splinters,   // wood + splitter: whatever touches the needle throws splinters sideways
        BricksUp,    // brick + gravity: the peg throws bricks up with the body it lifts, and they come down on everyone
    }

    /// <summary>
    /// A wall answered its peg (the Rules decided). Pieces: how many splinters or bricks the Simulation launches (0 for the fire).
    /// Each one then says itself that it's flying (WallPieceLaunched).
    /// </summary>
    public readonly struct WallFired
    {
        public readonly int Socket; public readonly WallEffect Effect; public readonly ChainId Chain; public readonly int Pieces;
        public WallFired(int socket, WallEffect effect, ChainId chain, int pieces)
        {
            Socket = socket; Effect = effect; Chain = chain; Pieces = pieces;
        }
    }

    /// <summary>
    /// A splinter or a brick is flying. It is a hitter in the chain that made it, and the chain waits for it like for a stone. It is not a
    /// throw and not a piece of one: no stone base, and what it knocks loose counts for the peg, not for the stone.
    /// </summary>
    public readonly struct WallPieceLaunched
    {
        public readonly ChainId Chain; public readonly GameId Piece; public readonly int Socket;
        public WallPieceLaunched(ChainId chain, GameId piece, int socket) { Chain = chain; Piece = piece; Socket = socket; }
    }

    /// <summary>It landed, or its time ran out: its chain lets go of it.</summary>
    public readonly struct WallPieceRemoved
    {
        public readonly ChainId Chain; public readonly GameId Piece;
        public WallPieceRemoved(ChainId chain, GameId piece) { Chain = chain; Piece = piece; }
    }
}
