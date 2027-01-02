using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// The ghost hand that shows a throw (#190): it comes, presses, drags, waits there so the line can be read, lets go and leaves, over and over until the
    /// player does it himself. Only the timing. Engine-free (CoreCheck); LessonGuide runs it, LessonTags draws it.
    /// </summary>
    public sealed class GhostDrag
    {
        private const float Comes = 0.35f, Presses = 0.25f, Drags = 1f, Waits = 0.55f, Goes = 0.3f, Rests = 0.8f;
        /// <summary>One whole time round (seconds).</summary>
        public const float Round = Comes + Presses + Drags + Waits + Goes + Rests;

        private float _t;

        public void Restart() => _t = 0f;
        /// <param name="dt">Real seconds: a stop in the game doesn't stop the hand.</param>
        public void Step(float dt) { _t += Math.Max(0f, dt); if (_t >= Round) _t %= Round; }

        /// <summary>0..1: how much of the hand is there.</summary>
        public float Seen => _t < Comes ? _t / Comes : _t < LetsGo ? 1f : Math.Max(0f, 1f - (_t - LetsGo) / Goes);
        /// <summary>It is pressed down: this is when the line shows.</summary>
        public bool Down => _t >= Comes + Presses * 0.5f && _t < LetsGo;
        /// <summary>0..1 along its way, soft at both ends.</summary>
        public float Along
        {
            get
            {
                float t = Math.Max(0f, Math.Min(1f, (_t - Comes - Presses) / Drags));
                return t * t * (3f - 2f * t);
            }
        }

        private static float LetsGo => Comes + Presses + Drags + Waits;
    }
}
