using System;

namespace Piglings.Presentation
{
    /// <summary>Which music the moment calls for. None = silence (the scene is about to reload).</summary>
    public enum MusicMood { None, Day, Night }

    /// <summary>
    /// The music's crossfades, engine-free so CoreCheck can play a whole night through them (#123: the music must never stop).
    /// A few decks, each an AudioSource in AudioDirector; at most one is the current one, fading to full, the others fade to
    /// silence. A pass of a tune hands over to the next deck while it is still sounding, so there is never a hole. Three
    /// decks, not two: day → night can come in the middle of a hand-over.
    /// </summary>
    public sealed class MusicDecks
    {
        public const int Count = 3;
        private readonly float[] _gain = new float[Count];
        private readonly float[] _seconds = new float[Count];   // how long a full fade takes on this deck

        /// <summary>The deck that plays the music now; -1 = none.</summary>
        public int Current { get; private set; } = -1;
        public float Gain(int deck) => _gain[deck];
        /// <summary>Faded out: its source can be stopped.</summary>
        public bool Silent(int deck) => deck != Current && _gain[deck] <= 0f;

        /// <summary>Hands over to the quietest other deck, which starts from silence. Returns it: play the next clip there.</summary>
        public int Start(float fadeIn, float fadeOut)
        {
            int next = -1;
            for (int i = 0; i < Count; i++)
                if (i != Current && (next < 0 || _gain[i] < _gain[next])) next = i;
            if (Current >= 0) _seconds[Current] = fadeOut;
            _gain[next] = 0f;
            _seconds[next] = fadeIn;
            Current = next;
            return next;
        }

        public void StopAll(float fadeOut)
        {
            if (Current >= 0) _seconds[Current] = fadeOut;
            Current = -1;
        }

        public void Step(float deltaTime)
        {
            for (int i = 0; i < Count; i++) _gain[i] = AudioMath.Approach(_gain[i], i == Current ? 1f : 0f, _seconds[i], deltaTime);
        }

        /// <summary>
        /// Time to start the next pass: the clip has reached its tail (the last Tail seconds repeat its opening, so the next
        /// pass can start under it). A clip too short to have a tail hands over halfway.
        /// </summary>
        public static bool ReachedTail(float time, float length, float tail) => time >= length - Math.Min(Math.Max(0f, tail), length * 0.5f);

        /// <summary>
        /// Where a pass begins when the music goes on after a Retry (#182): the second it was at. Too near the clip's tail to be worth it, or no such
        /// place in this clip = from its start.
        /// </summary>
        public static float GoesOnAt(float seconds, float length, float tail) =>
            float.IsNaN(seconds) || seconds <= 0f || ReachedTail(seconds + 2f, length, tail) ? 0f : seconds;

        /// <summary>
        /// The music's share on the camera's way down to the doors, where the scene reloads: full until From (of the move),
        /// silent by 95 % of it. Tied to the move, not to seconds, so it fits however far and fast the camera goes.
        /// </summary>
        public static float DescentShare(float progress, float from)
        {
            const float silentAt = 0.95f;
            if (progress <= from) return 1f;
            return progress >= silentAt ? 0f : (silentAt - progress) / (silentAt - from);
        }

        /// <summary>
        /// Which tune plays: each night opens with its own (First = the night's index), and after PassesPerTune times through
        /// it the next one takes over, so a long night isn't one tune. -1 = there are none.
        /// </summary>
        public static int Tune(int first, int pass, int passesPerTune, int count)
        {
            if (count <= 0) return -1;
            int i = (first + pass / Math.Max(1, passesPerTune)) % count;
            return i < 0 ? i + count : i;
        }
    }
}
