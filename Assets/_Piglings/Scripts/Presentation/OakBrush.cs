using System;

namespace Piglings.Presentation
{
    /// <summary>A colour without the engine, 0..1.</summary>
    public readonly struct OakTint
    {
        public readonly float R, G, B, A;
        public OakTint(float r, float g, float b, float a = 1f) { R = r; G = g; B = b; A = a; }
        public OakTint(uint rgb, float a = 1f) { R = (rgb >> 16 & 255) / 255f; G = (rgb >> 8 & 255) / 255f; B = (rgb & 255) / 255f; A = a; }
        public OakTint Clear(float a) => new OakTint(R, G, B, A * a);
        public OakTint To(OakTint other, float t) => new OakTint(R + (other.R - R) * t, G + (other.G - G) * t, B + (other.B - B) * t, A + (other.A - A) * t);
        public static readonly OakTint White = new OakTint(1f, 1f, 1f);
    }

    /// <summary>What really draws: the game's StagePainter (OakView), or the preview's page. In the stage's units, back to front.</summary>
    public interface IOakPaint
    {
        /// <summary>A piece of the sheet by its middle, this wide and high, turned clockwise (radians).</summary>
        void Piece(OakPiece piece, float x, float y, float wide, float high, float turn, OakTint tint);
        /// <summary>The game's font with its dark outline, by the middle.</summary>
        void Words(string says, float x, float y, float size, OakTint tint);
        float WidthOf(string says, float size);
        /// <summary>What comes next shows only inside the demo's wall.</summary>
        void OnWall(bool on);
    }

    /// <summary>Draws in a place of its own: moved, turned and sized, so a flower or a demo is drawn in its own units. Makes nothing.</summary>
    public sealed class OakBrush
    {
        public IOakPaint Paint;
        /// <summary>Everything is this much there.</summary>
        public float Alpha = 1f;
        private float _x, _y, _size = 1f, _turn, _cos = 1f, _sin;

        public void At(float x, float y, float size = 1f, float turn = 0f)
        {
            _x = x; _y = y; _size = size; _turn = turn;
            _cos = (float)Math.Cos(turn); _sin = (float)Math.Sin(turn);
        }
        public void Home() => At(0f, 0f);

        public void Box(OakPiece piece, float x, float y, float wide, float high, float turn, OakTint tint)
        {
            if (tint.A * Alpha <= 0.002f || wide * _size <= 0f || high * _size <= 0f) return;
            Paint.Piece(piece, _x + (x * _cos - y * _sin) * _size, _y + (x * _sin + y * _cos) * _size, wide * _size, high * _size, turn + _turn, tint.Clear(Alpha));
        }

        /// <summary>At its own size × scale.</summary>
        public void Put(OakPiece piece, float x, float y, float scale, float turn, OakTint tint) =>
            Box(piece, x, y, OakSheet.WideOf(piece) * scale, OakSheet.HighOf(piece) * scale, turn, tint);
        public void Put(OakPiece piece, float x, float y, float scale = 1f, float turn = 0f) => Put(piece, x, y, scale, turn, OakTint.White);

        /// <summary>A round one, by its radius.</summary>
        public void Disc(float x, float y, float r, OakTint tint) => Box(OakPiece.Disc, x, y, r * 72f / 34f, r * 72f / 34f, 0f, tint);
        public void Gon(float x, float y, float r, OakTint tint, float turn = 0f) => Box(OakPiece.Gon, x, y, r * 100f / 48f, r * 100f / 48f, turn, tint);
        public void Glow(float x, float y, float r, OakTint tint) => Box(OakPiece.Glow, x, y, r * 2f, r * 2f, 0f, tint);
        /// <summary>A flat box.</summary>
        public void Flat(float x, float y, float wide, float high, OakTint tint) => Box(OakPiece.Square, x, y, wide, high, 0f, tint);
        public void Line(float x0, float y0, float x1, float y1, float thick, OakTint tint)
        {
            float dx = x1 - x0, dy = y1 - y0;
            Box(OakPiece.Square, (x0 + x1) / 2f, (y0 + y1) / 2f, (float)Math.Sqrt(dx * dx + dy * dy) + thick * 0.5f, thick, (float)Math.Atan2(dy, dx), tint);
        }
        public void Say(string says, float x, float y, float size, OakTint tint)
        {
            if (string.IsNullOrEmpty(says) || tint.A * Alpha <= 0.02f) return;
            Paint.Words(says, _x + (x * _cos - y * _sin) * _size, _y + (x * _sin + y * _cos) * _size, size * _size, tint.Clear(Alpha));
        }
    }
}
