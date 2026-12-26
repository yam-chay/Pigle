using System;
using Piglings.Simulation;

namespace Piglings.Presentation
{
    /// <summary>What colours a piece: its own, the ink round a sleeve, the sleeves, or its own light (his eyes, the waves), which the night dims less.</summary>
    public enum WolfTone { Own, Ink, Sleeve, SleeveBehind, Light }

    /// <summary>Where one part is drawn, from the wolf's feet, in his units. y up, degrees counter-clockwise: as the engine wants it.</summary>
    public struct WolfPiece
    {
        public WolfPart Part;
        public WolfTone Tone;
        public float X, Y, Degrees, ScaleX, ScaleY, Alpha;
        /// <summary>A sleeve: how long it is from end to end of its own thickness. 0 = not a sleeve.</summary>
        public float Long;
    }

    /// <summary>
    /// Lays the wolf's parts for a pose (#170), from the back to the front. Always the same number of pieces in the same order, so a view makes its
    /// renderers once. Engine-free: the checks use the very same.
    /// </summary>
    public sealed class WolfRig
    {
        public const int Count = 29;
        public readonly WolfPiece[] Pieces = new WolfPiece[Count];

        private int _at;

        // Turning about a point, y down.
        private struct Turn
        {
            public float X, Y, Angle, DownBy;
            public void Map(float x, float y, out float ox, out float oy)
            {
                float c = (float)Math.Cos(Angle), s = (float)Math.Sin(Angle), dx = x - X, dy = y - Y;
                ox = X + dx * c - dy * s;
                oy = Y + dx * s + dy * c + DownBy;
            }
        }

        private Turn _body, _head;

        public void Lay(WolfActor wolf)
        {
            var p = wolf.Now;
            _at = 0;
            _body = new Turn { X = 0f, Y = -40f, Angle = p.Lean, DownBy = p.Down };
            _head = new Turn { X = 0f, Y = -208f, Angle = p.Head };

            Leg(24f, wolf.Stride);
            Leg(-22f, -wolf.Stride);
            Body(WolfPart.Tail, 44f, -70f, p.Tail);
            Arm(-26f, p.BackX, p.BackY, WolfTone.SleeveBehind);
            bool lit = wolf.SincePress < 0.5f;
            var remote = lit ? WolfPart.RemoteOn : WolfPart.RemoteOff;
            _body.Map(p.BackX - 8f, p.BackY - 14f, out float rx, out float ry);
            Put(remote, WolfTone.Own, rx, ry, p.Remote + p.Lean, 1f, 1f, wolf.Holds ? 1f : 0f);
            Body(WolfPart.Coat, 0f, -40f, 0f);
            Body(WolfPart.Collar, 0f, -40f, 0f);

            Head(WolfPart.EarBack, -14f, -46f, -p.Ear * 0.8f);
            Head(WolfPart.Jaw, -24f, 24f, -p.Jaw);
            float open = p.Jaw > 0.08f ? Math.Min(1f, p.Jaw * 5f) : 0f;
            Head(WolfPart.Mouth, -22f, 18f, 0f, 1f, (76f * (float)Math.Sin(Math.Max(0f, p.Jaw)) + 6f) / 42.4f, open);
            Head(WolfPart.Teeth, -60f, 26f, 0f, 1f, 1f, open);
            Head(WolfPart.Head, 0f, 0f, 0f);
            float eye = (Math.Max(3f, 11f * p.Eye) / 2f + 1f) / 13f;
            Head(WolfPart.Eye, -35f, -24f, 0f, 1f, eye, 1f, WolfTone.Light);
            Head(WolfPart.Eye, -10f, -24f, 0f, 1f, eye, 1f, WolfTone.Light);
            Head(WolfPart.Brow, -21f, -37f, 0f, 1f, Math.Max(0.05f, p.Brow * 2f), p.Brow > 0.04f ? 1f : 0f);
            Head(WolfPart.EarFront, 30f, -46f, p.Ear);
            Arm(16f, p.FrontX, p.FrontY, WolfTone.Sleeve);

            Put(WolfPart.RemoteOff, WolfTone.Own, wolf.RemoteX, wolf.RemoteY - 12f, wolf.RemoteTurn, 1f, 1f, wolf.Holds ? 0f : 1f);
            for (int i = 0; i < 3; i++)
            {
                float g = wolf.SincePress / 0.7f - i * 0.22f;
                bool on = wolf.Holds && g > 0f && g < 1f;
                float r = on ? (30f + g * 110f) / 100f : 1f;
                Put(WolfPart.Wave, WolfTone.Light, p.BackX - 26f, p.BackY - 120f, 0f, r, r, on ? (1f - g) * 0.9f : 0f);
            }
        }

        private void Leg(float x, float stride) => Put(WolfPart.Leg, WolfTone.Own, x, -62f - Math.Max(0f, stride) * 10f, -stride * 0.32f, 1f, 1f, 1f);

        private void Body(WolfPart part, float x, float y, float turn)
        {
            _body.Map(x, y, out float ox, out float oy);
            Put(part, WolfTone.Own, ox, oy, turn + _body.Angle, 1f, 1f, 1f);
        }

        // In the head's own drawing, whose 0, 0 is at (-4, -242).
        private void Head(WolfPart part, float x, float y, float turn, float scaleX = 1f, float scaleY = 1f, float alpha = 1f, WolfTone tone = WolfTone.Own)
        {
            _head.Map(x - 4f, y - 242f, out float hx, out float hy);
            _body.Map(hx, hy, out float ox, out float oy);
            Put(part, tone, ox, oy, turn + _head.Angle + _body.Angle, scaleX, scaleY, alpha);
        }

        // Shoulder, elbow, hand. The ink of both halves first, so the elbow has no line across it.
        private void Arm(float shoulderX, float x, float y, WolfTone sleeve)
        {
            const float shoulderY = -172f;
            float elbowX = (shoulderX + x) / 2f + 18f, elbowY = Math.Max(shoulderY, y) * 0.5f + (shoulderY + y) * 0.25f + 26f;
            for (int k = 0; k < 2; k++)
            {
                float thick = k == 0 ? 42f : 29f;
                var tone = k == 0 ? WolfTone.Ink : sleeve;
                Bar(shoulderX, shoulderY, elbowX, elbowY, thick, tone);
                Bar(elbowX, elbowY, x + 8f, y, thick, tone);
            }
            Body(WolfPart.Hand, x, y, 0f);
        }

        private void Bar(float x0, float y0, float x1, float y1, float thick, WolfTone tone)
        {
            _body.Map(x0, y0, out float ax, out float ay);
            _body.Map(x1, y1, out float bx, out float by);
            float dx = bx - ax, dy = by - ay, k = thick / WolfParts.LimbThick;
            Put(WolfPart.Limb, tone, (ax + bx) / 2f, (ay + by) / 2f, (float)Math.Atan2(dy, dx), k, k, 1f, (float)Math.Sqrt(dx * dx + dy * dy) + thick);
        }

        private void Put(WolfPart part, WolfTone tone, float x, float y, float turn, float scaleX, float scaleY, float alpha, float length = 0f)
        {
            Pieces[_at++] = new WolfPiece
            {
                Part = part, Tone = tone, X = x, Y = -y, Degrees = -turn * 57.29578f, ScaleX = scaleX, ScaleY = scaleY, Alpha = alpha, Long = length,
            };
        }

        /// <summary>How much of the picture of a sleeve is needed for its length (in the picture's units, its margins too).</summary>
        public static float LimbWidth(in WolfPiece piece) => piece.Long / piece.ScaleX + 2f * (WolfParts.LimbEnd - WolfParts.LimbThick / 2f);
    }
}
