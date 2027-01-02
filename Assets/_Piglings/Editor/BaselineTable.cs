using System.Collections.Generic;

namespace Piglings.EditorTools
{
    /// <summary>What to do with one asset's list of numbers.</summary>
    internal enum BaselineStep
    {
        /// <summary>It has the numbers from before: put the new ones in.</summary>
        Write,
        /// <summary>It already has the new ones.</summary>
        Done,
        /// <summary>It has neither, so somebody tuned it by hand: leave it.</summary>
        HandTuned,
    }

    /// <summary>
    /// The baseline's numbers (#160, Yam 2026-12-26: 1A 2A 3A 4A), before and after. No Unity in here, so CoreCheck can read it.
    /// BaselineTool puts them on the assets.
    /// All of it is simulated, not played: goals a new player loses about half of his tries on, WITH the slower pile. The two go
    /// together; the goals alone would be too low for today's pile. Night 13 came out as it is.
    /// Night 12 (plungers lead) is lowered again to a half, for the first special wolfbots (#163). Nights 9 (dodgers lead) and 14 (pathfinders
    /// lead) are lowered for them (#173), and again when those two began to break chains: what they were before is in Earlier, and is replaced as ours.
    /// Nights 1 to 6 are the onboarding's (#190): a beginner who throws early wins about 90% of his first tries on nights 1 to 3, 80% on 4 and half on
    /// 5 and 6. He comes to nights 7 and 8 with fewer stones than before, and with one place less on the shelf, so those two are lower as well.
    /// </summary>
    internal static class BaselineTable
    {
        /// <summary>One night: its file, and its hours' score targets before and after.</summary>
        internal readonly struct Goals
        {
            public readonly string File; public readonly int[] Before, After;
            /// <summary>What this tool wrote there in earlier builds, one list each. None = only ever After.</summary>
            public readonly int[][] Earlier;
            public Goals(string file, int[] before, int[] after, params int[][] earlier) { File = file; Before = before; After = after; Earlier = earlier; }
            /// <summary>These are numbers this tool wrote in an earlier build, so they are still ours.</summary>
            public bool IsEarlier(IReadOnlyList<int> now) => System.Array.Exists(Earlier, was => Same(now, was));
        }

        internal static readonly Goals[] Nights =
        {
            new Goals("Night_First", new[] { 400, 900, 1500 }, new[] { 75, 150, 275 }, new[] { 275, 600, 1050 }),
            new Goals("Night_FourthHour", new[] { 500, 1000, 1800, 3000 }, new[] { 75, 150, 250, 450 }, new[] { 275, 550, 950, 1600 }),
            new Goals("Night_01", new[] { 500, 1000, 2000, 5000, 10000 }, new[] { 75, 125, 200, 350, 650 }, new[] { 150, 275, 550, 1400, 2750 }),
            new Goals("Night_Bomb", new[] { 500, 1250, 3000, 6500, 12500 }, new[] { 75, 225, 475, 1000, 2000 }, new[] { 150, 350, 800, 1750, 3500 }),
            new Goals("Night_ThirdFloor", new[] { 750, 2000, 4500, 9500, 18000 }, new[] { 100, 300, 650, 1350, 2750 }, new[] { 250, 650, 1450, 3000, 5750 }),
            new Goals("Night_Faster", new[] { 1000, 2500, 5500, 12000, 25000 }, new[] { 175, 450, 1050, 2250, 4750 }, new[] { 450, 1100, 2500, 5250, 11000 }),
            new Goals("Night_02", new[] { 1000, 2500, 5000, 10000, 20000, 50000 }, new[] { 200, 450, 950, 1900, 3750, 9000 }, new[] { 450, 1100, 2250, 4500, 9000, 22500 }),
            new Goals("Night_Splitter", new[] { 1000, 2500, 6000, 13000, 28000, 55000 }, new[] { 150, 400, 900, 2000, 4250, 9250 }, new[] { 475, 1200, 2750, 6000, 13000, 26000 }),
            new Goals("Night_Wider", new[] { 1000, 2750, 6500, 14000, 30000, 57000 }, new[] { 325, 825, 1875, 4250, 9250, 18000 }, new[] { 450, 1150, 2600, 6000, 12750, 25250 }, new[] { 475, 1200, 2750, 6250, 13500, 26500 }),
            new Goals("Night_FourthFloor", new[] { 1500, 3500, 8000, 17000, 36000, 68000 }, new[] { 850, 2000, 4500, 9750, 20500, 39000 }),
            new Goals("Night_Crowd", new[] { 1500, 4000, 9000, 19000, 40000, 75000 }, new[] { 1250, 3250, 7500, 16000, 33000, 62000 }),
            new Goals("Night_03", new[] { 2500, 5000, 10000, 20000, 40000, 60000, 100000 }, new[] { 1000, 2000, 4000, 8000, 16000, 24000, 40000 }),
            new Goals("Night_Gravity", new[] { 3000, 6000, 12000, 23000, 44000, 70000, 105000 }, new[] { 3000, 6000, 12000, 23000, 44000, 70000, 105000 }),
            new Goals("Night_WiderStill", new[] { 3000, 6500, 13000, 25000, 47000, 74000, 110000 }, new[] { 1050, 2350, 4700, 9000, 16500, 26000, 39000 }, new[] { 1700, 3750, 7500, 14250, 26000, 41000, 61500 }, new[] { 2250, 5000, 10000, 19000, 35000, 55000, 82000 }),
            new Goals("Night_FifthFloor", new[] { 3500, 7000, 14000, 27000, 51000, 80000, 120000 }, new[] { 4750, 9750, 19500, 38000, 71000, 111000, 167000 }),
        };

        /// <summary>
        /// Night 9 while its wolfbots come in groups (#167): 1.75 × its goals then, rounded. Groups alone took a first try there from 35% to 93% won;
        /// with these it is 53% (simulated, 400 tries). One by one with these is nearly impossible (1%), so they go with the night's Groups
        /// switch: WaveNightTool writes them, and takes them back.
        /// </summary>
        internal const string GroupNight = "Night_Wider";
        internal static readonly int[] GroupGoals = { 825, 2100, 4800, 11000, 23500, 46500 };
        internal static bool IsGroupGoals(string file, IReadOnlyList<int> now) => file == GroupNight && Same(now, GroupGoals);

        /// <summary>
        /// × every wolfbot's climb on a barn of 2, 3, 4 and 5 floors (#167). Small on purpose: from the picture's edge to the roof it is 16 s
        /// instead of 18 on 4 floors and 23 instead of 27 on 5, and that already costs wins with the same goals (night 15: 22% to 7%, simulated).
        /// </summary>
        internal static readonly float[] ClimbByFloors = { 1f, 1f, 1.1f, 1.15f };

        /// <summary>The direct hits (in all) each stone level takes; the first is free. The onboarding gives about two levels (#190), then every stone
        /// takes longer: the pile no longer grows faster than the pegs and the walls.</summary>
        internal static readonly int[] StoneBefore = { 0, 20, 40, 60, 80, 100, 125, 150, 175, 200, 250, 300, 350, 400, 450, 500, 600, 700, 800, 900, 1000 };
        internal static readonly int[] StoneAfter = { 0, 10, 22, 50, 90, 140, 200, 260, 330, 410, 500, 600, 720, 860, 1020, 1200, 1400, 1620, 1860, 2120, 2400 };

        /// <summary>What this tool wrote before #190: the same, but for its first five steps.</summary>
        internal static readonly int[] StoneEarlier = { 0, 20, 45, 75, 110, 150, 200, 260, 330, 410, 500, 600, 720, 860, 1020, 1200, 1400, 1620, 1860, 2120, 2400 };
        internal static bool IsEarlierStone(IReadOnlyList<int> now) => Same(now, StoneEarlier);
        internal static bool IsEarlierGravel(IReadOnlyList<int> now) => Same(now, Twice(StoneEarlier));

        /// <summary>The gravel gets about twice the hits a night, so its levels stand twice as far apart (GravelTool). Not simulated.</summary>
        internal static readonly int[] GravelBefore = Twice(StoneBefore), GravelAfter = Twice(StoneAfter);
        private static int[] Twice(int[] a) => System.Array.ConvertAll(a, v => v * 2);

        /// <summary>Only numbers that are exactly the ones from before are replaced.</summary>
        internal static BaselineStep StepFor(IReadOnlyList<int> now, IReadOnlyList<int> from, IReadOnlyList<int> to) =>
            Same(now, to) ? BaselineStep.Done : Same(now, from) ? BaselineStep.Write : BaselineStep.HandTuned;

        private static bool Same(IReadOnlyList<int> a, IReadOnlyList<int> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}
