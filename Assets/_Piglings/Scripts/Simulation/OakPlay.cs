using System;
using System.Collections.Generic;
using Piglings.Meta;
using static Piglings.Simulation.OakStage;

namespace Piglings.Simulation
{
    /// <summary>What can be under the hand at the oak.</summary>
    public enum OakThing { None, Tree, Basket, Flower, Act, Demo }

    /// <summary>Something just happened at the oak: what sounds and answers go with.</summary>
    public enum OakBeat { Looked, Hung, TakenBack, Refused, Landed, Planted }

    /// <summary>
    /// The oak in the player's hand (#164): its apples and where each one is, what is dragged, pulled and looked at. The rules are OakTree's: this asks
    /// (Hang, TakeBack) and then follows what really hangs (Follow), so the debug panel moves the same apples. An apple counts for the shape only once it
    /// has landed, so everything can be turned round while it is in the air. In the stage's units (OakStage). Engine-free (CoreCheck); a frame makes
    /// nothing new. OakGarden feeds it the hand, OakPicture draws it.
    /// </summary>
    public sealed class OakPlay
    {
        // Where an apple is: a node's index, or one of these.
        public const int InBasket = -1, InSky = -2, ToMound = -3;

        public sealed class Apple
        {
            public int At = InBasket, Slot, Number;
            /// <summary>0..1 on its way there; 1 = it lies there.</summary>
            public float T = 1f;
            public float X, Y, FromX, FromY, Wait, Seconds = 0.4f, Arc;
            /// <summary>Still behind its star.</summary>
            public bool Hidden;
            public bool Landed => T >= 1f;
        }

        /// <summary>A leaf that falls, or the flower of the choice that wasn't taken.</summary>
        public struct Bit { public float X, Y, SpeedX, SpeedY, Age, Life, Size; public int Limb, Tone, Flower; }

        private const float Drag = 7f, PullOff = 50f, FlowerReach = 40f;

        public readonly OakShape Shape;
        public List<Apple> Apples => _apples;
        private readonly List<Apple> _apples = new List<Apple>();
        public readonly Bit[] Bits = new Bit[48];
        private int _nextBit;
        private float _odd;

        /// <summary>The rules' answers: true = it happened. Set by the owner.</summary>
        public Func<string, bool> Hang, TakeBack;
        public event Action<OakBeat> Beat;

        // ---------- what the picture reads ----------

        public float Clock { get; private set; }
        /// <summary>0 = from the map, 1 = at the oak. The camera's.</summary>
        public float Zoom;
        /// <summary>The basket's place by the barn's door.</summary>
        public float DoorX = TreeX + 240f;
        /// <summary>The flower that is looked at; null = none. Last: the one before, while it fades.</summary>
        public OakShape.Twig Selected { get; private set; }
        public OakShape.Twig Last { get; private set; }
        public float Dim { get; private set; }
        /// <summary>The demo's side: false = without the ability, true = with it.</summary>
        public bool With;
        /// <summary>Counts the demos asked for by hand: the picture starts it again.</summary>
        public int DemoTaps { get; private set; }
        /// <summary>Where the words for the one action are (the picture sets it: it knows how many lines there are over it).</summary>
        public float ActY = LineTop + 3f * LineStep;
        public bool Holding { get; private set; }
        public float HeldX { get; private set; }
        public float HeldY { get; private set; }
        /// <summary>The flower the held apple would go to.</summary>
        public OakShape.Twig Hot { get; private set; }
        public OakShape.Twig Pull { get; private set; }
        public float PullX { get; private set; }
        public float PullY { get; private set; }
        /// <summary>Let go now and it comes off.</summary>
        public bool PullFar { get; private set; }
        public bool Pressed { get; private set; }
        /// <summary>What couldn't be hung, and since when.</summary>
        public OakShape.Twig No { get; private set; }
        public float NoFor => Clock - _noAt;
        public OakShape.Twig Popped { get; private set; }
        public float PoppedFor => Clock - _poppedAt;
        public int LandedSlot { get; private set; } = -1;
        public float LandedFor => Clock - _landedAt;
        /// <summary>Hovered or pressed on the map, 0..1.</summary>
        public float Lit { get; private set; }
        public bool WantLit;

        private float _noAt = -99f, _poppedAt = -99f, _landedAt = -99f;
        private float _pressX, _pressY, _moved;
        private OakThing _pressOn;
        private OakShape.Twig _pressNode;

        public OakPlay(OakPlan plan, int apples) { Shape = new OakShape(plan, apples); }

        /// <summary>Apples that can be hung: in the basket or on their way to it.</summary>
        public int Free { get { int n = 0; foreach (var a in _apples) if (a.At < 0) n++; return n; } }
        /// <summary>What lies in the basket now: the number on it.</summary>
        public int Lying { get { int n = 0; foreach (var a in _apples) if (a.At == InBasket && a.Landed) n++; return n; } }
        /// <summary>Won, and the player hasn't seen them come yet.</summary>
        public int Waiting { get { int n = 0; foreach (var a in _apples) if (a.At == InSky) n++; return n; } }
        public bool Ready(OakShape.Twig node) => node != null && node.Open && !node.Own && Free >= node.Price;
        public bool AnyReady { get { foreach (var node in Shape.Nodes) if (Ready(node)) return true; return false; } }

        // ---------- what really hangs ----------

        /// <summary>The oak comes into the picture: everything is where it belongs at once, and the apples not seen yet (<paramref name="fresh"/>) wait in the sky.</summary>
        public void Enter(OakPlan plan, IReadOnlyList<string> hung, int earned, int fresh)
        {
            _apples.Clear();
            for (int i = 0; i < Bits.Length; i++) Bits[i].Life = 0f;
            Selected = Last = Hot = Pull = No = Popped = null;
            Holding = Pressed = PullFar = false;
            Dim = Lit = Shape.Pulled = 0f;
            Shape.Pulling.Clear();
            Know(plan, hung);
            foreach (var node in Shape.Nodes)
            {
                node.Landed = node.Own ? node.Price : 0;
                for (int i = 0; i < node.Landed; i++) _apples.Add(new Apple { At = node.Index, Number = _apples.Count });
            }
            int free = Math.Max(0, earned - _apples.Count), sky = Math.Max(0, Math.Min(free, fresh));
            for (int i = 0; i < free; i++) _apples.Add(new Apple { At = i < free - sky ? InBasket : InSky, Slot = i, Number = _apples.Count });
            Shape.Stands = earned > 0 && sky < earned;
            Shape.Planted = new OakSpring { At = Shape.Stands ? 1f : 0f };
            Shape.Settle();
            foreach (var apple in _apples) Follow(apple);
        }

        private void Know(OakPlan plan, IReadOnlyList<string> hung)
        {
            foreach (var node in Shape.Nodes) node.Own = node.Open = false;
            foreach (var id in hung) { var node = Shape.Find(id); if (node != null) node.Own = true; }
            foreach (var one in plan.Open(hung as IReadOnlyCollection<string>)) { var node = Shape.Find(one.Id); if (node != null) node.Open = true; }
        }

        private readonly List<OakShape.Twig> _left = new List<OakShape.Twig>(), _came = new List<OakShape.Twig>();

        /// <summary>The oak was changed, by the hand or by anyone else: the apples go where they belong now.</summary>
        public void Follow(OakPlan plan, IReadOnlyList<string> hung, int earned)
        {
            _left.Clear(); _came.Clear();
            foreach (var node in Shape.Nodes) if (node.Own) _left.Add(node);
            Know(plan, hung);
            foreach (var node in Shape.Nodes)
            {
                if (node.Own && !_left.Remove(node)) _came.Add(node);
            }
            // The outer ones come back first.
            _left.Sort((a, b) => a.Step != b.Step ? b.Step - a.Step : a.Index - b.Index);
            int k = 0;
            foreach (var node in _left)
            {
                foreach (var apple in _apples)
                {
                    if (apple.At != node.Index) continue;
                    if (apple.Landed) Spot(node, out apple.X, out apple.Y);
                    Send(apple, InBasket, k * 0.09f, 0.5f, 60f);
                    apple.Slot = 900 + k++;
                }
                Fall(node, 8);
            }
            if (_left.Count > 0) { Beat?.Invoke(OakBeat.TakenBack); if (_left.Contains(Selected)) Selected = null; }

            // More apples, or fewer (the debug panel). New ones come out of the sky.
            for (int have = _apples.Count; have < earned; have++) _apples.Add(new Apple { At = InSky, Slot = 950 + have, Number = have });
            for (int i = _apples.Count - 1; i >= 0 && _apples.Count > earned; i--) if (_apples[i].At < 0) _apples.RemoveAt(i);
            if (earned == 0) Shape.Stands = false;
            else if (Waiting < earned) Shape.Stands = true;
            Reslot();

            foreach (var node in _came)
            {
                bool byHand = Holding && Hot == node;
                for (int i = 0; i < node.Price; i++)
                {
                    var apple = TopFree();
                    if (apple == null) break;
                    if (byHand && i == 0) { apple.X = HeldX; apple.Y = HeldY; Send(apple, node.Index, 0f, 0.12f, 0f); }
                    else Send(apple, node.Index, i * 0.2f, 0.42f, 46f);
                }
                // The other half falls off: you see that it was one of the two.
                if (node.Other != null && node.Other.There.At > 0.4f)
                {
                    Spot(node.Other, out float x, out float y);
                    Add(new Bit { X = x, Y = y, SpeedX = node.Other.First ? -30f : 30f, SpeedY = -80f, Life = 1.3f, Flower = node.Other.Index + 1, Limb = node.Limb });
                    node.Other.There.At = 0.3f;
                }
                Beat?.Invoke(OakBeat.Hung);
            }
            if (_came.Count > 0) Selected = null;
            if (Selected != null && !Selected.Seen) Selected = null;
            Holding = false; Hot = null;
            Reslot();
        }

        // From the basket's top; one still in the sky only when there's nothing else.
        private Apple TopFree()
        {
            Apple best = null;
            foreach (var apple in _apples) if (apple.At < 0 && (best == null || Rank(apple) > Rank(best))) best = apple;
            return best;
        }
        private static int Rank(Apple apple) => apple.At == InBasket ? 2000 + apple.Slot : apple.At == ToMound ? 1000 : apple.Slot - 1000;

        private readonly List<Apple> _order = new List<Apple>();
        private void Reslot()
        {
            _order.Clear();
            foreach (var apple in _apples) if (apple.At < 0) _order.Add(apple);
            _order.Sort((a, b) => a.Slot != b.Slot ? a.Slot - b.Slot : a.Number - b.Number);
            for (int i = 0; i < _order.Count; i++) _order[i].Slot = i;
        }

        /// <summary>The new apples come down now, from these places (stage units): from the stars of the nights that gave them.</summary>
        public void Land(Func<int, (float x, float y)> from)
        {
            int k = 0;
            foreach (var apple in _apples)
            {
                if (apple.At != InSky) continue;
                (apple.X, apple.Y) = from(k);
                // The very first one goes into the earth, and the oak comes up.
                apple.Hidden = true;
                bool plants = !Shape.Stands && k == 0;
                Send(apple, plants ? ToMound : InBasket, plants ? 0f : (Shape.Stands ? 0f : 1.5f) + k * 0.22f, plants ? 1.1f : 1f, plants ? 60f : 90f);
                k++;
            }
        }

        private static void Send(Apple apple, int to, float wait, float seconds, float arc)
        {
            apple.FromX = apple.X; apple.FromY = apple.Y;
            if (to >= 0) apple.Hidden = false;
            apple.At = to; apple.Wait = wait; apple.Seconds = seconds; apple.Arc = arc; apple.T = 0f;
        }

        // ---------- where things are ----------

        public void Spot(OakShape.Twig node, out float x, out float y) { Shape.Place(node, out x, out y); x += TreeX; y += GroundY; }

        /// <summary>The basket's foot. From the barn's door it comes along in three hops.</summary>
        public void Basket(out float x, out float y)
        {
            float z = Ease(Zoom);
            x = Mix(DoorX, Mix(BasketX, BasketAsideX, Ease(Dim)), z);
            y = Mix(GroundY + 4f, BasketY, z) - Math.Abs(Sin(z * 3f * (float)Math.PI)) * 24f;
            if (NoFor < 0.5f) x += Sin(NoFor * 42f) * 5f * (1f - NoFor * 2f);
        }

        private static readonly int[] Rows = { 4, 5, 4, 2 };
        public void SlotAt(int slot, out float x, out float y)
        {
            int row = 0;
            // More than fifteen lie on top, a little higher each time.
            int over = Math.Max(0, slot - 14);
            slot -= over;
            while (row < 3 && slot >= Rows[row]) slot -= Rows[row++];
            Basket(out float bx, out float by);
            x = bx + ((slot - (Rows[row] - 1) / 2f) * 37f + (row % 2 != 0 ? 0f : 3f)) * BasketSize;
            y = by - (84f + row * 31f + over * 8f) * BasketSize;
        }

        private void Follow(Apple apple)
        {
            if (apple.At == InSky) return;
            float x, y;
            if (apple.At == InBasket) SlotAt(apple.Slot, out x, out y);
            else if (apple.At == ToMound) { x = TreeX; y = GroundY - 6f; }
            else Spot(Shape.Nodes[apple.At], out x, out y);
            if (apple.Landed) { apple.X = x; apple.Y = y; return; }
            float t = Ease(apple.T);
            apple.X = Mix(apple.FromX, x, t);
            apple.Y = Mix(apple.FromY, y, t) - Sin(t * (float)Math.PI) * apple.Arc;
        }

        // ---------- a step ----------

        public void Step(float dt)
        {
            Clock += dt;
            for (int i = 0; i < _apples.Count; i++)
            {
                var apple = _apples[i];
                if (apple.At == InSky) continue;
                if (!apple.Landed)
                {
                    if ((apple.Wait -= dt) > 0f) { if (apple.T <= 0f) { apple.X = apple.FromX; apple.Y = apple.FromY; } continue; }
                    apple.Hidden = false;
                    apple.T = Math.Min(1f, apple.T + dt / apple.Seconds);
                    if (apple.Landed) Arrived(apple);
                }
                Follow(apple);
            }
            foreach (var node in Shape.Nodes) node.Landed = 0;
            foreach (var apple in _apples) if (apple.At >= 0 && apple.Landed) Shape.Nodes[apple.At].Landed++;

            if (Pull != null && !Pressed)
            {
                float k = (float)Math.Pow(0.0005, dt);
                PullX *= k; PullY *= k; Shape.Pulled *= k; PullFar = false;
                if (Shape.Pulled < 0.02f) StopPull();
            }
            Shape.Step(dt);
            Dim += ((Selected != null ? 1f : 0f) - Dim) * (1f - (float)Math.Exp(-dt * 9f));
            Lit += ((WantLit ? 1f : 0f) - Lit) * (1f - (float)Math.Exp(-dt * 12f));
            if (Selected != null) Last = Selected;
            for (int i = 0; i < Bits.Length; i++)
            {
                if (Bits[i].Life <= 0f) continue;
                Bits[i].Age += dt;
                if (Bits[i].Age >= Bits[i].Life) { Bits[i].Life = 0f; continue; }
                Bits[i].SpeedY += (Bits[i].Flower > 0 ? 420f : 330f) * dt;
                Bits[i].X += Bits[i].SpeedX * dt; Bits[i].Y += Bits[i].SpeedY * dt;
            }
        }

        private void Arrived(Apple apple)
        {
            if (apple.At == ToMound)
            {
                Shape.Stands = true;
                Shape.Shake(1.2f);
                for (int i = 0; i < 9; i++) Leaf(TreeX, GroundY - 14f, 0);
                apple.X = TreeX; apple.Y = GroundY - 30f;
                Send(apple, InBasket, 0.55f, 0.7f, 80f);
                Beat?.Invoke(OakBeat.Planted);
                return;
            }
            if (apple.At == InBasket) { LandedSlot = apple.Slot; _landedAt = Clock; }
            else
            {
                Popped = Shape.Nodes[apple.At]; _poppedAt = Clock;
                Shape.Knock(Popped);
                Fall(Popped, 5);
            }
            Beat?.Invoke(OakBeat.Landed);
        }

        private void StopPull() { Pull = null; Shape.Pulled = 0f; Shape.Pulling.Clear(); PullX = PullY = 0f; PullFar = false; }

        private void Fall(OakShape.Twig node, int leaves) { Spot(node, out float x, out float y); for (int i = 0; i < leaves; i++) Leaf(x, y, node.Limb); }
        private void Leaf(float x, float y, int limb)
        {
            float a = Odd(_odd += 1f), b = Odd(_odd += 1f), c = Odd(_odd += 1f);
            Add(new Bit { X = x, Y = y, SpeedX = (a - 0.5f) * 300f, SpeedY = -60f - b * 170f, Life = 0.8f + c * 0.5f, Size = 6f + a * 5f, Limb = limb, Tone = (int)(b * 2.99f) });
        }
        private void Add(Bit bit) { Bits[_nextBit] = bit; _nextBit = (_nextBit + 1) % Bits.Length; }

        // ---------- the hand ----------

        public OakShape.Twig FlowerAt(float x, float y)
        {
            OakShape.Twig best = null;
            float nearest = FlowerReach;
            foreach (var node in Shape.Nodes)
            {
                if (node.There.At < 0.5f || !node.Seen) continue;
                Spot(node, out float nx, out float ny);
                float far = Far(nx - x, ny - y);
                if (far < nearest) { nearest = far; best = node; }
            }
            return best;
        }

        public bool OnBasket(float x, float y) { Basket(out float bx, out float by); return _apples.Count > 0 && Math.Abs(x - bx) < 62f && y > by - 112f && y < by + 18f; }

        /// <summary>On its leaves, its trunk or the mound.</summary>
        public bool OnTree(float x, float y)
        {
            float dx = x - TreeX, dy = y - GroundY;
            if (dy > 18f) return false;
            if (!Shape.Stands) return Math.Abs(dx) < 62f && dy > -40f;
            if (Math.Abs(dx) < 34f && dy > -Shape.Fork - 40f) return true;
            foreach (var node in Shape.Nodes) if (node.There.At > 0.5f && Far(node.X - dx, node.Y - dy) < 66f) return true;
            return false;
        }

        public OakThing ThingAt(float x, float y)
        {
            if (Selected != null)
            {
                if (Math.Abs(x - DemoX) < DemoWide / 2f && y < DemoBottom && y > DemoBottom - DemoTall) return OakThing.Demo;
                if (Math.Abs(x - WordsX) < WordsWide / 2f + 10f && Math.Abs(y - ActY) < 24f) return OakThing.Act;
            }
            if (OnBasket(x, y)) return OakThing.Basket;
            if (FlowerAt(x, y) != null) return OakThing.Flower;
            return OnTree(x, y) ? OakThing.Tree : OakThing.None;
        }

        public void Press(float x, float y)
        {
            Pressed = true; _pressX = x; _pressY = y; _moved = 0f;
            _pressOn = ThingAt(x, y);
            _pressNode = _pressOn == OakThing.Flower ? FlowerAt(x, y) : null;
        }

        /// <param name="lift">How far over the hand the apple is held: a finger would cover it.</param>
        public void Move(float x, float y, float lift)
        {
            if (!Pressed) return;
            float dx = x - _pressX, dy = y - _pressY, far = Far(dx, dy);
            _moved = Math.Max(_moved, far);
            if (_moved < Drag) return;
            if (_pressOn == OakThing.Basket && Lying > 0)
            {
                Holding = true; HeldX = x; HeldY = y - lift;
                var node = FlowerAt(x, y - lift) ?? FlowerAt(x, y);
                Hot = node != null && !node.Own ? node : null;
            }
            else if (_pressOn == OakThing.Flower && _pressNode != null && _pressNode.Own)
            {
                float k = far > 62f ? (62f + (far - 62f) * 0.35f) / far : 1f;
                if (Pull != _pressNode)
                {
                    Pull = _pressNode;
                    Shape.Pulling.Clear();
                    Shape.Pulling.Add(Pull);
                    ComingWith(Pull, Shape.Pulling);
                }
                PullX = dx * k; PullY = dy * k; PullFar = far > PullOff;
                Shape.Pulled = Clamp(far / 56f);
            }
        }

        /// <summary>What comes back with it. The rules' word (OakTree.ComingBack), set by the owner.</summary>
        public Action<OakShape.Twig, List<OakShape.Twig>> ComingWith = (node, into) => { };

        /// <summary>Let go. True = the player touched past everything: back to the map.</summary>
        public bool Release(float x, float y)
        {
            if (!Pressed) return false;
            Pressed = false;
            if (Holding)
            {
                var to = Hot;
                if (to != null && Ready(to) && Hang != null && Hang(to.Id)) return false;
                if (to != null) Refuse(to);
                // Home, from where it was let go.
                var apple = TopFree();
                if (apple != null) { apple.X = HeldX; apple.Y = HeldY; Send(apple, InBasket, 0f, 0.35f, 20f); }
                Holding = false; Hot = null;
                return false;
            }
            if (_moved >= Drag)
            {
                if (Pull != null && PullFar) Off(Pull);
                return false;
            }
            switch (_pressOn)
            {
                case OakThing.Flower:
                    if (_pressNode == null || !_pressNode.Seen) return false;
                    if (Selected == _pressNode) Do(_pressNode); else Look(_pressNode);
                    return false;
                case OakThing.Act: if (Selected != null) Do(Selected); return false;
                case OakThing.Demo: With = !With; DemoTaps++; return false;
                case OakThing.Basket: return false;
                default: return !Back() && _pressOn == OakThing.None;
            }
        }

        /// <summary>The hand is gone (the camera moves, the panel is up).</summary>
        public void LetGo() { Pressed = Holding = false; Hot = null; }

        /// <summary>What is looked at is put away. False = nothing was.</summary>
        public bool Back() { bool was = Selected != null; Selected = null; return was; }

        public void Look(OakShape.Twig node) { Selected = Last = node; With = false; DemoTaps++; Beat?.Invoke(OakBeat.Looked); }

        private void Do(OakShape.Twig node)
        {
            if (node.Own) Off(node);
            else if (!Ready(node) || Hang == null || !Hang(node.Id)) Refuse(node);
        }

        private void Off(OakShape.Twig node) { StopPull(); if (TakeBack == null || !TakeBack(node.Id)) Refuse(node); }

        private void Refuse(OakShape.Twig node) { No = node; _noAt = Clock; Beat?.Invoke(OakBeat.Refused); }
    }
}
