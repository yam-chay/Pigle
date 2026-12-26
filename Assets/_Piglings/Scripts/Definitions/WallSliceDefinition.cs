using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>What a slice does on top of being a wall. Only the data slot for now: wood / straw / brick come later.</summary>
    public enum SliceEffect { None }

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
        [Tooltip("Not used yet: wood / straw / brick effects come later.")]
        [SerializeField] private SliceEffect effect = SliceEffect.None;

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
        public SliceEffect Effect => effect;
    }
}
