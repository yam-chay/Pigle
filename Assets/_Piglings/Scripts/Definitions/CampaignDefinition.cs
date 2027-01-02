using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Piglings.Definitions
{
    /// <summary>
    /// The campaign owns progression (R3): the nights in order, what a dawn on each night unlocks (a peg type, slices), and
    /// the fixed starting loadout the player begins with and upgrades over time (peg types, slices, the weapon, peg throws
    /// per round). One night's own content lives on its NightDefinition. Read by NightSession (TestNight).
    /// The save stores the player's causes (dawns per night id, the current night); unlocks are derived from this table.
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Campaign Definition", fileName = "Campaign")]
    public sealed class CampaignDefinition : ScriptableObject
    {
        [Tooltip("In order: night 1 first. Each night's id is a save key. A dawn on a night unlocks what its entry lists.")]
        [SerializeField] private List<CampaignNight> nights = new List<CampaignNight>();
        [Tooltip("The save this campaign plays on: piglings_<name>.json (and, in a browser build, its localStorage copy). The " +
                 "title screen and the night read it here, so both use the same save. A different name = a separate save, for " +
                 "testing without touching the real one. Letters, digits, - and _ only. Renaming it orphans players' saves.")]
        [SerializeField] private string saveName = "campaign";

        [Tooltip("The nights this campaign had before it was reordered (#135), in their old order. A save from then only knows \"the third " +
                 "night\": this says which one that was. Empty = never reordered. Newer saves know their night by id.")]
        [SerializeField] private List<NightDefinition> nightsBefore = new List<NightDefinition>();

        [Header("Starting loadout")]
        [Tooltip("Peg types owned from the first night (Bouncy).")]
        [SerializeField] private List<PegDefinition> startingPegs = new List<PegDefinition>();
        [Tooltip("Slices owned from the first night. The first one also fills any tower slot nothing else is in.")]
        [FormerlySerializedAs("slices")]
        [SerializeField] private List<WallSliceDefinition> startingSlices = new List<WallSliceDefinition>();
        [Tooltip("The weapon thrown (the stone). A weapon-select screen will choose from the owned weapons later.")]
        [SerializeField] private ThrowableDefinition weapon;
        [Tooltip("More weapons to choose from at the stone pile (#149). A trial: they are all owned from the start; which dawn gives which comes later.")]
        [SerializeField] private List<ThrowableDefinition> moreWeapons = new List<ThrowableDefinition>();
        [Tooltip("Peg throws every hour's placement round gives, before any type's follow-ups (those come from its copies). " +
                 "The oak's SECOND and THIRD PEG come on top.")]
        [SerializeField, Min(0)] private int pegThrowsPerRound = 1;

        [Tooltip("How many peg types fit on the shelf for one night (#107): the player picks them on the barn's pegboard, from " +
                 "the types they own. 2 to 5: with 1 there would be nothing to take off first (ShelfPick), 5 is the shelf's own limit " +
                 "(PegSetup.ShelfCapacity).")]
        [SerializeField, Range(2, 5)] private int pegTypesOnShelf = 2;
        [Tooltip("The last of those places opens with a dawn on this night; until then there is one less (#190). Empty = all of them from the start.")]
        [SerializeField] private NightDefinition lastShelfPlaceOnDawn;

        /// <summary>A slice as it was given before the order changed.</summary>
        [System.Serializable]
        public struct SliceBefore
        {
            public WallSliceDefinition slice;
            [Tooltip("The night whose dawn gave it. Empty = it was there from the start.")]
            public NightDefinition onDawn;
        }

        [Tooltip("How the slices were given before each came together with its own peg (#190). A save from then keeps the ones it already had. " +
                 "Written once by the onboarding tool.")]
        [SerializeField] private List<SliceBefore> slicesBefore = new List<SliceBefore>();
        public IReadOnlyList<SliceBefore> SlicesBefore => slicesBefore;
        public NightDefinition LastShelfPlaceOnDawn => lastShelfPlaceOnDawn;

        // Which rounds of the onboarding tool have written here, so that it never writes the same thing twice.
        [SerializeField, HideInInspector] private int onboardingRound;

        [Tooltip("A taller tower is also wider (#129). Its own On switch turns it off. Empty = the narrow barn.")]
        [SerializeField] private WideBarnDefinition wideBarn;

        [Tooltip("The pig's skill tree (#164). Each night won for the first time is an apple to hang on it. Empty = no oak.")]
        [SerializeField] private OakDefinition oak;
        public OakDefinition Oak => oak;

        [Tooltip("The wolf's tree (#164): each kind's levels, and the nights with a tyre. Empty = nobody has levels and nobody is invited.")]
        [SerializeField] private WolfTreeDefinition wolfTree;
        public WolfTreeDefinition WolfTree => wolfTree;

        /// <summary>A kind of wolfbot that leads no night, and whether it comes at all.</summary>
        [System.Serializable]
        public struct KindAside
        {
            public RobotDefinition kind;
            [Tooltip("On = it may come as a guest. Off = it rests: its asset and code stay.")]
            public bool comes;
            [Tooltip("From this night on (1 = the first).")]
            [Min(1)] public int fromNight;
        }

        [Header("Wolfbots")]
        [Tooltip("Kinds that lead no night. Comes is the one switch that brings one back as a guest (#173: the dish rests).")]
        [SerializeField] private List<KindAside> kindsAside = new List<KindAside>();

        /// <summary>The wide barn's data. Null = the narrow barn.</summary>
        public WideBarnDefinition WideBarn => wideBarn;
        /// <summary>Seconds between a night's wolfbots, for the width its tower has. Ask this, not the night.</summary>
        public float SpawnIntervalOf(NightDefinition night) => wideBarn != null ? wideBarn.SpawnIntervalOf(night) : night.SpawnInterval;
        /// <summary>× the wolfbots' climb speed on a night, for the width its tower has (1 = as usual).</summary>
        public float ClimbSpeedOf(NightDefinition night) => wideBarn != null ? wideBarn.ClimbSpeedOf(night) : 1f;
        /// <summary>A night's score targets, for the width its tower has. Ask this, not the night.</summary>
        public IReadOnlyList<int> ThresholdsOf(NightDefinition night) => wideBarn != null ? wideBarn.ThresholdsOf(night) : night.Thresholds;

        public IReadOnlyList<CampaignNight> Nights => nights;
        public IReadOnlyList<NightDefinition> NightsBefore => nightsBefore;
        /// <summary>How wide the barn is on a night (#129, #135).</summary>
        public BarnWidth WidthOf(NightDefinition night) => wideBarn != null ? wideBarn.WidthFor(night) : default;
        public string SaveName => saveName;
        public IReadOnlyList<PegDefinition> StartingPegs => startingPegs;
        public IReadOnlyList<WallSliceDefinition> StartingSlices => startingSlices;
        public ThrowableDefinition Weapon => weapon;

        /// <summary>Every weapon there is to choose from: the campaign's own first.</summary>
        public List<ThrowableDefinition> Weapons()
        {
            var all = new List<ThrowableDefinition>();
            if (weapon != null) all.Add(weapon);
            foreach (var other in moreWeapons) if (other != null && !all.Contains(other)) all.Add(other);
            return all;
        }

        /// <summary>A weapon by id; the campaign's own if there's none by that id (never picked, or taken out since).</summary>
        public ThrowableDefinition FindWeapon(string id)
        {
            foreach (var one in Weapons()) if (one.Id == id) return one;
            return weapon;
        }
        public int PegThrowsPerRound => pegThrowsPerRound;
        public int PegTypesOnShelf => pegTypesOnShelf;

        public NightDefinition NightAt(int index) =>
            nights.Count == 0 ? null : nights[Mathf.Clamp(index, 0, nights.Count - 1)].night;

        /// <summary>
        /// The kinds of wolfbots met up to and including a night (#163), plain ones first: a kind is met on the first night it leads.
        /// One that leads no night only comes with its own switch (Kinds Aside).
        /// </summary>
        public List<RobotDefinition> KindsUpTo(int nightIndex)
        {
            var kinds = new List<RobotDefinition>();
            for (int i = 0; i < nights.Count && i <= nightIndex; i++)
            {
                var night = nights[i] != null ? nights[i].night : null;
                if (night == null) continue;
                if (night.Robot != null && !kinds.Contains(night.Robot)) kinds.Insert(0, night.Robot);
                if (night.Lead != null && !kinds.Contains(night.Lead)) kinds.Add(night.Lead);
            }
            foreach (var aside in kindsAside)
                if (aside.comes && aside.kind != null && nightIndex >= aside.fromNight - 1 && !kinds.Contains(aside.kind)) kinds.Add(aside.kind);
            return kinds;
        }

        /// <summary>Every kind there is, also one that rests: for the debug panel.</summary>
        public List<RobotDefinition> AllKinds()
        {
            var kinds = KindsUpTo(int.MaxValue);
            foreach (var aside in kindsAside) if (aside.kind != null && !kinds.Contains(aside.kind)) kinds.Add(aside.kind);
            return kinds;
        }

        /// <summary>A kind of wolfbot by id. Null if the campaign doesn't have it.</summary>
        public RobotDefinition FindKind(string id)
        {
            foreach (var kind in AllKinds()) if (kind.Id == id) return kind;
            return null;
        }

        /// <summary>A slice by id: the starting ones, then every night's unlocks. Null if the campaign doesn't have it.</summary>
        public WallSliceDefinition FindSlice(string id)
        {
            foreach (var s in startingSlices) if (s != null && s.Id == id) return s;
            foreach (var n in nights)
                if (n != null)
                    foreach (var s in n.slicesOnDawn) if (s != null && s.Id == id) return s;
            return null;
        }

        /// <summary>A peg type the campaign can give (starting or unlocked), by id. Null if none.</summary>
        public PegDefinition FindPeg(string id)
        {
            foreach (var p in startingPegs) if (p != null && p.Id == id) return p;
            foreach (var n in nights) if (n != null && n.unlocksOnDawn != null && n.unlocksOnDawn.Id == id) return n.unlocksOnDawn;
            return null;
        }

        /// <summary>Every peg type of the campaign that is in all the wanted families, starting ones first. None = all of them.</summary>
        public List<PegDefinition> PegsIn(PegFamily wanted)
        {
            var all = new List<PegDefinition>(startingPegs);
            foreach (var n in nights) if (n != null) all.Add(n.unlocksOnDawn);
            all.RemoveAll(p => p == null);   // Unity's own null: an emptied slot
            return PegFamilies.Search(all, p => p.Families, wanted);
        }
    }

    /// <summary>One night of the campaign, and what a dawn on it unlocks.</summary>
    [System.Serializable]
    public sealed class CampaignNight
    {
        public NightDefinition night;
        [Tooltip("The peg type a dawn on this night unlocks (empty = none). It starts with 1 copy.")]
        public PegDefinition unlocksOnDawn;
        [Tooltip("The slices a dawn on this night unlocks (R3). Until then the slice picker shows them locked.")]
        public List<WallSliceDefinition> slicesOnDawn = new List<WallSliceDefinition>();
    }
}
