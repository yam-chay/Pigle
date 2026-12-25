using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// How big the peg drum and its shelf are, and how close the camera comes (#125). In one asset, so tuning survives a new run of the
    /// barn tool, which builds the drum in the scene again. World units, from the drum's own object.
    /// The proportions are the approved sketch's (sea-alive-studio, diegetic-picking-01), 0.16 world units for one of its.
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Peg Drum Definition", fileName = "PegDrum")]
    public sealed class PegDrumDefinition : ScriptableObject
    {
        [Header("The drum")]
        [SerializeField] private Vector2 drumCentre = new Vector2(0f, 0.02f);
        [Tooltip("The wood between the two ends.")]
        [SerializeField, Min(0.05f)] private float drumWidth = 0.97f;
        [SerializeField, Min(0.05f)] private float drumRadius = 0.323f;
        [SerializeField, Min(0.01f)] private float capWidth = 0.118f;
        [Tooltip("Peg holes along one row. More pegs than fit on a side bring more holes, closer together.")]
        [SerializeField, Range(3, 12)] private int holesInRow = 6;
        [Tooltip("The biggest a peg hangs (its diameter).")]
        [SerializeField, Min(0.02f)] private float pegSize = 0.118f;

        [Header("The shelf (tonight's pegs)")]
        [Tooltip("The middle place, where a peg stands.")]
        [SerializeField] private Vector2 shelfCentre = new Vector2(0f, -0.5f);
        [SerializeField, Min(0.05f)] private float shelfGap = 0.192f;
        [SerializeField, Min(0.02f)] private float shelfPegSize = 0.133f;
        [Tooltip("How near a place a peg must be dropped. A peg of the shelf let go further than this from every place comes off.")]
        [SerializeField, Min(0.02f)] private float dropReach = 0.15f;

        [Header("The close-up")]
        [Tooltip("Air over and under the drum and its shelf, as a share of their height (the camera's spot padding).")]
        [SerializeField, Min(0f)] private float closeUpAir = 0.16f;
        [Tooltip("How dark the picture's corners get around the drum. 0 = no lamp light.")]
        [SerializeField, Range(0f, 1f)] private float cornerShade = 0.7f;

        public Vector2 DrumCentre => drumCentre;
        public float DrumWidth => drumWidth;
        public float DrumRadius => drumRadius;
        public float CapWidth => capWidth;
        public int HolesInRow => holesInRow;
        public float PegSize => pegSize;
        public Vector2 ShelfCentre => shelfCentre;
        public float ShelfGap => shelfGap;
        public float ShelfPegSize => shelfPegSize;
        public float DropReach => dropReach;
        public float CloseUpAir => closeUpAir;
        public float CornerShade => cornerShade;
    }
}
