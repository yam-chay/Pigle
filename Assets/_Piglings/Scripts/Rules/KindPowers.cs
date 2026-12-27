namespace Piglings.Rules
{
    /// <summary>
    /// What the level of one kind of wolfbot changes tonight (the wolf's tree, #164), as plain numbers. Every one starts at "nothing changes": a
    /// kind at level 1 is exactly the kind it was before there was a tree. The first part is what the wolf gets while he climbs, the second what
    /// the player gets when he is knocked off (never at the night's end sweep). Built by the Simulation from the level's asset, fixed once the
    /// scene is loaded: what is earned tonight plays from the next night. Mostly physics, read by the Simulation; the Rules decide the lent peg.
    /// </summary>
    public sealed class KindPowers
    {
        public int Level = 1;

        // ---------- let him climb ----------

        /// <summary>× his climb speed.</summary>
        public float ClimbTimes = 1f;
        /// <summary>SPRINGS: × how long he climbs slowly between two leaps, and × how long a leap lasts (its length).</summary>
        public float WaitTimes = 1f, LeapTimes = 1f;
        /// <summary>DODGER: leaps before he is off balance, and × how long he is.</summary>
        public int LeapsInARow = 1;
        public float OffBalanceTimes = 1f;
        /// <summary>PLUNGERS: hits it takes, and × how far he slips.</summary>
        public int Hits = 2;
        public float SlipTimes = 1f;
        /// <summary>PATHFINDER: × the least he rests under a hold.</summary>
        public float RestTimes = 1f;

        // ---------- knock him off ----------

        /// <summary>His ball: × its mass and × its size, and how much of its speed it keeps when it knocks another one off (0 = bounces, 1 = all).</summary>
        public float MassTimes = 1f, SizeTimes = 1f, GoesThrough;
        /// <summary>His ball's bounciness. 0 = its own.</summary>
        public float Bounce;
        /// <summary>He starts his fall with this much speed up (units/s), and this much to the side he leans to.</summary>
        public float HopUp, Swing;
        /// <summary>He leaves a peg of this level on the nearest empty hold, until the next hour. 0 = none. At most this many at once.</summary>
        public int PegLevel, PegsAtMost = 1;
        /// <summary>He falls into this many of the special pegs under him, one after the other.</summary>
        public int PegsHeHits;
    }
}
