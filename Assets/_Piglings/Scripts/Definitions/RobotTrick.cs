using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// What a wolfbot does that a plain one doesn't (#163), with ONLY its own numbers and its own pictures: one class per kind, held by the
    /// RobotDefinition through [SerializeReference], like a peg's effect. None = a plain wolfbot. How it moves is in WolfbotMoves
    /// (engine-free), what it wears in RobotGear. Plain [Serializable] types, so they share this file.
    /// Made and filled by Piglings ▸ Wolfbots ▸ Set up the first three.
    /// </summary>
    [System.Serializable]
    public abstract class RobotTrick { }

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
