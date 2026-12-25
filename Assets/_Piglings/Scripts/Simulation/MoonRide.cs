using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// The moon's moves along its path (#125), engine-free (CoreCheck): caught, dragged, let go, or on its way to a night by itself. All
    /// in positions along the path (MoonPath). A press stops it where it is, so it never jumps to a hand that caught it on its way.
    /// </summary>
    public sealed class MoonRide
    {
        private readonly float _secondsPerNight;
        private float _grab, _from, _t, _seconds;
        private bool _wasGoing;

        public float Position { get; private set; }
        /// <summary>The hand has moved it.</summary>
        public bool Held { get; private set; }
        /// <summary>It's on its way to a night by itself.</summary>
        public bool Going { get; private set; }
        public int To { get; private set; }
        /// <summary>The hand is on it (it may not have moved it yet).</summary>
        public bool Pressed { get; private set; }
        /// <summary>The choice isn't made: held, on its way, or stopped on its way by a hand.</summary>
        public bool Moving => Held || Going || (Pressed && _wasGoing);

        public MoonRide(float secondsPerNight) => _secondsPerNight = secondsPerNight;

        /// <summary>Puts it on a night at once.</summary>
        public void Set(float position) { Position = position; Held = Going = Pressed = _wasGoing = false; }

        /// <summary>A hand takes it at a point of the path. It stops there.</summary>
        public void Press(float hand)
        {
            Pressed = true;
            _wasGoing = Going;
            Going = false;
            _grab = Position - hand;
        }

        /// <summary>The hand moves: the moon goes with it, held to the open nights.</summary>
        public void DragTo(float hand, MoonPath path, out float strain)
        {
            strain = 0f;
            if (!Pressed) return;
            Held = true;
            Position = path.Hold(hand + _grab, out strain);
        }

        /// <summary>
        /// Let go. True = it settles on the nearest open night now; false = it was only a click on a moon that stood still, nothing moves.
        /// </summary>
        public bool Release(MoonPath path)
        {
            bool settle = Held || (Pressed && _wasGoing);
            Held = Pressed = _wasGoing = false;
            if (settle) GoTo(path.Nearest(Position));
            return settle;
        }

        public void GoTo(int night)
        {
            if (night < 0) return;
            To = night;
            _from = Position;
            _t = 0f;
            _seconds = Math.Max(0.01f, _secondsPerNight * Math.Min(3f, Math.Max(0.45f, Math.Abs(night - Position))));
            Going = true;
        }

        /// <summary>One frame. True when it has just arrived.</summary>
        public bool Step(float dt)
        {
            if (!Going) return false;
            _t = Math.Min(1f, _t + dt / _seconds);
            Position = _from + (To - _from) * _t * _t * (3f - 2f * _t);
            if (_t < 1f) return false;
            Going = false;
            Position = To;
            return true;
        }
    }
}
