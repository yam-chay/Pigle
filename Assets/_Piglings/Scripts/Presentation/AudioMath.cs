using System;

namespace Piglings.Presentation
{
    /// <summary>
    /// The sound's numbers (#109), engine-free so Tools/CoreCheck can check them: how a hit's strength becomes volume and
    /// pitch, how a chain step or a level raises the pitch (capped, so a long chain never turns shrill), and the clamps.
    /// Pitch is worked in semitones (musical steps) and turned into a playback ratio once at the end.
    /// </summary>
    /// <summary>The ladder a chain climbs (mirrors Definitions' ChainScale; AudioDirector maps it).</summary>
    public enum PitchLadder { Pentatonic, WholeTone, Free }

    public static class AudioMath
    {
        /// <summary>A hit's place between "silent" and "full", 0..1. Below silent it's 0 (and Audible says no).</summary>
        public static float StrengthShare(float strength, float silentBelow, float fullAt)
        {
            if (float.IsNaN(strength)) return 0f;
            if (fullAt <= silentBelow) return strength >= fullAt ? 1f : 0f;
            return Clamp01((strength - silentBelow) / (fullAt - silentBelow));
        }

        /// <summary>A surface touch this weak makes no sound (a ball settling on a hold). NaN is never audible.</summary>
        public static bool Audible(float strength, float silentBelow) => strength >= silentBelow;

        /// <summary>The weakest audible hit plays at Quietest, the strongest at 1.</summary>
        public static float StrengthVolume(float share, float quietest)
        {
            quietest = Clamp01(quietest);
            return quietest + (1f - quietest) * Clamp01(share);
        }

        /// <summary>Weak hits at AtWeak semitones, strong ones at AtStrong, straight in between.</summary>
        public static float StrengthSemitones(float share, float atWeak, float atStrong) => atWeak + (atStrong - atWeak) * Clamp01(share);

        /// <summary>
        /// Steps × PerStep semitones, held within ± Cap. No steps (or a negative count) = 0: the first knock of a chain and a
        /// level-1 peg play at their own pitch.
        /// </summary>
        public static float StepSemitones(int steps, float perStep, float cap)
        {
            if (steps <= 0 || perStep == 0f) return 0f;
            cap = Math.Abs(cap);
            float raw = steps * perStep;
            return raw > cap ? cap : raw < -cap ? -cap : raw;
        }

        /// <summary>
        /// The chain's climb in semitones (P-audio-003, musical): step n of a major pentatonic (0, 2, 4, 7, 9, 12, 14…) or a
        /// whole-tone ladder (0, 2, 4, 6…), or Free = n × PerStep. With a ladder, PerStep only says on (≠ 0) and its sign the
        /// direction. Held within ± Cap; a ladder note above the cap is not played — the cap itself is (7 = a fifth up).
        /// </summary>
        public static float ChainSemitones(int steps, PitchLadder ladder, float perStep, float cap)
        {
            if (steps <= 0 || perStep == 0f) return 0f;
            if (ladder == PitchLadder.Free) return StepSemitones(steps, perStep, cap);
            float up;
            if (ladder == PitchLadder.WholeTone) up = steps * 2f;
            else
            {
                int octave = steps / 5, degree = steps % 5;
                up = octave * 12 + (degree == 0 ? 0 : degree == 1 ? 2 : degree == 2 ? 4 : degree == 3 ? 7 : 9);
            }
            cap = Math.Abs(cap);
            if (up > cap) up = cap;
            return perStep < 0f ? -up : up;
        }

        /// <summary>
        /// The other sounds' share while a ducking cue (danger, the big boom) is on: DuckTo until DuckUntil, then back to 1
        /// over Release. The Web mixer can't duck (volume only), so this is done per voice in code.
        /// </summary>
        public static float DuckShare(float now, float duckUntil, float duckTo, float release)
        {
            duckTo = Clamp01(duckTo);
            if (now < duckUntil) return duckTo;
            float t = now - duckUntil;
            if (release <= 0f || t >= release || float.IsInfinity(t)) return 1f;
            return duckTo + (1f - duckTo) * (t / release);
        }

        /// <summary>
        /// Which chain-end moment a closed chain earns (Yam, 2026-12-24: once, at the end, only when big enough): -1 below the
        /// first milestone, else the index of the highest milestone reached (0 = the sting … last = the big boom). Milestones
        /// are expected rising; no repeats — a chain closes once.
        /// </summary>
        public static int ChainEndTier(int dropped, int[] milestones)
        {
            if (milestones == null || milestones.Length == 0 || dropped <= 0) return -1;
            int tier = -1;
            for (int i = 0; i < milestones.Length; i++) if (milestones[i] > 0 && dropped >= milestones[i]) tier = i;
            return tier;
        }

        /// <summary>
        /// How big the boom is, 0..1: 0 at the top milestone, growing straight to 1 at Cap robots, then held — like the
        /// chain-close camera shake, it escalates with the chain instead of jumping to full.
        /// </summary>
        public static float ChainEndIntensity(int dropped, int topMilestone, int capRobots)
        {
            if (dropped <= topMilestone) return 0f;
            if (capRobots <= topMilestone) return 1f;
            return Clamp01((float)(dropped - topMilestone) / (capRobots - topMilestone));
        }

        /// <summary>Straight between A (t = 0) and B (t = 1), t clamped.</summary>
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);

        /// <summary>Semitones → playback ratio: +12 = ×2 (an octave up), −12 = ×0.5.</summary>
        public static float Ratio(float semitones) => (float)Math.Pow(2.0, semitones / 12.0);

        /// <summary>The final pitch, always inside [min, max] (the Web plays positive pitch only, so min is kept above 0).</summary>
        public static float Pitch(float semitones, float minPitch, float maxPitch)
        {
            if (minPitch < 0.01f) minPitch = 0.01f;
            if (maxPitch < minPitch) maxPitch = minPitch;
            float p = Ratio(semitones);
            return p < minPitch ? minPitch : p > maxPitch ? maxPitch : p;
        }

        /// <summary>A 0..1 volume as mixer decibels (−80 dB = silent).</summary>
        public static float ToDecibels(float volume) => volume <= 0.0001f ? -80f : 20f * (float)Math.Log10(Math.Min(volume, 1f));

        /// <summary>Stereo pan from where the sound is on screen: −Amount at the left edge, +Amount at the right.</summary>
        public static float Pan(float x, float centreX, float halfWidth, float amount)
        {
            if (halfWidth <= 0f) return 0f;
            float side = (x - centreX) / halfWidth;
            side = side > 1f ? 1f : side < -1f ? -1f : side;
            return side * Clamp01(amount);
        }

        /// <summary>Moves a volume towards a target, a full 0 → 1 taking Seconds (music fades), never overshooting.</summary>
        public static float Approach(float current, float target, float seconds, float deltaTime)
        {
            if (seconds <= 0f) return target;
            float step = deltaTime / seconds;
            return current < target ? Math.Min(target, current + step) : Math.Max(target, current - step);
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>
    /// Picks a clip variation at random, never the one it picked last (P-audio-006). One per cue; plain C#, so CoreCheck
    /// checks it with a seeded Random.
    /// </summary>
    public sealed class NoRepeatPicker
    {
        private int _last = -1;

        public int Next(int count, Random random)
        {
            if (count <= 0) return -1;
            if (count == 1) return _last = 0;
            if (_last >= count) _last = -1;   // the list got shorter while playing (Play-mode tuning)
            int i = random.Next(_last < 0 ? count : count - 1);
            if (_last >= 0 && i >= _last) i++;   // skip over the last one
            return _last = i;
        }
    }
}
