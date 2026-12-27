using System;

namespace Piglings.Presentation
{
    /// <summary>
    /// The wolfbots that walk down the hill (#170). Each one is a real one that is coming: the first here is the next up the wall. Its pace is only
    /// what is left of the way over what is left of its time, so it gets to the barn as the real one comes up, whatever happens on the way (a break,
    /// another rate). It decides when the wolf sends some, and how many; it never changes who comes or when. Engine-free (CoreCheck).
    /// </summary>
    public sealed class WolfbotWalk
    {
        /// <summary>The most on the way at once, those that still hang included. A rate that needs more leaves some without a walk.</summary>
        public const int Most = 22;
        /// <summary>From the hook to the ground.</summary>
        public const float DropSeconds = 0.36f;
        // He may press this much earlier when it is a good moment, and a walk shorter than this isn't worth sending.
        private const float Early = 1.5f, Shortest = 2.5f;

        // The sheet (Tools/Art/wolf_hill.py): a row for each kind, three steps in it. In units of the wolfbot's own drawing (900 to its canvas).
        public const int Rows = 6, Steps = 3;
        public const float CellWide = 700f, CellTall = 840f, FeetUnder = 800f;
        /// <summary>A unit of that drawing on the wall, in the world.</summary>
        public const float RigUnit = 0.001f;
        private const float HopHeight = 50f, OnPath = 60f;     // up in a hop; and their feet a little below the path's middle line

        /// <summary>The kind's row on the sheet. A kind without one walks as the plain one.</summary>
        public static int RowOf(string kind) =>
            kind == "wolfbot_jumper" ? 1 : kind == "wolfbot_plungers" ? 2 : kind == "wolfbot_dish" ? 3
            : kind == "wolfbot_pathfinder" ? 4 : kind == "wolfbot_dodger" ? 5 : 0;

        private struct Walker
        {
            public int Number;      // the so-manyth wolfbot of the night
            public float Age;       // seconds since it let go of the tree; below 0 = it still hangs
            public float Way;       // 0 = the tree, 1 = the barn
        }

        /// <summary>One of them in the picture (points, its feet).</summary>
        public struct Look
        {
            public float X, Y, Size, Degrees, Alpha;
            public int Step;
            public bool Uphill;
        }

        /// <summary>WolfHillDefinition's numbers. Read at every step, so they can be tuned in Play mode.</summary>
        public float WalkSeconds = 6f, DropGap = 0.44f, PressEvery = 10f;
        public int MostInBatch = 8;

        private readonly Walker[] _all = new Walker[Most];
        private int _next;              // the first one that wasn't sent yet
        private bool _open;
        private float _clock, _over;
        private bool _ended, _won;

        /// <summary>In the order they come: 0 is the nearest to the barn.</summary>
        public int Count { get; private set; }
        /// <summary>How many let go of the tree in the last step.</summary>
        public int LetGo { get; private set; }
        public int Number(int i) => _all[i].Number;
        public float Way(int i) => _all[i].Way;
        public float Age(int i) => _all[i].Age;

        /// <summary>Another night, or nobody walks.</summary>
        public void Reset() { Count = 0; _open = _ended = false; _clock = _over = 0f; }

        /// <summary>Dawn: they turn and run. A lost night: they go on, jumping for joy. Those that still hang stay on the tree.</summary>
        public void NightOver(bool won)
        {
            _ended = true; _won = won; _over = 0f;
            while (Count > 0 && _all[Count - 1].Age < 0f) Count--;
        }

        /// <param name="dt">0 = the wall stands still, and so do they.</param>
        /// <param name="came">How many real ones came so far.</param>
        /// <param name="nextIn">Seconds until the next one, and <paramref name="every"/> between two.</param>
        /// <param name="clear">A good moment for him to press.</param>
        /// <returns>How many he sends now: he presses. 0 = none.</returns>
        public int Step(float dt, int came, float nextIn, float every, bool clear)
        {
            _clock += dt;
            LetGo = 0;
            if (_ended) { After(dt); return 0; }
            every = Math.Max(0.05f, every);
            if (!_open)
            {
                // The first ones come up at once, so the way is already full of them.
                _open = true;
                Count = 0;
                for (_next = came; Count < Most && Left(_next, came, nextIn, every) < WalkSeconds; _next++)
                    _all[Count++] = new Walker { Number = _next, Age = 9f, Way = 1f - Left(_next, came, nextIn, every) / WalkSeconds };
            }
            int gone = 0;
            while (gone < Count && _all[gone].Number < came) gone++;
            if (gone > 0) { Count -= gone; Array.Copy(_all, gone, _all, 0, Count); }
            if (dt <= 0f) return 0;

            for (int i = 0; i < Count; i++)
            {
                ref var one = ref _all[i];
                bool hung = one.Age < 0f;
                one.Age += dt;
                if (hung && one.Age >= 0f) LetGo++;
                if (one.Age < DropSeconds) continue;
                one.Way += (1f - one.Way) * dt / (Left(one.Number, came, nextIn, every) + dt);
            }

            _next = Math.Max(_next, came);
            while (Left(_next, came, nextIn, every) < Shortest) _next++;
            float until = Left(_next, came, nextIn, every), due = WalkSeconds + WolfActor.PressAt;
            int many = Math.Min(Most - Count, Math.Max(2, Math.Min(MostInBatch, (int)Math.Round(PressEvery / every))));
            if (many < 2 || until > (clear ? due + Early : due)) return 0;
            // Closer than they come up, so they leave as a bunch and spread out on the way; nobody ever passes the one before.
            float gap = Math.Min(DropGap, 0.6f * every);
            for (int i = 0; i < many; i++) _all[Count++] = new Walker { Number = _next++, Age = -WolfActor.PressAt - i * gap };
            return many;
        }

        private static float Left(int number, int came, float nextIn, float every) => nextIn + (number - came) * every;

        private void After(float dt)
        {
            _over += dt;
            if (_won) _clock += dt;     // their legs too
            int stay = 0;
            for (int i = 0; i < Count; i++)
            {
                var one = _all[i];
                one.Age += dt;
                // Round in a third of a second, then three times as fast as they came.
                float pace = _won ? 1f - 4f * Math.Min(1f, _over / 0.35f) : 1f;
                if (one.Age >= DropSeconds || _won) one.Way += pace * dt / WalkSeconds;
                if (one.Way <= 0f && _won || one.Way >= 1f) continue;
                _all[stay++] = one;
            }
            Count = stay;
        }

        /// <summary>How one of them looks now. False = it still hangs on the tree.</summary>
        /// <param name="hill">Tonight's.</param>
        /// <param name="hookX">Its place on the tree: where its feet hang, and how big it is there.</param>
        /// <param name="fromSize">Its size at the tree's foot, and <paramref name="toSize"/> at the barn: points to a unit of its drawing.</param>
        public bool Place(int i, in HillLayout hill, float hookX, float hookY, float hookSize, float fromSize, float toSize, out Look look)
        {
            var one = _all[i];
            look = default;
            if (one.Age < 0f) return false;
            float way = Math.Max(0f, Math.Min(1f, one.Way));
            var (x, y) = hill.Path(way);
            float size = fromSize + (toSize - fromSize) * way;
            y += OnPath * size;
            look.Alpha = 1f;
            look.Step = 1;
            if (one.Age < DropSeconds)
            {
                float s = one.Age / DropSeconds;
                look.X = hookX;
                look.Y = hookY + (y - hookY) * s * s;
                look.Size = hookSize + (size - hookSize) * s;
                return true;
            }
            // From where it landed onto the path.
            float on = Math.Min(1f, way / 0.12f);
            on = on * on * (3f - 2f * on);
            if (_ended && _won) { look.Uphill = _over > 0.12f; look.Alpha = Math.Min(1f, way * 14f); }
            float p = _clock + one.Number * 1.3f, sway = (float)Math.Sin(p * 7f), swing = (float)Math.Sin(p * 6f);
            look.X = hookX + (x - hookX) * on;
            look.Y = y - Math.Abs(sway) * HopHeight * (_ended && !_won ? 3.5f : 1f) * size;
            look.Size = size;
            // y goes down in the picture, so to the left (downhill) is a turn above 0.
            look.Degrees = (-sway * 0.1f + 0.06f) * 57.29578f * (look.Uphill ? -1f : 1f);
            look.Step = swing < -0.35f ? 0 : swing > 0.35f ? 2 : 1;
            return true;
        }
    }
}
