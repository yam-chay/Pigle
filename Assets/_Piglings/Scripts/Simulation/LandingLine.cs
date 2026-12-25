using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// Where a falling stone or ball counts as landed (#144): a margin above the bottom of the night's picture, so a chain ends
    /// where the player sees it. Read from the camera's own night frame, never a second copy of its number. Engine-free, for CoreCheck.
    /// </summary>
    public static class LandingLine
    {
        /// <summary>The line's height: the frame's bottom edge + <paramref name="margin"/>.</summary>
        public static float Y(CameraPose night, float margin) => night.Y - night.Size + Math.Max(0f, margin);
    }
}
