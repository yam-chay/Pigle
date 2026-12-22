using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// Game feel (Yam, 2026-12-21: feel gets its own asset, not Visuals): how a moment lands in the hands — the micro-stop
    /// on a hard hit, the optional beat when a deep chain closes, and later the camera shake and timing curves. Visuals keeps what things look like; this keeps how
    /// they feel, so feel can be tuned without touching colours.
    /// On NightSession ▸ Feel. Unassigned = no hit-stop (ThrowController warns once at play start).
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Feel", fileName = "Feel")]
    public sealed class FeelDefinition : ScriptableObject
    {
        // Round 2 (#76, Yam 2026-12-22: "where the hit lands and how hard"): the stop comes from the hit itself.
        [Header("Impact hit-stop (a hard hit knocks a robot loose)")]
        [Tooltip("Hits slower than this (units/s: closing speed along the contact × the mass factor) don't stop time. " +
                 "Set it above a typical ball-on-ball link, so only real hits stop and a chain doesn't stutter.")]
        [SerializeField, Min(0f)] private float impactStopMinSpeed = 5f;
        [Tooltip("A hit this fast or faster gets the longest stop (Max Seconds). In between, the stop grows on an ease-in " +
                 "curve (the share of the way from Min to Full Speed, squared): slow at first, so a hard stone holds clearly longer than a medium one.")]
        [SerializeField, Min(0f)] private float impactStopFullSpeed = 14f;
        [Tooltip("Real seconds of stop for a hit right at Min Speed.")]
        [SerializeField, Min(0f)] private float impactStopMinSeconds = 0.035f;
        [Tooltip("Real seconds of stop for a hit at Full Speed or faster. 0 = the impact stop is off.")]
        [SerializeField, Min(0f)] private float impactStopMaxSeconds = 0.1f;
        [Tooltip("Real seconds after a stop ends before another hit may stop time. Hits in between just play on.")]
        [SerializeField, Min(0f)] private float impactStopCooldown = 0.15f;
        [Tooltip("At most this many impact stops start in any one second, however many hard hits land.")]
        [SerializeField, Min(0)] private int impactStopMaxPerSecond = 3;
        [Tooltip("The game's time scale during an impact stop. 0 = a full freeze; 0.05 = a crawl.")]
        [SerializeField, Range(0f, 1f)] private float impactStopTimeScale = 0f;
        [Tooltip("Real seconds of stop when a Bomb goes off, however many robots it catches. Its victims are pushed, not hit, " +
                 "so their Impact Speed is near 0 and would never stop time. Ignores the Cooldown (the stone often knocks a robot loose " +
                 "just before it reaches the bomb), but counts toward Max Per Second. 0 = the bomb doesn't stop time.")]
        [SerializeField, Min(0f)] private float bombStopSeconds = 0.18f;
        [Tooltip("After a Bomb's freeze, real seconds for the game to ease back from slow to normal speed, so you see what the " +
                 "blast throws. 0 = snap back.")]
        [SerializeField, Min(0f)] private float bombReturnSeconds = 0.35f;
        [Tooltip("How slow that return starts, as a share of normal speed (0.15 = 15%). It eases up to 1 from there.")]
        [SerializeField, Range(0.02f, 1f)] private float bombReturnFrom = 0.15f;
        [Tooltip("Shake (trauma, 0..1) a Bomb adds to the camera. The shake is trauma squared, so 0.4 is barely visible and 1 is " +
                 "the full kick. It plays when the freeze ends. How far and how fast it shakes is on the camera (Camera Shake).")]
        [SerializeField, Range(0f, 1f)] private float bombTrauma = 0.4f;

        [Header("Hit-stop (a chain closes)")]
        [Tooltip("Off by default since round 2: it lands about a second after the cascade, on a calm board (Yam's return " +
                 "on #76), and the impact stop now carries the punch. On = a deep chain still gets a beat when it closes.")]
        [SerializeField] private bool chainCloseStop = false;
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

        public float ImpactStopMinSpeed => impactStopMinSpeed;
        public float ImpactStopFullSpeed => impactStopFullSpeed;
        public float ImpactStopMinSeconds => impactStopMinSeconds;
        public float ImpactStopMaxSeconds => impactStopMaxSeconds;
        public float ImpactStopCooldown => impactStopCooldown;
        public int ImpactStopMaxPerSecond => impactStopMaxPerSecond;
        public float ImpactStopTimeScale => impactStopTimeScale;
        public float BombStopSeconds => bombStopSeconds;
        public float BombReturnSeconds => bombReturnSeconds;
        public float BombReturnFrom => bombReturnFrom;
        public float BombTrauma => bombTrauma;
        public bool ChainCloseStop => chainCloseStop;
        public int HitStopMinDepth => hitStopMinDepth;
        public float HitStopBaseSeconds => hitStopBaseSeconds;
        public float HitStopSecondsPerDepth => hitStopSecondsPerDepth;
        public float HitStopMaxSeconds => hitStopMaxSeconds;
        public float HitStopTimeScale => hitStopTimeScale;
    }
}
