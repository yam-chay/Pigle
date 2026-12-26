using System;

namespace Piglings.Definitions
{
    /// <summary>
    /// How much faster every wolfbot climbs, by how many floors tonight's barn has (#167): × its speed, 1 = as usual. A taller barn is a longer
    /// climb, so without this the way up takes twice as long on the last nights. One table for every kind and every night. 0 = not set yet,
    /// counts as 1 (WaveNightTool fills it in only then). Engine-free (CoreCheck).
    /// </summary>
    [Serializable]
    public sealed class ClimbByFloors
    {
        public float twoFloors, threeFloors, fourFloors, fiveFloors;

        /// <summary>× the climb on a barn with this many floors. Lower than two = two, higher than five = five.</summary>
        public float For(int floors)
        {
            float x = floors <= 2 ? twoFloors : floors == 3 ? threeFloors : floors == 4 ? fourFloors : fiveFloors;
            return x > 0f ? x : 1f;
        }
    }
}
