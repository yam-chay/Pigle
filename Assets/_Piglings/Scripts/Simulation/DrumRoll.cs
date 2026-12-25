using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// The drum's turning (#125), engine-free (CoreCheck): it follows the hand one to one, keeps a little of the hand's speed when let go,
    /// and settles by itself on a side that has pegs. The slice picker's rules, for something round.
    /// </summary>
    public sealed class DrumRoll
    {
        private const float Carry = 0.16f, MaxCarry = 45f;      // seconds of the hand's speed kept, degrees at most: one flick = one side
        private const float SpeedMemory = 0.05f;                // seconds the measured speed looks back

        private DrumLayout _layout;
        private float _seconds = 0.4f;
        private float _grabbedAt, _last;
        private float _from, _to, _t = 1f;

        /// <summary>How far the drum is rolled (degrees, + = its front moves up). A peg at angle a is seen at a + Angle.</summary>
        public float Angle { get; private set; }
        /// <summary>Degrees a second: the pegs rattle with it.</summary>
        public float Speed { get; private set; }
        public bool Held { get; private set; }
        public bool Settling => _t < 1f;
        /// <summary>The side facing the player (the nearest one while it rolls); -1 = no pegs.</summary>
        public int Front => Nearest(Angle, out _);

        /// <param name="seconds">How long it takes to settle on a side.</param>
        public void Set(DrumLayout layout, float seconds)
        {
            _layout = layout; _seconds = Math.Max(0.01f, seconds);
            Held = false; _t = 1f; Speed = 0f;
        }

        /// <summary>Puts a side in front at once (as the drum is built).</summary>
        public void Show(int group) { Angle = TurnTo(group, 0f); _last = Angle; _t = 1f; Speed = 0f; }

        public void Grab() { Held = true; _t = 1f; _grabbedAt = Angle; }

        /// <summary>The hand has moved this many degrees since Grab.</summary>
        public void DragTo(float degrees) { if (Held) Angle = _grabbedAt + degrees; }

        public void LetGo()
        {
            if (!Held) return;
            Held = false;
            float carry = Speed * Carry;
            if (carry > MaxCarry) carry = MaxCarry; else if (carry < -MaxCarry) carry = -MaxCarry;
            Nearest(Angle + carry, out float to);
            Settle(to);
        }

        /// <summary>Rolls to a side, the short way round.</summary>
        public void RollTo(int group)
        {
            if (_layout == null || !_layout.HasPegs(group)) return;
            Held = false;
            Settle(TurnTo(group, Angle));
        }

        /// <summary>The next side above (+1) or below (-1) the front one.</summary>
        public void RollBy(int step)
        {
            int front = Front;
            if (front < 0) return;
            int n = _layout.Groups.Count, to = front;
            do to = ((to + step) % n + n) % n; while (to != front && !_layout.HasPegs(to));      // past a side of bare wood
            RollTo(to);
        }

        /// <summary>One frame. True when it has just settled (the landing wobble, the sound).</summary>
        public bool Step(float dt)
        {
            bool landed = false;
            if (Settling)
            {
                _t = Math.Min(1f, _t + dt / _seconds);
                Angle = _from + (_to - _from) * _t * _t * (3f - 2f * _t);
                landed = _t >= 1f && Math.Abs(_to - _from) > 3f;
            }
            if (dt > 0f) Speed += ((Angle - _last) / dt - Speed) * (1f - (float)Math.Exp(-dt / SpeedMemory));
            _last = Angle;
            return landed;
        }

        private void Settle(float to) { _from = Angle; _to = to; _t = 0f; }

        // The roll that puts a side in front, nearest to a given roll.
        private float TurnTo(int group, float near)
        {
            float to = -_layout.AngleOf(group);
            return to + 360f * (float)Math.Round((near - to) / 360f);
        }

        private int Nearest(float angle, out float to)
        {
            int best = -1; to = angle;
            for (int g = 0; _layout != null && g < _layout.Groups.Count; g++)
            {
                if (!_layout.HasPegs(g)) continue;
                float t = TurnTo(g, angle);
                if (best < 0 || Math.Abs(t - angle) < Math.Abs(to - angle)) { best = g; to = t; }
            }
            return best;
        }
    }
}
