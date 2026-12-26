using System;
using Piglings.Definitions;
using Piglings.Simulation;

namespace Piglings.Presentation
{
    /// <summary>
    /// Where the hill and what stands on it are in tonight's picture (#170). There is one drawing of the hill, for the lowest barn; for the others it
    /// is stretched, from the barn's wall to the picture's right edge and from its top to the picture's foot. In points on 1920×1080, from the top left,
    /// painted to the Night frame like the stars (NightSkyLayout.World). Engine-free (CoreCheck).
    /// </summary>
    public readonly struct HillLayout
    {
        // The drawing (Tools/Art/wolf_hill): from the hill's foot to the right edge, from its top to the picture's foot, and its margins.
        public const float DrawnWide = 519f, DrawnTall = 312f, DrawnRight = 60f, DrawnTop = 24f, DrawnBottom = 40f;
        /// <summary>The hill starts this far behind the barn's wall.</summary>
        public const float BehindWall = 24f;

        // Its outline as it is drawn: how far from the right edge, how far under its top.
        private static readonly float[] Outline = { 519f, 278f, 455f, 193f, 394f, 53f, 322f, 7f, 192f, 0f, 96f, 10f, 0f, 43f };
        // The way down from the tree to the barn, a bezier of the same points. The hill's picture has it drawn.
        private static readonly float[] Way = { 139f, 41f, 192f, 156f, 324f, 96f, 507f, 293f };

        /// <summary>The barn's right wall in the picture.</summary>
        public readonly float Wall;
        public readonly float Crest, StretchX, StretchY;

        public HillLayout(float wall, float crest)
        {
            Wall = wall;
            Crest = crest;
            StretchX = (NightWide - (wall - BehindWall)) / DrawnWide;
            StretchY = (StarPlaces.Height - crest) / DrawnTall;
        }

        private const float NightWide = StarPlaces.Width;

        /// <summary>For tonight's barn. <paramref name="wallX"/>: its right wall in the world.</summary>
        public static HillLayout For(CameraPose frame, float homeX, float aspect, float wallX, float crest) =>
            new HillLayout(PointX(frame, homeX, aspect, wallX), crest);

        /// <summary>A world x in the picture.</summary>
        public static float PointX(CameraPose frame, float homeX, float aspect, float worldX) =>
            ((worldX - homeX - frame.X) / (2f * Math.Max(0.01f, frame.Size) * aspect) + 0.5f) * NightWide;

        /// <summary>A place this far from the right edge on the drawing, in the picture.</summary>
        public float X(float fromRight) => NightWide - fromRight * StretchX;

        /// <summary>The hill's ground there.</summary>
        public float Ground(float fromRight)
        {
            for (int i = 0; i + 3 < Outline.Length; i += 2)
            {
                if (fromRight > Outline[i] || fromRight < Outline[i + 2]) continue;
                float t = (Outline[i] - fromRight) / (Outline[i] - Outline[i + 2]);
                return Crest + (Outline[i + 1] + (Outline[i + 3] - Outline[i + 1]) * t) * StretchY;
            }
            return Crest + (fromRight > Outline[0] ? Outline[1] : Outline[Outline.Length - 1]) * StretchY;
        }

        /// <summary>The way down, 0 = at the tree, 1 = at the barn's wall. For the groups that will walk it (#170, stage 2).</summary>
        public (float x, float y) Path(float t)
        {
            float u = 1f - t, a = u * u * u, b = 3f * u * u * t, c = 3f * u * t * t, d = t * t * t;
            return (X(a * Way[0] + b * Way[2] + c * Way[4] + d * Way[6]), Crest + (a * Way[1] + b * Way[3] + c * Way[5] + d * Way[7]) * StretchY);
        }

        /// <summary>
        /// The land follows the camera: there while it is on the night's picture, coming and going as it does (0..1). <paramref name="was"/>: a frame
        /// ago. A move that starts while it is still coming goes on from where it was.
        /// </summary>
        public static float Shown(float was, bool toNight, float moved) => toNight ? Math.Max(was, moved) : Math.Min(was, 1f - moved);
    }
}
