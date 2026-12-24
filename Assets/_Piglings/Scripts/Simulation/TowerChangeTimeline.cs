using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// How the tower turns into another night's tower (#108), as one timeline of plain numbers — engine-free, so
    /// Tools/CoreCheck can check that nothing jumps where the tower is really rebuilt:
    ///
    ///   0 ─roof lifts─▶ LiftEnds ─floors leaving slide out─▶ SwapAt (the rebuild) ─roof to its new height, new floors slide in─▶ LandStarts ─roof drops on─▶ Duration
    ///
    /// The roof lifts and lands even when the two nights have the same tower, so picking a night always moves something.
    /// </summary>
    public readonly struct TowerChangeTimeline
    {
        public readonly float LiftEnds, SwapAt, LandStarts, Duration;
        private readonly float _oldTop, _newTop, _lift, _floorSeconds, _stagger;

        /// <param name="oldTop">The roof's height now; <paramref name="newTop"/> its height on the other night (world y).</param>
        /// <param name="leaving">Floors that go (a shorter tower); <paramref name="coming"/> floors that arrive (a taller one).</param>
        /// <param name="lift">How far the roof lifts off the tower while the floors move.</param>
        /// <param name="floorSeconds">One floor's slide; each next one starts <paramref name="stagger"/> later.</param>
        public TowerChangeTimeline(float oldTop, float newTop, int leaving, int coming, float lift, float liftSeconds,
                                   float floorSeconds, float stagger, float landSeconds)
        {
            _oldTop = oldTop; _newTop = newTop; _lift = Math.Max(0f, lift);
            _floorSeconds = Math.Max(0.01f, floorSeconds); _stagger = Math.Max(0f, stagger);
            LiftEnds = Math.Max(0.01f, liftSeconds);
            SwapAt = LiftEnds + Slides(leaving, _floorSeconds, _stagger);
            // Even with nothing arriving the roof needs the time to come down to a shorter tower.
            float settle = Slides(coming, _floorSeconds, _stagger);
            if (settle <= 0f && Math.Abs(newTop - oldTop) > 0.001f) settle = _floorSeconds;
            LandStarts = SwapAt + settle;
            Duration = LandStarts + Math.Max(0.01f, landSeconds);
        }

        private static float Slides(int floors, float seconds, float stagger) => floors <= 0 ? 0f : seconds + (floors - 1) * stagger;

        /// <summary>The roof's height at time t: up off the old tower, over to the new height, down onto it.</summary>
        public float RoofY(float t)
        {
            if (t <= LiftEnds) return _oldTop + _lift * Smooth(t / LiftEnds);
            if (t <= SwapAt) return _oldTop + _lift;
            if (t < LandStarts) return _oldTop + (_newTop - _oldTop) * Smooth((t - SwapAt) / (LandStarts - SwapAt)) + _lift;
            float fall = Clamp01((t - LandStarts) / (Duration - LandStarts));
            return _newTop + _lift * (1f - fall * fall);   // speeds up like a fall: it lands, it doesn't settle
        }

        /// <summary>A leaving floor's way out, 0 (in its place) → 1 (gone). The top floor is k = 0 and goes first.</summary>
        public float OutAt(float t, int k)
        {
            float x = Clamp01((t - LiftEnds - k * _stagger) / _floorSeconds);
            return x * x;
        }

        /// <summary>An arriving floor's distance from its place, 1 (still outside) → 0 (in). The lowest new floor is k = 0 and comes first.</summary>
        public float InAt(float t, int k)
        {
            float left = 1f - Clamp01((t - SwapAt - k * _stagger) / _floorSeconds);
            return left * left;
        }

        private static float Smooth(float t) { t = Clamp01(t); return t * t * (3f - 2f * t); }
        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
