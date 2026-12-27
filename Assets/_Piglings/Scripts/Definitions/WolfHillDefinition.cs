using System.Collections.Generic;
using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// The right side of the night (#170): the hill, the wolf with his remote and how he takes the game, and the tree his wolfbots hang on. Places are
    /// points on a 1920×1080 picture. Made by Piglings ▸ Night ▸ Set up the wolf's hill, never written over (only an empty picture is filled in).
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Wolf Hill Definition", fileName = "WolfHill")]
    public sealed class WolfHillDefinition : ScriptableObject
    {
        /// <summary>A kind of wolfbot and its picture on the tree.</summary>
        [System.Serializable]
        public struct Hanging
        {
            [Tooltip("The Robot Definition's id.")]
            public string kind;
            public Sprite sprite;
        }

        [Header("Pictures (replace them by the same names)")]
        [SerializeField] private Texture2D wolfSheet;       // wolf_sheet: its parts' places are WolfParts
        [SerializeField] private Sprite hill;               // hill_land
        [SerializeField] private Sprite farLand;            // hill_far
        [SerializeField] private Sprite cloud;              // hill_cloud
        [SerializeField] private Sprite tree;               // hill_tree
        [SerializeField] private Sprite lamp;               // hill_tree_lamp (light, so it can be tinted)
        [SerializeField] private Sprite glow;               // sky_moon_glow
        [Tooltip("A kind that isn't here hangs as the first one.")]
        [SerializeField] private List<Hanging> wolfbots = new List<Hanging>();

        [Header("Places. X = a barn of 2 floors, Y = a barn of 5; between them it is even")]
        [Tooltip("The hill's top, from the picture's top.")]
        [SerializeField] private Vector2 crest = new Vector2(HillPlaces.CrestFewest, HillPlaces.CrestMost);
        [Tooltip("The wolf's size (1 = 330 points tall).")]
        [SerializeField] private Vector2 wolfScale = new Vector2(HillPlaces.WolfFewest, HillPlaces.WolfMost);
        [Tooltip("The low horizon behind everything.")]
        [SerializeField] private Vector2 horizon = new Vector2(HillPlaces.FarFewest, HillPlaces.FarMost);
        [Tooltip("From the picture's right edge. The hill gets wider beside a narrower wall, and these with it.")]
        [SerializeField, Min(0f)] private float wolfFromRight = HillPlaces.WolfFromRight;
        [SerializeField, Min(0f)] private float treeFromRight = HillPlaces.TreeFromRight;
        [SerializeField, Min(0.1f)] private float treeScale = HillPlaces.TreeScale;

        [Header("The moon in the last hour")]
        [SerializeField, Min(0f)] private float moonFromRight = HillPlaces.MoonFromRight;
        [Tooltip("Its middle ends this far under the hill's top. Below 0 = over it: half of it still shows as the last hour ends.")]
        [SerializeField] private float moonUnder = HillPlaces.MoonUnder;
        [Tooltip("As it goes down the last hour it gets this many times as big.")]
        [SerializeField, Range(1f, 3f)] private float moonGrows = HillPlaces.MoonGrows;

        [Header("The tree (its own units: 0, 0 = its foot, y up)")]
        [SerializeField] private Vector2[] lamps = { new Vector2(-84f, 190f), new Vector2(-16f, 250f), new Vector2(92f, 218f) };
        [Tooltip("Where the wolfbots hang. The first is the lead's, then the guests. Z = how long its cable is.")]
        [SerializeField] private Vector3[] hooks = { new Vector3(48f, 156f, 6f), new Vector3(94f, 156f, 10f), new Vector3(-40f, 134f, 6f), new Vector3(-78f, 134f, 22f), new Vector3(96f, 156f, 72f) };
        [Tooltip("How big the lead hangs, and a guest (1 = the picture's own size, about 90 points).")]
        [SerializeField, Min(0.1f)] private float leadSize = 0.9f;
        [SerializeField, Min(0.1f)] private float guestSize = 0.58f;

        [Header("The wolfbots on the path (each one is a real one that is coming)")]
        [SerializeField] private Texture2D walkerSheet;     // hill_walkers: its rows and columns are WolfbotWalk's
        [Tooltip("The walk from the tree to the barn (seconds). He sends them this long before they come up the wall; when they come up is the night's.")]
        [SerializeField, Range(3f, 12f)] private float walkSeconds = 6f;
        [Tooltip("Between two that drop from the tree (seconds). A busier night has them closer.")]
        [SerializeField, Range(0.1f, 1f)] private float dropGap = 0.44f;
        [Tooltip("The most he sends with one press.")]
        [SerializeField, Range(2, 10)] private int mostInBatch = 8;
        [Tooltip("How big they are at the tree. At the barn they are as big as on the wall (1).")]
        [SerializeField, Range(0.2f, 1f)] private float sizeAtTree = 0.42f;

        [Header("Light. At rest the night covers him, so the wall keeps the eye")]
        [SerializeField] private Color wolfAtRest = new Color(0.63f, 0.60f, 0.76f);
        [SerializeField] private Color treeAtRest = new Color(0.68f, 0.66f, 0.81f);
        [SerializeField] private Color lampOff = new Color(0.25f, 0.44f, 0.47f);
        [SerializeField] private Color lampSent = new Color(0.50f, 0.94f, 0.89f);
        [SerializeField] private Color lampLine = new Color(1f, 0.42f, 0.33f);
        [Tooltip("Seconds the lamps stay lit after he presses, and red after a wolfbot is over the golden line.")]
        [SerializeField, Min(0.1f)] private float lampSeconds = 1.6f;
        [Tooltip("The night's sky over the game's pattern: its top, its bottom, how much.")]
        [SerializeField] private Color skyTop = new Color(0.114f, 0.094f, 0.188f);
        [SerializeField] private Color skyBottom = new Color(0.235f, 0.196f, 0.376f);
        [SerializeField, Range(0f, 1f)] private float skyStrength = 0.58f;
        [Tooltip("The dawn's warm light over the land.")]
        [SerializeField] private Color dawnLight = new Color(1f, 0.77f, 0.51f, 0.22f);

        [Header("How he takes the game")]
        [Tooltip("About how long between two presses (seconds): he sends as many as come up the wall in that time, up to Most In Batch. Not on a " +
                 "night whose wolfbots come in groups: there he presses for each group.")]
        [SerializeField, Min(2f)] private float pressEvery = 10f;
        [Tooltip("Wolfbots down in one chain: he winces at its end, he worries while it still falls, he throws the remote at its end.")]
        [SerializeField, Min(1)] private int winceAt = 3;
        [SerializeField, Min(1)] private int worryAt = 5;
        [SerializeField, Min(1)] private int rageAt = 7;
        [Tooltip("At least this long between two thrown remotes (seconds). In between he only winces.")]
        [SerializeField, Min(0f)] private float rageGap = 12f;
        [Tooltip("At least this long between two hops for the golden line (seconds).")]
        [SerializeField, Min(0f)] private float gleeGap = 6f;

        public Texture2D WolfSheet => wolfSheet;
        public Sprite Hill => hill;
        public Sprite FarLand => farLand;
        public Sprite Cloud => cloud;
        public Sprite Tree => tree;
        public Sprite Lamp => lamp;
        public Sprite Glow => glow;
        public float CrestFor(int floors) => HillPlaces.For(floors, crest.x, crest.y);
        public float WolfScaleFor(int floors) => HillPlaces.For(floors, wolfScale.x, wolfScale.y);
        public float HorizonFor(int floors) => HillPlaces.For(floors, horizon.x, horizon.y);
        public float WolfFromRight => wolfFromRight;
        public float TreeFromRight => treeFromRight;
        public float TreeScale => treeScale;
        public float MoonFromRight => moonFromRight;
        public float MoonUnder => moonUnder;
        public float MoonGrows => moonGrows;
        public IReadOnlyList<Vector2> Lamps => lamps;
        public IReadOnlyList<Vector3> Hooks => hooks;
        public float LeadSize => leadSize;
        public float GuestSize => guestSize;
        public Texture2D WalkerSheet => walkerSheet;
        public float WalkSeconds => walkSeconds;
        public float DropGap => dropGap;
        public int MostInBatch => mostInBatch;
        public float SizeAtTree => sizeAtTree;
        public Color WolfAtRest => wolfAtRest;
        public Color TreeAtRest => treeAtRest;
        public Color LampOff => lampOff;
        public Color LampSent => lampSent;
        public Color LampLine => lampLine;
        public float LampSeconds => lampSeconds;
        public Color SkyTop => skyTop;
        public Color SkyBottom => skyBottom;
        public float SkyStrength => skyStrength;
        public Color DawnLight => dawnLight;
        public float PressEvery => pressEvery;
        public int WinceAt => winceAt;
        public int WorryAt => worryAt;
        public int RageAt => rageAt;
        public float RageGap => rageGap;
        public float GleeGap => gleeGap;

        /// <summary>A kind's picture on the tree. Null = there are none at all.</summary>
        public Sprite PictureOf(string kind)
        {
            foreach (var bot in wolfbots) if (bot.kind == kind && bot.sprite != null) return bot.sprite;
            return wolfbots.Count > 0 ? wolfbots[0].sprite : null;
        }
    }
}
