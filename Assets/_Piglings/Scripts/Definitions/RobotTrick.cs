using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// What a wolfbot does that a plain one doesn't (#163), with ONLY its own numbers and its own pictures: one class per kind, held by the
    /// RobotDefinition through [SerializeReference], like a peg's effect. None = a plain wolfbot. How it moves is in WolfbotMoves
    /// (engine-free), what it wears in RobotGear. Plain [Serializable] types, so they share this file.
    /// Made and filled by Piglings ▸ Wolfbots ▸ Set up the kinds.
    /// </summary>
    [System.Serializable]
    public abstract class RobotTrick
    {
        /// <summary>Which round of the setup tool's numbers it has (WolfbotKindsTool), so that the tool changes them once and never yours.</summary>
        [HideInInspector] public int numbersRound;
    }

    /// <summary>The jumper: springs for feet. Climbs slowly, crouches, leaps. Falls to one hit.</summary>
    [System.Serializable]
    public sealed class JumperTrick : RobotTrick
    {
        [Tooltip("How long it climbs slowly between leaps (seconds).")]
        [Min(0f)] public float climbSeconds = 1.9f;
        [Tooltip("× its climb speed while it climbs slowly.")]
        [Range(0f, 1f)] public float climbShare = 0.7f;
        [Tooltip("It stands still and crouches before the leap (seconds): the tell, and the best moment to throw.")]
        [Min(0.1f)] public float crouchSeconds = 0.5f;
        [Tooltip("How long the leap lasts (seconds).")]
        [Min(0.05f)] public float leapSeconds = 0.35f;
        [Tooltip("× its climb speed in the leap.")]
        [Min(1f)] public float leapShare = 5f;

        [Header("Its look")]
        public Sprite spring;
        public Sprite foot;
        [Tooltip("How low it gets in the crouch (1 = not at all).")]
        [Range(0.5f, 1f)] public float crouchHeight = 0.78f;
        [Tooltip("How long it gets in the leap (1 = not at all).")]
        [Range(1f, 1.5f)] public float leapHeight = 1.15f;
        [Tooltip("The springs' length in the crouch and in the leap (1 = as it climbs).")]
        [Range(0.2f, 1f)] public float springCrouch = 0.4f;
        [Range(1f, 3f)] public float springLeap = 1.9f;
    }

    /// <summary>The one with the plungers: the first hit frees one hand and it slides down a little, the second drops it.</summary>
    [System.Serializable]
    public sealed class PlungerTrick : RobotTrick
    {
        [Tooltip("How far down it slides when one hand comes off (world units; a floor is 1.6).")]
        [Min(0f)] public float slipDistance = 0.45f;
        [Tooltip("How long the slide takes (seconds).")]
        [Min(0.02f)] public float slipSeconds = 0.3f;
        [Tooltip("After the first hit nothing counts for this long (seconds), so one bouncing stone doesn't use up both hits. A bomb always counts.")]
        [Min(0f)] public float safeSeconds = 0.2f;

        [Header("Its look")]
        public Sprite plunger;
        [Tooltip("How far the free arm hangs down (degrees).")]
        [Range(0f, 160f)] public float armDrop = 109f;
        [Tooltip("The plunger stays on the wall this long after the hand came off (seconds).")]
        [Min(0f)] public float leftOnWall = 0.8f;
    }

    /// <summary>
    /// The pathfinder (#173): climbs from hold to hold, rests under each and shows where he goes next. Keeps away from special pegs, so they
    /// steer him. As fast as a plain one over the whole way. Runs from under a wolfbot that falls at him while he rests, never from a stone.
    /// Falls to one hit.
    /// </summary>
    [System.Serializable]
    public sealed class PathfinderTrick : RobotTrick
    {
        [Tooltip("How fast he runs between two holds (world units a second; a floor is 1.6).")]
        [Min(0.1f)] public float runSpeed = 5f;
        [Tooltip("He rests at least this long under a hold (seconds), with the next one already chosen. Usually longer: he rests the time he won " +
                 "by running. Longer = more of a tell, and a slower climb.")]
        [Min(0.1f)] public float restSeconds = 0.4f;
        [Tooltip("How far under a hold he rests (world units).")]
        [Min(0f)] public float restsUnder = 0.3f;
        [Tooltip("No way of his goes nearer than this to a special peg above him (world units). A level 1 bomb reaches 1.")]
        [Min(0f)] public float keepsAway = 0.5f;

        [Header("A wolfbot falls at him")]
        [Tooltip("He sees it this long before it gets to him (seconds). 0 = he never runs from one.")]
        [Min(0f)] public float seesSeconds = 0.5f;
        [Tooltip("Only one that would pass him nearer than this (world units).")]
        [Min(0f)] public float near = 0.5f;
        [Tooltip("The way beside him shows this long before he runs it (seconds).")]
        [Min(0.02f)] public float startleSeconds = 0.15f;

        [Header("Its look")]
        public Sprite lamp;
        public Sprite map;
        [Tooltip("× his climb animation while he rests, and while he runs.")]
        [Min(0f)] public float restPace = 0.4f;
        [Min(0f)] public float runPace = 4f;
        [Tooltip("How far he leans into the run (degrees).")]
        [Range(0f, 45f)] public float runLean = 16f;

        [Header("The way he shows")]
        [Tooltip("One dot; the line is made of many.")]
        public Sprite dot;
        public Sprite cross;
        [Tooltip("Flashes on the special peg that turned him away.")]
        public Sprite ring;
        [Tooltip("The line shows only this long before he runs (seconds), and while he runs. Shorter = fewer lines on a full wall.")]
        [Min(0f)] public float showSeconds = 0.4f;
        [Tooltip("How strong it is at the foot of the wall; at the top it is full. So on a full wall the lines near the roof read first.")]
        [Range(0f, 1f)] public float strengthLow = 0.45f;
        [Tooltip("How long the ring on the peg takes to fade (seconds).")]
        [Min(0.05f)] public float ringSeconds = 0.7f;
    }

    /// <summary>
    /// The dodger (#173): always leans to the side he will leap to. Leaps far, once, from a stone that comes straight from the pig or a wolfbot
    /// that falls at him, then is off balance, stands still and is easier to hit. A stone that has touched anything he doesn't see. Falls to
    /// one hit.
    /// </summary>
    [System.Serializable]
    public sealed class DodgerTrick : RobotTrick
    {
        [Tooltip("How far he leaps to the side, at least (world units; the holds are 1.1 apart, a wolfbot is 0.35 wide). Under about 1.2 he lands " +
                 "in the same bunch, and the chain goes on through him.")]
        [Min(0f)] public float leapNearest = 1.6f;
        [Tooltip("And at most. He takes the farthest place between the two where nobody is.")]
        [Min(0f)] public float leapFarthest = 2.4f;
        [Tooltip("He crouches this long before it (seconds).")]
        [Min(0f)] public float crouchSeconds = 0.12f;
        [Tooltip("How long the leap takes (seconds).")]
        [Min(0.02f)] public float leapSeconds = 0.3f;
        [Tooltip("How long he is off balance after it (seconds): he stands still and doesn't see stones.")]
        [Min(0f)] public float offBalanceSeconds = 1f;
        [Tooltip("× his size for whatever hits him while he is off balance.")]
        [Range(1f, 2f)] public float offBalanceTarget = 1.5f;
        [Tooltip("He sees a stone or a falling wolfbot this long before it gets to him (seconds). Must be longer than the crouch.")]
        [Min(0f)] public float seesSeconds = 0.4f;
        [Tooltip("Only one that would pass him nearer than this (world units).")]
        [Min(0f)] public float near = 0.42f;

        [Header("Its look")]
        public Sprite band;
        public Sprite tails;
        [Tooltip("Shows the side he leans to. Drawn pointing right.")]
        public Sprite arrow;
        [Tooltip("Three of them go round his head while he is off balance.")]
        public Sprite star;
        [Tooltip("How far he leans, and how far in the leap (degrees).")]
        [Range(0f, 45f)] public float lean = 14f;
        [Range(0f, 90f)] public float hopLean = 62f;
        [Tooltip("How far he sways off balance (degrees). It gets smaller toward the end.")]
        [Range(0f, 60f)] public float sway = 24f;
        [Tooltip("His height in the crouch, in the leap and as he lands (1 = as he climbs). As much wider as he is lower.")]
        [Range(0.5f, 1f)] public float crouchHeight = 0.7f;
        [Range(1f, 1.5f)] public float leapHeight = 1.28f;
        [Range(0.5f, 1f)] public float landHeight = 0.78f;
    }

    /// <summary>The one with the dish: hears the others and climbs away from them. Falls to one hit.</summary>
    [System.Serializable]
    public sealed class DishTrick : RobotTrick
    {
        [Tooltip("How near another wolfbot has to be for it to hear it (world units; a floor is 1.6).")]
        [Min(0f)] public float hears = 0.95f;
        [Tooltip("The dish turns to the sound this long before it moves (seconds): the tell.")]
        [Min(0f)] public float listenSeconds = 0.35f;
        [Tooltip("How fast it goes sideways (world units a second). It keeps climbing.")]
        [Min(0f)] public float sideSpeed = 0.35f;

        [Header("Its look")]
        public Sprite pole;
        public Sprite dish;
        [Tooltip("How far the dish turns to a sound (degrees).")]
        [Range(0f, 90f)] public float turn = 55f;
        [Tooltip("How far it sweeps from side to side while nobody is near (degrees).")]
        [Range(0f, 60f)] public float sweep = 22f;
    }
}
