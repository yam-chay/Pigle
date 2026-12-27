namespace Piglings.Rules
{
    /// <summary>
    /// What the oak's abilities (#164) change tonight, as plain numbers. Every one starts at "nothing changes", so a night without apples is
    /// exactly the night before there was an oak. Built by the Simulation from the hung abilities' assets, fixed once the night begins.
    /// The Rules get the ones they decide (ONE MORE, the pegs, SECOND WIND, LANDSLIDE); the rest is physics and is read by the Simulation.
    /// </summary>
    public sealed class NightAbilities
    {
        /// <summary>The abilities hung, in the order they were hung: "goggles+wind". "none" = none. For the balance log.</summary>
        public string Build = "none";

        /// <summary>GOGGLES: how long the line goes on after the first bounce (seconds). 0 = no bounce shown.</summary>
        public float BounceSeconds;

        /// <summary>WIND-UP: hold the aim this long (seconds) for a big stone. 0 = off. Then × its radius and × its mass.</summary>
        public float WindUpSeconds;
        public float WindUpSize = 1f, WindUpMass = 1f;

        /// <summary>ONE MORE: later stones that may join a chain that is still falling. 0 = none.</summary>
        public int JoinsPerChain;

        /// <summary>BAG: pegs thrown before the wolfbots come.</summary>
        public int OpeningPegs;
        /// <summary>SECOND WIND: wolfbots in a chain that make used pegs ready again, once a chain. 0 = off.</summary>
        public int PegsReadyAt;
        /// <summary>SECOND PEG, THIRD PEG: more pegs every hour. They add up.</summary>
        public int MorePegs;

        /// <summary>GREASE: × a wolfbot's climb past the golden line.</summary>
        public float GreaseShare = 1f;

        /// <summary>STOP THIEF: a thief can be hit, and his theft takes × this long. 0 = off.</summary>
        public float ThiefTimes;
        public bool CatchesThieves => ThiefTimes > 0f;

        /// <summary>LANDSLIDE: how many more fall with one hit past the golden line, once a chain, and how near they must be. 0 = off.</summary>
        public int SlideRobots;
        public float SlideReach;
    }
}
