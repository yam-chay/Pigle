using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// What one ability of the oak does (#164), with ONLY its own numbers: one class per effect, held by an OakAbilityDefinition through
    /// [SerializeReference], like a peg's effect. The numbers here are the ones Piglings ▸ Oak ▸ Set up the oak starts with; tune the assets.
    /// OakAbilities (Simulation) turns them into tonight's NightAbilities: a new effect is a class here, a line there, and its hook in play.
    /// Plain [Serializable] types, so they share this file.
    /// </summary>
    [System.Serializable]
    public abstract class OakEffect { }

    [System.Serializable]
    public sealed class GogglesEffect : OakEffect
    {
        [Tooltip("How long the aim line goes on after the first bounce (seconds of flight).")]
        [Min(0.05f)] public float bounceSeconds = 0.5f;
    }

    [System.Serializable]
    public sealed class WindUpEffect : OakEffect
    {
        [Tooltip("Hold the aim this long (seconds) and the stone in the hand is full grown.")]
        [Min(0.1f)] public float holdSeconds = 1.5f;
        [Tooltip("× its radius.")]
        [Range(1f, 2f)] public float size = 1.5f;
        [Tooltip("× its mass: how hard it knocks.")]
        [Range(1f, 5f)] public float mass = 2f;
    }

    [System.Serializable]
    public sealed class OneMoreEffect : OakEffect
    {
        [Tooltip("How many later stones may join one chain while its wolfbots are falling.")]
        [Min(1)] public int stonesAChain = 1;
    }

    [System.Serializable]
    public sealed class BagEffect : OakEffect
    {
        [Tooltip("Pegs to throw before the wolfbots come. They come off the shelf like any other.")]
        [Min(1)] public int pegs = 1;
    }

    [System.Serializable]
    public sealed class SecondWindEffect : OakEffect
    {
        [Tooltip("Wolfbots in one chain that make every used peg ready again, once a chain.")]
        [Min(1)] public int wolfbots = 4;
    }

    /// <summary>SECOND PEG and THIRD PEG: they add up.</summary>
    [System.Serializable]
    public sealed class MorePegsEffect : OakEffect
    {
        [Tooltip("More pegs to throw every hour, on top of the campaign's and of the ones before it on the limb.")]
        [Min(1)] public int pegs = 1;
    }

    [System.Serializable]
    public sealed class GreaseEffect : OakEffect
    {
        [Tooltip("× a wolfbot's climb from the golden line to the roof.")]
        [Range(0.2f, 1f)] public float climbShare = 0.7f;
    }

    [System.Serializable]
    public sealed class StopThiefEffect : OakEffect
    {
        [Tooltip("× how long the theft takes (Robot ▸ Breach Seconds, 1.2): the time to hit him.")]
        [Range(1f, 3f)] public float theftTimes = 1.5f;
    }

    [System.Serializable]
    public sealed class LandslideEffect : OakEffect
    {
        [Tooltip("How many more fall with the one hit past the golden line, once a chain.")]
        [Min(1)] public int wolfbots = 3;
        [Tooltip("How near to him they must be (world units; a floor is 1.6).")]
        [Min(0.1f)] public float reach = 0.9f;
    }
}
