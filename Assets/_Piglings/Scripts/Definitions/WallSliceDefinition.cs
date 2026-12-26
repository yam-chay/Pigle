using Piglings.Events;
using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// One 1.6-unit slice of the tower (GDD: the barn is built from slices, bottom → top). A night lists its slices;
    /// TowerBuilder stacks them and puts a Hold at each layout point. The default layout is the one the original scene's
    /// slices use, so a new slice asset only needs its sprite.
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Wall Slice Definition", fileName = "Slice_")]
    public sealed class WallSliceDefinition : ScriptableObject
    {
        [Tooltip("Save key: a player's tower choices are saved by this id. Never rename it once players have a save.")]
        [SerializeField] private string id = "barn";
        [Tooltip("The slice's art (same size and pivot as barn_slice.png).")]
        [SerializeField] private Sprite sprite;
        [Tooltip("The same wall with its repair on the other side (#128): shown when the floor below is this wall too, so a repair " +
                 "never repeats right above itself. Empty = the same art on every floor.")]
        [SerializeField] private Sprite otherSideSprite;

        [Header("In the material choice (#147): the material by itself, not the wall")]
        [Tooltip("Straw, wood or bricks. Empty = the wall's own art, tinted when locked.")]
        [SerializeField] private Sprite choiceSprite;
        [Tooltip("The same picture with its rim, under the pointer. Same canvas. Empty = no change.")]
        [SerializeField] private Sprite choiceHoverSprite;
        [Tooltip("Not won yet: the dimmed picture, its lock drawn in. Same canvas. Empty = the picture, tinted, under a lock.")]
        [SerializeField] private Sprite choiceLockedSprite;

        [Header("The wall itself")]
        [Tooltip("Hold positions inside the slice (local units from its pivot). Every slice needs the same count (7): a night's " +
                 "socket count is slices × holds, fixed before it starts.")]
        [SerializeField] private Vector2[] holds =
        {
            new Vector2(-1.1f, 1.12f), new Vector2(0f, 1.12f), new Vector2(1.1f, 1.12f),
            new Vector2(-1.7f, 0.54f), new Vector2(-0.55f, 0.54f), new Vector2(0.55f, 0.54f), new Vector2(1.7f, 0.54f),
        };
        [Tooltip("The holds' physics material (how balls bounce off this slice). Empty = the Hold prefab's own.")]
        [SerializeField] private PhysicsMaterial2D holdMaterial;
        [Header("With its own peg (#149). Without it this wall is the red one")]
        [Tooltip("Burns: a bomb here drops everyone on the floor. Splinters: a needle here throws splinters at every touch. Bricks Up: a gravity " +
                 "peg here throws bricks up with every lift.")]
        [SerializeField] private WallEffect effect = WallEffect.None;
        [Tooltip("Splinters a touch, bricks a lift. Start: 2 splinters, 1 brick (two bricks were far too strong in the simulation).")]
        [SerializeField, Min(0)] private int pieces = 1;
        [Tooltip("Splinters: touches of one needle that throw them in one chain. 0 = no limit.")]
        [SerializeField, Min(0)] private int touchesPerChain = 4;
        [Tooltip("A piece's radius and mass (a wolfbot's mass is 1), and how fast it leaves: X = to the side (they take turns left and right), Y = up.")]
        [SerializeField, Min(0.01f)] private float pieceRadius = 0.06f;
        [SerializeField, Min(0.01f)] private float pieceMass = 0.3f;
        [SerializeField] private Vector2 pieceSpeed = new Vector2(2.2f, 2.5f);
        [Tooltip("Seconds until a piece that never landed is taken away: its chain waits for it.")]
        [SerializeField, Min(0.5f)] private float pieceSeconds = 6f;
        [Tooltip("The splinter's or brick's picture. Empty = a plain block in the colour below, until it is drawn.")]
        [SerializeField] private Sprite pieceSprite;
        [Tooltip("The plain block's colour, and the fire's.")]
        [SerializeField] private Color pieceColour = Color.white;
        [Tooltip("The plain block's size, x the piece's diameter (a splinter is long and thin).")]
        [SerializeField] private Vector2 pieceShape = Vector2.one;

        public string Id => id;
        public Sprite Sprite => sprite;
        public Sprite OtherSideSprite => otherSideSprite != null ? otherSideSprite : sprite;
        public Sprite ChoiceSprite => choiceSprite;
        public Sprite ChoiceHoverSprite => choiceHoverSprite != null ? choiceHoverSprite : choiceSprite;
        public Sprite ChoiceLockedSprite => choiceLockedSprite;
        public Vector2[] Holds => holds;
        /// <summary>The holds on a barn this wide (#129). The narrow barn: Holds itself.</summary>
        public Vector2[] HoldsFor(BarnWidth width)
        {
            if (width.Extra == 0) return holds;
            var xs = new float[holds.Length]; var ys = new float[holds.Length];
            for (int i = 0; i < holds.Length; i++) { xs[i] = holds[i].x; ys[i] = holds[i].y; }
            var outX = new System.Collections.Generic.List<float>(); var outY = new System.Collections.Generic.List<float>();
            width.Holds(xs, ys, outX, outY);
            var wide = new Vector2[outX.Count];
            for (int i = 0; i < wide.Length; i++) wide[i] = new Vector2(outX[i], outY[i]);
            return wide;
        }
        public PhysicsMaterial2D HoldMaterial => holdMaterial;
        public WallEffect Effect => effect;
        public int Pieces => pieces;
        public int TouchesPerChain => touchesPerChain;
        public float PieceRadius => pieceRadius;
        public float PieceMass => pieceMass;
        public Vector2 PieceSpeed => pieceSpeed;
        public float PieceSeconds => pieceSeconds;
        public Sprite PieceSprite => pieceSprite;
        public Color PieceColour => pieceColour;
        public Vector2 PieceShape => pieceShape;
    }
}
