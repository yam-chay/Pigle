using System;
using System.Collections.Generic;
using Piglings.Meta;
using static Piglings.Simulation.OakStage;

namespace Piglings.Simulation
{
    /// <summary>What just happened at the wolf's tree, for the sound.</summary>
    public enum WolfTreeBeat { Looked, Taken, Invited, SentHome, Refused }

    /// <summary>One kind at the wolf's tree: where he sits, and where he is now.</summary>
    public sealed class WolfSeat
    {
        public WolfKind Kind;
        /// <summary>His place on the tower (WolfStage.Spots).</summary>
        public int Spot;
        public bool Met, Leads;
        /// <summary>The first one that wasn't met yet.</summary>
        public bool Next;
        /// <summary>The tyre he sits in, -1 = he is at home on the tower.</summary>
        public int Tyre = -1;
        /// <summary>On his way there from From: 0 to 1.</summary>
        public float T = 1f, FromX, FromY;
        /// <summary>Seconds since he shook his head.</summary>
        public float NoFor = 9f;
    }

    /// <summary>
    /// The wolf's tree in the player's hand (#164): who sits where, who is held, which tyre is under him, and who is looked at. The rules are
    /// WolfTree's: this asks it, and follows what it says. Engine-free (CoreCheck); WolfGarden gives it the hand, WolfPicture draws it.
    /// </summary>
    public sealed class WolfPlay
    {
        private const float Reach = 36f, TyreReach = 48f, DragFrom = 10f;

        private readonly WolfTree _tree;
        private readonly List<WolfSeat> _seats = new List<WolfSeat>();
        private WolfSeat _pressed;
        private float _pressX, _pressY;
        private bool _far;

        public WolfTree Tree => _tree;
        public IReadOnlyList<WolfSeat> Seats => _seats;
        /// <summary>How many tyres hang tonight. 0 = no invitation tonight.</summary>
        public int Tyres { get; private set; }
        public int Guests { get; private set; }

        /// <summary>0..1: how far the camera is here. Set by the owner.</summary>
        public float Zoom;
        /// <summary>The hand is on it, on the map. Set by the owner.</summary>
        public bool WantLit;
        public float Lit { get; private set; }
        public float Clock { get; private set; }

        /// <summary>Who is looked at. Last stays while the words fade.</summary>
        public WolfSeat Selected { get; private set; }
        public WolfSeat Last { get; private set; }
        public float Dim { get; private set; }
        /// <summary>The level that is shown, 1 and up, and which of its two lines: left to climb, or knocked off.</summary>
        public int Level { get; private set; } = 1;
        public bool Climbs;
        /// <summary>A touch on the demo or on a level: it starts from its beginning.</summary>
        public int DemoTaps { get; private set; }
        /// <summary>Where the picture wrote what can be done: it can be touched too.</summary>
        public float ActY = -999f;

        public bool Pressed { get; private set; }
        /// <summary>Who is in the hand, and the tyre under him (-1 = none).</summary>
        public WolfSeat Held { get; private set; }
        public float HeldX { get; private set; }
        public float HeldY { get; private set; }
        public int HotTyre { get; private set; } = -1;

        private readonly OakSpring[] _grow = new OakSpring[2];
        private readonly float[] _kick = new float[2];

        public event Action<WolfTreeBeat> Beat;

        public WolfPlay(WolfTree tree)
        {
            _tree = tree;
            var taken = new bool[WolfStage.Spots.Length];
            foreach (var kind in tree.Plan.Kinds)
            {
                int spot = FreeSpot(taken, kind.Place);
                if (spot < 0) spot = FreeSpot(taken, "");
                if (spot < 0) for (int i = 0; i < taken.Length && spot < 0; i++) if (!taken[i]) spot = i;
                if (spot < 0) break;      // more kinds than places
                taken[spot] = true;
                _seats.Add(new WolfSeat { Kind = kind, Spot = spot });
            }
            for (int i = 0; i < _grow.Length; i++) _grow[i].At = 1f;
        }

        private static int FreeSpot(bool[] taken, string place)
        {
            for (int i = 0; i < taken.Length; i++) if (!taken[i] && WolfStage.Spots[i].Place == place) return i;
            return -1;
        }

        /// <summary>The map opens: everybody is where he belongs at once.</summary>
        public void Enter()
        {
            LetGo();
            Selected = Last = null; Dim = 0f; Lit = 0f;
            Follow();
            foreach (var seat in _seats) { seat.T = 1f; seat.NoFor = 9f; }
        }

        /// <summary>The tree changed (here, or in the debug panel): whoever must be somewhere else goes there from where he is.</summary>
        public void Follow()
        {
            var invited = _tree.Invited;
            var next = _tree.NextToMeet;
            string leader = _tree.Leader;
            int tyres = Math.Min(_tree.Places, _grow.Length);
            Guests = 0;
            foreach (var seat in _seats)
            {
                int to = -1;
                for (int i = 0; i < invited.Count && i < tyres; i++) if (invited[i] == seat.Kind.Id) to = i;
                if (to >= 0) Guests++;
                if (to != seat.Tyre)
                {
                    Spot(seat, out float x, out float y);
                    seat.FromX = x; seat.FromY = y; seat.T = 0f;
                    seat.Tyre = to;
                    if (to >= 0) _kick[to] = 1f;
                }
                seat.Met = _tree.IsMet(seat.Kind.Id);
                seat.Next = seat.Kind == next;
                seat.Leads = seat.Kind.Id == leader;
            }
            Tyres = tyres;
        }

        public void Step(float dt)
        {
            Clock += dt;
            Lit += ((WantLit ? 1f : 0f) - Lit) * (1f - (float)Math.Exp(-dt * 10f));
            float dim = Selected != null && Held == null ? 1f : 0f;
            Dim += Clamp(dim - Dim, -dt * 5f, dt * 5f);
            for (int i = 0; i < _grow.Length; i++)
            {
                _grow[i].Step(HotTyre == i ? 1.16f : 1f, dt, 160f, 12f);
                _kick[i] *= (float)Math.Pow(0.32, dt);
            }
            foreach (var seat in _seats)
            {
                seat.T = Math.Min(1f, seat.T + dt * 3.6f);
                seat.NoFor += dt;
            }
        }

        // ---------- where things are (the stage's units) ----------

        public float TyreSize(int tyre) => (Tyres > 1 ? 0.9f : 1.12f) * WolfStage.Size * _grow[tyre].At;
        public float Swing(int tyre) => Sin(Clock * 1.4f + tyre) * 0.05f + _kick[tyre] * Sin(Clock * 7f) * 0.3f;

        /// <summary>A tyre's middle. The second one hangs from the first.</summary>
        public void TyreAt(int tyre, out float x, out float y)
        {
            float down = (Tyres > 1 ? (tyre == 0 ? 62f : 150f) * 0.9f : 88f * 1.12f) * WolfStage.Size, turn = Swing(0) + (tyre > 0 ? Swing(1) * 0.5f : 0f);
            x = WolfStage.TreeX - Sin(turn) * down;
            y = GroundY + WolfStage.ChainY * WolfStage.Size + Cos(turn) * down;
        }

        /// <summary>His place on the tower.</summary>
        public static void HomeOf(WolfSeat seat, out float x, out float y)
        {
            var spot = WolfStage.Spots[seat.Spot];
            x = WolfStage.TreeX + spot.X * WolfStage.Size; y = GroundY + spot.Y * WolfStage.Size;
        }

        /// <summary>Where he is now: in the hand, on his way, in a tyre or at home.</summary>
        public void Spot(WolfSeat seat, out float x, out float y)
        {
            if (seat == Held) { x = HeldX; y = HeldY; return; }
            if (seat.Tyre >= 0) { TyreAt(seat.Tyre, out x, out y); y -= 7f * TyreSize(seat.Tyre); } else HomeOf(seat, out x, out y);
            if (seat.T >= 1f) return;
            float t = Ease(seat.T);
            x = Mix(seat.FromX, x, t); y = Mix(seat.FromY, y, t) - Sin(t * (float)Math.PI) * 26f;
        }

        public WolfSeat SeatAt(float x, float y)
        {
            WolfSeat best = null;
            float near = Reach;
            foreach (var seat in _seats)
            {
                Spot(seat, out float sx, out float sy);
                float far = Far(x - sx, y - sy);
                if (far < near) { near = far; best = seat; }
            }
            return best;
        }

        private int TyreUnder(float x, float y)
        {
            int best = -1;
            float near = TyreReach;
            for (int i = 0; i < Tyres; i++)
            {
                TyreAt(i, out float tx, out float ty);
                float far = Far(x - tx, y - ty);
                if (far < near) { near = far; best = i; }
            }
            return best;
        }

        /// <summary>On the tower or on somebody who sits on it: the map's touch.</summary>
        public bool OnTree(float x, float y) =>
            y < GroundY + 14f && y > GroundY + (WolfStage.HeadY - 70f) * WolfStage.Size && Math.Abs(x - WolfStage.TreeX) < 74f || SeatAt(x, y) != null;

        /// <summary>He may be taken in the hand: met, not tonight's leader, and tonight has a tyre.</summary>
        public bool CanTake(WolfSeat seat) => seat != null && seat.Met && !seat.Leads && Tyres > 0 && _tree.CanChange;

        // ---------- the hand ----------

        public void Press(float x, float y)
        {
            Pressed = true; _far = false;
            _pressX = x; _pressY = y;
            _pressed = SeatAt(x, y);
            // Behind the words the others are dark: only he who is looked at can be taken there.
            if (Selected != null && _pressed != Selected && x > DarkFrom) _pressed = null;
        }
        private const float DarkFrom = WolfStage.DemoX - WolfStage.DemoWide / 2f - 14f;

        /// <param name="over">How far over the finger he is held.</param>
        public void Move(float x, float y, float over)
        {
            if (!Pressed) return;
            if (!_far && Far(x - _pressX, y - _pressY) > DragFrom)
            {
                _far = true;
                if (CanTake(_pressed)) { Held = _pressed; Beat?.Invoke(WolfTreeBeat.Taken); }
                else if (_pressed != null) Refuse(_pressed);
            }
            if (Held == null) return;
            HeldX = x; HeldY = y - over;
            int hot = TyreUnder(HeldX, HeldY);
            HotTyre = hot >= 0 ? hot : TyreUnder(x, y);
        }

        /// <summary>True = a touch past everything: the player wants to go.</summary>
        public bool Release(float x, float y)
        {
            if (!Pressed) return false;
            Pressed = false;
            var seat = _pressed;
            _pressed = null;
            if (Held != null) { Drop(); return false; }
            return !_far && Tap(seat, x, y);
        }

        /// <summary>The hand is gone (the picture moves, a window is open): he goes back to where he was.</summary>
        public void LetGo()
        {
            Pressed = false; _pressed = null;
            if (Held != null) PutDown();
        }

        // From the hand to where he belongs: his way there begins here.
        private WolfSeat PutDown()
        {
            var seat = Held;
            seat.FromX = HeldX; seat.FromY = HeldY; seat.T = 0f;
            Held = null; HotTyre = -1;
            return seat;
        }

        private void Drop()
        {
            int tyre = HotTyre;
            float x = HeldX, y = HeldY;
            var seat = PutDown();
            bool changed = false;
            if (tyre < 0) { if (seat.Tyre >= 0) changed = _tree.SendHome(seat.Kind.Id); }
            else if (seat.Tyre < 0) changed = _tree.Invite(seat.Kind.Id, SitterOf(tyre)?.Kind.Id);      // whoever sat there goes home
            if (!changed) return;
            Follow();
            seat.FromX = x; seat.FromY = y; seat.T = 0f;
            Beat?.Invoke(seat.Tyre >= 0 ? WolfTreeBeat.Invited : WolfTreeBeat.SentHome);
        }

        public WolfSeat SitterOf(int tyre) { foreach (var seat in _seats) if (seat.Tyre == tyre) return seat; return null; }

        private bool Tap(WolfSeat seat, float x, float y)
        {
            if (Selected != null)
            {
                for (int level = 1; level <= Selected.Kind.Levels.Count; level++)
                    if (Far(x - WolfStage.LampX, y - LampY(level)) < WolfStage.LampR + 5f)
                    {
                        if (level <= _tree.LevelOf(Selected.Kind.Id)) { Level = level; Climbs = false; DemoTaps++; Beat?.Invoke(WolfTreeBeat.Looked); }
                        return false;
                    }
                if (Math.Abs(x - WolfStage.DemoX) < WolfStage.DemoWide / 2f + 8f)
                {
                    if (y > WolfStage.DemoBottom - WolfStage.DemoTall - 34f && y < WolfStage.DemoBottom + 8f) { Climbs = !Climbs; DemoTaps++; Beat?.Invoke(WolfTreeBeat.Looked); return false; }
                    if (Math.Abs(y - ActY) < 20f) { Act(Selected); return false; }
                }
                if (seat == Selected) { Act(seat); return false; }
                if (seat == null) { Selected = null; return false; }
            }
            if (seat == null) return !OnTree(x, y);
            if (!seat.Met) { Refuse(seat); return false; }
            Selected = Last = seat;
            Level = _tree.LevelOf(seat.Kind.Id);
            Climbs = false; DemoTaps++;
            Beat?.Invoke(WolfTreeBeat.Looked);
            return false;
        }

        public static float LampY(int level) => WolfStage.LampTop + (level - 1) * WolfStage.LampStep;

        /// <summary>The second touch, the same as the drag: he is invited, or goes home. Into a full tyre he goes instead of the first one.</summary>
        private void Act(WolfSeat seat)
        {
            string id = seat.Kind.Id;
            bool done = seat.Tyre >= 0 ? _tree.SendHome(id) : _tree.Invite(id, _tree.CanInvite(id) == InviteRefusal.Full ? SitterOf(0)?.Kind.Id : null);
            if (!done) { Refuse(seat); return; }
            Follow();
            Selected = null;
            Beat?.Invoke(seat.Tyre >= 0 ? WolfTreeBeat.Invited : WolfTreeBeat.SentHome);
        }

        private void Refuse(WolfSeat seat) { seat.NoFor = 0f; Beat?.Invoke(WolfTreeBeat.Refused); }

        /// <summary>One step back: who is looked at is put away. False = nobody was.</summary>
        public bool Back()
        {
            if (Selected == null) return false;
            Selected = null;
            return true;
        }
    }
}
