using System;
using System.Collections.Generic;
using Piglings.Definitions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Piglings.Presentation
{
    /// <summary>
    /// Simple shapes made in code, as sprites one unit across (#125): the drum's wood, its head, the family marks, the night sign's marks.
    /// Stand-ins in the game's flat look until the art direction (#106) draws the real ones. White, so the view tints them (the head is
    /// in its own colours). A plain class owned by a view: make it once, dispose of it with the view.
    /// </summary>
    public sealed class ShapeArt : IDisposable
    {
        private readonly List<Object> _made = new List<Object>();
        private Sprite _square, _disc, _ring, _shade, _plate, _star, _turn, _waves;

        /// <summary>A plain square.</summary>
        public Sprite Square => _square != null ? _square : _square = Make(4, (x, y) => 1f);
        public Sprite Disc => _disc != null ? _disc : _disc = Make(128, (x, y) => Edge(0.98f - Mathf.Sqrt(x * x + y * y), 64f));
        public Sprite Ring => _ring != null ? _ring : _ring = Make(128, (x, y) => Edge(0.1f - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.86f), 64f));
        /// <summary>Clear in the middle, solid at the top and bottom: the roundness of a drum.</summary>
        public Sprite Shade => _shade != null ? _shade : _shade = Make(64, (x, y) => { float d = Mathf.Clamp01((Mathf.Abs(y) - 0.35f) / 0.65f); return d * d * 0.85f; });
        /// <summary>A square with round corners.</summary>
        public Sprite Plate => _plate != null ? _plate : _plate = Make(64, (x, y) =>
        {
            const float corner = 0.2f;
            float dx = Mathf.Max(0f, Mathf.Abs(x) - (0.98f - corner)), dy = Mathf.Max(0f, Mathf.Abs(y) - (0.98f - corner));
            return Edge(corner - Mathf.Sqrt(dx * dx + dy * dy), 32f);
        });

        /// <summary>Score: a star.</summary>
        public Sprite Star => _star != null ? _star : _star = Make(128, (x, y) =>
        {
            const float outer = 0.95f, inner = 0.42f, step = Mathf.PI / 5f;
            float a = Mathf.Atan2(x, y), r = Mathf.Sqrt(x * x + y * y);
            float k = Mathf.Abs(Mathf.Repeat(a + step, 2f * step) - step);      // 0 at a point, step in a notch
            // The straight edge from the point to the notch.
            var p = new Vector2(outer, 0f);
            var n = new Vector2(inner * Mathf.Cos(step), inner * Mathf.Sin(step));
            var q = new Vector2(r * Mathf.Cos(k), r * Mathf.Sin(k));
            var e = n - p;
            float side = (e.x * (q.y - p.y) - e.y * (q.x - p.x)) / e.magnitude;
            return Edge(side, 64f);
        });

        /// <summary>Manipulation: an arrow that turns back.</summary>
        public Sprite Turn => _turn != null ? _turn : _turn = Make(128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);         // open from -100° to 200° (over the top)
            float arc = a > -1.6f || a < -2.8f ? Edge(0.15f - Mathf.Abs(r - 0.6f), 64f) : 0f;
            // The head, at the arc's lower end, pointing left.
            float hx = x + 0.42f, hy = y + 0.6f;
            float head = hx > 0f && hx < 0.5f ? Edge(hx * 0.72f - Mathf.Abs(hy), 64f) : 0f;
            return Mathf.Max(arc, head);
        });

        /// <summary>Environmental: a dot and the waves around it.</summary>
        public Sprite Waves => _waves != null ? _waves : _waves = Make(128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return Mathf.Max(Edge(0.2f - r, 64f), Mathf.Max(Edge(0.08f - Mathf.Abs(r - 0.5f), 64f), 0.75f * Edge(0.07f - Mathf.Abs(r - 0.88f), 64f)));
        });

        /// <summary>A single family's mark. Each has its own shape, not only its own colour.</summary>
        public Sprite MarkOf(PegFamily family) =>
            family == PegFamily.Score ? Star : family == PegFamily.Manipulation ? Turn : family == PegFamily.Environmental ? Waves : null;

        /// <summary>A sprite one unit across from a coverage function on -1..1 (y up), tinted by whoever draws it.</summary>
        public Sprite Make(int size, Func<float, float, float> alpha) => MakeColour(size, (x, y) => new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(x, y))));

        /// <summary>The same with its own colours (the drum's head).</summary>
        public Sprite MakeColour(int size, Func<float, float, Color> colour)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Four looks at every pixel, so the edges between colours are smooth.
                    var sum = new Vector4();
                    for (int k = 0; k < 4; k++)
                    {
                        var c = colour((x + 0.25f + k % 2 * 0.5f) / size * 2f - 1f, (y + 0.25f + k / 2 * 0.5f) / size * 2f - 1f);
                        sum.x += c.r; sum.y += c.g; sum.z += c.b; sum.w += c.a;
                    }
                    pixels[y * size + x] = new Color(sum.x / 4f, sum.y / 4f, sum.z / 4f, sum.w / 4f);
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            _made.Add(sprite);
            _made.Add(texture);
            return sprite;
        }

        /// <summary>A soft edge one pixel wide: how far inside (+) in the -1..1 square, and half the picture's size in pixels.</summary>
        public static float Edge(float inside, float half) => Mathf.Clamp01(inside * half + 0.5f);

        public void Dispose()
        {
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            _square = _disc = _ring = _shade = _plate = _star = _turn = _waves = null;
        }
    }
}
