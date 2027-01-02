namespace Piglings.Meta
{
    /// <summary>
    /// The ways on that a new player is told once (#181): a small wooden tag hangs on the thing until the player has done it himself. The ids are
    /// in the save ("learned"), so never rename them.
    /// </summary>
    public static class Ways
    {
        public const string HoldMoon = "holdMoon", TryAgain = "tryAgain", ToBarn = "toBarn";

        /// <summary>He has done it before. A save from before the tags has nights in it: somebody held that moon. Not while he learns it all once more
        /// (#190): then only what he did since counts.</summary>
        public static bool Knows(PlayerProfile profile, string way) =>
            profile.Learned.Contains(way) || (way == HoldMoon && !profile.LessonsAgain && (profile.LastNights.Count > 0 || profile.Dawns.Count > 0 || profile.Weapons.Count > 0));

        /// <summary>False = he knew it already.</summary>
        public static bool Learn(PlayerProfile profile, string way) => !string.IsNullOrEmpty(way) && profile.Learned.Add(way);
    }
}
