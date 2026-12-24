using System;

namespace Piglings.Presentation
{
    /// <summary>
    /// The shape of a glow that follows a silhouette (#107), engine-free so Tools/CoreCheck can check it: every pixel's alpha
    /// depends only on how far it is from the silhouette, so the rim is the same width all the way round — whatever the outline.
    /// The falloff was measured on the materials pile's own drawn glow (room_materials_glow against room_materials): 0.9 at the
    /// outline, half at 0.027 world units, gone by 0.07.
    /// </summary>
    public static class RimGlowShape
    {
        private const float Far = 1e12f;

        /// <summary>
        /// The glow's alpha for a <paramref name="w"/> × <paramref name="h"/> silhouette (0..255, row by row). Distances in
        /// pixels: full up to <paramref name="solid"/> (negative = the fade already begins inside the outline), 0 from
        /// <paramref name="reach"/> on, a smooth fade between.
        /// </summary>
        public static byte[] Glow(byte[] silhouette, int w, int h, float solid, float reach)
        {
            var toShape = Distances(silhouette, w, h, inside: false);   // outside pixels: how far to the silhouette
            var toEdge = Distances(silhouette, w, h, inside: true);     // inside pixels: how far to the outside
            var glow = new byte[w * h];
            for (int i = 0; i < glow.Length; i++)
            {
                // Pixel centres sit half a pixel from the outline on either side of it.
                float d = toShape[i] > 0f ? toShape[i] - 0.5f : 0.5f - toEdge[i];
                glow[i] = (byte)Math.Round(255f * AlphaAt(d, solid, reach));
            }
            return glow;
        }

        /// <summary>The falloff: 1 up to solid, 0 from reach, smooth between.</summary>
        public static float AlphaAt(float distance, float solid, float reach)
        {
            if (reach <= solid) return distance <= solid ? 1f : 0f;
            float t = (distance - solid) / (reach - solid);
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return 1f - t * t * (3f - 2f * t);
        }

        // Exact distance (pixels) from every pixel to the nearest one that is inside (or outside) the silhouette: columns, then
        // rows, each a lower envelope of parabolas (Felzenszwalb) — linear in the pixel count.
        private static float[] Distances(byte[] silhouette, int w, int h, bool inside)
        {
            var d = new float[w * h];
            for (int i = 0; i < d.Length; i++) d[i] = (silhouette[i] >= 128) != inside ? 0f : Far;
            int n = Math.Max(w, h);
            var line = new float[n]; var result = new float[n]; var at = new int[n]; var from = new float[n + 1];
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++) line[y] = d[y * w + x];
                Line(line, h, result, at, from);
                for (int y = 0; y < h; y++) d[y * w + x] = result[y];
            }
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++) line[x] = d[y * w + x];
                Line(line, w, result, at, from);
                for (int x = 0; x < w; x++) d[y * w + x] = (float)Math.Sqrt(result[x]);
            }
            return d;
        }

        private static void Line(float[] f, int n, float[] result, int[] at, float[] from)
        {
            int k = 0;
            at[0] = 0; from[0] = float.NegativeInfinity; from[1] = float.PositiveInfinity;
            for (int q = 1; q < n; q++)
            {
                float s = Meet(f, q, at[k]);
                while (s <= from[k]) { k--; s = Meet(f, q, at[k]); }
                k++;
                at[k] = q; from[k] = s; from[k + 1] = float.PositiveInfinity;
            }
            k = 0;
            for (int q = 0; q < n; q++)
            {
                while (from[k + 1] < q) k++;
                float dx = q - at[k];
                result[q] = Math.Min(Far, dx * dx + f[at[k]]);
            }
        }

        // Double: the "nothing here" value is far bigger than a float can add a pixel to.
        private static float Meet(float[] f, int q, int p) =>
            (float)(((double)f[q] + (double)q * q - ((double)f[p] + (double)p * p)) / (2.0 * q - 2.0 * p));
    }
}
