using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// Game feel (Yam, 2026-12-21: feel gets its own asset, not Visuals): how a moment lands in the hands — the beat when a
    /// deep chain closes, and later the camera shake and timing curves. Visuals keeps what things look like; this keeps how
    /// they feel, so feel can be tuned without touching colours.
    /// On NightSession ▸ Feel. Unassigned = no hit-stop (ThrowController warns once at play start).
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Feel", fileName = "Feel")]
    public sealed class FeelDefinition : ScriptableObject
    {
        [Header("Hit-stop (a chain closes)")]
        [Tooltip("A closed chain this deep or deeper freezes the game for a beat, so a big chain lands. Shallower: no stop. " +
                 "Depth 1 = a robot knocked loose by a falling ball. At least 1, so a miss never stops.")]
        [SerializeField, Min(1)] private int hitStopMinDepth = 2;
        [Tooltip("Real seconds of stop for a chain exactly at Min Depth.")]
        [SerializeField, Min(0f)] private float hitStopBaseSeconds = 0.06f;
        [Tooltip("Real seconds added for each depth past Min Depth.")]
        [SerializeField, Min(0f)] private float hitStopSecondsPerDepth = 0.03f;
        [Tooltip("The longest a stop can be, however deep the chain. Overlapping closes never add up: the longest one left wins.")]
        [SerializeField, Min(0f)] private float hitStopMaxSeconds = 0.25f;
        [Tooltip("The game's time scale during the stop. 0 = a full freeze; 0.05 = a crawl. After the stop, time goes back to " +
                 "what it was (fast-forward stays fast).")]
        [SerializeField, Range(0f, 1f)] private float hitStopTimeScale = 0f;

        public int HitStopMinDepth => hitStopMinDepth;
        public float HitStopBaseSeconds => hitStopBaseSeconds;
        public float HitStopSecondsPerDepth => hitStopSecondsPerDepth;
        public float HitStopMaxSeconds => hitStopMaxSeconds;
        public float HitStopTimeScale => hitStopTimeScale;
    }
}
