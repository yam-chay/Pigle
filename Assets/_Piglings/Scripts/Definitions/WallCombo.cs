using Piglings.Events;
using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// What a wall adds when its partner peg fires on it (#149): straw burns with a bomb, wood throws splinters with a splitter,
    /// brick throws bricks with a gravity peg. Every strength is here, on the wall's own asset; the starting numbers come from
    /// the simulation and nothing is final before the balance work (Piglings ▸ Walls ▸ Back to starting values).
    /// </summary>
    [System.Serializable]
    public sealed class WallCombo
    {
        [Tooltip("The switch. Off = the wall is exactly like red, and its peg works as anywhere else.")]
        public bool on;
        public WallReaction reaction = WallReaction.None;
        [Tooltip("The peg it answers. Plain = none.")]
        public PegEffect partner = PegEffect.Plain;
        [Tooltip("On: a touch is enough, also by a body the peg does nothing to (a wolfbot on a needle). Once per peg per body. " +
                 "Off: only when the peg itself fires.")]
        public bool anyTouch;
        [Tooltip("Most times one peg does this in one chain. 0 = as often as the peg fires.")]
        [Min(0)] public int maxPerChain;

        [Header("Burn")]
        [Tooltip("How much of the floor burns, from the bomb outward: 1 = all of it, 0.5 = half the floor's width to each side.")]
        [Range(0f, 1f)] public float burnReach = 1f;
        [Tooltip("The push on whoever loses its grip to the fire, on top of the wolfbot's Knock Min Speed. 0 = a small hop and a fall.")]
        [Min(0f)] public float burnPush;

        [Header("Throw pieces")]
        [Tooltip("Splinters or bricks thrown each time. 0 = none.")]
        [Min(0)] public int pieces;
        [Tooltip("The size that hits (world units). A wolfbot is 0.17, a stone 0.08.")]
        [Min(0.01f)] public float pieceRadius = 0.06f;
        [Tooltip("How hard it hits. A wolfbot and a stone are 1.")]
        [Min(0.01f)] public float pieceMass = 0.3f;
        [Min(0f)] public float pieceSpeed = 3f;
        [Tooltip("Degrees above sideways: 0 = flat, 90 = straight up. Pieces go left and right in turns; a single one goes toward the middle.")]
        [Range(-90f, 90f)] public float pieceAngle = 45f;
        [Tooltip("On a gravity peg only: the pieces go up to the golden line with the peg's own strength and limits, then fall.")]
        public bool piecesRise;
        [Tooltip("Longest time in the air (game seconds). The chain stays open while a piece flies.")]
        [Min(0.1f)] public float pieceSeconds = 4f;

        [Header("Look")]
        [Tooltip("Where a piece is cut out of the wall's own picture, as shares of it from the bottom left.")]
        public Rect pieceCut = new Rect(0.4f, 0.4f, 0.05f, 0.05f);
        [Tooltip("A piece's drawn width (world units).")]
        [Min(0.01f)] public float pieceWidth = 0.3f;
        [Tooltip("fx_sparkle: the flames of a burning floor, or the dust where pieces come out. Empty = none.")]
        public Sprite spark;
        public Color sparkColour = new Color(1f, 0.6f, 0.2f, 1f);
        public FxMotion sparkMotion = new FxMotion { seconds = 0.7f, startScale = 0.6f, endScale = 0.1f, rise = 0.5f, spin = 40f };
        [Tooltip("Flames across the floor, or specks of dust.")]
        [Min(0)] public int sparks = 5;
        [Tooltip("Burn: seconds for the flames to run from the bomb to the far end of the floor. Only the look: everyone falls at once.")]
        [Min(0f)] public float spreadSeconds = 0.25f;
        [Tooltip("Burn: the warm glow over the floor, how strong at its peak (0 = none) and how long it takes to rise and fade.")]
        [Range(0f, 1f)] public float glow = 0.35f;
        [Min(0.1f)] public float glowSeconds = 1.2f;
    }
}
