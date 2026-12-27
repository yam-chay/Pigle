namespace Piglings.EditorTools
{
    /// <summary>
    /// The corrected words of #181, as UiFixTool writes them: what a text said and what it says now. Only a text that still says one of the old ones is changed, so
    /// what was typed by hand stays. Engine-free: CoreCheck holds the new words to the code's own defaults.
    /// </summary>
    internal static class UiFixTable
    {
        private const string Small = "{left}<br><size=44%><color=#b9c4b8>", End = "</color></size>";

        /// <summary>UiTextsDefinition's fields.</summary>
        internal static readonly (string field, string now, string[] was)[] Texts =
        {
            ("leftToHour", Small + "points to hour {hour}" + End, new[] { Small + "to hour {hour}" + End }),
            ("leftToDawn", Small + "points to dawn" + End, new[] { Small + "to dawn" + End }),
            ("dawnTitle", "SCORE", new[] { "I SEE DAWN!", "DAWN" }),
            ("labelBestTonight", "Best throw", new[] { "BEST TONIGHT" }),
            ("openedWall", "WALL", new[] { "NEW WALL" }),
            ("summaryShortOfHour", "{count} POINTS SHORT OF HOUR {hour}", new[] { "{count} SHORT OF HOUR {hour}" }),
            ("summaryShortOfDawn", "{count} POINTS SHORT OF DAWN", new[] { "{count} SHORT OF DAWN" }),
            ("summaryHourLast", "Last time: {count}", new[] { "Last {count}" }),
            ("summarySources", "POINTS FROM HITS BY", new[] { "WHAT BROUGHT THE POINTS" }),
            ("adviceStolen", "Wolfbots stole {count} stones in hour {hour}. Hit the high ones first.", new[] { "Wolfbots took {count} stones in hour {hour}. Hit the high ones first." }),
            // The hour's real multiplier (#185, Yam 2026-12-27: "at the chain's end write the multiplier, not the hour"), so the sum adds up.
            ("popupChain", "{score} ×{mult} ×{hourMult} = {total}", new[] { "{score} ×{mult} ×H{hour} = {total}" }),
            ("buttonRetry", "Try again", new[] { "Try the night again", "Retry night" }),
        };

        /// <summary>Tips.asset: the tags whose words changed in TipTable (the new ones are read from there).</summary>
        internal static readonly (string id, string title, string line)[] TipsWere =
        {
            ("laterHour", "HOUR {hour}", "The points that end it, and its multiplier."),
            ("best", "BEST TONIGHT", "Your best throw so far tonight."),
        };
    }
}
