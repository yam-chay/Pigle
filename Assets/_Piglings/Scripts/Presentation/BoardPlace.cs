using System;
using Piglings.Simulation;

namespace Piglings.Presentation
{
    /// <summary>
    /// Where the ladder board is in the picture when the camera leaves the night (#148): it stands in the world, left of the barn, at the place it
    /// has in the Night frame. In canvas units from the picture's middle, y up. Engine-free (CoreCheck).
    /// </summary>
    public static class BoardPlace
    {
        /// <param name="x">Its corner in the Night frame. <paramref name="y"/> the same.</param>
        /// <param name="half">Half the picture's height in canvas units (540).</param>
        /// <param name="nowX">The camera now: its middle (x from home) and its size.</param>
        public static (float x, float y, float scale) At(float x, float y, float half, CameraPose night, float nowX, float nowY, float nowSize)
        {
            float size = Math.Max(0.01f, nowSize), worldX = night.X + x * night.Size / half, worldY = night.Y + y * night.Size / half;
            return ((worldX - nowX) * half / size, (worldY - nowY) * half / size, night.Size / size);
        }

        /// <summary>How long its post is, in the board's own units, to stand on the ground. <paramref name="y"/>: the post's top in the Night frame.</summary>
        public static float PostLength(float y, float half, CameraPose night, float groundY) =>
            Math.Max(0f, (night.Y + y * night.Size / half - groundY) * half / Math.Max(0.01f, night.Size));
    }
}
