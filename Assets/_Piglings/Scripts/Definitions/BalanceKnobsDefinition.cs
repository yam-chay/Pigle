using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// Global tuning knobs over every night (M11.T3): one place to make the whole game faster or slower while balancing,
    /// without editing each night. 1 = as the nights are authored. Every balance-log row records the values in force, so
    /// runs at different settings stay comparable. On NightSession ▸ Balance Knobs; unassigned = 1 / 1.
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Balance Knobs", fileName = "BalanceKnobs")]
    public sealed class BalanceKnobsDefinition : ScriptableObject
    {
        [Tooltip("Every wolf climbs this much faster (2 = twice as fast), on top of the night's robot and wall.")]
        [SerializeField, Min(0.05f)] private float climbSpeedMultiplier = 1f;
        [Tooltip("Wolves spawn this much more often (2 = twice as many: half the night's spawn interval).")]
        [SerializeField, Min(0.05f)] private float spawnRateMultiplier = 1f;

        [Tooltip("And this much faster by how many floors tonight's barn has (#167), for every kind of wolfbot. 1 = as usual, 0 = not set (as 1).")]
        [SerializeField] private ClimbByFloors climbByFloors = new ClimbByFloors();

        /// <summary>× the climb, by the barn's floors.</summary>
        public ClimbByFloors ClimbByFloors => climbByFloors;
        /// <summary>× every climb. The floors come on top (NightSession.ClimbSpeedMultiplier has both).</summary>
        public float ClimbSpeedMultiplier => climbSpeedMultiplier;
        public float SpawnRateMultiplier => spawnRateMultiplier;
    }
}
