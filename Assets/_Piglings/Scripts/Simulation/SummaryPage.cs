using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// The night's summary as a page (#154): where things are, on 1920×1080 from the top left, and when they come. The hours' strings all start on
    /// one line with one step, so their lengths compare; the two lists stand on both sides of the barn. Engine-free (CoreCheck). In Simulation,
    /// because NightFlow has to know when the page has finished.
    /// </summary>
    public static class SummaryPage
    {
        public const float Width = 1920f, Height = 1080f;

        // ---------- the hours ----------
        public const float StarY = 236f, FirstStoneY = 283f, StoneStepX = 34f, StoneStepY = 30f, StoneSize = 38f;
        public const int MostRows = 6, MostAcross = 5;

        public static float HourWidth(int hours) => Math.Min(250f, 1560f / Math.Max(1, hours));
        public static float HourX(int index, int hours) => Width / 2f + (index - (hours - 1) / 2f) * HourWidth(hours);

        /// <summary>How many stones side by side, the same for every hour: as few as still fit the longest string.</summary>
        public static int Across(int most) => Math.Max(1, Math.Min(MostAcross, (most + MostRows - 1) / MostRows));

        /// <summary>A stone's place on its string, from the string's middle. More than fit aren't drawn: the number says them.</summary>
        public static bool TryStone(int index, int across, out float x, out float y)
        {
            int row = index / Math.Max(1, across);
            x = (index % Math.Max(1, across) - (across - 1) / 2f) * StoneStepX;
            y = FirstStoneY + row * StoneStepY;
            return row < MostRows;
        }

        // ---------- when (seconds) ----------
        public const float StoneApart = 0.05f;
        public static float HourAt(int index) => 0.3f + index * 0.28f;
        public static float SourcesAt(int hours) => HourAt(hours) + 0.35f;
        public static float GrowingAt(int hours, int sources) => SourcesAt(hours) + sources * 0.16f + 0.3f;
        public static float AdviceAt(int hours, int sources, int growing) => GrowingAt(hours, sources) + growing * 0.16f + 0.35f;
        public static float EndsAt(int hours, int sources, int growing) => AdviceAt(hours, sources, growing) + 0.5f;
    }
}
