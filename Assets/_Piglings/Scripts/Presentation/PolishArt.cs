using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The art polish's runtime sprites (#128): PolishShapes drawn once into one small texture, so every shadow in the night
    /// shares a texture and a material. A sprite is one unit wide and centred on the ball; scale it by
    /// 2 × PolishShapes.Reach × the ball's radius. Owned and freed by NightLighting.
    /// </summary>
    public sealed class PolishArt
    {
        private const int Cell = 128;   // pixels per shape: about twice what a robot covers on a 1080p screen; not a tuning value

        private readonly Texture2D _texture;
        private readonly Sprite[] _sprites;   // by PolishShape

        public Sprite this[PolishShape shape] => _sprites[(int)shape];

        /// <param name="dark">The shapes' own dark (the game's outline colour).</param>
        /// <param name="light">The snarl's teeth.</param>
        public PolishArt(Color dark, Color light)
        {
            var shapes = (PolishShape[])System.Enum.GetValues(typeof(PolishShape));
            int width = Cell * shapes.Length;
            _texture = new Texture2D(width, Cell, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Art polish shapes (runtime)",
            };
            var pixels = new Color32[width * Cell];
            for (int s = 0; s < shapes.Length; s++)
            for (int y = 0; y < Cell; y++)
            for (int x = 0; x < Cell; x++)
            {
                float u = (x + 0.5f) / Cell * 2f - 1f, v = (y + 0.5f) / Cell * 2f - 1f;
                PolishShapes.Paint(shapes[s], u, v, 3f / Cell, out float alpha, out float tone);
                // The shadows are white here and take their colour from the renderer; the face carries its own two tones.
                bool shadow = shapes[s] == PolishShape.BallShadow || shapes[s] == PolishShape.RobotShadow;
                var c = shadow ? Color.white : Color.Lerp(dark, light, tone);
                c.a = alpha;
                pixels[y * width + s * Cell + x] = c;
            }
            _texture.SetPixels32(pixels);
            _texture.Apply(false, true);
            _sprites = new Sprite[shapes.Length];
            for (int s = 0; s < shapes.Length; s++)
                _sprites[(int)shapes[s]] = Sprite.Create(_texture, new Rect(s * Cell, 0f, Cell, Cell), new Vector2(0.5f, 0.5f), Cell, 0, SpriteMeshType.FullRect);
        }

        public void Dispose()
        {
            foreach (var s in _sprites) if (s != null) Object.Destroy(s);
            if (_texture != null) Object.Destroy(_texture);
        }
    }
}
