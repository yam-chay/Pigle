using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// The row of piles in the stone choice (#159), engine-free (CoreCheck): it follows the hand, keeps some of its speed when let go, and
    /// settles with one pile in the light. The owned kinds come first; the locked ones after them can be pulled in to look at, on a rubber
    /// band, and spring back. Every pile rattles with the row's speed.
    /// </summary>
    public sealed class StoneRow
    {
        private const float Pull = 90f, Drag = 11f;                 // the spring that brings a pile into the light
        private const float Carry = 0.16f, MostCarried = 6f, MostSpeed = 7f;
        private const float Stiff = 0.35f, Loose = 0.62f;           // past the ends the row follows this share of the hand; toward a locked sack more

        private float[] _rattle = new float[0];
        private float _grabbedAt, _last, _hand;

        public int Count { get; private set; }
        public int Owned { get; private set; }
        /// <summary>Which pile is in the light (between two while it moves).</summary>
        public float At { get; private set; }
        public float Speed { get; private set; }
        /// <summary>The pile it settles on: always an owned one.</summary>
        public int Goal { get; private set; }
        public bool Held { get; private set; }

        private int LastOwned => Math.Max(0, Owned - 1);

        public void Set(int count, int owned, int start)
        {
            Count = Math.Max(1, count);
            Owned = Math.Max(1, Math.Min(owned, Count));
            Goal = Clamp(start);
            At = _last = Goal;
            Speed = 0f;
            Held = false;
            _rattle = new float[Count];
        }

        /// <summary>0..1: how hard pile i rattles.</summary>
        public float Rattle(int i) => i >= 0 && i < _rattle.Length ? _rattle[i] : 0f;
        public void Shake(int i, float strength) { if (i >= 0 && i < _rattle.Length) _rattle[i] = Math.Max(_rattle[i], strength); }

        /// <summary>A pile is in the light: the pig takes it.</summary>
        public bool Settled => !Held && Math.Abs(At - Goal) < 0.06f;

        public void Go(int i) => Goal = Clamp(i);

        /// <summary>A locked sack was tapped: the row leans toward it and comes back.</summary>
        public void Refuse(int i) { Shake(i, 1f); Speed = i > At ? 1.2f : -1.2f; }

        public void Grab() { Held = true; _grabbedAt = _last = At; _hand = 0f; }

        /// <summary>The hand has moved this many piles to the left since Grab (dragging left brings the next one in).</summary>
        public void DragTo(float moved)
        {
            if (!Held) return;
            float to = _grabbedAt + moved, end = LastOwned;
            bool more = Count > Owned;
            if (to < 0f) At = to * Stiff;
            else if (to > end) At = Math.Min(end + (to - end) * (more ? Loose : Stiff), Count - 0.8f);
            else At = to;
            if (more && to > end + 0.25f) Shake(Math.Min(Count - 1, (int)Math.Floor(At + 0.9f)), 0.7f);
        }

        public void LetGo()
        {
            if (!Held) return;
            Held = false;
            float from = Math.Max(-0.4f, Math.Min(LastOwned + 0.4f, At));
            Goal = Clamp((int)Math.Floor(from + Limit(_hand, MostCarried) * Carry + 0.5f));
            Speed = Limit(_hand, MostSpeed);
        }

        public void Step(float dt)
        {
            if (dt <= 0f) return;
            if (Held) _hand += ((At - _last) / dt - _hand) * (1f - (float)Math.Exp(-dt * 18f));
            else { Speed = (Speed + (Goal - At) * Pull * dt) * (float)Math.Exp(-Drag * dt); At += Speed * dt; }
            float moving = Math.Min(1f, Math.Abs(At - _last) / dt * 0.35f);
            _last = At;
            for (int i = 0; i < _rattle.Length; i++) _rattle[i] = Math.Max(_rattle[i] * (float)Math.Exp(-dt * 4f), moving);
        }

        private int Clamp(int i) => Math.Max(0, Math.Min(LastOwned, i));
        private static float Limit(float v, float most) => Math.Max(-most, Math.Min(most, v));
    }
}
