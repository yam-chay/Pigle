using System;
using System.Collections.Generic;
using Piglings.Simulation;
using static Piglings.Simulation.OakStage;

namespace Piglings.Presentation
{
    /// <summary>The oak's few words, from UiTextsDefinition ({count} = a number). Each filled one is made once.</summary>
    public sealed class OakWords
    {
        public string Or = "OR", HintHang = "HANG AN APPLE", HintLook = "TOUCH A FLOWER", HintPull = "PULL AN APPLE OFF", LetGo = "LET GO", LetGoMany = "{count} APPLES COME BACK",
                      Hang = "HANG IT", HangMany = "HANG {count} APPLES", TakeBack = "TAKE IT BACK", TakeBackMany = "TAKE BACK {count} APPLES",
                      FirstOne = "TAKE BACK 1 APPLE FIRST", FirstMany = "TAKE BACK {count} APPLES FIRST";
        private readonly Dictionary<(string, int), string> _filled = new Dictionary<(string, int), string>();
        public string Fill(string words, int count) =>
            _filled.TryGetValue((words, count), out var says) ? says : _filled[(words, count)] = (words ?? "").Replace("{count}", count.ToString());
        public string Number(int count) => Fill("{count}", count);
    }

    /// <summary>
    /// The oak's whole picture (#164), back to front, as the approved sketch has it: the tree, its flowers and apples, the basket, and what is looked at
    /// with its demo. From far (the map) without words. Reads OakPlay, draws through OakBrush; the game and the previews use this same class. Engine-free,
    /// and a frame makes nothing new.
    /// </summary>
    public sealed class OakPicture
    {
        // A limb's colours, by its place: AIM blue, BUILD green, DARE orange. Its name and frame, the medallion's ground, the leaves from dark to light.
        private static readonly OakTint[] Main = { new OakTint(0x4cc4ee), new OakTint(0x86d14f), new OakTint(0xff9a3d) }, Ground = { new OakTint(0xe4f6fb), new OakTint(0xeff8dc), new OakTint(0xfff0d6) };
        private static readonly OakTint[] Dark = { new OakTint(0x1c5878), new OakTint(0x23623a), new OakTint(0x8a3d2a) }, Mid = { new OakTint(0x277798), new OakTint(0x348043), new OakTint(0xb4582b) },
            Light = { new OakTint(0x3b9ab8), new OakTint(0x569f48), new OakTint(0xd97d35) }, Bright = { new OakTint(0x7ccbdc), new OakTint(0x97c95e), new OakTint(0xf5b45a) };
        private static readonly OakTint Ink = new OakTint(0x2a2233), Gold = new OakTint(0xffd45e), Cream = new OakTint(0xf6ebdc), Pink = new OakTint(0xf7b9c0), Red = new OakTint(0xff7a5c),
            Rim = new OakTint(0xfff3cf), Warm = new OakTint(0xffc46e), Moonlight = new OakTint(0xd6ccf2), Lilac = new OakTint(0xbea0ff), Grey = new OakTint(0xa99fb0), Hole = new OakTint(0x4a2f4c),
            Dusk = new OakTint(0x140c26), Frame = new OakTint(0x7d7794), Without = new OakTint(0x3a3050), Dash = new OakTint(0xa79fc0);

        private readonly OakPlay _play;
        private readonly OakShape _shape;
        private readonly OakBrush _b;
        private readonly OakWords _words;
        private readonly OakDemo _demo = new OakDemo();
        private readonly OakShape.Leaves[] _leaves = new OakShape.Leaves[10];
        private readonly OakPiece[] _icons;
        private readonly List<OakShape.Twig> _coming = new List<OakShape.Twig>();
        private int _taps = -1;
        private OakShape.Twig _demoOf;
        private readonly List<string> _rows = new List<string>();
        private OakShape.Twig _rowsOf;

        /// <summary>The pig: his feet, how tall, and whether he is there at all. The owner draws him, between the tree and the flowers.</summary>
        public Action<float, float, float> Pig;
        /// <summary>The pig in the barn's doorway: how tall he is and where he stands (units).</summary>
        public float PigTallAtDoor = 100f, PigDoorX = TreeX + 480f, PigDoorY = GroundY;

        public OakPicture(OakPlay play, OakBrush brush, OakWords words)
        {
            _play = play; _shape = play.Shape; _b = brush; _words = words;
            _icons = new OakPiece[_shape.Nodes.Count];
            for (int i = 0; i < _icons.Length; i++) _icons[i] = Enum.TryParse("Icon_" + _shape.Nodes[i].Id, out OakPiece piece) ? piece : OakPiece.Icon_none;
        }

        public void Step(float dt)
        {
            if (_play.Selected == null) { _demoOf = null; return; }
            var node = _play.Selected;
            if (!OakDemo.Has(node.Id)) return;
            // Another flower, or a touch on the wall: from its beginning. By itself it goes on: without, with, without.
            if (_demoOf != node || _taps != _play.DemoTaps) { _demoOf = node; _taps = _play.DemoTaps; _demo.Start(node.Id, _play.With); }
            _demo.Step(dt);
            if (!_demo.Over) return;
            _play.With = !_play.With;
            _demo.Start(node.Id, _play.With);
        }

        // ---------- the picture ----------

        /// <param name="there">0..1: it comes and goes with the map's sky.</param>
        public void Draw(float there)
        {
            float near = Ease(_play.Zoom);
            _b.Home();
            _b.Alpha = there;
            float up = Math.Max(0f, _shape.Planted.At);
            Tree(up);
            _play.Basket(out float bx, out float by);
            DrawPig(near);

            _b.Alpha = there * near;
            if (near > 0.01f && up > 0.5f) Names(up);
            _b.Alpha = there;
            foreach (var node in _shape.Nodes) if (node != _play.Selected && node != _play.Pull) Flower(node, up, near);
            if (_play.Pull != null && _play.Pull != _play.Selected) Flower(_play.Pull, up, near);
            _b.Alpha = there * near;
            if (up > 0.5f) Ors(up);
            _b.Alpha = there;

            float dim = _play.Dim;
            if (dim < 0.5f) Basket(bx, by, near);
            if (dim > 0.01f)
            {
                _b.Flat(Width / 2f, Height / 2f, 2400f, 1500f, Dusk.Clear(0.68f * dim));
                if (_play.Selected != null) Flower(_play.Selected, up, near);
                if (dim >= 0.5f) Basket(bx, by, near);
                _b.Alpha = there * Clamp(dim * 2f - 1f);
                if (_play.Last != null) Focus(_play.Last);
                _b.Alpha = there;
            }
            Hints(there * Clamp(near * 8f - 7f));
            Ghost();
            Air();
            _b.Alpha = 1f;
        }

        // ---------- the tree ----------

        private void Tree(float up)
        {
            var s = _shape;
            float tall = s.Tall * up;
            _b.Glow(TreeX, GroundY - tall * 0.5f, 130f + tall * 0.8f, Lilac.Clear(0.16f + 0.2f * _play.Lit));
            if (up < 0.98f)
            {
                float small = Math.Max(0f, 1f - up);
                // Before the first apple only the earth is there. It stirs a little under the hand.
                _b.Put(OakPiece.Mound, TreeX, GroundY - 8f, small * (1f + 0.06f * _play.Lit), Sin(_play.Clock * 9f) * 0.03f * _play.Lit, Moonlight);
            }
            if (up < 0.02f) return;

            float w = Mix(20f, OakShape.TrunkWide, s.Size) / OakShape.TrunkWide, h = (s.Fork + Mix(4f, 13f, s.Size)) / 99f;
            // All the outlines lie under all the wood.
            for (int ink = 1; ink >= 0; ink--)
            {
                var trunk = ink == 1 ? OakPiece.Trunk_ink : OakPiece.Trunk;
                _b.Box(trunk, TreeX, GroundY - 47f * h * up, OakSheet.WideOf(trunk) * w * up, OakSheet.HighOf(trunk) * h * up, s.Sway(-s.Fork) * 0.006f, Moonlight);
                for (int i = 0; i < s.Limbs.Count; i++) Limb(i, ink == 1 ? OakPiece.Limb_ink : OakPiece.Limb, w * OakShape.TrunkWide, up);
            }
            Crown(0, up); Crown(2, up); Crown(1, up);
        }

        // Three lengths of wood, from the fork into the crown.
        private void Limb(int i, OakPiece piece, float trunk, float up)
        {
            if (i >= _shape.Limbs.Count) return;
            var limb = _shape.Limbs[i];
            float open = Clamp(limb.Open.At);
            if (open <= 0.05f) return;
            float fork = _shape.Fork, thick = trunk * (i == 1 ? 0.62f : Mix(0.95f, 0.66f, _shape.Lean)), sway = _shape.Sway(limb.Y);
            float px = _shape.Sway(-fork), py = -fork + trunk * 0.35f;
            for (int part = 0; part < 3; part++)
            {
                float along = part == 0 ? 0.42f : part == 1 ? 0.86f : 1f, high = part == 0 ? 0.3f : part == 1 ? 0.72f : 1f;
                float x = limb.X * along + sway * (part == 0 ? 0.6f : 1f), y = Mix(-fork, Mix(-fork, limb.Y, high), open), t = thick * (part == 0 ? 0.92f : part == 1 ? 0.72f : 0.5f) * open;
                float dx = x - px, dy = y - py, length = Far(dx, dy);
                if (length > 0.5f)
                    _b.Box(piece, TreeX + (px + x) / 2f * up, GroundY + (py + y) / 2f * up, OakSheet.WideOf(piece) * (length + 6f) / 104f * up, OakSheet.HighOf(piece) * t / 37f * up, (float)Math.Atan2(dy, dx), Moonlight);
                px = x; py = y;
            }
        }

        private void Crown(int i, float up)
        {
            if (i >= _shape.Limbs.Count) return;
            int n = _shape.LeavesOf(_shape.Limbs[i], _leaves);
            var ring = OakPiece.Crown_aim0 + i * 2;
            for (int k = 0; k < n; k++)
            {
                var l = _leaves[k];
                _b.Put(ring + l.Look % 2, TreeX + l.X * up, GroundY + l.Y * up, l.R / 66f * up, Sin(_shape.Time + l.Look) * 0.02f, Moonlight);
            }
            for (int k = 0; k < n; k++) _b.Gon(TreeX + _leaves[k].X * up, GroundY + _leaves[k].Y * up, _leaves[k].R * 0.97f * up, Shade(Dark[i]), 0.3f);
            for (int k = 0; k < n; k++) _b.Gon(TreeX + (_leaves[k].X - _leaves[k].R * 0.1f) * up, GroundY + (_leaves[k].Y - _leaves[k].R * 0.1f) * up, _leaves[k].R * 0.8f * up, Shade(Mid[i]), 0.5f);
        }
        private static OakTint Shade(OakTint c) => new OakTint(c.R * Moonlight.R, c.G * Moonlight.G, c.B * Moonlight.B, c.A);

        private void Names(float up)
        {
            for (int i = 0; i < _shape.Limbs.Count; i++)
            {
                var limb = _shape.Limbs[i];
                float seen = Clamp(limb.Open.At * 2f - 1f);
                _shape.NameAt(limb, out float x, out float y);
                _b.Say(limb.Title, TreeX + x * up, GroundY + y * up, 23f, Main[i].Clear(seen * (1f - 0.6f * _play.Dim)));
            }
        }

        private void Ors(float up)
        {
            foreach (var node in _shape.Nodes)
            {
                if (!node.First || node.Own || node.Other.Own || node.There.At < 0.85f || node.Other.There.At < 0.85f) continue;
                _shape.Place(node, out float ax, out float ay);
                _shape.Place(node.Other, out float bx, out float by);
                _b.Say(_words.Or, TreeX + (ax + bx) / 2f * up, GroundY + ((ay + by) / 2f - 27f * OakShape.Scale) * up, 17f, Cream.Clear(1f - 0.75f * _play.Dim));
            }
        }

        // ---------- a flower is a choice, an apple is yours ----------

        private void Flower(OakShape.Twig node, float up, float near)
        {
            float there = node.There.At;
            if (there < 0.04f || up < 0.05f) return;
            bool whole = node.Own && node.Landed >= node.Price, ready = _play.Ready(node) || node.Own, chosen = _play.Selected == node, hot = _play.Hot == node && ready;
            float clock = _play.Clock, no = _play.No == node ? _play.NoFor : 9f;
            _play.Spot(node, out float x, out float y);
            x = TreeX + (x - TreeX) * up; y = GroundY + (y - GroundY) * up;
            float turn = Sin(clock * 0.9f + x) * 0.04f;
            if (_play.Pull == node) { x += _play.PullX; y += _play.PullY; }
            else if (_shape.Pulled > 0f && _shape.Pulling.Contains(node)) turn += Sin(clock * 38f + node.Index * 2f) * 0.14f * _shape.Pulled;
            if (no < 0.5f) turn += Sin(no * 42f) * 0.25f;
            // From far a bit bigger, so it reads small.
            float size = Back(Clamp(there)) * OakShape.FlowerScale * up * Mix(1.08f, 1f, near);

            if (whole)
            {
                float pop = _play.Popped == node && _play.PoppedFor < 0.34f ? 0.75f + 0.25f * Back(_play.PoppedFor * 3f) : 1f;
                _b.At(x, y, size * pop, turn);
                if (chosen) _b.Put(OakPiece.Apple_rim, 0f, 0f, 1f, 0f, Rim);
                _b.Put(OakPiece.Apple, 0f, -8f);
                Medal(node, 0f, 4f, 0.98f, Ground[node.Limb], 1f);
                _b.Home();
                return;
            }

            float beat = _play.Ready(node) ? 1f + 0.05f * Sin(clock * 3f + x) + (hot ? 0.16f : 0f) : 0.93f;
            _b.At(x, y, size * beat, turn);
            if (_play.Ready(node)) _b.Glow(0f, 0f, 88f, Rim.Clear(0.34f * near));
            if (chosen || hot) _b.Put(OakPiece.Flower_rim, 0f, 0f, 1f, 0f, Rim);
            _b.Put((ready ? OakPiece.Flower_aim : OakPiece.Dull_aim) + node.Limb * 2, 0f, 0f);
            _b.Disc(0f, 0f, 31f, Ink);
            _b.Gon(0f, 0f, 28f, ready || chosen ? Ground[node.Limb] : Grey);
            _b.Put(_icons[node.Index], 0f, 0f, 1.1f, 0f, OakTint.White.Clear(ready || chosen ? 1f : 0.75f));

            // Its price: empty places for the apples. One apple needs none, unless there isn't one.
            if (node.Price > 1 || !ready || no < 1f)
            {
                float seen = near;
                _b.At(x, y, size, turn);
                for (int i = 0; i < node.Price; i++)
                {
                    float a = (float)Math.PI / 2f - (i - (node.Price - 1) / 2f) * 0.47f, sx = Cos(a) * 49f, sy = Sin(a) * 49f;
                    if (i < node.Landed) { _b.Put(OakPiece.Apple_bare, sx, sy - 3f); continue; }
                    _b.Disc(sx, sy, 11.5f, Ink.Clear(seen));
                    _b.Disc(sx, sy, 7f, Hole.Clear(seen));
                    if (no >= 1f) continue;
                    // Not enough: the ones he has show up in their places, and the places that stay empty say so.
                    float t = Clamp((no - i * 0.07f) * 7f) * Clamp((1f - no) * 6f);
                    if (i < _play.Free) _b.Put(OakPiece.Apple_bare, sx, sy - 3f, Back(t) * 0.95f, 0f, OakTint.White.Clear(t));
                    else { float ring = 11f + 5f * Math.Abs(Sin(no * 12f)); _b.Box(OakPiece.Ring, sx, sy, ring * 2.25f, ring * 2.25f, 0f, Red.Clear(t)); _b.Disc(sx, sy, 7f, Red.Clear(0.75f * t)); }
                }
            }
            _b.Home();
        }

        private void Medal(OakShape.Twig node, float x, float y, float scale, OakTint ground, float seen)
        {
            _b.Disc(x, y, 34f, Ink);
            _b.Disc(x, y, 30.5f, Main[node.Limb]);
            _b.Gon(x, y, 25.5f * scale, ground);
            _b.Put(_icons[node.Index], x, y, scale, 0f, OakTint.White.Clear(seen));
        }

        // ---------- the basket ----------

        private void Basket(float x, float y, float near)
        {
            // It comes with the oak: before the first apple there's nothing to carry.
            float clock = _play.Clock, k = BasketSize * Clamp(_shape.Planted.At), lying = _play.Lying;
            if (_play.Apples.Count == 0 || k < 0.02f) return;
            // It calls softly while there is an apple to hang: now and then the top one hops.
            bool calls = lying > 0 && _play.AnyReady && !_play.Pressed;
            float round = clock % 3.2f, hop = calls && round < 0.7f ? Math.Abs(Sin(round / 0.7f * 2f * (float)Math.PI)) * (round < 0.35f ? 13f : 6f) : 0f;
            _b.Glow(x, y - 45f, 100f, Warm.Clear((0.22f + (calls ? 0.1f * (1f + Sin(clock * 2f)) : 0f)) + 0.2f * _play.Lit * (1f - near)));
            _b.Put(OakPiece.Basket_back, x, y - 44f * k, k);
            OakPlay.Apple top = null;
            foreach (var apple in _play.Apples) if (apple.At == OakPlay.InBasket && apple.Landed && (top == null || apple.Slot > top.Slot)) top = apple;
            // By their places, so the ones in front are drawn last.
            for (int slot = 0; slot < _play.Apples.Count; slot++)
                foreach (var apple in _play.Apples)
                {
                    if (apple.At != OakPlay.InBasket || !apple.Landed || apple.Slot != slot || apple == top && _play.Holding) continue;
                    float since = _play.LandedSlot == slot ? _play.LandedFor * 5f : 9f, over = (since < 1f ? Sin(since * 3.1f) * 8f : 0f) + (apple == top ? hop : 0f);
                    Apple(apple.X, apple.Y - over, 21f * k, (Odd(apple.Number + 3) - 0.5f) * 0.9f, apple.Number % 2 == 1);
                }
            _b.Put(OakPiece.Basket, x, y - 32f * k, k);
            _b.Say(_words.Number(_play.Lying - (_play.Holding ? 1 : 0)), x, y - 15f * k, 62f * k, Gold);
        }

        private void Apple(float x, float y, float r, float turn, bool leaf, float seen = 1f) =>
            _b.Put(leaf ? OakPiece.Apple_small : OakPiece.Apple_bare, x, y - 3f * r / 12f, r / 12f, turn, OakTint.White.Clear(seen));

        // Where the hand would take it: a pale apple goes the way, again and again, until the player does.
        private void Ghost()
        {
            if (_play.Zoom < 1f || _play.Pressed || _play.Lying == 0) return;
            OakShape.Twig to = null;
            if (_play.Selected != null) to = _play.Ready(_play.Selected) ? _play.Selected : null;
            else
            {
                int n = 0;
                foreach (var node in _shape.Nodes) if (_play.Ready(node)) n++;
                if (n == 0) return;
                int which = (int)(_play.Clock / 2.6f) % n;
                foreach (var node in _shape.Nodes) if (_play.Ready(node) && which-- == 0) { to = node; break; }
            }
            if (to == null || to.There.At < 0.9f) return;
            float v = _play.Clock % 2.6f, t = Ease(v / 1.5f);
            _play.SlotAt(_play.Lying - 1, out float ax, out float ay);
            _play.Spot(to, out float bx, out float by);
            Apple(Mix(ax, bx, t), Mix(ay, by, t) - Sin(t * 3.14f) * 40f, 15f, 0f, true, 0.75f * Clamp(v * 4f) * Clamp((1.9f - v) * 4f));
        }

        private void Air()
        {
            foreach (var apple in _play.Apples)
                if (!apple.Landed && !apple.Hidden && apple.At != OakPlay.InSky)
                    Apple(apple.X, apple.Y, Mix(21f * BasketSize, 17f, apple.At < 0 ? 1f - apple.T : apple.T), apple.T * 5f, true);
            if (_play.Holding)
            {
                _b.Glow(_play.HeldX, _play.HeldY, 60f, Warm.Clear(0.5f));
                Apple(_play.HeldX, _play.HeldY, 20f, Sin(_play.Clock * 9f) * 0.1f, true);
            }
            foreach (var bit in _play.Bits)
            {
                if (bit.Life <= 0f) continue;
                float seen = Clamp((bit.Life - bit.Age) * 3f);
                if (bit.Flower > 0)
                {
                    _b.At(bit.X, bit.Y, OakShape.FlowerScale, bit.Age * 2f);
                    _b.Put(OakPiece.Flower_aim + bit.Limb * 2, 0f, 0f, 1f, 0f, OakTint.White.Clear(seen));
                    _b.Disc(0f, 0f, 31f, Ink.Clear(seen));
                    _b.Gon(0f, 0f, 28f, Ground[bit.Limb].Clear(seen));
                    _b.Put(_icons[bit.Flower - 1], 0f, 0f, 1.1f, 0f, OakTint.White.Clear(seen));
                    _b.Home();
                    continue;
                }
                var tone = bit.Tone == 0 ? Mid[bit.Limb] : bit.Tone == 1 ? Light[bit.Limb] : Bright[bit.Limb];
                _b.Put(OakPiece.Leaf_bit, bit.X + Sin(bit.Age * 7f + bit.Size) * 5f, bit.Y, bit.Size / 12f, bit.Age * 4f, tone.Clear(seen));
            }
        }

        // ---------- the pig ----------

        // Out of the barn with the basket, in the same hops; aside when something is looked at.
        private void DrawPig(float near)
        {
            if (Pig == null) return;
            if (_play.Zoom <= 0.001f) { Pig(0f, 0f, 0f); return; }
            float hop = Math.Abs(Sin(near * 4f * (float)Math.PI)) * 16f * (1f - near);
            Pig(Mix(PigDoorX, Mix(PigX, -150f, Ease(_play.Dim)), near), Mix(PigDoorY, PigY, near) - hop, Mix(PigTallAtDoor, PigTall, near));
        }

        // ---------- one thing is looked at: one demo, one line, one thing to do ----------

        private void Focus(OakShape.Twig node)
        {
            var main = Main[node.Limb];
            float top = DemoBottom - DemoTall, clock = _play.Clock;
            bool demo = OakDemo.Has(node.Id);
            if (demo)
            {
                _demo.Draw(_b, DemoX, DemoBottom, DemoWide, _demo.With ? main : Frame);
                // Which one is this: without the apple, or with it.
                float bx = DemoX - DemoWide / 2f + 6f, by = top + 4f;
                if (_demo.With)
                {
                    _b.At(bx, by, Back(_demo.Time * 3f) * 0.8f);
                    _b.Put(OakPiece.Apple, 0f, -8f);
                    Medal(node, 0f, 4f, 0.96f, Ground[node.Limb], 1f);
                    _b.Home();
                }
                else
                {
                    _b.Disc(bx, by, 26f, Ink);
                    _b.Disc(bx, by, 22f, Without);
                    for (int i = 0; i < 8; i++) { float a = i * 0.7854f + clock * 0.3f; _b.Box(OakPiece.Square, bx + Cos(a) * 15f, by + Sin(a) * 15f, 7f, 3.6f, a + 1.5708f, Dash); }
                }
            }
            _b.Say(node.Title, demo ? DemoX + 8f : WordsX, demo ? top - 20f : LineTop - 44f, 27f, main);

            if (_rowsOf != node) { _rowsOf = node; Wrap(node.Line, WordsWide); }
            for (int i = 0; i < _rows.Count; i++) _b.Say(_rows[i], WordsX, LineTop + i * LineStep, LineSize, Cream);
            _play.ActY = LineTop + _rows.Count * LineStep + 13f;
            Act(node, out var says, out var tint);
            float beat = 1f + 0.025f * Sin(clock * 4f);
            _b.Say(says, WordsX, _play.ActY, Fit(says, ActSize, WordsWide - 16f) * beat, tint);
        }

        private void Act(OakShape.Twig node, out string says, out OakTint tint)
        {
            tint = Gold;
            if (node.Own)
            {
                _coming.Clear();
                _coming.Add(node);
                _play.ComingWith(node, _coming);
                int all = PriceOf(_coming);
                says = all > 1 ? _words.Fill(_words.TakeBackMany, all) : _words.TakeBack;
                return;
            }
            if (_play.Ready(node)) { says = node.Price > 1 ? _words.Fill(_words.HangMany, node.Price) : _words.Hang; return; }
            tint = Pink;
            int missing = Math.Max(1, node.Price - _play.Free);
            says = missing > 1 ? _words.Fill(_words.FirstMany, missing) : _words.FirstOne;
        }
        private static int PriceOf(List<OakShape.Twig> nodes) { int sum = 0; foreach (var node in nodes) sum += node.Price; return sum; }

        private void Hints(float there)
        {
            if (there < 0.02f) return;
            if (_play.Pull != null && _play.PullFar && _play.Pressed)
            {
                int all = PriceOf(_shape.Pulling);
                string back = all > 1 ? _words.Fill(_words.LetGoMany, all) : _words.LetGo;
                _b.Say(back, PigX, HintY, Fit(back, 25f, 250f), Red.Clear(there));
                return;
            }
            float seen = there * (1f - _play.Dim * 3f);
            if (seen <= 0.02f || _play.Pressed || !_shape.Stands) return;
            bool none = true;
            foreach (var node in _shape.Nodes) none &= !node.Own;
            // Nothing hangs yet: what to do. Later: what can be done.
            string says = _play.AnyReady ? none ? _words.HintHang : _words.HintLook : _words.HintPull;
            if (!_play.AnyReady && none) return;
            _b.Say(says, PigX, HintY, Fit(says, 25f, 250f), (_play.AnyReady ? Gold : Pink).Clear(seen));
        }

        private float Fit(string says, float size, float room) { float wide = _b.Paint.WidthOf(says, size); return wide > room ? size * room / wide : size; }

        // Into rows that fit, as even as they can be.
        private void Wrap(string line, float room)
        {
            _rows.Clear();
            var parts = (line ?? "").Split(' ');
            Rows(parts, room);
            int least = _rows.Count;
            for (float narrower = room * 0.95f; narrower > room * 0.45f; narrower -= room * 0.05f)
            {
                var was = new List<string>(_rows);
                Rows(parts, narrower);
                if (_rows.Count <= least) continue;
                _rows.Clear(); _rows.AddRange(was);
                break;
            }
        }
        private void Rows(string[] parts, float room)
        {
            _rows.Clear();
            string row = "";
            foreach (var part in parts)
            {
                string longer = row.Length == 0 ? part : row + " " + part;
                if (row.Length > 0 && _b.Paint.WidthOf(longer, LineSize) > room) { _rows.Add(row); row = part; } else row = longer;
            }
            if (row.Length > 0) _rows.Add(row);
        }
    }
}
