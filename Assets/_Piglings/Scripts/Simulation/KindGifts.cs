using System;

namespace Piglings.Simulation
{
    // What a wolfbot gives when he is knocked off, by his level on the wolf's tree (#164): the parts that are maths. Without the engine, like
    // WolfbotMoves: RobotController uses them on his ball, and CoreCheck runs them.

    public static class KindLaunch
    {
        /// <summary>
        /// How his ball leaves the wall: up first (SPRINGS), or off to the side he leaned to and never down with it (DODGER). With both at 0 the
        /// hit's own push stays as it is.
        /// </summary>
        public static void Apply(ref float speedX, ref float speedY, float hopUp, float swing, int side)
        {
            if (hopUp > 0f) speedY = Math.Max(0f, speedY) + hopUp;
            if (swing <= 0f || side == 0) return;
            speedX = side * (Math.Abs(speedX) + swing);
            speedY = Math.Max(0f, speedY);
        }
    }

    /// <summary>
    /// The PATHFINDER knows where the special pegs are, so he falls into them: the nearest one under him, then the nearest under that one. He is
    /// only bent to the side, softly: the holds on his way still throw him about.
    /// </summary>
    public sealed class PegAim
    {
        private const float Under = 0.4f, Touches = 0.3f, Fastest = 4f, Bends = 14f, Soonest = 0.08f;

        private int _left;     // pegs he still aims at, with this one
        private int _at = -1, _was = -1;   // the peg he falls to, and the one before it: he doesn't turn back to that one

        public PegAim(int pegs) => _left = Math.Max(0, pegs);

        /// <summary>The hold he falls to now. -1 = none.</summary>
        public int At => _at;

        /// <summary>One step on. Returns his speed to the side.</summary>
        /// <param name="gravity">How fast he speeds up downward (units a second, a second).</param>
        public float Step(float seconds, float x, float y, float speedX, float speedY, float gravity, PegMap map)
        {
            if (_at >= map.Count) _at = -1;
            if (_at >= 0 && (map.Y(_at) > y - 0.1f || Near(map.X(_at) - x, map.Y(_at) - y))) { _was = _at; _at = -1; _left--; }
            if (_left <= 0 || gravity <= 0f) return speedX;
            if (_at < 0) _at = Next(x, y, _was, map);
            if (_at < 0) return speedX;
            float down = y - map.Y(_at);
            float when = (speedY + (float)Math.Sqrt(Math.Max(0f, speedY * speedY + 2f * gravity * down))) / gravity;
            float wanted = Math.Max(-Fastest, Math.Min(Fastest, (map.X(_at) - x) / Math.Max(Soonest, when)));
            float most = Bends * seconds;
            return speedX + Math.Max(-most, Math.Min(most, wanted - speedX));
        }

        private static bool Near(float dx, float dy) => dx * dx + dy * dy < Touches * Touches;

        private static int Next(float x, float y, int was, PegMap map)
        {
            int best = -1;
            float least = float.MaxValue;
            for (int i = 0; i < map.Count; i++)
            {
                if (i == was || !map.IsSpecial(i) || map.Y(i) > y - Under) continue;
                float dx = map.X(i) - x, dy = map.Y(i) - y, far = dx * dx + dy * dy;
                if (far < least) { least = far; best = i; }
            }
            return best;
        }
    }
}
