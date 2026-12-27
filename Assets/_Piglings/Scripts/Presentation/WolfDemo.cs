using System;
using System.Collections.Generic;
using static Piglings.Simulation.OakStage;

namespace Piglings.Presentation
{
    /// <summary>
    /// What a kind on the wolf's tree does (#164), on the oak's little wall (OakDemo, 320 × 240, y down): knocked off, with what he gives at this level, or
    /// left to climb. A picture of the promise, not the game's physics. A kind it doesn't know falls and climbs like the plain one. Engine-free.
    /// </summary>
    public sealed class WolfDemo
    {
        private const float Fall = 430f, BotR = 19f, HitAt = 0.8f;
        private static readonly OakTint Ink = new OakTint(0x2a2233), Post = new OakTint(0x8a5a3c), Pale = new OakTint(0xfff2c4), Fire = new OakTint(0xffa53d);
        private static readonly float[] PegX = { 70, 160, 250, 40, 120, 200, 280, 70, 160, 250, 40, 120, 200, 280 }, PegY = { 40, 40, 40, 92, 92, 92, 92, 144, 144, 144, 200, 200, 200, 200 };
        // PATHFINDER's special pegs as he falls, and his way around one as he climbs.
        private static readonly float[] BombX = { 92f, 214f, 120f }, BombY = { 136f, 148f, 200f }, WayX = { 160f, 104f, 100f, 150f, 160f }, WayY = { 212f, 170f, 112f, 66f, 26f };

        private sealed class Ball { public float X, Y, SpeedX, SpeedY, R, Turn; public bool Fell; }
        private struct Mark { public float X, Y, Size, At; public bool Boom; }

        private readonly List<Ball> _bots = new List<Ball>(), _spare = new List<Ball>();
        private readonly Mark[] _marks = new Mark[16];
        private Ball _he;
        private string _id = "";
        private int _level, _fell, _mark, _bounces, _bombs, _stones, _way;
        private bool _climbs;
        private float _t, _length, _hopTo, _hopFrom, _hopAt, _slipLeft, _stoneX, _stoneY;

        public bool Over => _t > _length;
        public float Time => _t;
        /// <summary>For the checks: how many fell, he too; and how high he came.</summary>
        public int Fell => _fell;
        public float HisY => _he?.Y ?? 0f;

        public void Start(string id, int level, bool climbs)
        {
            _id = id; _level = Math.Max(1, level); _climbs = climbs;
            _t = 0f; _length = climbs ? 3.6f : 3.4f;
            _fell = _mark = _bounces = _bombs = _stones = _way = 0;
            _hopAt = -9f; _slipLeft = 0f;
            for (int i = 0; i < _marks.Length; i++) _marks[i].At = -9f;
            _spare.AddRange(_bots); _bots.Clear();
            if (climbs) { _he = Put(160f, 212f); Put(52f, 196f); Put(270f, 176f); }
            else { _he = Put(160f, 58f); Put(156f, 122f); Put(168f, 184f); Put(104f, 158f); Put(218f, 164f); Put(262f, 92f); Put(50f, 96f); }
            _hopFrom = _hopTo = _he.X;
        }

        private Ball Put(float x, float y)
        {
            Ball b;
            if (_spare.Count > 0) { b = _spare[_spare.Count - 1]; _spare.RemoveAt(_spare.Count - 1); } else b = new Ball();
            b.X = x; b.Y = y; b.SpeedX = b.SpeedY = b.Turn = 0f; b.R = BotR; b.Fell = false;
            _bots.Add(b);
            return b;
        }

        public void Step(float dt)
        {
            if (_he == null) return;
            float was = _t;
            _t += dt;
            foreach (var b in _bots)
            {
                if (!b.Fell) { if (b != _he) b.Y -= 5f * dt; continue; }
                b.SpeedY += (b == _he && Swings ? 90f : Fall) * dt;
                b.X += b.SpeedX * dt; b.Y += b.SpeedY * dt; b.Turn += b.SpeedX * dt * 0.05f;
                if (b.X < 16f && b.SpeedX < 0f || b.X > 304f && b.SpeedX > 0f) b.SpeedX *= -0.7f;
            }
            if (_climbs) Climb(dt, was); else Knocked(was);
        }

        // ---------- knocked off ----------

        private bool Swings => _id == "wolfbot_dodger" && _level > 1 && _t < HitAt + (_level > 2 ? 1.1f : 0.75f);
        private bool Heavy => (_id == "wolfbot_basic" && _level > 1) || Swings;

        private void Knocked(float was)
        {
            if (was < HitAt && _t >= HitAt)
            {
                Star(_he.X + 8f, _he.Y - 10f, 26f);
                Knock(_he, 0f, 20f);
                if (_level > 1) switch (_id)
                {
                    case "wolfbot_basic": if (_level > 2) _he.R = 44f; break;
                    case "wolfbot_jumper": if (_level > 2) _he.SpeedY = -190f; break;
                    case "wolfbot_dodger": _he.SpeedX = _level > 2 ? -330f : 170f; _he.SpeedY = 30f; break;
                    case "wolfbot_pathfinder": Toward(BombX[0], BombY[0]); break;
                }
            }
            if (!_he.Fell) return;
            foreach (var b in _bots)
            {
                if (b.Fell || Far(b.X - _he.X, b.Y - _he.Y) > _he.R + BotR) continue;
                if (_fell > 1 && !Heavy && !Springs) break;      // a plain one hits one and is out of the way
                float side = b.X >= _he.X ? 1f : -1f;
                Star((b.X + _he.X) / 2f, (b.Y + _he.Y) / 2f, 18f);
                Knock(b, side * 60f, 10f);
                if (Heavy) continue;
                if (Springs) { Bounce(); continue; }
                _he.SpeedY = Math.Min(_he.SpeedY, 0f) - 60f; _he.SpeedX = -side * 130f;
            }
            if (Springs && _he.SpeedY > 0f && _he.Y > 210f) Bounce();
            if (_id == "wolfbot_pathfinder" && _bombs < Bombs && Far(_he.X - BombX[_bombs], _he.Y - BombY[_bombs]) < 24f)
            {
                float x = BombX[_bombs], y = BombY[_bombs];
                _marks[_mark = (_mark + 1) % _marks.Length] = new Mark { X = x, Y = y, Size = 74f, At = _t, Boom = true };
                foreach (var b in _bots) if (!b.Fell && Far(b.X - x, b.Y - y) < 74f) Knock(b, (b.X - x) * 2f, -80f);
                _bombs++;
                if (_bombs < Bombs) Toward(BombX[_bombs], BombY[_bombs]);
            }
        }

        private bool Springs => _id == "wolfbot_jumper" && _level > 1;
        // Each bounce goes to the nearest one who still climbs. The last level has more of them.
        private void Bounce()
        {
            if (_bounces >= _level + 1) return;
            Ball to = null;
            foreach (var b in _bots) if (!b.Fell && (to == null || Far(b.X - _he.X, b.Y - _he.Y) < Far(to.X - _he.X, to.Y - _he.Y))) to = b;
            _bounces++;
            const float seconds = 0.55f;
            if (to != null) { _he.SpeedX = (to.X - _he.X) / seconds; _he.SpeedY = (to.Y - _he.Y) / seconds - Fall * seconds / 2f; }
            else _he.SpeedY = -150f;
            Star(_he.X, _he.Y + 16f, 12f);
        }

        private int Bombs => _id != "wolfbot_pathfinder" || _level < 2 ? 0 : _level > 2 ? 3 : 1;
        private void Toward(float x, float y) { const float seconds = 0.45f; _he.SpeedX = (x - _he.X) / seconds; _he.SpeedY = (y - _he.Y) / seconds - Fall * seconds / 2f; }
        private void Knock(Ball b, float speedX, float speedY) { b.Fell = true; b.SpeedX = speedX; b.SpeedY = speedY; _fell++; }
        private void Star(float x, float y, float size) => _marks[_mark = (_mark + 1) % _marks.Length] = new Mark { X = x, Y = y, Size = size, At = _t };

        // ---------- left to climb ----------

        private float StoneAt(int i) => _id == "wolfbot_plungers" ? 0.9f + i * 1.5f : 1f + i * 0.75f;
        private int Stones => !_climbs ? 1 : _id == "wolfbot_plungers" ? 2 : _id == "wolfbot_dodger" ? _level > 2 ? 2 : 1 : 0;

        private void Climb(float dt, float was)
        {
            if (_he.Fell) return;
            float speed = 40f;
            switch (_id)
            {
                case "wolfbot_jumper":
                {
                    const float beat = 1.05f;
                    float part = _t % beat;
                    speed = part < 0.68f ? 0f : (30f + 16f * _level) / (beat - 0.68f);
                    break;
                }
                case "wolfbot_dodger":
                {
                    float since = _t - _hopAt;
                    if (since < 0.28f) { _he.X = Mix(_hopFrom, _hopTo, Ease(since / 0.28f)); speed = 60f; }
                    else { if (_hopAt > 0f) _he.X = _hopTo; speed = _hopAt > 0f && since < (_level > 1 ? 0.5f : 1.2f) ? 0f : 32f; }
                    break;
                }
                case "wolfbot_plungers":
                    speed = 34f;
                    if (_slipLeft > 0f) { float slip = Math.Min(_slipLeft, 130f * dt); _slipLeft -= slip; _he.Y += slip; speed = 0f; }
                    break;
                case "wolfbot_pathfinder":
                {
                    float rest = _level > 2 ? 0.08f : _level > 1 ? 0.3f : 0.55f, one = 0.26f + rest;
                    _way = Math.Min((int)(_t / one), WayX.Length - 2);
                    float t = Ease((_t - _way * one - rest) / 0.26f);
                    _he.X = Mix(WayX[_way], WayX[_way + 1], t); _he.Y = Mix(WayY[_way], WayY[_way + 1], t);
                    return;
                }
                default: speed = 28f + 13f * _level; break;
            }
            _he.Y = Math.Max(-30f, _he.Y - speed * dt);
            for (int i = _stones; i < Stones; i++)
            {
                // The stone goes to where he is a moment before it lands.
                if (_t < StoneAt(i) - 0.3f) { _stoneX = _he.X; _stoneY = _he.Y - 6f; }
                bool dodges = _id == "wolfbot_dodger";
                float at = StoneAt(i) - (dodges ? 0.14f : 0f);
                if (was >= at || _t < at) break;
                _stones = i + 1;
                if (dodges) { _hopFrom = _he.X; _hopTo = i % 2 == 0 ? _he.X + 72f : _he.X - 72f; _hopAt = _t; }
                else
                {
                    Star(_he.X + 6f, _he.Y - 12f, 24f);
                    if (i == 0) _slipLeft = _level > 2 ? 0f : _level > 1 ? 12f : 40f; else Knock(_he, 30f, 0f);
                }
                break;
            }
        }

        // ---------- the picture ----------

        /// <param name="he">His own picture; the others are plain ones.</param>
        public void Draw(OakBrush b, float x, float bottom, float wide, OakTint rim, Action<float, float, float, float> he)
        {
            float k = wide / OakDemo.Wide, left = x - wide / 2f, top = bottom - OakDemo.High * k;
            b.At(left, top, k);
            for (int i = 0; i < 2; i++) { float post = i == 0 ? 49f : 273f; b.Flat(post, 250f, 26f, 32f, Ink); b.Flat(post, 249f, 18f, 24f, Post); }
            b.Flat(160f, 120f, 347f, 267f, Ink);
            b.Flat(160f, 120f, 336f, 256f, rim);
            b.Box(OakPiece.Wall, 160f, 120f, 320f, 240f, 0f, OakTint.White);

            b.Paint.OnWall(true);
            for (int i = 0; i < PegX.Length; i++) b.Box(OakPiece.Peg_plain, PegX[i], PegY[i], 23f, 23f, 0f, OakTint.White);
            for (int i = _bombs; i < Bombs && !_climbs; i++) b.Box(OakPiece.Peg_bomb, BombX[i], BombY[i], 44f, 44f, 0f, OakTint.White);
            if (_climbs && _id == "wolfbot_pathfinder") b.Box(OakPiece.Peg_bomb, 172f, 122f, 44f, 44f, 0f, OakTint.White);
            if (!_climbs && _id == "wolfbot_plungers" && _t > HitAt + 0.2f)
                for (int i = 1; i < _level; i++)
                {
                    float in_ = Clamp((_t - HitAt - 0.05f - i * 0.15f) * 4f), px = i == 1 ? 160f : 214f, py = i == 1 ? 58f : 78f;
                    if (in_ < 1f) b.Glow(px, py, 46f, Pale.Clear(1f - in_));
                    b.Box(OakPiece.Peg_bouncy, px, py, 44f * Back(in_), 44f * Back(in_), 0f, OakTint.White);
                }
            foreach (var bot in _bots)
            {
                if (bot.Y > 300f) continue;
                if (bot == _he && !bot.Fell)
                {
                    float lean = _id == "wolfbot_dodger" && _climbs ? _hopAt > 0f && _t - _hopAt > 0.28f && _t - _hopAt < 1f ? Sin(_t * 14f) * 0.25f : 0.16f : Sin(_t * 5f) * 0.05f;
                    b.Glow(bot.X, bot.Y, 40f, Pale.Clear(0.55f));
                    he(left + bot.X * k, top + bot.Y * k, k * 0.92f, lean);
                }
                else if (bot.Fell)
                {
                    if (bot == _he) b.Glow(bot.X, bot.Y, bot.R * 1.9f, Pale.Clear(0.6f));
                    b.Put(OakPiece.Bot_ball, bot.X, bot.Y, bot.R / BotR, bot.Turn);
                }
                else b.Put(Sin((_t + bot.X * 0.1f) * 6f) > 0f ? OakPiece.Bot_a : OakPiece.Bot_b, bot.X, bot.Y, 0.9f, Sin(_t * 3f + bot.X) * 0.04f);
            }
            DrawStone(b);
            foreach (var m in _marks)
            {
                float age = _t - m.At;
                if (age < 0f || age > 0.45f) continue;
                if (m.Boom) b.Glow(m.X, m.Y, m.Size * 1.3f, Fire.Clear(1f - age / 0.45f));
                else if (age < 0.25f) b.Put(OakPiece.Star, m.X, m.Y, m.Size * (0.8f + age * 2.4f) / 30f, 0.2f, Pale);
            }
            b.Paint.OnWall(false);
            b.Home();
        }

        // It comes from over the wall. Past somebody who leapt away it goes on.
        private void DrawStone(OakBrush b)
        {
            if (_he == null) return;
            for (int i = 0; i < Stones; i++)
            {
                float at = _climbs ? StoneAt(i) : HitAt, u = (_t - at) / 0.32f + 1f;
                if (u < 0f || u > (_climbs && _id == "wolfbot_dodger" ? 1.6f : 1f)) continue;
                float toX = _climbs ? _stoneX : 166f, toY = _climbs ? _stoneY : 44f;
                b.Put(OakPiece.Stone, Mix(toX + 90f, toX, u), Mix(-30f, toY, u), 0.5f, _t * 6f);
            }
        }
    }
}
