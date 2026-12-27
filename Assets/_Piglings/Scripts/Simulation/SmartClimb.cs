using System;

namespace Piglings.Simulation
{
    // Wolfbots that choose their way up (#173), without the engine, like WolfbotMoves: RobotController steps them, RobotGear draws the tell
    // from the same numbers, and CoreCheck runs them. Time stands still while the wall does.

    /// <summary>The wall's holds as a pathfinder sees them: where they are, and which have a special peg.</summary>
    public sealed class PegMap
    {
        // Up from where he rests: nearer than this is no step, farther he doesn't look. And how much a way to the side counts against up.
        private const float Nearest = 0.3f, Farthest = 1.7f, SideCounts = 1.2f;

        private float[] _x = new float[0], _y = new float[0];
        private bool[] _special = new bool[0];

        public int Count { get; private set; }
        public float X(int i) => _x[i];
        public float Y(int i) => _y[i];

        /// <summary>A new wall with this many holds. Set every one of them after it.</summary>
        public void Resize(int count)
        {
            Count = Math.Max(0, count);
            if (_x.Length >= Count) return;
            _x = new float[Count]; _y = new float[Count]; _special = new bool[Count];
        }

        public void Set(int i, float x, float y, bool special) { _x[i] = x; _y[i] = y; _special[i] = special; }

        /// <summary>The first special peg above him that is nearer than <paramref name="keep"/> to the straight way there. -1 = the way is clear.</summary>
        public int InTheWay(float fromX, float fromY, float toX, float toY, float keep)
        {
            float wayX = toX - fromX, wayY = toY - fromY, square = wayX * wayX + wayY * wayY;
            for (int i = 0; i < Count; i++)
            {
                if (!_special[i] || _y[i] <= fromY) continue;
                float along = square > 0f ? Math.Max(0f, Math.Min(1f, ((_x[i] - fromX) * wayX + (_y[i] - fromY) * wayY) / square)) : 0f;
                float dx = fromX + along * wayX - _x[i], dy = fromY + along * wayY - _y[i];
                if (dx * dx + dy * dy < keep * keep) return i;
            }
            return -1;
        }

        /// <summary>The hold he climbs to next, resting <paramref name="under"/> below it. -1 = none he would go to.</summary>
        /// <param name="shy">The special peg that kept him from the hold he would have liked best; -1 = none.</param>
        public int Next(float x, float y, float under, float keep, out int shy)
        {
            int best = -1;
            float least = float.MaxValue, liked = float.MaxValue;
            shy = -1;
            for (int i = 0; i < Count; i++)
            {
                float up = _y[i] - under - y;
                if (up <= Nearest || up >= Farthest) continue;
                float cost = up + SideCounts * Math.Abs(_x[i] - x);
                if (cost >= least) continue;
                int peg = InTheWay(x, y, _x[i], _y[i] - under, keep);
                if (peg < 0) { least = cost; best = i; }
                else if (cost < liked) { liked = cost; shy = peg; }
            }
            if (liked >= least) shy = -1;
            return best;
        }
    }

    /// <summary>
    /// The pathfinder: rests under a hold, chooses the next one (the tell), runs there. Over the whole way as fast as a plain wolfbot: what he
    /// wins by running he rests. With no way he would take he climbs straight up like a plain one until there is one.
    /// </summary>
    public sealed class PathClimb
    {
        private readonly float _run, _rest, _under, _keep;
        private int _to = -1;

        public PathClimb(float runSpeed, float restSeconds, float restsUnder, float keepsAway)
        {
            _run = Math.Max(0.1f, runSpeed);
            _rest = Math.Max(0.1f, restSeconds);   // never a run without its tell
            _under = Math.Max(0f, restsUnder);
            _keep = Math.Max(0f, keepsAway);
        }

        /// <summary>He knows where he goes next: To X, To Y.</summary>
        public bool HasWay => _to >= 0;
        public float ToX { get; private set; }
        public float ToY { get; private set; }
        /// <summary>Seconds until he runs. 0 = he runs (if he has a way).</summary>
        public float GoesIn { get; private set; }
        public bool Runs { get; private set; }

        /// <summary>The special peg that turned him away last, and how long ago (seconds).</summary>
        public float ShyX { get; private set; }
        public float ShyY { get; private set; }
        public float ShyFor { get; private set; } = float.MaxValue;
        private int _shy = -1;

        /// <summary>One step on, from where he is. <paramref name="climb"/> = a plain wolfbot's speed now. Gives how far he moves in this step.</summary>
        public void Step(float seconds, float x, float y, float climb, PegMap map, out float moveX, out float moveY)
        {
            moveX = moveY = 0f;
            if (ShyFor < float.MaxValue) ShyFor += seconds;
            if (_to < 0 && !Choose(x, y, climb, map)) { moveY = climb * seconds; return; }
            if (!Runs)
            {
                GoesIn = Math.Max(0f, GoesIn - seconds);
                if (GoesIn > 0f) return;
                // The player may have put a peg there while he rested: then he chooses again, and shows that one first too.
                if (map.InTheWay(x, y, ToX, ToY, _keep) >= 0) { _to = -1; return; }
                Runs = true;
            }
            float dx = ToX - x, dy = ToY - y, left = (float)Math.Sqrt(dx * dx + dy * dy), step = _run * seconds;
            if (left <= step) { moveX = dx; moveY = dy; _to = -1; Runs = false; return; }
            moveX = dx / left * step;
            moveY = dy / left * step;
        }

        private bool Choose(float x, float y, float climb, PegMap map)
        {
            Runs = false;
            _to = map.Next(x, y, _under, _keep, out int shy);
            // With no way he asks again at every step: the same peg counts once in a while, not all the time.
            if (shy >= 0 && (shy != _shy || ShyFor > 2f)) { _shy = shy; ShyFor = 0f; ShyX = map.X(shy); ShyY = map.Y(shy); }
            if (_to < 0) { GoesIn = 0f; return false; }
            ToX = map.X(_to);
            ToY = map.Y(_to) - _under;
            float dx = ToX - x, dy = ToY - y;
            GoesIn = Math.Max(_rest, dy / Math.Max(0.05f, climb) - (float)Math.Sqrt(dx * dx + dy * dy) / _run);
            return true;
        }
    }

    public enum DodgePart { Leans, Hops, OffBalance }

    /// <summary>
    /// The dodger: always leans to the side he will hop to. A stone that comes straight from the pig makes him hop once; then he is off balance,
    /// stands still and is easier to hit, and after it he leans the other way.
    /// </summary>
    public sealed class HopDodge
    {
        // How much a stone falls faster on the way to him, on average over what he sees (units a second).
        private const float FallsFaster = 1.5f;

        private readonly float _hop, _hopSeconds, _offBalance, _left, _right;
        private float _at;   // seconds into the part

        /// <param name="side">The side he leans to first: -1 left, 1 right.</param>
        /// <param name="left">He never hops past these two.</param>
        public HopDodge(int side, float x, float hop, float hopSeconds, float offBalanceSeconds, float left, float right)
        {
            _hop = Math.Max(0f, hop);
            _hopSeconds = Math.Max(0.02f, hopSeconds);
            _offBalance = Math.Max(0f, offBalanceSeconds);
            _left = left; _right = right;
            Side = side < 0 ? -1 : 1;
            MindTheWall(x);
        }

        /// <summary>The side he leans to, and hops to: -1 left, 1 right.</summary>
        public int Side { get; private set; }
        public DodgePart Part { get; private set; }
        /// <summary>Seconds he has been off balance, and is still going to be.</summary>
        public float OffFor => Part == DodgePart.OffBalance ? _at : 0f;
        public float OffLeft => Part == DodgePart.OffBalance ? Math.Max(0f, _offBalance - _at) : 0f;

        /// <summary>One step on. <paramref name="stone"/>: one comes straight at him. Returns how far he moves to the side in this step.</summary>
        public float Step(float seconds, float x, bool stone)
        {
            switch (Part)
            {
                case DodgePart.Leans:
                    if (stone) { Part = DodgePart.Hops; _at = 0f; }
                    return 0f;
                case DodgePart.Hops:
                    float from = _at;
                    _at += seconds;
                    if (_at > _hopSeconds - 0.001f) _at = _hopSeconds;   // no last step of nothing
                    float move = Side * _hop * (_at - from) / _hopSeconds;
                    if (_at >= _hopSeconds) { Part = DodgePart.OffBalance; _at = 0f; }
                    return move;
                default:
                    _at += seconds;
                    if (_at >= _offBalance) { Part = DodgePart.Leans; Side = -Side; MindTheWall(x); }
                    return 0f;
            }
        }

        private void MindTheWall(float x)
        {
            float to = x + Side * _hop;
            if (to < _left || to > _right) Side = -Side;
        }

        /// <summary>
        /// Will a stone that flies like this pass near him soon? <paramref name="toX"/>, <paramref name="toY"/>: from the stone to him.
        /// </summary>
        public static bool Comes(float toX, float toY, float speedX, float speedY, float seesSeconds, float near)
        {
            speedY -= FallsFaster;
            float square = speedX * speedX + speedY * speedY;
            if (square < 0.01f) return false;
            float when = (toX * speedX + toY * speedY) / square;   // when it is nearest to him
            if (when <= 0f || when > seesSeconds) return false;
            float dx = toX - speedX * when, dy = toY - speedY * when;
            return dx * dx + dy * dy < near * near;
        }
    }
}
