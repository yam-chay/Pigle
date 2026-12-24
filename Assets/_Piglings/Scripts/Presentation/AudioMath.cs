using System;

namespace Piglings.Presentation
{
    /// <summary>The ladder a chain climbs (mirrors Definitions' ChainScale; AudioDirector maps it).</summary>
    public enum PitchLadder { Pentatonic, WholeTone, Free }

    /// <summary>
    /// The sound's numbers (#109), engine-free so Tools/CoreCheck can check them: how a hit's strength becomes volume and
    /// pitch, how a chain step or a level raises the pitch (capped, so a long chain never turns shrill), and the clamps.
    /// Pitch is worked in semitones (musical steps) and turned into a playback ratio once at the end.
    /// </summary>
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
        /// A note of the ladder in semitones. Degree 0 is the sound's own pitch, 1 the next note up, -1 the next one down:
        /// major pentatonic … -5, -3, 0, 2, 4, 7, 9, 12, 14 …, whole tones … -2, 0, 2, 4 …, or Free = degree × PerStep.
        /// </summary>
        public static float LadderNote(int degree, PitchLadder ladder, float perStep)
        {
            if (ladder == PitchLadder.Free) return degree * perStep;
            if (ladder == PitchLadder.WholeTone) return degree * 2f;
            int octave = degree >= 0 ? degree / 5 : -((4 - degree) / 5);   // rounds down, so -1 is the 9 of the octave below
            int note = degree - octave * 5;
            return octave * 12 + (note == 0 ? 0 : note == 1 ? 2 : note == 2 ? 4 : note == 3 ? 7 : 9);
        }

        /// <summary>
        /// Which rung of the ladder a chain's step plays: the contour's own list (0, 2, 1, 3…), and past its end its last
        /// three rungs again and again — a long chain keeps moving at the top instead of hammering one note. No contour =
        /// one rung per step.
        /// </summary>
        public static int ContourDegree(int step, int[] contour)
        {
            if (step < 0) step = 0;
            if (contour == null || contour.Length == 0) return step;
            if (step < contour.Length) return contour[step];
            int tail = Math.Min(3, contour.Length);
            return contour[contour.Length - tail + (step - contour.Length) % tail];
        }

        /// <summary>
        /// The chain's note in semitones (P-audio-003): the contour's rung for this step, counted from the chain's own start
        /// rung, on the ladder. All chains share one key, so a chain starting lower is another phrase of the same tune. A note
        /// above Cap plays Cap. PerStep 0 = the cue doesn't climb; with a scale only its sign counts (negative = downwards).
        /// </summary>
        public static float ChainSemitones(int step, int startDegree, int[] contour, PitchLadder ladder, float perStep, float cap)
        {
            if (perStep == 0f) return 0f;
            float up = LadderNote(startDegree + ContourDegree(step, contour), ladder, Math.Abs(perStep));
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

        /// <summary>A music phrase's volume share: up over FadeIn, full, down over FadeOut to 0 at its end.</summary>
        public static float PhraseShare(float elapsed, float length, float fadeIn, float fadeOut)
        {
            if (elapsed < 0f || elapsed >= length) return 0f;
            float up = fadeIn <= 0f ? 1f : Clamp01(elapsed / fadeIn);
            float down = fadeOut <= 0f ? 1f : Clamp01((length - elapsed) / fadeOut);
            return up < down ? up : down;
        }

        /// <summary>
        /// The silence after a music phrase: Longest in hour 1, shrinking to Shortest at LastHour, ± a quarter at random
        /// (Roll 0..1) so the ear can't count it. The night closes in without new music.
        /// </summary>
        public static float Breath(int hour, int lastHour, float longest, float shortest, float roll)
        {
            float t = lastHour <= 1 ? 1f : (hour - 1f) / (lastHour - 1f);
            return Lerp(longest, shortest, t) * (0.75f + 0.5f * Clamp01(roll));
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>
    /// Round robin that doesn't sound like one (P-audio-006): every variation plays once, in random order, before any plays
    /// again. The half of the bag that played last can't open the next one, so between two plays of the same variation there
    /// are always at least Count / 2 others (integer division), across the bags too. Plain C#, checked by CoreCheck.
    ///
    /// Peek, then Take: a sound the voice limiter refuses was never heard, so its variation must stay next in line.
    /// </summary>
    public sealed class ShuffleBag
    {
        private int[] _order = new int[0];
        private int _next;

        /// <summary>The next variation, 0..count-1 (-1 = there are none). The same answer until Take.</summary>
        public int Peek(int count, Random random)
        {
            if (count <= 0) return -1;
            if (_order.Length != count)   // the first pick, or the list changed while playing (Play-mode tuning)
            {
                _order = new int[count];
                for (int i = 0; i < count; i++) _order[i] = i;
                Shuffle(0, count, random);
                _next = 0;
            }
            else if (_next >= count)
            {
                int recent = count / 2;
                Shuffle(0, count - recent, random);   // the older half, so the first `recent` places come from it
                Shuffle(recent, count, random);       // then the rest mixes with the recent half
                _next = 0;
            }
            return _order[_next];
        }

        public void Take() => _next++;

        public int Next(int count, Random random)
        {
            int i = Peek(count, random);
            if (i >= 0) Take();
            return i;
        }

        private void Shuffle(int from, int to, Random random)
        {
            for (int i = to - 1; i > from; i--)
            {
                int j = random.Next(from, i + 1);
                int t = _order[i]; _order[i] = _order[j]; _order[j] = t;
            }
        }
    }
}
