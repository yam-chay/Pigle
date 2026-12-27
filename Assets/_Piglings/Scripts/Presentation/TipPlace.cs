using System;
using System.Text;

namespace Piglings.Presentation
{
    /// <summary>Where a tag hangs from its thing.</summary>
    public enum TipSide { Below, Above, Right, Left }

    /// <summary>A box on the screen, in pixels, y up.</summary>
    public readonly struct TipBox
    {
        public readonly float X, Y, W, H;
        public TipBox(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }
        public float Right => X + W;
        public float Top => Y + H;
        /// <summary>The area two boxes share.</summary>
        public float Over(TipBox o) => Math.Max(0f, Math.Min(Right, o.Right) - Math.Max(X, o.X)) * Math.Max(0f, Math.Min(Top, o.Top) - Math.Max(Y, o.Y));
    }

    /// <summary>
    /// Where a little wooden tag goes (#162): always inside the picture, never over its own thing or under the hand. Below, above, right or
    /// left, the first with room; a row of words (the board, the stone's numbers) tries its sides first, a finger above. Also how big its
    /// letters are and where its line breaks. Pixels of the screen, y up. Engine-free (CoreCheck); TipsView draws it.
    /// </summary>
    public readonly struct TipPlace
    {
        public readonly TipBox Box;
        public readonly TipSide Side;
        /// <summary>Where it is tied: on the thing's edge.</summary>
        public readonly float KnotX, KnotY;
        /// <summary>It covers neither its thing nor the hand. False = there is no room at this size.</summary>
        public readonly bool Clear;

        private TipPlace(TipBox box, TipSide side, float knotX, float knotY, bool clear) { Box = box; Side = side; KnotX = knotX; KnotY = knotY; Clear = clear; }

        // The approved sketch's sizes, for letters of 16 pixels.
        private const float Letters = 16f, Gap = 16f, Edge = 8f, Tied = 3f;
        private static readonly TipSide[] Mouse = { TipSide.Below, TipSide.Above, TipSide.Right, TipSide.Left };
        private static readonly TipSide[] Rows = { TipSide.Right, TipSide.Left, TipSide.Below, TipSide.Above };
        private static readonly TipSide[] Touch = { TipSide.Above, TipSide.Left, TipSide.Right, TipSide.Below };

        /// <summary>The sentence's letters: a share of the picture, and never under 16 of the screen's own points (a phone packs 2 or 3 pixels in one).</summary>
        /// <param name="dpi">Screen.dpi; 0 = unknown.</param>
        public static float LetterSize(float pictureWidth, float dpi) => Math.Max(Letters * Clamp(dpi / 96f, 1f, 3f), pictureWidth * 0.0145f);

        /// <summary>The most a line may take.</summary>
        public static float MostWide(float pictureWidth, float letters) => Clamp(pictureWidth * 0.56f, 190f * letters / Letters, letters * 13.5f);

        /// <param name="picture">The game's picture, without the bars beside it.</param>
        /// <param name="thing">What the tag is about.</param>
        /// <param name="handX">The pointer.</param>
        /// <param name="rows">The thing is a row among rows: its neighbours above and below are worth seeing.</param>
        /// <param name="letters">LetterSize: everything grows with it.</param>
        public static TipPlace For(TipBox picture, TipBox thing, float handX, float handY, bool finger, bool rows, float width, float height, float letters)
        {
            float k = letters / Letters, gap = Gap * k, edge = Edge * k, w = width, h = height;
            var hand = finger ? new TipBox(handX - 34f * k, handY - 70f * k, 68f * k, 110f * k) : new TipBox(handX - 6f * k, handY - 30f * k, 28f * k, 36f * k);
            // On a long thing it hangs near the hand, on a short one from its middle.
            float near = thing.W > w * 1.5f ? Clamp(handX, thing.X + 30f * k, thing.Right - 30f * k) : thing.X + thing.W / 2f;
            float level = thing.H > h * 1.5f ? Clamp(handY, thing.Y + 20f * k, thing.Top - 20f * k) : thing.Y + thing.H / 2f;
            float left = picture.X + edge, right = picture.Right - w - edge, low = picture.Y + edge, high = picture.Top - h - edge;
            float cx = Clamp(near - w / 2f, left, right), cy = Clamp(level - h / 2f, low, high);
            bool overHand = cx < hand.Right && cx + w > hand.X, besideHand = cy < hand.Top && cy + h > hand.Y;

            TipBox best = default;
            var side = TipSide.Below;
            float least = float.MaxValue;
            bool clear = false;
            var order = finger ? Touch : rows ? Rows : Mouse;
            for (int i = 0; i < order.Length; i++)
            {
                float x = cx, y = cy;
                switch (order[i])
                {
                    case TipSide.Below: y = Math.Min(thing.Y, overHand ? hand.Y + gap - 4f * k : float.MaxValue) - gap - h; break;
                    case TipSide.Above: y = Math.Max(thing.Top, overHand ? hand.Top - gap + 4f * k : float.MinValue) + gap; break;
                    case TipSide.Right: x = Math.Max(thing.Right, besideHand ? hand.Right - gap + 4f * k : float.MinValue) + gap; break;
                    default: x = Math.Min(thing.X, besideHand ? hand.X + gap - 4f * k : float.MaxValue) - gap - w; break;
                }
                var box = new TipBox(Clamp(x, left, right), Clamp(y, low, high), w, h);
                float covers = box.Over(thing), hides = box.Over(hand);
                float cost = covers * 3f + hides * 9f + (Math.Abs(box.X - x) + Math.Abs(box.Y - y)) * 5f + i * 4f * k;
                if (cost >= least) continue;
                least = cost; best = box; side = order[i];
                clear = covers <= 0f && hides <= 0f;
            }

            float knotX = Clamp(Clamp(near, best.X + 22f * k, best.Right - 22f * k), thing.X + 4f * k, thing.Right - 4f * k), knotY = Clamp(level, thing.Y + 4f * k, thing.Top - 4f * k);
            if (side == TipSide.Below) knotY = thing.Y + Tied * k;
            else if (side == TipSide.Above) knotY = thing.Top - Tied * k;
            else if (side == TipSide.Right) knotX = thing.Right - Tied * k;
            else knotX = thing.X + Tied * k;
            return new TipPlace(best, side, knotX, knotY, clear);
        }

        /// <summary>
        /// A tag that hangs by itself, on one side of its thing and always the same one (#181): under the moon, or standing over the barn's doors. Moved
        /// sideways only as far as the picture's edge asks. Not clear = it doesn't fit there, and then there is none.
        /// </summary>
        public static TipPlace Hang(TipBox picture, TipBox thing, bool above, float width, float height, float letters)
        {
            float k = letters / Letters, edge = Edge * k, middle = thing.X + thing.W / 2f;
            float x = Clamp(middle - width / 2f, picture.X + edge, picture.Right - width - edge);
            var box = new TipBox(x, above ? thing.Top + Gap * k : thing.Y - Gap * k - height, width, height);
            bool fits = box.Y >= picture.Y && box.Top <= picture.Top && middle >= picture.X && middle <= picture.Right;
            return new TipPlace(box, above ? TipSide.Above : TipSide.Below, Clamp(middle, box.X + 22f * k, box.Right - 22f * k), above ? thing.Top - Tied * k : thing.Y + Tied * k, fits);
        }

        /// <summary>Such a tag's letters: as big as the others', but on a small picture never so big that it covers the page.</summary>
        public static float HangingLetters(float pictureWidth, float dpi) => Math.Min(LetterSize(pictureWidth, dpi), pictureWidth * 9f / 16f * 0.03f);

        /// <summary>The line with its breaks: as few lines as fit in <paramref name="most"/>, and then as narrow as they allow, so no word stands alone.</summary>
        /// <param name="widths">How wide each word is written.</param>
        public static string Break(string[] words, float[] widths, float space, float most)
        {
            int lines = Lines(widths, space, most);
            float fits = most, tooNarrow = 0f;
            for (int i = 0; i < 12; i++)
            {
                float half = (fits + tooNarrow) / 2f;
                if (Lines(widths, space, half) <= lines) fits = half; else tooNarrow = half;
            }
            var text = new StringBuilder();
            float at = 0f;
            for (int i = 0; i < words.Length; i++)
            {
                bool next = i > 0 && at + space + widths[i] > fits;
                if (i > 0) text.Append(next ? '\n' : ' ');
                at = i == 0 || next ? widths[i] : at + space + widths[i];
                text.Append(words[i]);
            }
            return text.ToString();
        }

        // Too narrow for a word = more lines than anyone would take.
        private static int Lines(float[] widths, float space, float most)
        {
            int lines = 1;
            float at = 0f;
            for (int i = 0; i < widths.Length; i++)
            {
                if (widths[i] > most && most > 0f && widths.Length > 1) lines += 100;
                if (i > 0 && at + space + widths[i] > most) { lines++; at = widths[i]; }
                else at = i == 0 ? widths[i] : at + space + widths[i];
            }
            return lines;
        }

        private static float Clamp(float v, float least, float most) => least > most ? (least + most) / 2f : v < least ? least : v > most ? most : v;
    }
}
