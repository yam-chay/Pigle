using System;
using System.Collections.Generic;

namespace Piglings.Simulation
{
    /// <summary>
    /// The nights as stops on the moon's way over the barn (#125), engine-free (CoreCheck). A position is a number along the way: 0 = night 1,
    /// 1.5 = halfway between nights 2 and 3. From it comes where the moon hangs and how many floors the tower has, so the
    /// tower moves with the hand and never jumps.
    /// </summary>
    public sealed class MoonPath
    {
        private const float Give = 0.22f, MaxGive = 0.45f;   // past the last open night the moon gives a little, and comes back

        private readonly int[] _floors;
        private readonly bool[] _open;
        private readonly int _last = -1;   // the last night that can be played

        public int Count => _floors.Length;

        public MoonPath(IReadOnlyList<int> floors, IReadOnlyList<bool> open)
        {
            _floors = new int[floors.Count];
            _open = new bool[floors.Count];
            for (int i = 0; i < _floors.Length; i++)
            {
                _floors[i] = floors[i];
                _open[i] = open[i];
                if (_open[i]) _last = i;
            }
        }

        /// <summary>A position's place on the arc: across -1..1, and how far below the top (0 in the middle, 1 at the ends).</summary>
        public (float across, float below) At(float position)
        {
            float k = Count < 2 ? 0f : position / (Count - 1) * 2f - 1f;
            return (k, k * k);
        }

        /// <summary>The position under a point across the arc (-1..1), not yet held to the open nights.</summary>
        public float PositionAt(float across) => Count < 2 ? 0f : (across + 1f) / 2f * (Count - 1);

        /// <summary>
        /// Where the moon goes when the hand is at <paramref name="wanted"/>: not before night 1, and only a little past the last open night.
        /// <paramref name="strain"/> is how far the hand pulls past it (0 = not): the next night's lock shakes.
        /// </summary>
        public float Hold(float wanted, out float strain)
        {
            strain = 0f;
            if (wanted < 0f || _last < 0) return 0f;
            if (wanted <= _last) return wanted;
            if (_last == Count - 1) return _last;
            strain = wanted - _last;
            return _last + Math.Min(MaxGive, strain * Give);
        }

        /// <summary>The night the moon settles on from here: the nearest one that can be played (-1 = none).</summary>
        public int Nearest(float position)
        {
            int best = -1;
            for (int i = 0; i < Count; i++)
                if (_open[i] && (best < 0 || Math.Abs(i - position) < Math.Abs(best - position))) best = i;
            return best;
        }

        public bool IsOpen(int night) => night >= 0 && night < Count && _open[night];
        public int FloorsOf(int night) => _floors[night];

        /// <summary>The tower's height at a position, in floors: whole at every night, easing from one to the next between them.</summary>
        public float FloorsAt(float position)
        {
            if (Count == 0) return 0f;
            int i = (int)Math.Floor(position);
            if (i < 0) return _floors[0];
            if (i >= Count - 1) return _floors[Count - 1];
            float t = position - i;
            return _floors[i] + (_floors[i + 1] - _floors[i]) * t * t * (3f - 2f * t);
        }

        /// <summary>The tallest tower the moon can reach: the floors to have ready, and what the camera must fit.</summary>
        public int MostFloors()
        {
            int most = 0;
            for (int i = 0; i <= _last; i++) most = Math.Max(most, _floors[i]);   // a locked one on the way is passed over too
            // The give past the last open night leans toward the next one.
            if (_last >= 0 && _last < Count - 1) most = Math.Max(most, (int)Math.Ceiling(FloorsAt(_last + MaxGive) - 1e-4f));
            return most;
        }
    }
}
