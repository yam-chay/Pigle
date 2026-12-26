namespace Piglings.Simulation
{
    /// <summary>What the wolf on the hill is doing (#170). A view of the game only: nothing in it ever depends on this. Append only.</summary>
    public enum WolfMood
    {
        Idle,
        Watches,    // a stone is in the air: he only looks
        Presses,    // the remote: wolfbots come
        Worried,    // a chain is getting big
        Winces,     // it was a good one
        Rages,      // it was a big one: he throws the remote, stamps, and picks it up again
        Hops,       // a wolfbot is over the golden line
        Runs,       // dawn
        Howls,      // the night is his
    }
}
