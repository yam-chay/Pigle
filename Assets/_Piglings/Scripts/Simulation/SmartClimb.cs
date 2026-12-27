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
        public bool IsSpecial(int i) => _special[i];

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

        // A hold beside him: this far to the side, and not much under or over him.
        private const float BesideNear = 0.4f, BesideFar = 1.3f, BesideUnder = 0.1f, BesideOver = 1.2f;

        /// <summary>The hold beside him he saves himself to, the far ones first, on <paramref name="side"/> if there is one. -1 = none.</summary>
        public int Beside(float x, float y, float under, float keep, int side)
        {
            int best = -1;
            float least = float.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                float up = _y[i] - under - y, dx = _x[i] - x, far = Math.Abs(dx);
                if (up < -BesideUnder || up > BesideOver || far < BesideNear || far > BesideFar) continue;
                float cost = 0.3f * up - far + (dx * side > 0f ? 0f : 1f);
                if (cost >= least || InTheWay(x, y, _x[i], _y[i] - under, keep) >= 0) continue;
                least = cost;
                best = i;
            }
            return best;
        }
    }

    /// <summary>
    /// The pathfinder: rests under a hold, chooses the next one (the tell), runs there. Over the whole way as fast as a plain wolfbot: what he
    /// wins by running he rests. With no way he would take he climbs straight up like a plain one until there is one.
    /// When a wolfbot falls at him while he rests he goes at once, to a hold beside him. A stone he never runs from: that is how to hit him.
    /// </summary>
    public sealed class PathClimb
    {
        private readonly float _run, _rest, _under, _keep, _startle;
        private int _to = -1;
        private bool _saves;    // on his way out from under a falling wolfbot
        private float _owed;    // the rest he cut short for it: he takes it at the next hold too, so saving himself costs him time on the wall

        public PathClimb(float runSpeed, float restSeconds, float restsUnder, float keepsAway, float startleSeconds)
        {
            _run = Math.Max(0.1f, runSpeed);
            _rest = Math.Max(0.1f, restSeconds);   // never a run without its tell
            _under = Math.Max(0f, restsUnder);
            _keep = Math.Max(0f, keepsAway);
            _startle = Math.Max(0.02f, startleSeconds);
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

        /// <summary>He rests, and isn't about to run anyway: a falling wolfbot would make him go.</summary>
        public bool CanSave => HasWay && !Runs && !_saves && GoesIn > _startle;

        /// <summary>A wolfbot falls at him: he shows a hold beside him, away from it, and runs there. With none he stays.</summary>
        /// <param name="side">The side away from it: -1 left, 1 right.</param>
        public void Save(float x, float y, int side, PegMap map)
        {
            if (!CanSave) return;
            int to = map.Beside(x, y, _under, _keep, side);
            if (to < 0) return;
            _saves = true;
            _owed = GoesIn - _startle;
            GoesIn = _startle;
            GoTo(to, map);
        }

        private void GoTo(int hold, PegMap map)
        {
            _to = hold;
            ToX = map.X(hold);
            ToY = map.Y(hold) - _under;
        }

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
            Runs = _saves = false;
            _to = map.Next(x, y, _under, _keep, out int shy);
            // With no way he asks again at every step: the same peg counts once in a while, not all the time.
            if (shy >= 0 && (shy != _shy || ShyFor > 2f)) { _shy = shy; ShyFor = 0f; ShyX = map.X(shy); ShyY = map.Y(shy); }
            if (_to < 0) { GoesIn = 0f; return false; }
            GoTo(_to, map);
            float dx = ToX - x, dy = ToY - y;
            GoesIn = Math.Max(_rest, _owed + dy / Math.Max(0.05f, climb) - (float)Math.Sqrt(dx * dx + dy * dy) / _run);
            _owed = 0f;
            return true;
        }
    }

    /// <summary>Where the others on the wall are, for one who looks for a free place. Filled again for each look; the arrays stay.</summary>
    public sealed class Crowd
    {
        // Somebody within these two is in the way there. Within Lane to the side and Above over it, he would fall on him.
        private const float Wide = 0.45f, High = 0.5f, Lane = 0.35f, Above = 1.7f;

        private float[] _x = new float[32], _y = new float[32];
        private int _count;

        public void Clear() => _count = 0;

        public void Add(float x, float y)
        {
            if (_count == _x.Length) { Array.Resize(ref _x, _count * 2); Array.Resize(ref _y, _count * 2); }
            _x[_count] = x; _y[_count++] = y;
        }

        /// <summary>How bad a place is: 0 = nobody there, and nobody right above it.</summary>
        public int At(float x, float y)
        {
            int bad = 0;
            for (int i = 0; i < _count; i++)
            {
                float side = Math.Abs(_x[i] - x), up = _y[i] - y;
                if (side < Wide && Math.Abs(up) < High) bad += 3;
                else if (side < Lane && up > 0f && up < Above) bad++;
            }
            return bad;
        }
    }

    public enum DodgePart { Leans, Crouches, Leaps, OffBalance }

    /// <summary>
    /// The dodger: always leans to the side he will leap to. A stone straight from the pig, or a wolfbot that falls at him, makes him crouch and
    /// leap far to that side, out of the way of everything that falls there: a short hop only landed him in the same bunch, and the chain went
    /// on through him. Then he is off balance, stands still and is easier to hit, and after it he leans the other way.
    /// </summary>
    public sealed class HopDodge
    {
        // How much a stone falls faster on the way to him, on average over what he sees (units a second).
        private const float FallsFaster = 1.5f;
        private const float Apart = 0.2f;   // he looks at places this far apart

        private readonly float _nearest, _farthest, _crouch, _leap, _offBalance, _left, _right;
        private readonly int _leaps;
        private int _leapt;   // since he was off balance
        private float _at;    // seconds into the part
        private float _far;   // how far this leap goes

        /// <param name="side">The side he leans to first: -1 left, 1 right.</param>
        /// <param name="nearest">A leap is at least this far, and at most <paramref name="farthest"/>.</param>
        /// <param name="left">He never leaps past these two.</param>
        /// <param name="leaps">How many leaps he has in him before he is off balance (his level on the wolf's tree, #164).</param>
        public HopDodge(int side, float x, float nearest, float farthest, float crouchSeconds, float leapSeconds, float offBalanceSeconds,
                        float left, float right, int leaps = 1)
        {
            _leaps = Math.Max(1, leaps);
            // Wherever he stands there must be room for the shortest leap on one side.
            _nearest = Math.Max(0f, Math.Min(nearest, (right - left) / 2f));
            _farthest = Math.Max(_nearest, farthest);
            _crouch = Math.Max(0f, crouchSeconds);
            _leap = Math.Max(0.02f, leapSeconds);
            _offBalance = Math.Max(0f, offBalanceSeconds);
            _left = left; _right = right;
            Side = side < 0 ? -1 : 1;
            MindTheWall(x);
        }

        /// <summary>The side he leans to, and leaps to: -1 left, 1 right.</summary>
        public int Side { get; private set; }
        public DodgePart Part { get; private set; }
        /// <summary>Seconds he has been off balance, and is still going to be.</summary>
        public float OffFor => Part == DodgePart.OffBalance ? _at : 0f;
        public float OffLeft => Part == DodgePart.OffBalance ? Math.Max(0f, _offBalance - _at) : 0f;

        /// <summary>Something comes at him: he crouches, for a leap to the farthest free place on his side. Only while he leans.</summary>
        public void Go(float x, float y, Crowd others)
        {
            if (Part != DodgePart.Leans) return;
            Part = DodgePart.Crouches;
            _at = 0f;
            float room = Side < 0 ? x - _left : _right - x;
            float farthest = Math.Min(_farthest, room);
            _far = Math.Max(0f, Math.Min(_nearest, room));
            int least = int.MaxValue;
            for (float far = farthest; far >= _nearest - 0.001f; far -= Apart)
            {
                int bad = others.At(x + Side * far, y);
                if (bad >= least) continue;
                least = bad;
                _far = far;
                if (bad == 0) break;
            }
        }

        /// <summary>One step on. Returns how far he moves to the side in it.</summary>
        public float Step(float seconds, float x)
        {
            if (Part == DodgePart.Leans) return 0f;
            float from = _at;
            _at += seconds;
            switch (Part)
            {
                case DodgePart.Crouches:
                    if (_at > _crouch - 0.001f) { Part = DodgePart.Leaps; _at = 0f; }
                    return 0f;
                case DodgePart.Leaps:
                    if (_at > _leap - 0.001f) _at = _leap;   // no last step of nothing
                    float move = Side * _far * (_at - from) / _leap;
                    if (_at < _leap) return move;
                    _at = 0f;
                    if (++_leapt < _leaps) { Part = DodgePart.Leans; MindTheWall(x + move); }   // on his feet at once, ready for the next
                    else { _leapt = 0; Part = DodgePart.OffBalance; }
                    return move;
                default:
                    if (_at >= _offBalance) { Part = DodgePart.Leans; Side = -Side; MindTheWall(x); }
                    return 0f;
            }
        }

        private void MindTheWall(float x)
        {
            float to = x + Side * _nearest;
            if (to < _left || to > _right) Side = -Side;
        }

        /// <summary>
        /// Will a stone (or a wolfbot) that flies like this pass near him soon? <paramref name="toX"/>, <paramref name="toY"/>: from it to him.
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
