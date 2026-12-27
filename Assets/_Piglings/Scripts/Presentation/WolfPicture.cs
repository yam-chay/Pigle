using System;
using System.Collections.Generic;
using Piglings.Meta;
using Piglings.Simulation;
using static Piglings.Simulation.OakStage;

namespace Piglings.Presentation
{
    /// <summary>What draws the wolf's tree: the oak's things, and a piece of its own sheet (WolfTreeSheet).</summary>
    public interface IWolfPaint : IOakPaint
    {
        void Piece(TowerPiece piece, float x, float y, float wide, float high, float turn, OakTint tint);
    }

    /// <summary>The words at the wolf's tree (UiTexts).</summary>
    public sealed class WolfWords
    {
        public string HintDrag = "DRAG ONE INTO THE TYRE", HintLook = "TOUCH A WOLFBOT", LetGo = "LET GO", LetGoHome = "LET GO TO SEND HIM HOME", Invite = "INVITE HIM", SendHome = "SEND HIM HOME",
                      Leads = "HE LEADS TONIGHT", NoGuests = "NO GUESTS TONIGHT", KnockHimOff = "KNOCK HIM OFF", LetHimClimb = "LET HIM CLIMB";
    }

    /// <summary>
    /// The wolf's tree's whole picture (#164), back to front, as the approved sketch has it (trees-07): the tower with an arm for each kind, the tyres in
    /// its middle, the wolf's head, who sits on it, and who is looked at with his demo and his levels. From far (the map) without words. Reads WolfPlay,
    /// draws through OakBrush and IWolfPaint. Engine-free.
    /// </summary>
    public sealed class WolfPicture
    {
        private static readonly OakTint Ink = new OakTint(0x2a2233), Gold = new OakTint(0xffd45e), Cream = new OakTint(0xf6ebdc), Pink = new OakTint(0xf7b9c0), Red = new OakTint(0xff7a5c), Green = new OakTint(0xa9dc7c),
            Lilac = new OakTint(0xbea0ff), Dusk = new OakTint(0x140c26), Lead = new OakTint(0xff6446), Shape = new OakTint(0x1b1430), Edge = new OakTint(0x5b4b80), Brass = new OakTint(0x8a6433), Hole = new OakTint(0x40365e), Faint = new OakTint(0xa79fc0),
            Sea = new OakTint(0x5fd0c0), Steel = new OakTint(0xa3afc4), GiveRim = new OakTint(0x7fb765), CostRim = new OakTint(0xcf5a4a), Brown = new OakTint(0x5a3530);
        private const float WordsX = WolfStage.DemoX, WordsWide = 300f;

        private readonly WolfPlay _play;
        private readonly OakBrush _b;
        private readonly IWolfPaint _paint;
        private readonly WolfWords _words;
        private readonly WolfDemo _demo = new WolfDemo();
        private readonly Dictionary<WolfSeat, TowerPiece> _look = new Dictionary<WolfSeat, TowerPiece>();
        private readonly Action<float, float, float, float> _drawHim;
        private int _taps = -1;
        private string _rowsOf;
        private readonly List<string> _rows = new List<string>();
        private readonly string[] _numbers = { "", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

        public WolfPicture(WolfPlay play, IWolfPaint paint, WolfWords words)
        {
            _play = play; _paint = paint; _words = words ?? new WolfWords();
            _b = new OakBrush { Paint = paint };
            // Three pieces a kind, in this order: Bot_, Lead_, Rim_. One without its own drawing looks like the plain one.
            foreach (var seat in play.Seats)
                _look[seat] = Enum.TryParse("Bot_" + seat.Kind.Id.Replace("wolfbot_", ""), out TowerPiece piece) ? piece : TowerPiece.Bot_basic;
            _drawHim = (x, y, size, turn) => { if (_play.Last != null) Put(_look[_play.Last], x, y, size, turn, OakTint.White); };
        }

        public void Step(float dt)
        {
            var seat = _play.Selected;
            if (seat == null) return;
            if (_taps != _play.DemoTaps) { _taps = _play.DemoTaps; _demo.Start(seat.Kind.Id, _play.Level, _play.Climbs); }
            _demo.Step(dt);
            if (!_demo.Over) return;
            // By itself it goes on: what he gives, what he costs, and again.
            _play.Climbs = !_play.Climbs;
            _demo.Start(seat.Kind.Id, _play.Level, _play.Climbs);
        }

        // A piece by the point it stands on or hangs from.
        private void Put(TowerPiece piece, float x, float y, float size, float turn, OakTint tint)
        {
            float a = tint.A * _b.Alpha;
            if (a <= 0.002f || size <= 0f) return;
            float mx = WolfTreeSheet.MiddleX(piece) * size, my = WolfTreeSheet.MiddleY(piece) * size, cos = Cos(turn), sin = Sin(turn);
            _paint.Piece(piece, x + mx * cos - my * sin, y + mx * sin + my * cos, WolfTreeSheet.WideOf(piece) * size, WolfTreeSheet.HighOf(piece) * size, turn, tint.Clear(_b.Alpha));
        }
        // On the tower, in the sketch's units from its foot.
        private void On(TowerPiece piece, float x, float y, float size = 1f, float turn = 0f) =>
            Put(piece, WolfStage.TreeX + x * WolfStage.Size, GroundY + y * WolfStage.Size, size * WolfStage.Size, turn, OakTint.White);

        /// <param name="there">0..1: it comes and goes with the map's sky.</param>
        public void Draw(float there)
        {
            float near = Ease(_play.Zoom), dim = _play.Dim;
            _b.Home();
            _b.Alpha = there;
            _b.Glow(WolfStage.TreeX, GroundY - 170f, 300f, Lilac.Clear(0.14f + 0.2f * _play.Lit));
            Tower();
            for (int i = _play.Tyres - 1; i >= 0; i--) Tyre(i);
            foreach (var seat in _play.Seats) if (WolfStage.Spots[seat.Spot].Place == "inside") On(TowerPiece.Cage_back, 0f, WolfStage.Spots[seat.Spot].Y);
            Head();
            foreach (var seat in _play.Seats)
            {
                if (seat != _play.Held && seat.Tyre < 0) Bot(seat, false);
                var spot = WolfStage.Spots[seat.Spot];
                if (spot.Place == "inside") On(TowerPiece.Cage_front, 0f, spot.Y);
                if (spot.Place == "side") On(TowerPiece.Seat_side, spot.X - Math.Sign(spot.X) * 15f, spot.Y + 28f);
            }
            foreach (var seat in _play.Seats) if (seat != _play.Held && seat.Tyre >= 0) InTyre(seat, false);

            if (dim > 0.01f)
            {
                _b.Flat(Width / 2f, Height / 2f, 2400f, 1500f, Dusk.Clear(0.68f * dim));
                if (_play.Selected != null) { if (_play.Selected.Tyre >= 0) { Tyre(_play.Selected.Tyre); InTyre(_play.Selected, true); } else Bot(_play.Selected, true); }
                _b.Alpha = there * Clamp(dim * 2f - 1f);
                if (_play.Last != null) Focus(_play.Last);
                _b.Alpha = there;
            }
            Ghost();
            if (_play.Held != null)
            {
                _b.Glow(_play.HeldX, _play.HeldY, 62f, Gold.Clear(0.5f));
                Look(_play.Held, _play.HeldX, _play.HeldY, WolfStage.Size * (_play.HotTyre >= 0 ? 1f : 1.16f), Sin(_play.Clock * 11f) * 0.08f, true);
            }
            Hints(there * Clamp(near * 8f - 7f));
            _b.Alpha = 1f;
        }

        // ---------- the tower ----------

        private void Tower()
        {
            foreach (var seat in _play.Seats) if (seat.Spot < 4) On(TowerPiece.Arm_low_left + seat.Spot, 0f, 0f);      // the four arms are in the hands' order
            On(TowerPiece.Tower, 0f, 0f);
            float turn = _play.Clock * 0.4f;
            On(TowerPiece.Gear_brass, 0f, -344f, 1f, turn);
            On(TowerPiece.Gear_steel, -30f, -354f, 1f, -turn);
            On(TowerPiece.Gear_rust, 31f, -355f, 1f, turn * 1.25f);
        }

        private void Head()
        {
            float y = WolfStage.HeadY + Sin(_play.Clock * 1.3f) * 1.5f, x = WolfStage.TreeX, eyes = 0.3f + 0.3f * Sin(_play.Clock * 2f) + 0.4f * _play.Lit;
            On(TowerPiece.Head, 0f, y);
            for (int side = -1; side <= 1; side += 2) _b.Glow(x + side * 25f * WolfStage.Size, GroundY + (y - 18f) * WolfStage.Size, 17f, Lead.Clear(eyes * 0.8f));
            foreach (var seat in _play.Seats) if (WolfStage.Spots[seat.Spot].Place == "head") On(TowerPiece.Seat_top, 0f, WolfStage.Spots[seat.Spot].Y + 31f);
        }

        // ---------- the tyres ----------

        private void Tyre(int i)
        {
            _play.TyreAt(i, out float x, out float y);
            float k = _play.TyreSize(i), beat = 0.5f + 0.5f * Sin(_play.Clock * 3f);
            bool hot = _play.Held != null && _play.HotTyre == i, free = _play.SitterOf(i) == null;
            if (hot || free) _b.Glow(x, y, 84f * WolfStage.Size * (hot ? 1.5f : 1.2f), Gold.Clear(hot ? 0.8f : 0.28f + 0.25f * beat));
            float fromX = WolfStage.TreeX, fromY = GroundY + WolfStage.ChainY * WolfStage.Size;
            if (i > 0) { _play.TyreAt(i - 1, out fromX, out fromY); fromY += 36f * _play.TyreSize(i - 1); }
            _b.Line(fromX, fromY, x, y - 34f * k, 8f, Ink);
            _b.Line(fromX, fromY, x, y - 34f * k, 3.4f, Steel);
            Put(hot ? TowerPiece.Tyre_gold : TowerPiece.Tyre, x, y, k, _play.Swing(i), OakTint.White);
            if (free) Put(TowerPiece.Tyre_dash, x, y, k, _play.Clock * 0.3f, OakTint.White.Clear(0.45f + 0.45f * beat));
        }

        // He sits in it: its near side is before him, and the green flag says he comes tonight.
        private void InTyre(WolfSeat seat, bool chosen)
        {
            _play.Spot(seat, out float x, out float y);
            float k = _play.TyreSize(seat.Tyre), turn = _play.Swing(seat.Tyre);
            Look(seat, x, y, seat.T < 1f ? WolfStage.Size : k * 0.92f, turn, chosen);
            if (seat.T < 1f) return;
            _play.TyreAt(seat.Tyre, out float tx, out float ty);
            Put(TowerPiece.Tyre_front, tx, ty, k, turn, OakTint.White);
            Put(TowerPiece.Flag, tx + 33f * k, ty + 8f * k, k * 0.85f, 0f, OakTint.White);
        }

        // ---------- the wolfbots ----------

        private void Bot(WolfSeat seat, bool chosen)
        {
            _play.Spot(seat, out float x, out float y);
            var spot = WolfStage.Spots[seat.Spot];
            float turn = spot.Place == "hand" && seat.Spot != 1 ? Sin(_play.Clock * 1.3f + x) * 0.06f : spot.Place == "side" ? Math.Sign(spot.X) * 0.12f : 0f;
            if (seat.NoFor < 0.5f) turn += Sin(seat.NoFor * 40f) * 0.2f * (1f - seat.NoFor * 2f);
            if (seat.Leads) _b.Glow(x, y, 62f * WolfStage.Size * 1.2f, Lead.Clear(0.8f));
            if (seat.Met) { Look(seat, x, y, WolfStage.Size, turn, chosen); return; }
            // Not met yet: his dark shape. The next one asks who he is.
            var rim = _look[seat] + 2;
            Put(rim, x, y, WolfStage.Size * 1.07f, turn, Edge);
            Put(rim, x, y, WolfStage.Size * 0.97f, turn, Shape);
            if (seat.Next) _b.Say("?", x, y + 1f, 26f, Cream);
        }

        private void Look(WolfSeat seat, float x, float y, float size, float turn, bool chosen)
        {
            var piece = _look[seat];
            if (chosen) Put(piece + 2, x, y, size, turn, Gold);
            Put(seat.Leads ? piece + 1 : piece, x, y, size, turn, OakTint.White);
        }

        // The move, by itself, until somebody is invited: a pale one goes from his place to the tyre.
        private void Ghost()
        {
            if (_play.Zoom < 1f || _play.Pressed || _play.Selected != null || _play.Guests > 0) return;
            int n = 0;
            foreach (var seat in _play.Seats) if (_play.CanTake(seat)) n++;
            if (n == 0) return;
            int which = (int)(_play.Clock / 3.2f) % n;
            WolfSeat who = null;
            foreach (var seat in _play.Seats) if (_play.CanTake(seat) && which-- == 0) { who = seat; break; }
            if (who == null || who.T < 1f) return;
            float v = _play.Clock % 3.2f, t = Ease((v - 0.3f) / 1.4f);
            _play.Spot(who, out float ax, out float ay);
            _play.TyreAt(0, out float bx, out float by);
            Put(_look[who], Mix(ax, bx, t), Mix(ay, by, t) - Sin(t * 3.14f) * 24f, WolfStage.Size, 0f, OakTint.White.Clear(0.6f * Clamp(v * 4f) * Clamp((2.3f - v) * 4f)));
        }

        // ---------- one kind is looked at: his demo, his line, his levels, one thing to do ----------

        private void Focus(WolfSeat seat)
        {
            var tree = _play.Tree;
            string id = seat.Kind.Id;
            bool climbs = _play.Climbs;
            float top = WolfStage.DemoBottom - WolfStage.DemoTall;
            _demo.Draw(_b, WolfStage.DemoX, WolfStage.DemoBottom, WolfStage.DemoWide, climbs ? CostRim : GiveRim, _drawHim);
            _b.Say(seat.Kind.Name, WolfStage.DemoX, top - 50f, 27f, Cream);
            string side = climbs ? _words.LetHimClimb : _words.KnockHimOff;
            _b.Say(side, WolfStage.DemoX, top - 21f, 23f, climbs ? Red : Green);

            // The levels: the one that is shown is gold, one he hasn't reached is dark. Under them, how far the next one is.
            int reached = tree.LevelOf(id), levels = Math.Min(seat.Kind.Levels.Count, 9);
            for (int level = 1; level <= levels; level++)
            {
                float y = WolfPlay.LampY(level);
                bool on = level == _play.Level, has = level <= reached;
                if (on) _b.Glow(WolfStage.LampX, y, 30f, Gold.Clear(0.6f));
                _b.Disc(WolfStage.LampX, y, WolfStage.LampR + 2.5f, Ink);
                _b.Disc(WolfStage.LampX, y, WolfStage.LampR, on ? Gold : has ? Brass : Hole);
                _b.Say(_numbers[level], WolfStage.LampX, y + 1f, 17f, on ? Brown : has ? Cream : Faint);
            }
            if (reached < levels)
            {
                float y0 = WolfPlay.LampY(levels) + 26f, high = 46f, full = high * tree.ProgressOf(id);
                _b.Flat(WolfStage.LampX, y0 + high / 2f, 13f, high + 5f, Ink);
                _b.Flat(WolfStage.LampX, y0 + high / 2f, 8f, high, Hole);
                if (full > 1f) _b.Flat(WolfStage.LampX, y0 + high - full / 2f, 8f, full, Sea);
            }

            string line = climbs ? tree.LetHimClimb(id, _play.Level) : tree.KnockHimOff(id, _play.Level);
            if (_rowsOf != line) { _rowsOf = line; Wrap(line); }
            for (int i = 0; i < _rows.Count; i++) _b.Say(_rows[i], WordsX, LineTop + i * LineStep, LineSize, Cream);
            // Always under two lines, so it never jumps as the two sides take turns.
            _play.ActY = LineTop + Math.Max(2, _rows.Count) * LineStep + 13f;
            string says = seat.Leads ? _words.Leads : _play.Tyres == 0 ? _words.NoGuests : seat.Tyre >= 0 ? _words.SendHome : _words.Invite;
            bool can = _play.CanTake(seat);
            _b.Say(says, WordsX, _play.ActY, Fit(says, ActSize, WordsWide - 16f) * (can ? 1f + 0.025f * Sin(_play.Clock * 4f) : 1f), seat.Leads ? Red : can ? Gold : Pink);
        }

        private void Hints(float there)
        {
            if (there < 0.02f) return;
            string says; var tint = Gold;
            if (_play.Held != null)
            {
                bool home = _play.Held.Tyre >= 0 && _play.HotTyre < 0, stays = _play.HotTyre >= 0;
                if (!home && !stays) return;
                says = home ? _words.LetGoHome : _words.LetGo; tint = home ? Pink : Green;
            }
            else
            {
                there *= Clamp(1f - _play.Dim * 3f);
                if (there < 0.02f || _play.Pressed) return;
                bool any = false;
                foreach (var seat in _play.Seats) any |= _play.CanTake(seat);
                says = any && _play.Guests == 0 ? _words.HintDrag : _words.HintLook;
            }
            _b.Say(says, WolfStage.TreeX, HintY, Fit(says, 25f, 340f), tint.Clear(there));
        }

        private float Fit(string says, float size, float room) { float wide = _b.Paint.WidthOf(says, size); return wide > room ? size * room / wide : size; }

        private void Wrap(string line)
        {
            _rows.Clear();
            string row = "";
            foreach (var part in (line ?? "").Split(' '))
            {
                string longer = row.Length == 0 ? part : row + " " + part;
                if (row.Length > 0 && _b.Paint.WidthOf(longer, LineSize) > WordsWide) { _rows.Add(row); row = part; } else row = longer;
            }
            if (row.Length > 0) _rows.Add(row);
        }
    }
}
