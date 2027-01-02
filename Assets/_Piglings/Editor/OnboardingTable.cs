namespace Piglings.EditorTools
{
    /// <summary>
    /// The order of the first nights (#190, Yam 2027-01-02), before and after: what OnboardingTool writes on the Campaign, the nights and the wolf's tree.
    /// The one rule in it: a floor arrives together with its own peg (straw and Bomb, wood and Splitter, brick and Gravity).
    /// The goals are BaselineTable's. Files, not ids. Engine-free, so CoreCheck plays it.
    /// </summary>
    internal static class OnboardingTable
    {
        /// <summary>Night 1 teaches the throw and nothing else.</summary>
        internal const string NightWithoutPegs = "Night_First";

        /// <summary>Two of the first peg on these nights, earned or not: the second is thrown on the first. By the end of night 4 the second one is nearly
        /// earned (7 to 8 of its 10), so it doesn't go missing for long.</summary>
        internal static readonly string[] TwoPegNights = { "Night_FourthHour", "Night_01", "Night_Bomb" };
        internal const int FirstPegs = 2;

        /// <summary>Night 4 is the first with three floors: the straw has just come.</summary>
        internal const string TallerNight = "Night_Bomb";
        internal const int FloorsWere = 2, FloorsNow = 3;

        /// <summary>Night 3 is the jumper's.</summary>
        internal const string JumperNight = "Night_01", Jumper = "Robot_Jumper";

        internal static readonly string[] StartingSlicesWere = { "Slice_barn", "Slice_barn_straw" };
        internal static readonly string[] StartingSlices = { "Slice_barn" };

        /// <summary>The night whose dawn gives the slice, and the peg that dawn gives with it.</summary>
        internal static readonly (string night, string was, string now, string peg)[] SliceOnDawn =
        {
            ("Night_01", "Slice_barn_wood", "Slice_barn_straw", "Peg_Bomb"),
            ("Night_02", "Slice_barn_brick", "Slice_barn_wood", "Peg_Splitter"),
            ("Night_03", null, "Slice_barn_brick", "Peg_Gravity"),
        };

        /// <summary>The shelf's third place: night 8 is played with two of three types, and its dawn opens it.</summary>
        internal const string LastShelfPlaceOnDawn = "Night_Splitter";
    }
}
