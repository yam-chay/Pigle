using System;

namespace Piglings.Simulation
{
    // How the special wolfbots move (#163), as clocks without the engine: RobotController asks them each physics step, RobotView
    // draws the tell from the same numbers, and CoreCheck runs them. Time stands still while the wall does.

    public enum JumpPart { Climb, Crouch, Leap }

    /// <summary>The jumper: climbs slowly, crouches (the tell, and the moment to throw), leaps. Over and over.</summary>
    public sealed class JumpClock
    {
        private readonly float _climb, _crouch, _leap, _climbShare, _leapShare;
        private float _at;

        public JumpClock(float climbSeconds, float climbShare, float crouchSeconds, float leapSeconds, float leapShare)
        {
            _climb = Math.Max(0f, climbSeconds);
            _crouch = Math.Max(0.1f, crouchSeconds);   // never a leap without its tell
            _leap = Math.Max(0.05f, leapSeconds);
            _climbShare = climbShare;
            _leapShare = leapShare;
        }

        public JumpPart Part => _at < _climb ? JumpPart.Climb : _at < _climb + _crouch ? JumpPart.Crouch : JumpPart.Leap;

        /// <summary>How far through the part it is, 0 to 1.</summary>
        public float Progress
        {
            get
            {
                switch (Part)
                {
                    case JumpPart.Climb: return _at / _climb;
                    case JumpPart.Crouch: return (_at - _climb) / _crouch;
                    default: return Math.Min(1f, (_at - _climb - _crouch) / _leap);
                }
            }
        }

        /// <summary>One step on. Returns × its climb speed for this step.</summary>
        public float Step(float seconds)
        {
            var part = Part;
            _at += seconds;
            if (_at >= _climb + _crouch + _leap) _at = 0f;
            return part == JumpPart.Climb ? _climbShare : part == JumpPart.Crouch ? 0f : _leapShare;
        }

        /// <summary>× a plain wolfbot's climb over a whole round.</summary>
        public float Average => (_climb * _climbShare + _leap * _leapShare) / (_climb + _crouch + _leap);
    }

    /// <summary>The one with the dish: hears the nearest wolfbot, turns the dish to it (the tell), then climbs away from it.</summary>
    public sealed class DishEar
    {
        private readonly float _listen;
        private float _heardFor;

        public DishEar(float listenSeconds) => _listen = Math.Max(0f, listenSeconds);

        /// <summary>The side the sound comes from: -1 left, 1 right, 0 = nobody near.</summary>
        public int Side { get; private set; }
        /// <summary>It has heard enough and is on its way.</summary>
        public bool Moving => Side != 0 && _heardFor >= _listen;

        /// <summary>
        /// One step on, with the side of the nearest wolfbot it can hear (0 = none). A sound from the other side starts the listening
        /// again, so between two of them it stays where it is. Returns which way it climbs: -1, 0 or 1.
        /// </summary>
        public int Step(float seconds, int side)
        {
            if (side != Side) { Side = side; _heardFor = 0f; }
            else if (side != 0) _heardFor += seconds;
            return Moving ? -Side : 0;
        }
    }

    /// <summary>
    /// A group of dishes (#167): hears a stone, turns the dishes to it (the tell), opens to the sides, and closes again when it's quiet.
    /// </summary>
    public sealed class GroupFan
    {
        private readonly float _listen, _opens, _stays, _closes;
        private float _heardFor, _stay, _open;

        public GroupFan(float listenSeconds, float openSeconds, float staySeconds, float closeSeconds)
        {
            _listen = Math.Max(0f, listenSeconds);
            _opens = Math.Max(0.02f, openSeconds);
            _stays = Math.Max(0f, staySeconds);
            _closes = Math.Max(0.02f, closeSeconds);
        }

        /// <summary>The side the stone is on: -1 left, 1 right, 0 = quiet. Kept while the group stays open.</summary>
        public int Side { get; private set; }
        /// <summary>0 = closed, 1 = open. Starts and ends softly.</summary>
        public float Open => _open * _open * (3f - 2f * _open);

        /// <summary>One step on, with the side of the nearest stone it can hear (0 = none).</summary>
        public void Step(float seconds, int side)
        {
            bool opening = false;
            if (side != 0)
            {
                Side = side;
                _heardFor += seconds;
                if (_heardFor >= _listen) { _stay = _stays; opening = true; }
            }
            else _heardFor = 0f;
            if (!opening && _stay > 0f) { _stay -= seconds; opening = true; }
            if (!opening && side == 0) Side = 0;
            _open = opening ? Math.Min(1f, _open + seconds / _opens) : Math.Max(0f, _open - seconds / _closes);
        }
    }

    /// <summary>
    /// The one with the plungers: the first hit pulls one hand off the wall and it slides down a little; the second drops it. A bomb
    /// tears both off at once.
    /// </summary>
    public sealed class PlungerGrip
    {
        private readonly float _distance, _seconds, _safe;
        private float _since = -1f;   // seconds since the hand came off; under 0 = both still hold
        private int _more;            // hits it still takes without falling

        /// <param name="hits">Hits it takes, the one that drops it included (its level on the wolf's tree, #164).</param>
        public PlungerGrip(float slipDistance, float slipSeconds, float safeSeconds, int hits = 2)
        {
            _more = Math.Max(1, hits) - 1;
            _distance = Math.Max(0f, slipDistance);
            _seconds = Math.Max(0.02f, slipSeconds);
            _safe = Math.Max(0f, safeSeconds);
        }

        public bool Slipped => _since >= 0f;
        public bool Sliding => Slipped && _since < _seconds;

        /// <summary>
        /// It was hit. True = it still holds on. For a moment after the first hit nothing counts, or the same stone, bouncing between it
        /// and a hold, would use up both hits.
        /// </summary>
        public bool Holds(bool blast)
        {
            if (blast) return false;
            if (Slipped && _since < _safe) return true;
            if (_more <= 0) return false;
            _more--;
            _since = 0f;   // it slides again
            return true;
        }

        /// <summary>One step on. Returns how far down it slides in this step (world units): fast at first, then it catches itself.</summary>
        public float Step(float seconds)
        {
            if (!Slipped) return 0f;
            float from = Slid(_since);
            _since += seconds;
            return Slid(_since) - from;
        }

        private float Slid(float since)
        {
            float left = 1f - Math.Min(1f, since / _seconds);
            return _distance * (1f - left * left);
        }
    }
}
