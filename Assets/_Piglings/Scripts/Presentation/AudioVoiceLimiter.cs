using System.Collections.Generic;

namespace Piglings.Presentation
{
    /// <summary>What the limiter said: play on this voice (Slot ≥ 0), or don't play. Stole = it took a busier voice.</summary>
    public readonly struct VoiceGrant
    {
        public readonly int Slot; public readonly bool Stole;
        public VoiceGrant(int slot, bool stole) { Slot = slot; Stole = stole; }
        public bool Ok => Slot >= 0;
        public static readonly VoiceGrant Denied = new VoiceGrant(-1, false);
    }

    /// <summary>
    /// Decides which sounds may play when a chain throws dozens at once (#109; Vampire Survivors-style limiting), so a big
    /// chain stays clear and within the Web's voice budget. Plain C# on the caller's clock (real seconds), checked by CoreCheck.
    ///
    /// The rules, in order:
    /// 1. Cooldown: a cue that started less than Cooldown ago doesn't start again (twenty knocks in one frame = one).
    /// 2. Per-cue limit: a cue already playing MaxForCue times doesn't start (0 = no limit of its own).
    /// 3. A free voice, if any.
    /// 4. All voices busy: take the voice of the least important sound playing (the oldest of those), only if the new
    ///    sound is more important. Otherwise drop the new one. So the danger cue and the big boom (priority 10) are always
    ///    heard, and a ball's tick never cuts a knock.
    /// </summary>
    public sealed class AudioVoiceLimiter
    {
        private readonly int[] _cue;
        private readonly int[] _priority;
        private readonly float[] _start;
        private readonly float[] _end;
        private readonly Dictionary<int, float> _lastStart = new Dictionary<int, float>();

        public AudioVoiceLimiter(int slots)
        {
            if (slots < 1) slots = 1;
            _cue = new int[slots]; _priority = new int[slots]; _start = new float[slots]; _end = new float[slots];
            for (int i = 0; i < slots; i++) _end[i] = float.NegativeInfinity;
        }

        public int Slots => _end.Length;

        public bool IsBusy(int slot, float now) => _end[slot] > now;

        public int ActiveCount(float now)
        {
            int n = 0;
            for (int i = 0; i < _end.Length; i++) if (_end[i] > now) n++;
            return n;
        }

        public int ActiveFor(int cue, float now)
        {
            int n = 0;
            for (int i = 0; i < _end.Length; i++) if (_end[i] > now && _cue[i] == cue) n++;
            return n;
        }

        public VoiceGrant Request(int cue, int priority, float now, float duration, int maxForCue, float cooldown)
        {
            if (cooldown > 0f && _lastStart.TryGetValue(cue, out float last) && now - last < cooldown) return VoiceGrant.Denied;
            if (maxForCue > 0 && ActiveFor(cue, now) >= maxForCue) return VoiceGrant.Denied;

            int slot = -1; bool stole = false;
            for (int i = 0; i < _end.Length; i++) if (_end[i] <= now) { slot = i; break; }
            if (slot < 0)
            {
                int weakest = 0;
                for (int i = 1; i < _end.Length; i++)
                    if (_priority[i] < _priority[weakest] || (_priority[i] == _priority[weakest] && _start[i] < _start[weakest])) weakest = i;
                if (_priority[weakest] >= priority) return VoiceGrant.Denied;
                slot = weakest; stole = true;
            }

            _cue[slot] = cue; _priority[slot] = priority; _start[slot] = now;
            _end[slot] = now + (duration > 0f ? duration : 0.01f);
            _lastStart[cue] = now;
            return new VoiceGrant(slot, stole);
        }

        /// <summary>The voice stopped early (stopped by its owner): it is free at once.</summary>
        public void Release(int slot)
        {
            if (slot >= 0 && slot < _end.Length) _end[slot] = float.NegativeInfinity;
        }
    }
}
