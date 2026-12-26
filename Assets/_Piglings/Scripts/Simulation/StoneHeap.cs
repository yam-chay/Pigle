using System;
using System.Collections.Generic;

namespace Piglings.Simulation
{
    /// <summary>One place in a heap: the middle of a throw, across from the heap's middle and up from the ground, its turn (radians) and its row.</summary>
    public readonly struct HeapPlace
    {
        public readonly float X, Up, Turn;
        public readonly int Row;
        public HeapPlace(float x, float up, float turn, int row) { X = x; Up = up; Turn = turn; Row = row; }
    }

    /// <summary>
    /// How throws lie in the stone choice and on the barn's rug (#159): one place is one throw, a single stone or a handful of gravel.
    /// Engine-free (CoreCheck), in whatever unit the diameter comes in. The numbers are the approved sketch's.
    /// </summary>
    public static class StoneHeap
    {
        // A handful's stones, in diameters from its middle (x, up).
        private static readonly float[][,] Hands =
        {
            new[,] { { 0f, 0f } },
            new[,] { { -0.5f, 0f }, { 0.5f, 0.06f } },
            new[,] { { -0.5f, -0.3f }, { 0.5f, -0.34f }, { 0.02f, 0.46f } },
            new[,] { { -0.52f, -0.42f }, { 0.5f, -0.46f }, { -0.46f, 0.46f }, { 0.52f, 0.4f } },
            new[,] { { -0.92f, -0.42f }, { 0f, -0.5f }, { 0.92f, -0.4f }, { -0.46f, 0.42f }, { 0.48f, 0.44f } },
            new[,] { { -0.95f, -0.46f }, { 0f, -0.54f }, { 0.95f, -0.44f }, { -0.5f, 0.32f }, { 0.5f, 0.34f }, { 0.02f, 1.12f } },
        };

        /// <summary>Stone i of a handful of <paramref name="pieces"/>, in diameters from its middle. Past six they lie on the others.</summary>
        public static void InHand(int pieces, int i, out float x, out float up)
        {
            var hand = Hands[Math.Max(1, Math.Min(pieces, Hands.Length)) - 1];
            int k = i % hand.GetLength(0);
            x = hand[k, 0]; up = hand[k, 1];
        }

        /// <summary>A throw's width, in diameters.</summary>
        public static float Width(int pieces) => pieces <= 1 ? 1f : pieces < 5 ? 1.95f : 2.7f;

        /// <summary>The bottom row for this many throws.</summary>
        public static int BottomRow(int count) =>
            Math.Max(3, Math.Max((int)Math.Sqrt(2.6 * count), (int)Math.Ceiling((Math.Sqrt(8.0 * count + 1) - 1) / 2)));

        /// <summary>Every throw's place, bottom row first. The heap is never wider than <paramref name="across"/> nor much higher than half of it.</summary>
        public static List<HeapPlace> Places(int count, int pieces, float diameter, float across)
        {
            var places = new List<HeapPlace>(Math.Max(0, count));
            if (count <= 0) return places;
            bool hand = pieces > 1;
            float wide = Width(pieces) * diameter;
            int row0 = BottomRow(count), rows = 0;
            for (int left = count; left > 0; rows++) left -= Math.Max(1, row0 - rows);
            float dx = Math.Min(wide * (hand ? 0.9f : 0.84f), Math.Max(0f, across * (hand ? 1f : 0.92f) - wide) / (row0 - 1));
            float dy = Math.Min(diameter * (hand ? 1.45f : 0.74f), 0.56f * across / Math.Max(1, rows - 1));
            for (int row = 0, left = count; left > 0; row++)
            {
                int full = Math.Max(1, row0 - row), here = Math.Min(left, full);
                for (int i = 0; i < here; i++)
                {
                    // Laid by hand: a little off its place and turned, and the same place always the same.
                    double j = Math.Sin(places.Count * 12.9) * 43758.5;
                    float off = (float)(j - Math.Floor(j)) - 0.5f;
                    places.Add(new HeapPlace((i - (full - 1) / 2f) * dx + off * across * 0.014f, diameter * (hand ? 0.85f : 0.5f) + row * dy, off * 0.7f, row));
                }
                left -= here;
            }
            return places;
        }
    }
}
