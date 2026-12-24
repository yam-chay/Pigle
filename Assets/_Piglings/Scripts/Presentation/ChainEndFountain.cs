using Piglings.Definitions;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The chain-end fountain (#110, Yam 2026-12-24 and 12-25): the last link of a big chain drops out of the screen like a
    /// ball into a basket, and at that moment pieces burst up from that spot, arc and fall back: more and bigger ones for a
    /// bigger chain. It answers "what gave me this".
    ///
    /// A plain class owned by NightLighting (like FxSprites), so there is nothing new to wire in the scene. Everything is
    /// made once in the constructor: a fixed pool of sprites and one small texture they all share, so a burst creates
    /// nothing and every sprite draws with the same material and texture (WebGL). Pieces follow a formula, not physics: they can't touch
    /// the game. Its own random numbers, so it never shifts the game's.
    /// </summary>
    public sealed class ChainEndFountain
    {
        private struct Piece
        {
            public SpriteRenderer Look; public bool On; public float Start; public Vector2 From;
            public FountainMath.Flight Flight; public float Gravity, Size, Angle, Spin; public Color Colour;
        }

        private const int Cell = 64;     // pixels per shape: more than a piece ever covers on screen; not a tuning value

        private readonly NightLightingDefinition _definition;
        private readonly Transform _root;
        private readonly Texture2D _texture;
        private readonly Sprite[] _sprites;   // by FountainShape
        private readonly SpriteRenderer _glow;
        private readonly Piece[] _pieces;
        private readonly System.Random _random = new System.Random();
        private int _next;   // the pool is a ring (NextSlot)
        private float _glowAt = float.NegativeInfinity;
        private float _glowWidth;

        public ChainEndFountain(NightLightingDefinition definition, Transform parent, Material unlit)
        {
            _definition = definition;
            _root = new GameObject("Chain end fountain").transform;
            _root.SetParent(parent, false);
            _texture = DrawShapes(out _sprites);
            _glow = NewSprite("Glow", unlit, definition.FountainOrder);
            _glow.sprite = _sprites[(int)FountainShape.Glow];
            _pieces = new Piece[Mathf.Max(1, definition.FountainMaxPieces)];
            for (int i = 0; i < _pieces.Length; i++) _pieces[i].Look = NewSprite("Piece", unlit, definition.FountainOrder + 1);
        }

        /// <summary>Frees the texture and sprites made here (the objects go with their parent).</summary>
        public void Dispose()
        {
            foreach (var s in _sprites) if (s != null) Object.Destroy(s);
            if (_texture != null) Object.Destroy(_texture);
        }

        /// <summary>
        /// Bursts now (or after Fountain Burst Delay). <paramref name="at"/> = the exit point on the screen's bottom
        /// edge; <paramref name="frameHeight"/> = the visible height (every size is a share of it, so the fountain looks the
        /// same on a 2-floor and a 4-floor night); robots, ramp and growth = the chain's size (NightLightBlend.Sized).
        /// </summary>
        /// <param name="withGlow">False = pieces only: another moment has just started (the photosensitivity gap).</param>
        public void Launch(Vector2 at, float frameHeight, int robots, float ramp, float growth, float now, bool withGlow)
        {
            var d = _definition;
            float SizedNow(float first, float top) => NightLightBlend.Sized(first, top, ramp, growth);
            int wanted = FountainMath.Count(robots, d.ComboMilestones, d.FountainPiecesPerRobot(0), d.FountainPiecesPerRobot(1), _pieces.Length);
            int free = 0;
            foreach (var piece in _pieces) if (!piece.On) free++;
            int count = FountainMath.Share(wanted, free);
            float height = SizedNow(d.FountainHeight(0), d.FountainHeight(1)) * frameHeight;
            float spread = SizedNow(d.FountainSpread(0), d.FountainSpread(1)) * frameHeight;
            float size = SizedNow(d.FountainPieceSize(0), d.FountainPieceSize(1)) * frameHeight;
            float gravity = d.FountainGravity * frameHeight;
            float burst = now + d.FountainBurstDelay;
            for (int i = 0; i < count; i++)
            {
                ref var p = ref _pieces[NextSlot(ref free)];
                float side = (i + Next(0f, 1f)) / count * 2f - 1f;
                p.On = true;
                p.Start = burst + Next(0f, d.FountainStagger);
                p.From = at;
                p.Gravity = gravity;
                p.Flight = FountainMath.Launch(side, Next(0.6f, 1f), height, spread, gravity);
                p.Size = size * Next(0.75f, 1.2f);
                p.Angle = Next(0f, 360f);
                p.Spin = d.FountainSpin * Next(0.4f, 1f) * (side < 0f ? 1f : -1f);   // tumbles outward
                p.Colour = d.FountainColour(_random.Next());
                p.Look.sprite = _sprites[(int)Pick(d.FountainPieces, i)];
                p.Look.enabled = false;
            }
            if (!withGlow) return;
            _glowAt = now;
            _glowWidth = SizedNow(d.FountainGlowWidth(0), d.FountainGlowWidth(1)) * frameHeight;
            _glow.transform.position = new Vector3(at.x, at.y, 0f);
        }

        /// <summary>Moves everything to <paramref name="now"/> (real time). strength 0..1 fades it all (danger, day).</summary>
        public void Update(float now, float strength)
        {
            var d = _definition;
            FountainMath.Swallow(now - _glowAt, d.FountainBurstDelay, d.FountainGlowRelease, out float width, out float alpha);
            alpha *= strength * d.FountainGlowColour.a;
            bool lit = alpha > 0.001f;
            if (_glow.enabled != lit) _glow.enabled = lit;
            if (lit)
            {
                var c = d.FountainGlowColour; c.a = alpha;
                _glow.color = c;
                // Its centre is on the screen's edge, so the visible half is a low dome.
                _glow.transform.localScale = new Vector3(_glowWidth * width, _glowWidth * 0.6f, 1f);
            }

            for (int i = 0; i < _pieces.Length; i++)
            {
                ref var p = ref _pieces[i];
                if (!p.On) continue;
                float t = now - p.Start;
                if (t < 0f) continue;   // not burst yet, or waiting its turn
                // A little past the edge, so it leaves the picture instead of vanishing on it.
                if (t > p.Flight.Seconds * 1.1f) { p.On = false; p.Look.enabled = false; continue; }
                FountainMath.At(p.Flight, p.Gravity, t, out float x, out float y);
                var tr = p.Look.transform;
                tr.position = new Vector3(p.From.x + x, p.From.y + y, 0f);
                tr.rotation = Quaternion.Euler(0f, 0f, p.Angle + p.Spin * t);
                tr.localScale = Vector3.one * (p.Size * Mathf.Lerp(0.4f, 1f, t / 0.1f));   // grows out of the spot, no pop
                var c = p.Colour; c.a *= strength;
                p.Look.color = c;
                if (!p.Look.enabled) p.Look.enabled = true;
            }
        }

        // A resting piece while there is one; after that the oldest slot, whose piece is falling already.
        private int NextSlot(ref int free)
        {
            if (free > 0)
            {
                free--;
                while (_pieces[_next].On) _next = (_next + 1) % _pieces.Length;
            }
            int slot = _next;
            _next = (_next + 1) % _pieces.Length;
            return slot;
        }

        // The mix of a look: broken wolfbots = cogs, bolts and sparks in turn; stars = two stars to a spark.
        private static FountainShape Pick(ChainEndPieces pieces, int i)
        {
            switch (pieces)
            {
                case ChainEndPieces.Stars: return i % 3 == 2 ? FountainShape.Spark : FountainShape.Star;
                case ChainEndPieces.Sparks: return FountainShape.Spark;
                default: return i % 3 == 0 ? FountainShape.Cog : i % 3 == 1 ? FountainShape.Bolt : FountainShape.Spark;
            }
        }

        private float Next(float from, float to) => from + (to - from) * (float)_random.NextDouble();

        private SpriteRenderer NewSprite(string name, Material unlit, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = unlit;
            sr.sortingLayerName = _definition.ComboScreenFlashLayer;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        // Every shape in one strip, so all the sprites share a texture and batch. White, tinted per piece; the second tone
        // is baked in as a darker grey.
        private static Texture2D DrawShapes(out Sprite[] sprites)
        {
            var shapes = (FountainShape[])System.Enum.GetValues(typeof(FountainShape));
            int width = Cell * shapes.Length;
            var tex = new Texture2D(width, Cell, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Chain end pieces (runtime)",
            };
            var pixels = new Color32[width * Cell];
            for (int s = 0; s < shapes.Length; s++)
            for (int y = 0; y < Cell; y++)
            for (int x = 0; x < Cell; x++)
            {
                float u = (x + 0.5f) / Cell * 2f - 1f, v = (y + 0.5f) / Cell * 2f - 1f;
                FountainMath.Paint(shapes[s], u, v, 3f / Cell, out float alpha, out float shade);
                byte tone = (byte)Mathf.RoundToInt(shade * 255f);
                pixels[y * width + s * Cell + x] = new Color32(tone, tone, tone, (byte)Mathf.RoundToInt(alpha * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            sprites = new Sprite[shapes.Length];
            for (int s = 0; s < shapes.Length; s++)
                sprites[(int)shapes[s]] = Sprite.Create(tex, new Rect(s * Cell, 0f, Cell, Cell), new Vector2(0.5f, 0.5f), Cell, 0, SpriteMeshType.FullRect);
            return tex;
        }
    }
}
