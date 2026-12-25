using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// Everything that slows the game for a moment, in one place: a hit's or bomb's stop (#76, #98), the slow return after a
    /// bomb (#98) and the big combo's freeze (#92). It answers one question: what share of normal speed applies now?
    /// ThrowController, the one owner of the time scale, asks it every frame.
    ///
    /// When several overlap, the slowest wins: they never multiply and never add up. The bomb's slow return waits while
    /// anything holds the game still, so a bomb that also reaches a combo milestone gives one freeze (the longer one)
    /// and then its whole blast in slow motion, not a blast that ran out behind the freeze.
    ///
    /// Real seconds, and only those a beat was really in force: one that starts after this frame's Tick loses nothing.
    /// Engine-free so Tools/CoreCheck can check the overlaps.
    /// </summary>
    public sealed class TimeBeats
    {
        private readonly HitStopTimer _stop = new HitStopTimer();
        private readonly SlowReturn _return = new SlowReturn();
        private readonly ComboFreeze _combo = new ComboFreeze();
        private float _stopScale;   // the running stop's (hits, bombs and chain closes each have their own)
        private bool _stopInForce, _returnInForce, _comboInForce;

        /// <summary>The combo's freeze or its ease back is under way: a hit in it doesn't ask for a stop of its own.</summary>
        public bool ComboActive => _combo.IsActive;

        /// <summary>A stop. The one with the most time left decides; a shorter one arriving during it changes nothing.</summary>
        public void StartStop(float seconds, float timeScale)
        {
            if (seconds <= _stop.Remaining) return;
            _stopScale = Math.Max(0f, Math.Min(timeScale, 1f));
            _stop.Start(seconds);
        }

        /// <summary>The slow way back, after whatever is holding the game still now.</summary>
        public void StartReturn(float seconds, float from) => _return.Start(seconds, from);

        /// <summary>The big combo's freeze; its own rules can refuse it (<see cref="ComboFreeze.TryStart"/>).</summary>
        public bool TryStartCombo(float now, float hold, float ease, float holdScale, float minGap) =>
            _combo.TryStart(now, hold, ease, holdScale, minGap);

        public void EndCombo() => _combo.Stop();

        /// <summary>Counts the real time since the last call, then returns the share of normal speed to use now (1 = nothing).</summary>
        public float Tick(float realSeconds)
        {
            if (_stopInForce) _stop.Advance(realSeconds);
            if (_comboInForce) _combo.Advance(realSeconds);
            if (_returnInForce) _return.Advance(realSeconds);

            _stopInForce = _stop.IsStopping;
            _comboInForce = _combo.IsActive;
            _returnInForce = _return.IsReturning && !_stopInForce && !_combo.IsHolding;

            float share = 1f;
            if (_stopInForce) share = Math.Min(share, _stopScale);
            if (_comboInForce) share = Math.Min(share, _combo.Scale);
            if (_returnInForce) share = Math.Min(share, _return.Scale);
            return share;
        }
    }
}
