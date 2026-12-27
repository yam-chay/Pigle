using System;
using System.Collections.Generic;
using static Piglings.Simulation.OakStage;

namespace Piglings.Presentation
{
    /// <summary>
    /// One player for all the oak's demos (#164): a little piece of the barn's wall, 320 × 240, with simple physics of its own. Every ability is shown
    /// twice: the same moment without it, then with it. An ability is a line in Scene (who climbs where, which throws) and, if it does something of its
    /// own, a few lines in Rule. Ported from the approved sketch (demo.js). Only what is drawn: nothing here touches the game. Engine-free.
    /// A new ability without a scene has no demo: only its name and its line.
    /// </summary>
    public sealed class OakDemo
    {
        private const float Fall = 430f, BotR = 19f;
        public const float Wide = 320f, High = 240f;
        private static readonly float[] PegX = { 70, 160, 250, 40, 120, 200, 280, 70, 160, 250, 40, 120, 200, 280, 70, 160, 250 },
                                        PegY = { 40, 40, 40, 66, 66, 66, 66, 120, 120, 120, 146, 146, 146, 146, 200, 200, 200 };
        private static readonly string[] Times = MakeTimes();
        private static string[] MakeTimes() { var all = new string[12]; for (int i = 0; i < all.Length; i++) all[i] = "×" + i; return all; }

        private static readonly OakTint Gold = new OakTint(0xffd45e), Ink = new OakTint(0x2a2233), Red = new OakTint(0xff7a5c), Pale = new OakTint(0xfff2c4),
            Fire = new OakTint(1f, 0.67f, 0.31f), Post = new OakTint(0x8e5a38), Leaf = new OakTint(0x8fc25f), Night = new OakTint(0.2f, 0.16f, 0.31f, 0.42f);

        private struct Peg { public OakPiece Look; public bool Special, Dim; public float X, Y, Since, Popped; }
        private sealed class Ball { public float X, Y, SpeedX, SpeedY, R, Mass, Turn, Spin, Age, Climb, Safe; public bool Bot, Fell, Gone, Gold, Bag, Free; }
        private struct Throw { public float At, X, Y, Seconds, R, Mass; public bool Gold; }
        private struct Flight { public OakPiece Look; public float ToX, ToY, T; public bool On; }
        private struct Mark { public string Says; public float X, Y, Size, Age; public OakTint Tint; public bool On; }
        private struct Boom { public float X, Y, R, At; }

        private string _id = "";
        private bool _with;
        private float _t, _length, _line;
        private int _fell, _thrown, _placed, _bounced;
        private readonly Peg[] _pegs = new Peg[PegX.Length];
        private readonly List<Ball> _bots = new List<Ball>(), _stones = new List<Ball>(), _spare = new List<Ball>();
        private readonly List<Throw> _throws = new List<Throw>();
        private readonly List<(float at, float x, float y, OakPiece look)> _puts = new List<(float, float, float, OakPiece)>();
        private readonly Flight[] _flights = new Flight[4];
        private readonly Mark[] _marks = new Mark[24];
        private readonly Boom[] _booms = new Boom[8];
        private readonly float[] _trace = new float[98 * 3];
        private int _nextMark, _nextBoom, _traceLength;
        // An ability's own moments: when each happened, below 0 = not yet.
        private float _first, _second, _third;

        public string Id => _id;
        public bool With => _with;
        /// <summary>It has been shown to its end.</summary>
        public bool Over => _t > _length;
        public float Time => _t;
        public static bool Has(string id) => Array.IndexOf(Known, id) >= 0;
        public static readonly string[] Known = { "goggles", "windup", "onemore", "bag", "wind", "peg2", "peg3", "grease", "thief", "slide" };
        /// <summary>For the checks: how many wolfbots were knocked off so far.</summary>
        public int Fell => _fell;

        // ---------- the scenes ----------

        public void Start(string id, bool with)
        {
            _id = id; _with = with;
            _t = 0f; _length = 3f; _line = 0f; _fell = _thrown = _placed = _bounced = _nextMark = _nextBoom = _traceLength = 0;
            _first = _second = _third = -1f;
            _spare.AddRange(_bots); _spare.AddRange(_stones);
            _bots.Clear(); _stones.Clear(); _throws.Clear(); _puts.Clear();
            for (int i = 0; i < _pegs.Length; i++) _pegs[i] = new Peg { Look = OakPiece.Peg_plain, X = PegX[i], Y = PegY[i], Since = -9f, Popped = -9f };
            for (int i = 0; i < _flights.Length; i++) _flights[i].On = false;
            for (int i = 0; i < _marks.Length; i++) _marks[i].On = false;
            for (int i = 0; i < _booms.Length; i++) _booms[i].At = -9f;
            Scene();
        }

        private void Scene()
        {
            switch (_id)
            {
                case "goggles":
                    Bots(60, 200, 254, 176);
                    Trace(_with ? 118f : 250f);
                    Stone(2f, _with ? 118f : 250f, 64f, 0.42f);
                    _length = _with ? 3.9f : 3.3f;
                    break;
                case "windup":
                    Bots(152, 84, 108, 128, 198, 126, 112, 186, 196, 190);
                    if (_with) Stone(1.3f, 156f, 84f, 0.4f, 25f, 9f); else Stone(0.7f, 152f, 84f, 0.4f);
                    _length = _with ? 3f : 2.3f;
                    break;
                case "onemore":
                    Bots(150, 76, 120, 124, 232, 150, 206, 192, 262, 200);
                    Stone(0.5f, 156f, 66f, 0.4f);
                    if (_with) Stone(1.05f, 226f, 138f, 0.36f, 12f, 5.5f, true);
                    _length = _with ? 3f : 2.4f;
                    break;
                case "bag":
                    Bots(84, 250, 160, 262, 236, 254);
                    foreach (var b in _bots) b.Climb = 58f;
                    if (_with) Special(160f, 120f, OakPiece.Peg_bomb);
                    Stone(1.7f, 160f, 116f, 0.4f);
                    _length = 3.2f;
                    break;
                case "wind":
                    Bots(160, 56, 130, 96, 180, 134, 140, 170, 206, 122, 294, 126, 252, 178);
                    Dim(Special(70f, 40f, OakPiece.Peg_bouncy)); Dim(Special(250f, 120f, OakPiece.Peg_bomb));
                    Dim(Special(120f, 146f, OakPiece.Peg_splitter)); Dim(Special(200f, 66f, OakPiece.Peg_gravity));
                    Stone(0.5f, 166f, 46f, 0.4f); Stone(1.9f, 250f, 112f, 0.4f);
                    _length = 3.3f;
                    break;
                case "peg2":
                    Bots(100, 180, 142, 184, 230, 152, 274, 150);
                    Bombs(_with ? 2 : 1, 120f, 146f, 250f, 120f);
                    break;
                case "peg3":
                    Bots(60, 154, 92, 160, 146, 180, 176, 184, 238, 156, 270, 160);
                    Bombs(_with ? 3 : 2, 70f, 120f, 160f, 146f, 250f, 120f);
                    break;
                case "grease":
                    _line = 90f;
                    Bots(70, 200, 120, 170, 170, 215, 220, 185, 262, 160);
                    Stone(2.2f, _with ? 164f : 210f, _with ? 74f : 60f, 0.45f, 11f, 5.5f);
                    _length = 3.7f;
                    break;
                case "thief":
                    Bots(90, 46, 230, 190);
                    _bots[0].Bag = true;
                    if (_with) Stone(0.8f, 184f, 40f, 0.5f);
                    _length = _with ? 3f : 3.9f;
                    break;
                case "slide":
                    _line = 104f;
                    Bots(166, 66, 86, 82, 240, 84, 118, 90, 56, 190, 270, 196);
                    Stone(0.7f, 162f, 54f, 0.45f);
                    _length = 2.7f;
                    break;
            }
        }

        // Pegs thrown first, then a stone on the first one, and they go one after the other.
        private void Bombs(int count, params float[] at)
        {
            for (int i = 0; i < count; i++) _puts.Add((0.3f + i * 0.4f, at[i * 2], at[i * 2 + 1], OakPiece.Peg_bomb));
            Stone(1.8f, at[0], at[1] - 10f, 0.4f);
            _length = 3.9f;
        }

        // What an ability does by itself.
        private void Rule()
        {
            switch (_id)
            {
                case "windup":
                    if (!_with) break;
                    foreach (var stone in _stones) Around(stone.X, stone.Y, 56f, 0.7f, stone.X);
                    break;
                case "bag": break;
                case "wind":
                    if (_t > 0.8f && _t < 1.5f)
                        foreach (var b in _bots) if (!b.Fell && b.X < 190f && b.Y < (_t - 0.8f) * 330f + 40f) Knock(b, b.X + 4f, 0f);
                    if (_with && _fell >= 4 && _first < 0f)
                    {
                        _first = _t;
                        for (int i = 0; i < _pegs.Length; i++) if (_pegs[i].Dim) { _pegs[i].Dim = false; _pegs[i].Since = _t; }
                    }
                    if (!_with && _fell > 5) Alone();
                    if (_t > 2.3f && _second < 0f) { _second = _t; if (_with) { Plain(250f, 120f); Blow(250f, 150f, 95f); } }
                    break;
                case "peg2": case "peg3":
                    if (_t < 2.22f || _third > 8f) break;
                    // From the left to the right.
                    if (_t < 2.22f + Math.Max(0f, _third + 1f) * 0.32f) break;
                    int next = -1;
                    for (int i = 0; i < _pegs.Length; i++) if (_pegs[i].Special && (next < 0 || _pegs[i].X < _pegs[next].X)) next = i;
                    if (next < 0) { _third = 9f; break; }
                    _third += 1f;
                    _pegs[next].Special = false; _pegs[next].Look = OakPiece.Peg_plain;
                    Blow(_pegs[next].X, _pegs[next].Y, 74f, 0.5f);
                    break;
                case "grease":
                    foreach (var b in _bots) if (!b.Fell) b.Climb = _with ? (b.Y > 80f + b.X % 3f * 5f ? 74f : 0f) : 44f + b.X % 7f * 12f;
                    if (_with && _fell > 0 && _t < 3.1f)
                        foreach (var b in _bots) if (!b.Fell && b.Y < 110f && _t > 2.75f + Math.Abs(b.X - 160f) * 0.0022f) Knock(b, 160f, 0f);
                    break;
                case "thief":
                    var thief = _bots[0];
                    if (thief.Fell) { if (_first < 0f) _first = _t; break; }
                    thief.X = 90f + _t * 74f;
                    thief.Climb = 0f;
                    if (thief.X > 336f && _second < 0f) { _second = _t; Say("-1", 270f, 60f, 34f, Red); }
                    break;
                case "slide":
                    if (_with && _fell > 0 && _first < 0f) _first = _t;
                    if (_first < 0f || _t < _first + 0.2f || _second >= 0f) break;
                    _second = _t;
                    Star(158f, 88f, 60f);
                    for (int i = 1; i < 4; i++) Knock(_bots[i], 160f, 0f);
                    break;
            }
        }

        private void WasHit(Ball b)
        {
            if (_id == "windup" && !_with) b.SpeedX = 4f;
            if (_id == "slide" && _fell == 1) { b.SpeedX = 6f; b.Mass = 9f; b.SpeedY = -40f; }
        }

        private void PegHit(int peg)
        {
            if (_id != "bag" || !_pegs[peg].Special || _first >= 0f) return;
            _first = _t;
            Plain(160f, 120f);
            Blow(160f, 120f, 100f);
        }

        // ---------- small things for the scenes ----------

        private void Bots(params float[] at) { for (int i = 0; i < at.Length; i += 2) { var b = Make(at[i], at[i + 1], BotR, 1f); b.Bot = true; b.Climb = 6f; _bots.Add(b); } }
        private Ball Make(float x, float y, float r, float mass)
        {
            Ball b;
            if (_spare.Count > 0) { b = _spare[_spare.Count - 1]; _spare.RemoveAt(_spare.Count - 1); } else b = new Ball();
            b.X = x; b.Y = y; b.R = r; b.Mass = mass;
            b.SpeedX = b.SpeedY = b.Turn = b.Spin = b.Age = b.Climb = b.Safe = 0f;
            b.Bot = b.Fell = b.Gone = b.Gold = b.Bag = b.Free = false;
            return b;
        }
        private void Stone(float at, float x, float y, float seconds, float r = 9f, float mass = 3f, bool gold = false) =>
            _throws.Add(new Throw { At = at, X = x, Y = y, Seconds = seconds, R = r, Mass = mass, Gold = gold });
        private Ball Shoot(float x, float y, float seconds, float r, float mass)
        {
            var s = Make(160f, -14f, r, mass);
            s.SpeedX = (x - 160f) / seconds;
            s.SpeedY = (y + 14f - Fall * seconds * seconds / 2f) / seconds;
            return s;
        }
        private int PegAt(float x, float y)
        {
            int best = 0;
            for (int i = 1; i < _pegs.Length; i++) if (Far(_pegs[i].X - x, _pegs[i].Y - y) < Far(_pegs[best].X - x, _pegs[best].Y - y)) best = i;
            return best;
        }
        private int Special(float x, float y, OakPiece look) { int i = PegAt(x, y); _pegs[i].Special = true; _pegs[i].Look = look; _pegs[i].Since = _t; return i; }
        private void Plain(float x, float y) { int i = PegAt(x, y); _pegs[i].Special = _pegs[i].Dim = false; _pegs[i].Look = OakPiece.Peg_plain; }
        private void Dim(int peg) => _pegs[peg].Dim = true;
        private void Star(float x, float y, float size) => Add(new Mark { X = x, Y = y, Size = size, On = true });
        private void Say(string says, float x, float y, float size, OakTint tint) => Add(new Mark { Says = says, X = x, Y = y, Size = size, Tint = tint, On = true });
        private void Add(Mark mark) { _marks[_nextMark] = mark; _nextMark = (_nextMark + 1) % _marks.Length; }
        // Without the ability he falls alone.
        private void Alone() { foreach (var b in _bots) if (!b.Fell) b.Safe = 99f; }

        private bool Knock(Ball b, float fromX, float fromSpeed, float strong = 1f)
        {
            if (b.Fell || b.Gone || b.Safe > _t) return false;
            b.Fell = true;
            b.SpeedX = Clamp((b.X - fromX) * 6f + fromSpeed * 0.4f, -170f, 170f) * strong;
            b.SpeedY = -70f * strong;
            b.Spin = b.SpeedX * 0.05f + 3f;
            b.Age = 0f;
            _fell++;
            Star(b.X, b.Y, 24f);
            if (_fell > 1) Say(Times[Math.Min(_fell, Times.Length - 1)], b.X, b.Y - 24f, 26f, Gold);
            WasHit(b);
            return true;
        }
        private void Around(float x, float y, float reach, float strong, float fromX) { foreach (var b in _bots) if (!b.Fell && Far(b.X - x, b.Y - y) < reach) Knock(b, fromX, 0f, strong); }
        private void Blow(float x, float y, float r, float strong = 1.2f)
        {
            _booms[_nextBoom] = new Boom { X = x, Y = y, R = r, At = _t };
            _nextBoom = (_nextBoom + 1) % _booms.Length;
            Star(x, y, r * 0.8f);
            Around(x, y, r, strong, x);
        }

        // The aim line: the same stone, thrown ahead of time through an empty wall.
        private void Trace(float toX)
        {
            var s = Shoot(toX, 64f, 0.42f, 9f, 3f);
            s.Free = true;
            _bounced = 0;
            for (int i = 0; i < 98 && s.Y < 290f && s.X < 340f; i++)
            {
                MoveBall(s, 1f / 60f, false);
                if (!_with && _bounced > 0) break;
                _trace[_traceLength * 3] = s.X; _trace[_traceLength * 3 + 1] = s.Y; _trace[_traceLength * 3 + 2] = _bounced;
                _traceLength++;
            }
            _bounced = 0;
            _spare.Add(s);
        }

        // ---------- a step ----------

        public void Step(float dt)
        {
            _t += dt;
            while (_thrown < _throws.Count && _t >= _throws[_thrown].At)
            {
                var one = _throws[_thrown++];
                var s = Shoot(one.X, one.Y, one.Seconds, one.R, one.Mass);
                s.Gold = one.Gold; s.Free = _traceLength > 0;
                _stones.Add(s);
            }
            while (_placed < _puts.Count && _t >= _puts[_placed].at)
            {
                var put = _puts[_placed];
                _flights[_placed++ % _flights.Length] = new Flight { Look = put.look, ToX = put.x, ToY = put.y, On = true };
            }
            for (int i = 0; i < _flights.Length; i++)
            {
                if (!_flights[i].On) continue;
                _flights[i].T += dt / 0.55f;
                if (_flights[i].T < 1f) continue;
                _flights[i].On = false;
                Special(_flights[i].ToX, _flights[i].ToY, _flights[i].Look);
                Star(_flights[i].ToX, _flights[i].ToY, 26f);
            }
            Rule();
            foreach (var b in _bots) if (!b.Fell && !b.Gone) b.Y -= b.Climb * dt;
            for (int i = 0; i < _stones.Count; i++) MoveBall(_stones[i], dt, true);
            for (int i = 0; i < _bots.Count; i++) if (_bots[i].Fell && !_bots[i].Gone) MoveBall(_bots[i], dt, true);
            for (int i = _stones.Count - 1; i >= 0; i--) if (_stones[i].Y >= 290f || _stones[i].X >= 340f) { _spare.Add(_stones[i]); _stones.RemoveAt(i); }
            foreach (var b in _bots) if (b.Fell && b.Y > 290f) b.Gone = true;
            for (int i = 0; i < _marks.Length; i++) if (_marks[i].On && (_marks[i].Age += dt) >= (_marks[i].Says == null ? 0.22f : 0.8f)) _marks[i].On = false;
        }

        private void MoveBall(Ball q, float dt, bool hits)
        {
            q.SpeedY += Fall * dt;
            q.X += q.SpeedX * dt; q.Y += q.SpeedY * dt;
            q.Turn += (q.Bot ? q.Spin : q.SpeedX * 0.04f) * dt;
            q.Age += dt;
            if (Math.Abs(q.X - 160f) > 148f - q.R) { q.X = 160f + Math.Sign(q.X - 160f) * (148f - q.R); q.SpeedX *= -0.5f; }
            for (int i = 0; i < _pegs.Length; i++)
            {
                var p = _pegs[i];
                // A stone passes the plain pegs until it has hit something, so it gets where the scene sends it.
                if (!p.Special && (!q.Bot && !q.Free || q.Bot && (p.X < 60f || p.X > 260f) || q.Mass > 5f)) continue;
                if (q.Age <= 0.05f || q.Bot && q.Age < 0.16f) continue;
                float reach = q.R * 0.8f + (p.Special ? 12f : 6f), dx = q.X - p.X, dy = q.Y - p.Y, far = Far(dx, dy);
                if (far >= reach || far <= 0f) continue;
                float into = (q.SpeedX * dx + q.SpeedY * dy) / far;
                q.X = p.X + dx / far * reach; q.Y = p.Y + dy / far * reach;
                if (into >= 0f) continue;
                float bounce = p.Look == OakPiece.Peg_bouncy ? 1f : 0.45f;
                q.SpeedX -= (1f + bounce) * into * dx / far; q.SpeedY -= (1f + bounce) * into * dy / far;
                _bounced++;
                if (p.Special && !p.Dim && hits) { _pegs[i].Popped = _t; PegHit(i); }
            }
            if (!hits) return;
            for (int i = 0; i < _bots.Count; i++)
            {
                var b = _bots[i];
                if (b == q || b.Fell || b.Gone || Far(b.X - q.X, b.Y - q.Y) >= q.R + b.R * 0.9f) continue;
                q.Free = true;
                bool ok = Knock(b, q.X, q.SpeedX);
                if (q.Mass >= 5f) continue;
                q.SpeedX *= 0.6f; q.SpeedY *= 0.4f;
                if (!ok) { q.SpeedY = -90f; q.SpeedX = -90f; }
            }
        }

        // ---------- the picture ----------

        /// <summary>The wall by its bottom's middle. <paramref name="rim"/>: the frame's colour.</summary>
        public void Draw(OakBrush b, float x, float bottom, float wide, OakTint rim)
        {
            float k = wide / Wide, left = x - wide / 2f, top = bottom - High * k;
            b.At(left, top, k);
            foreach (float post in Posts) { b.Flat(post, 250f, 26f, 32f, Ink); b.Flat(post, 249f, 18f, 24f, Post); }
            b.Flat(160f, 120f, 347f, 267f, Ink);
            b.Flat(160f, 120f, 336f, 256f, rim);
            b.Box(OakPiece.Wall, 160f, 120f, 320f, 240f, 0f, OakTint.White);

            b.Paint.OnWall(true);
            if (_line > 0f)
            {
                b.Flat(160f, _line / 2f, 320f, _line, Gold.Clear(0.16f));
                b.Flat(160f, _line, 312f, 11f, Ink);
                b.Flat(160f, _line, 312f, 5f, Gold);
            }
            for (int i = 0; i < _pegs.Length; i++)
            {
                var p = _pegs[i];
                float in_ = Clamp((_t - p.Since) * 4f), size = (p.Special ? 40f * (0.6f + 0.4f * Back(in_)) : 21f) * (_t - p.Popped < 0.2f ? 1.25f : 1f);
                if (p.Special && in_ < 1f) b.Glow(p.X, p.Y, 46f, Pale.Clear(1f - in_));
                b.Box(p.Look, p.X, p.Y, size * 1.1f, size * 1.1f, 0f, OakTint.White.Clear(p.Dim ? 0.38f : 1f));
            }
            if (_traceLength > 0 && _t < 2f)
            {
                int n = (int)(Clamp((_t - 0.3f) / 1.2f) * _traceLength);
                for (int i = 2; i < n; i += 3)
                {
                    bool after = _trace[i * 3 + 2] > 0f;
                    b.Disc(_trace[i * 3], _trace[i * 3 + 1], after ? 6.5f : 4.6f, Ink);
                    b.Disc(_trace[i * 3], _trace[i * 3 + 1], after ? 4.6f : 3.2f, after ? Gold : OakTint.White);
                }
            }
            foreach (var bot in _bots)
            {
                if (bot.Gone) continue;
                if (bot.Fell) b.Put(OakPiece.Bot_ball, bot.X, bot.Y, bot.R / BotR, bot.Turn);
                else b.Put(Sin((_t + bot.X * 0.1f) * 6f) > 0f || bot.Climb <= 0f && !bot.Bag ? OakPiece.Bot_a : OakPiece.Bot_b, bot.X, bot.Y, 1f, Sin(_t * 3f + bot.X) * 0.04f);
                if (bot.Bag && !bot.Fell) Stone(b, bot.X, bot.Y - 32f, 10f, 0f);
            }
            foreach (var s in _stones)
            {
                if (s.Gold || s.Mass > 5f) b.Glow(s.X, s.Y, s.R * 3.4f, Gold.Clear(0.6f));
                Stone(b, s.X, s.Y, s.R, s.Turn);
            }
            foreach (var f in _flights) if (f.On) b.Box(f.Look, Mix(160f, f.ToX, f.T), Mix(-30f, f.ToY, f.T), 48f, 48f, 0f, OakTint.White);
            foreach (var boom in _booms) if (_t < boom.At + 0.5f) b.Glow(boom.X, boom.Y, boom.R * 1.3f, Fire.Clear(1f - (_t - boom.At) * 2f));
            DrawOwn(b);
            if (!_with) b.Flat(160f, 120f, 320f, 240f, Night);
            foreach (var m in _marks) if (m.On && m.Says == null) b.Put(OakPiece.Star, m.X, m.Y, m.Size * (0.8f + m.Age * 2.4f) / 30f, 0.2f, Pale);
            b.Paint.OnWall(false);
            foreach (var m in _marks) if (m.On && m.Says != null) b.Say(m.Says, Clamp(m.X, 30f, 290f), Math.Max(24f, m.Y - m.Age * 26f), m.Size, m.Tint.Clear(Clamp((0.8f - m.Age) * 4f)));
            b.Home();
        }
        private static readonly float[] Posts = { 49f, 273f };

        private static void Stone(OakBrush b, float x, float y, float r, float turn) => b.Put(OakPiece.Stone, x, y, r / 18.7f, turn);

        private void DrawOwn(OakBrush b)
        {
            switch (_id)
            {
                case "windup" when _with && _t < 1.3f:
                    float up = Clamp(_t / 1.1f);
                    b.Glow(160f, 26f, 20f + 60f * up, Gold.Clear(up));
                    Stone(b, 160f, 26f, Mix(9f, 25f, up), 0f);
                    break;
                case "grease" when _with:
                    for (int i = 0; i < 9; i++)
                    {
                        float x = 24f + i * 34f, y = (_t * 22f + i * 31f) % 78f;
                        b.Box(OakPiece.Leaf_bit, x, y, 30f, 24f, 1.57f, Ink);
                        b.Box(OakPiece.Leaf_bit, x, y, 22f, 16f, 1.57f, Leaf);
                    }
                    break;
                case "thief" when _first >= 0f:
                    float back = Ease((_t - _first) * 1.4f), sx = Mix(178f, 160f, back), sy = Mix(46f, 20f, back) - Sin(back * 3.1f) * 14f;
                    b.Glow(sx, sy, 46f, Gold.Clear(0.7f));
                    Stone(b, sx, sy, 11f, 0f);
                    if (back >= 1f) b.Say("+1", 200f, 26f, 34f, Gold);
                    break;
            }
        }
    }
}
