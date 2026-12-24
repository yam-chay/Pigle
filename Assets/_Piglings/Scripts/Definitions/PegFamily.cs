namespace Piglings.Definitions
{
    /// <summary>
    /// What a peg does to the chain, in one word: how players (and a later filter) look for a peg of a certain kind (#120).
    /// One family per peg, by its main job. Set on the PegDefinition; no rule reads it, so it never changes play.
    /// At most four: a new peg has to fit one. Saved by number in the assets: don't reorder.
    /// </summary>
    public enum PegFamily
    {
        Unset,   // not a family: an asset nobody has sorted yet (NightSession warns)
        Boost,   // the chain is worth more: Plain, Bouncy
        Spread,  // more bodies in the chain: Splitter, Bomb
        Steer,   // the bodies go somewhere else: Kicker
        Rig,     // changes the wall around it, climbers or other pegs, for the chain to come: none yet (Lure, Relay Coil)
    }
}
