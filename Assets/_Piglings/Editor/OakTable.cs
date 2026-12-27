namespace Piglings.EditorTools
{
    /// <summary>
    /// The oak's starting data (#164): what OakTool writes into a new Oak.asset. Engine-free, so CoreCheck runs the rules on this very tree.
    /// The first ten abilities of the approved sketch (trees-06). Prices fitted again for ten, on the same fifteen apples: every whole build costs
    /// exactly 15, and the THIRD PEG always costs a limb.
    ///   AIM + BUILD to SECOND PEG + DARE = 5 + 5 + 5.   AIM + the whole of BUILD = 5 + 10.   The whole of BUILD + DARE = 10 + 5.
    /// </summary>
    internal static class OakTable
    {
        internal static readonly (string id, string title, int opensAtHung)[] Groups =
        {
            ("aim", "AIM", 0), ("build", "BUILD", 1), ("dare", "DARE", 4),
        };

        internal readonly struct Node
        {
            public readonly string Id, File, Group, OrElse, Title, Line; public readonly int Step, Price; public readonly string[] NeedsAnyOf;
            public Node(string id, string file, string group, int step, int price, string orElse, string[] needsAnyOf, string title, string line)
            {
                Id = id; File = file; Group = group; Step = step; Price = price; OrElse = orElse; NeedsAnyOf = needsAnyOf; Title = title; Line = line;
            }
        }

        private static readonly string[] Nothing = new string[0];

        // The ids are the sketch's, and save keys from now on.
        internal static readonly Node[] Nodes =
        {
            new Node("goggles", "Goggles", "aim", 1, 1, "windup", Nothing, "GOGGLES", "See where the stone goes after it bounces."),
            new Node("windup", "WindUp", "aim", 1, 1, "goggles", Nothing, "WIND-UP", "Hold the throw for one big, heavy stone."),
            new Node("onemore", "OneMore", "aim", 2, 4, "", new[] { "goggles", "windup" }, "ONE MORE", "Throw again while they fall. The chain goes on."),

            new Node("bag", "Bag", "build", 1, 2, "wind", Nothing, "BAG", "One peg is up before they come."),
            new Node("wind", "SecondWind", "build", 1, 2, "bag", Nothing, "SECOND WIND", "Four in a chain, and used pegs are ready again."),
            new Node("peg2", "SecondPeg", "build", 2, 3, "", new[] { "bag", "wind" }, "SECOND PEG", "Throw 2 pegs every hour."),
            new Node("peg3", "ThirdPeg", "build", 3, 5, "", new[] { "peg2" }, "THIRD PEG", "Throw 3 pegs every hour."),

            new Node("grease", "Grease", "dare", 1, 1, "thief", Nothing, "GREASE", "They bunch up at the golden line. One throw takes them all."),
            new Node("thief", "StopThief", "dare", 1, 1, "grease", Nothing, "STOP THIEF", "Hit the thief on the roof and get your stone back."),
            new Node("slide", "Landslide", "dare", 2, 4, "", new[] { "grease", "thief" }, "LANDSLIDE", "Hit one above the line and 3 more fall with him."),
        };
    }
}
