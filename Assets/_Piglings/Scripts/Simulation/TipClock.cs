using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// When a little wooden tag comes out and when it goes (#162). A mouse rests on a thing; a finger is held on it. Things are numbers here
    /// (0 = nothing). Any move, press or tap hides the tag at once. Engine-free (CoreCheck); TipHand reads the hand, TipsView draws.
    /// </summary>
    public sealed class TipClock
    {
        /// <summary>Seconds the mouse rests, and a finger is held.</summary>
        public float Rest = 1.5f, Press = 0.5f;
        /// <summary>One was just open: the next thing's comes after this rest, for so long (seconds).</summary>
        public float NextRest = 0.2f, NextFor = 0.8f;
        /// <summary>After a finger has lifted its tag stays this long (seconds).</summary>
        public float Stay = 5f;
        /// <summary>A hand trembles: less than this isn't a move (pixels). A finger gets twice as much.</summary>
        public float Slip = 6f;

        private float _x, _y, _still, _soon, _stays;
        private int _under;
        private bool _armed, _down, _spent;

        /// <summary>The thing whose tag is out; 0 = none.</summary>
        public int Open { get; private set; }
        /// <summary>The finger on the screen brought a tag out: until it lifts, that touch does nothing else.</summary>
        public bool Held { get; private set; }

        /// <summary>Tags may not show now (a throw, the camera, the switch…).</summary>
        /// <param name="down">A finger is on the screen.</param>
        public void Block(bool down)
        {
            Open = 0;
            _still = _soon = 0f;
            _armed = false;
            _spent = _down = down;
            if (!down) Held = false;
        }

        public void Mouse(float dt, int under, float x, float y, bool pressed)
        {
            Held = _down = false;
            bool moved = Moved(x, y, Slip);
            if (pressed)
            {
                // It meant something else, and wants to see what comes of it: nothing opens until the mouse moves again.
                Hide(false);
                _armed = false;
                _under = under;
                Stand(x, y);
                return;
            }
            if (moved)
            {
                Hide(true);
                Stand(x, y);
                _armed = true;
            }
            if (under != _under)
            {
                // The thing came to the hand (a wolfbot climbs by, the camera arrived), not the hand to the thing: nobody asked.
                if (!moved && (x != _lastX || y != _lastY)) _armed = true;
                else if (!moved) _armed = false;
                _under = under;
                _still = 0f;
                if (Open != under) Hide(true);
            }
            _lastX = x; _lastY = y;
            _soon = Math.Max(0f, _soon - dt);
            if (under == 0 || !_armed || Open == under) return;
            _still += dt;
            if (_still >= (_soon > 0f ? NextRest : Rest)) Open = under;
        }

        private float _lastX, _lastY;

        public void Finger(float dt, int under, float x, float y, bool down)
        {
            if (down && !_down)
            {
                Hide(false);
                Held = _spent = false;
                _under = under;
                Stand(x, y);
            }
            _down = down;
            if (!down)
            {
                Held = false;
                if (Open != 0 && (_stays -= dt) <= 0f) Open = 0;
                return;
            }
            if (_spent) return;
            if (Moved(x, y, Slip * 2f) || (Open == 0 && under != _under)) { Hide(false); _spent = true; return; }
            if (Open != 0 || under == 0) return;
            _still += dt;
            if (_still < Press) return;
            Open = under;
            Held = true;
            _stays = Stay;
        }

        private void Hide(bool next)
        {
            if (Open != 0) _soon = next ? NextFor : 0f;
            Open = 0;
        }

        private void Stand(float x, float y) { _x = _lastX = x; _y = _lastY = y; _still = 0f; }
        private bool Moved(float x, float y, float slip) => (x - _x) * (x - _x) + (y - _y) * (y - _y) > slip * slip;
    }
}
