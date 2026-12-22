using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>Immutable design data for one robot type. Never modified at runtime.</summary>
    [CreateAssetMenu(menuName = "Piglings/Robot Definition", fileName = "Robot_")]
    public sealed class RobotDefinition : ScriptableObject
    {
        [Tooltip("Save key: this robot type's ball stats are saved under this id. Never rename it once players have a " +
                 "save — their progress would be orphaned (it'd need a migration in ProfileJson).")]
        [SerializeField] private string id = "wolfbot_basic";
        [Tooltip("SCORE: what this robot adds to its chain when it's knocked loose (any cause: stone, ball, bomb, a split piece). " +
                 "Also what the dawn sweep scores for it, flat. (Moved here from the Scoring asset's Wolf Value, R2.)")]
        [SerializeField, Min(0)] private int scoreValue = 10;
        [SerializeField, Min(0f)] private float climbSpeed = 0.35f;         // units / second
        [Tooltip("Gameplay truth: how long a hit robot holds on before its ball drops (the Break state). The Break clip " +
                 "is timed to this, never the other way round.")]
        [SerializeField, Min(0f)] private float breakDuration = 0.6f;
        [Tooltip("Editor check only (never read in play): the robot's Break clip. A warning shows when its length differs " +
                 "from Break Duration, so the animation and the gameplay never drift apart silently.")]
        [SerializeField] private AnimationClip breakClip;

        // The knock-loose reaction (#83, KnockPush): the ball starts its fall with the push and spin of the hit that
        // knocked it loose — from where it landed on the robot and how hard. Share and Min at 0 = no push (before #83).
        [Header("Knock-loose reaction (KnockPush)")]
        [Tooltip("How much of the hit the robot takes: share of the hitter's closing speed (along the line from the " +
                 "contact into the robot's centre), times the mass factor (1 for equal masses). 0 = no carry.")]
        [SerializeField, Range(0f, 1.5f)] private float knockShare = 0f;
        [Tooltip("A grazing hit (near the robot's edge) pushes along the graze by this share of Knock Share. 0 = only " +
                 "head-on speed counts; 1 = a graze pushes as hard as a head-on hit of the same speed.")]
        [SerializeField, Range(0f, 1f)] private float knockTangentRatio = 0.5f;
        [Tooltip("Push added to every knock (units/s), so even a slow hit visibly sends the ball away. 0 with Knock " +
                 "Share 0 = no push.")]
        [SerializeField, Min(0f)] private float knockMinSpeed = 0f;
        [Tooltip("Pushes up to this speed (units/s) are kept exactly; above it they bend toward Knock Ceiling Speed, so a " +
                 "harder hit always pushes a little harder (replaces round 1's hard cap, Knock Max Speed).")]
        [SerializeField, Min(0f)] private float knockKneeSpeed = 3f;
        [Tooltip("The push never goes past this (units/s): the top of the soft curve, so a fast stone can't fling a ball out " +
                 "of the barn. 0 = no push. At or below the Knee = a hard cap here.")]
        [SerializeField, Min(0f)] private float knockCeilingSpeed = 8f;
        [Tooltip("Spin from an off-centre hit: 1 = the full physical spin of a disc hit at that point (r × push); less = " +
                 "some of it slips. A head-on hit never spins.")]
        [SerializeField, Range(0f, 1f)] private float knockSpinShare = 0.5f;
        [Tooltip("Cap on the hit's spin (degrees/s), so a graze can't turn the ball into a blur.")]
        [SerializeField, Min(0f)] private float knockMaxSpin = 1080f;
        [Tooltip("On: a random spin on top. A ball that falls without a hit (the sweep) or with no push gets the full " +
                 "random spin as before #83; a knocked ball gets Knock Random Spin Share of it. Off: no random spin at all.")]
        [SerializeField] private bool randomSpinOnFall = true;
        [Tooltip("Share of the random spin (±360°/s) a knocked ball keeps on top of the hit's own spin. Small, so the " +
                 "hit's spin reads; 0 = only the hit decides.")]
        [SerializeField, Range(0f, 1f)] private float knockRandomSpinShare = 0.25f;

        // The instant recoil (#83 round 2, Yam's option (c)): the push waits for the Break hold, so on the hit itself the
        // robot gives way, leans and starts turning — scaled by the same push and spin (KnockRecoil). Bombs: none (#98 first).
        [Tooltip("On: during the Break hold the robot gives way a little along the hit's push, leans with it and starts " +
                 "turning the way the hit spins it, from the very frame of the hit. Off: it hangs still until the ball drops.")]
        [SerializeField] private bool knockRecoil = true;
        [Tooltip("How far it gives way (units) per unit/s of push. 0.02 × a 3 u/s push = 0.06 (about a third of the ball's radius).")]
        [SerializeField, Min(0f)] private float knockRecoilPerSpeed = 0.02f;
        [Tooltip("The most it gives way (units), however hard the hit.")]
        [SerializeField, Min(0f)] private float knockRecoilMaxDistance = 0.12f;
        [Tooltip("How far it leans (degrees) per unit/s of sideways push: a push to the right leans its top to the right.")]
        [SerializeField, Min(0f)] private float knockRecoilTiltPerSpeed = 4f;
        [Tooltip("The most it leans (degrees).")]
        [SerializeField, Min(0f)] private float knockRecoilMaxTilt = 20f;
        [Tooltip("Seconds for the give-way and the lean to reach their full size (eased out). Keep it well under Break Duration.")]
        [SerializeField, Min(0f)] private float knockRecoilSeconds = 0.08f;
        [Tooltip("Share of the give-way and lean shown on the hit's very first frame, so it already reads through an impact " +
                 "freeze. 1 = all at once; 0 = it only starts moving after the freeze.")]
        [SerializeField, Range(0f, 1f)] private float knockRecoilSnap = 0.5f;
        [Tooltip("During the hold the robot turns at this share of the spin the hit gives its ball, so the spin starts on the " +
                 "hit and the full spin takes over at the drop. 0 = no turning before the drop.")]
        [SerializeField, Range(0f, 1f)] private float knockSpinOnsetShare = 0.15f;

        [Header("Ball")]
        [SerializeField, Min(0.01f)] private float ballRadius = 0.174f;      // 58 art px * 0.3 scale * 0.01
        [SerializeField, Min(0.01f)] private float ballMass = 1f;
        [SerializeField] private PhysicsMaterial2D ballMaterial;
        [Tooltip("A falling ball still in the air after this many seconds is removed (e.g. it came to rest on a hold). " +
                 "Without it, its chain never closes and the night can't reach the choice.")]
        [SerializeField, Min(0.5f)] private float maxFallSeconds = 6f;
        [Tooltip("A falling ball slower than this (units/s)… — e.g. wedged between pegs or holds.")]
        [SerializeField, Min(0f)] private float stuckSpeed = 0.2f;
        [Tooltip("…for this many seconds in a row is removed, so it doesn't hold its chain (and the next hour) open. " +
                 "Max Fall Seconds stays as the hard limit.")]
        [SerializeField, Min(0.05f)] private float stuckSeconds = 0.5f;
        [Tooltip("Hard limit on the breach sequence (reached the roof → gone). Whatever the animation does, the robot is " +
                 "removed after this many seconds — a breach must never hold the night open. The breach itself (stone " +
                 "theft or catch) is counted when the sequence starts, so this changes only how long it's on screen.")]
        [SerializeField, Min(0.1f)] private float breachSeconds = 1.5f;

        public string Id => id;
        public int ScoreValue => scoreValue;
        public float ClimbSpeed => climbSpeed;
        public float BreakDuration => breakDuration;
        public bool RandomSpinOnFall => randomSpinOnFall;
        public float KnockRandomSpinShare => knockRandomSpinShare;
        public float KnockShare => knockShare;
        public float KnockTangentRatio => knockTangentRatio;
        public float KnockMinSpeed => knockMinSpeed;
        public float KnockKneeSpeed => knockKneeSpeed;
        public float KnockCeilingSpeed => knockCeilingSpeed;
        public float KnockSpinShare => knockSpinShare;
        public float KnockMaxSpin => knockMaxSpin;
        public bool KnockRecoilEnabled => knockRecoil;
        public float KnockRecoilPerSpeed => knockRecoilPerSpeed;
        public float KnockRecoilMaxDistance => knockRecoilMaxDistance;
        public float KnockRecoilTiltPerSpeed => knockRecoilTiltPerSpeed;
        public float KnockRecoilMaxTilt => knockRecoilMaxTilt;
        public float KnockRecoilSeconds => knockRecoilSeconds;
        public float KnockRecoilSnap => knockRecoilSnap;
        public float KnockSpinOnsetShare => knockSpinOnsetShare;
        public float BallRadius => ballRadius;
        public float BallMass => ballMass;
        public PhysicsMaterial2D BallMaterial => ballMaterial;
        public float MaxFallSeconds => maxFallSeconds;
        public float StuckSpeed => stuckSpeed;
        public float StuckSeconds => stuckSeconds;
        public float BreachSeconds => breachSeconds;

        // Break Duration is the truth; the clip only gets checked against it (1/60 s = one frame at the clip's sample rate).
        private void OnValidate()
        {
            if (breakClip != null && Mathf.Abs(breakClip.length - breakDuration) > 1f / 60f)
                Debug.LogWarning($"{name}: the Break clip ({breakClip.name}) is {breakClip.length:0.###} s but Break Duration is " +
                                 $"{breakDuration:0.###} s — retime the clip to Break Duration (shorten the flail first).", this);
        }
    }
}
