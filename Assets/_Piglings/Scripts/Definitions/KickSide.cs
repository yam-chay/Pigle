namespace Piglings.Definitions
{
    /// <summary>
    /// Which way a Kicker throws. By default the socket decides, so choosing where to place it is choosing the direction and
    /// placement needs no extra input. Saved by number in the assets: don't reorder.
    /// </summary>
    public enum KickSide
    {
        AwayFromNearerWall,   // across the tower; a peg in the exact middle kicks right
        TowardNearerWall,     // out to the edge; a peg in the exact middle kicks left
        AlwaysLeft,
        AlwaysRight,
    }
}
