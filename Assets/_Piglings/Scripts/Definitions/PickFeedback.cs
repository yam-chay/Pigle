using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// How choosing something in the barn feels (#107, Yam 2026-12-24: "no feeling that I chose something"): the row's press,
    /// its confirm beat, and the hop of the thing in the world. One set for every picker, on the one visual SO (Visuals ▸ Picking).
    /// The curves live here too, so the rows and the world read the same beat. Real seconds: a beat never slows with the game.
    /// </summary>
    [System.Serializable]
    public sealed class PickFeedback
    {
        [Header("The row")]
        [Tooltip("Its size while the pointer is over it, and while it's held down (1 = as laid out).")]
        [Min(0.1f)] public float hoverScale = 1.02f;
        [Min(0.1f)] public float pressScale = 0.95f;
        [Tooltip("Seconds to ease between those sizes.")]
        [Min(0.01f)] public float pressSeconds = 0.06f;
        [Tooltip("The confirm beat: how much bigger it pops, the colour it flashes, how strongly, and how long the beat takes.")]
        [Min(0.1f)] public float popScale = 1.07f;
        public Color flashColour = new Color(1f, 0.85f, 0.42f, 1f);
        [Range(0f, 1f)] public float flashStrength = 0.9f;
        [Min(0.01f)] public float beatSeconds = 0.35f;

        [Header("The row, when a click changes nothing")]
        [Tooltip("It shakes its head: how far it tilts (degrees), how many times, and how long it takes. No pop, no flash — those " +
                 "mean a choice was made.")]
        [Min(0f)] public float refuseDegrees = 1f;
        [Min(1)] public int refuseShakes = 3;
        [Min(0.01f)] public float refuseSeconds = 0.25f;

        [Header("Leaving after a choice")]
        [Tooltip("The night map: the beat plays this long before the camera leaves with the choice (seconds).")]
        [Min(0f)] public float confirmSeconds = 0.35f;

        [Header("The thing in the world")]
        [Tooltip("How high it hops (world units) and how long a hop takes.")]
        [Min(0f)] public float hopHeight = 0.12f;
        [Min(0.01f)] public float hopSeconds = 0.35f;
        [Tooltip("The pegs of one type hop one after another, this far apart (seconds).")]
        [Min(0f)] public float hopStagger = 0.05f;
        [Tooltip("Sparkles that burst off it.")]
        [Min(0)] public int sparkles = 8;

        /// <summary>The row's size during its beat, <paramref name="since"/> seconds after the choice (1 before and after it).</summary>
        public float PopAt(float since) =>
            since < 0f || since >= beatSeconds ? 1f : 1f + (popScale - 1f) * Mathf.Sin(Mathf.PI * since / beatSeconds);

        /// <summary>Something was taken back: the pop the other way, a dip.</summary>
        public float DipAt(float since) => 2f - PopAt(since);

        /// <summary>The refusal's tilt (degrees), dying down; 0 before and after.</summary>
        public float RefuseAt(float since) =>
            since < 0f || since >= refuseSeconds ? 0f
                : refuseDegrees * (1f - since / refuseSeconds) * Mathf.Sin(2f * Mathf.PI * refuseShakes * since / refuseSeconds);

        /// <summary>How far toward Flash Colour the row is (0..1): full at the choice, fading over the beat.</summary>
        public float FlashAt(float since)
        {
            if (since < 0f || since >= beatSeconds) return 0f;
            float left = 1f - since / beatSeconds;
            return flashStrength * left * left;
        }

        /// <summary>How high the hop is (world units): up and down once, 0 before and after.</summary>
        public float HopAt(float since) =>
            since < 0f || since >= hopSeconds ? 0f : hopHeight * 4f * (since / hopSeconds) * (1f - since / hopSeconds);
    }
}
