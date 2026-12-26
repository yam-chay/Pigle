using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// Press and hold (#148, Yam: two seconds are confirmation enough): the moon fills while it's held and the night starts when it is full.
    /// Let go early, it empties gently and nothing happened. A short tap only shows what it wants: it fills a little by itself and lets go.
    /// Engine-free (CoreCheck).
    /// </summary>
    public sealed class HoldFill
    {
        private const float TeaseSeconds = 0.9f, TeaseTo = 0.3f;

        private bool _done;
        private float _tease = 1f;      // 0..1 through the hint; 1 = no hint

        /// <summary>0..1: how full the hand has made it.</summary>
        public float Fill { get; private set; }
        /// <summary>0..1: how full it looks (the hint too).</summary>
        public float Shown => Math.Max(Fill, _tease < 1f ? TeaseTo * (float)Math.Sin(_tease * Math.PI) : 0f);
        public bool Teasing => _tease < 1f;

        public void Reset() { Fill = 0f; _done = false; _tease = 1f; }

        /// <summary>It was only tapped.</summary>
        public void Tease() { if (_tease >= 1f && !_done) _tease = 0f; }

        /// <summary>One frame. True once: in the frame it gets full.</summary>
        /// <param name="seconds">From empty to full. <paramref name="emptySeconds"/>: from full to empty.</param>
        public bool Step(float dt, bool held, float seconds, float emptySeconds)
        {
            if (_tease < 1f) _tease = held ? 1f : Math.Min(1f, _tease + dt / TeaseSeconds);
            if (_done) return false;       // full stays full, until Reset
            if (!held)
            {
                Fill = Math.Max(0f, Fill - dt / Math.Max(0.01f, emptySeconds));
                return false;
            }
            Fill = Math.Min(1f, Fill + dt / Math.Max(0.01f, seconds));
            if (Fill < 1f - 1e-5f) return false;
            Fill = 1f;
            _done = true;
            return true;
        }
    }
}
