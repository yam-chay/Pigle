using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// The big combo's "rage" beat (Yam's director, 2026-12-22): the game stops for a moment while the big light bursts,
    /// then eases back into play. Not a long stop — a beat.
    ///
    /// It only says what share of the normal speed applies right now; ThrowController, the one owner of the time scale,
    /// multiplies it in. It counts real seconds (the freeze stops game time, so it can't be measured in it), and only the
    /// frames it was really in force, so an F2 pause in the middle doesn't eat it.
    ///
    /// Why a running freeze is never restarted or lengthened, and why there's a minimum gap: a chain of 15 or 20 reaches
    /// the big milestone again a moment later. Restarting would stretch one beat into a long dead stop; freezing again at
    /// once would stutter. The first beat is the one the player feels; the light still flashes on the later ones.
    ///
    /// Engine-free (no UnityEngine) so Tools/CoreCheck can check the timing.
    /// </summary>
    public sealed class ComboFreeze
    {
        private float _hold, _ease, _holdScale, _elapsed;
        private float _lastStart = float.NegativeInfinity;

        /// <summary>A freeze or its ease back is under way.</summary>
        public bool IsActive { get; private set; }

        /// <summary>Still in the hold itself, before the ease back.</summary>
        public bool IsHolding => IsActive && _elapsed < _hold;

        /// <summary>The share of normal speed right now: 1 when nothing is frozen.</summary>
        public float Scale => IsActive ? ScaleAt(_elapsed, _hold, _ease, _holdScale) : 1f;

        /// <summary>
        /// The share of normal speed <paramref name="t"/> real seconds into a freeze: <paramref name="holdScale"/> for
        /// <paramref name="hold"/> seconds, then up to 1 over <paramref name="ease"/> (ease-in: the share of the way,
        /// squared, so the first moments after the beat are still slow and the burst stays readable). Before 0 and after the
        /// end = 1.
        /// </summary>
        public static float ScaleAt(float t, float hold, float ease, float holdScale)
        {
            float s = Math.Max(0f, Math.Min(holdScale, 1f));
            if (t < 0f) return 1f;
            if (t < hold) return s;
            float d = t - Math.Max(0f, hold);
            if (ease <= 0f || d >= ease) return 1f;
            float k = d / ease;
            return s + (1f - s) * k * k;
        }

        /// <summary>
        /// Starts a freeze at real time <paramref name="now"/>. Refused (false) when <paramref name="hold"/> is 0, a
        /// freeze is still under way, or the last one started less than <paramref name="minGap"/> real seconds ago.
        /// </summary>
        public bool TryStart(float now, float hold, float ease, float holdScale, float minGap)
        {
            if (hold <= 0f || IsActive) return false;
            if (now - _lastStart < Math.Max(0f, minGap)) return false;
            _hold = hold;
            _ease = Math.Max(0f, ease);
            _holdScale = Math.Max(0f, Math.Min(holdScale, 1f));
            _elapsed = 0f;
            _lastStart = now;
            IsActive = true;
            return true;
        }

        /// <summary>Counts on by the real seconds the freeze was in force; ends it after hold + ease.</summary>
        public void Advance(float realSeconds)
        {
            if (!IsActive || realSeconds <= 0f) return;
            _elapsed += realSeconds;
            if (_elapsed >= _hold + _ease) IsActive = false;
        }

        /// <summary>Ends any freeze at once (the night left Running, e.g. the post-run opened).</summary>
        public void Stop() => IsActive = false;
    }
}
