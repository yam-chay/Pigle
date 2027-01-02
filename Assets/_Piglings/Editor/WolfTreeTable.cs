namespace Piglings.EditorTools
{
    /// <summary>
    /// The wolf's tree's starting data (#164): what WolfTreeTool writes into a new WolfTree.asset. Engine-free, so CoreCheck runs the rules on it.
    /// The kinds of the approved sketch (trees-07) that are in the game today. Everybody starts at level 1, and level 1 is the wolfbot as he was
    /// before there was a tree; so what the sketch had on levels 1 and 2 is on 2 and 3 here.
    /// The falls are placeholders, fitted to one real way through the campaign (1,800 falls in fourteen nights, Yam, 2026-12-27): level 2 comes
    /// about the second night a kind leads, level 3 late, and no two kinds change on the same night.
    /// </summary>
    internal static class WolfTreeTable
    {
        internal readonly struct Level
        {
            public readonly int Falls; public readonly string KnockHimOff, LetHimClimb;
            public Level(int falls, string knockHimOff, string letHimClimb) { Falls = falls; KnockHimOff = knockHimOff; LetHimClimb = letHimClimb; }
        }

        internal readonly struct Kind
        {
            public readonly string File, Id, Title, Place, Climbs; public readonly Level[] Levels;
            public Kind(string file, string id, string title, string place, string climbs, params Level[] levels)
            {
                File = file; Id = id; Title = title; Place = place; Climbs = climbs; Levels = levels;
            }
        }

        private const string Falls = "He falls on the ones under him.";

        // In the order they are met. The ids are the robots' own, and save keys.
        internal static readonly Kind[] Kinds =
        {
            new Kind("Robot_WolfBot", "wolfbot_basic", "WOLFBOT", "hand", "Straight up.",
                new Level(0, Falls, "He climbs straight up."),
                new Level(200, "He falls heavy, right through the ones under him.", "He climbs a little faster."),
                new Level(700, "He falls as a huge ball and takes all that is under him.", "He climbs faster still.")),
            new Kind("Robot_Jumper", "wolfbot_jumper", "SPRINGS", "hand", "Rests, then leaps.",
                new Level(0, Falls, "He leaps up the wall."),
                new Level(120, "He bounces all the way down and hits more of them.", "He leaps further."),
                new Level(400, "He springs up first, then bounces all the way down.", "He leaps much further.")),
            new Kind("Robot_Dodger", "wolfbot_dodger", "DODGER", "hand", "Leans to one side, and leaps that way from a stone.",
                new Level(0, Falls, "He leaps the way he leans. Aim at that side."),
                new Level(120, "He swings to the side and hits the ones next to him.", "He is back on his feet sooner."),
                new Level(300, "He swings across the whole floor.", "He leaps twice before he loses his balance.")),
            new Kind("Robot_Plungers", "wolfbot_plungers", "PLUNGERS", "side", "Holds on tight and slips down once.",
                new Level(0, Falls, "He takes two hits."),
                new Level(120, "He leaves you a Bouncy peg till the next hour.", "He takes two hits, and hardly slips."),
                new Level(300, "He leaves you two Bouncy pegs.", "He takes two hits, and never slips.")),
            new Kind("Robot_Pathfinder", "wolfbot_pathfinder", "PATHFINDER", "head", "Peg to peg, never near a special one.",
                new Level(0, Falls, "He goes around your special pegs. Throw as he runs."),
                new Level(150, "He falls into one of your special pegs.", "He rests less."),
                new Level(400, "He falls into three of your special pegs.", "He hardly rests.")),
        };

        /// <summary>The nights with a tyre: every one from night 3, which is also when the tree opens (#190).</summary>
        internal static readonly string[] InviteNights =
        {
            "Night_01", "Night_Bomb", "Night_ThirdFloor", "Night_Faster", "Night_02", "Night_Splitter", "Night_Wider", "Night_FourthFloor", "Night_Crowd", "Night_03",
            "Night_Gravity", "Night_WiderStill", "Night_FifthFloor",
        };
        /// <summary>Before #190: 8, 10, 13 and 15. OnboardingTool changes a list that still says this.</summary>
        internal static readonly string[] InviteNightsWere = { "Night_Splitter", "Night_FourthFloor", "Night_Gravity", "Night_FifthFloor" };

        internal const string LeavesPeg = "Peg_Bouncy";
    }
}
