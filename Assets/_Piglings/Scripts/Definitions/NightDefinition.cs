using System.Collections.Generic;
using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// One night's content (R3): its robots and spawn, its wall, the hours until dawn (score targets + hour multipliers) and
    /// its tower's height. What the player has to play it with — slices, pegs, the weapon, peg throws — is the Campaign's
    /// (progression); the stones come from the weapon's progression. NightSession turns it into the Rules' plain values.
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Night Definition", fileName = "Night_")]
    public sealed class NightDefinition : ScriptableObject
    {
        [Tooltip("Save key (campaign): dawns and tower choices are saved by this id. Never rename it once players have a save.")]
        [SerializeField] private string id = "night_01";
        [Tooltip("The plain wolfbot. What a wolfbot is worth in a chain is its Score Value, whatever kind falls.")]
        [SerializeField] private RobotDefinition robot;
        [SerializeField] private WallMaterialDefinition wall;
        [SerializeField, Min(0.1f)] private float spawnInterval = 1.6f;

        [Header("Who comes tonight (#163)")]
        [Tooltip("The kind that leads the night. Empty = the plain wolfbot above. A kind is unlocked from the first night it leads.")]
        [SerializeField] private RobotDefinition lead;
        [Tooltip("The lead's part of the swarm. The guests share the rest evenly. 1 = no guests.")]
        [SerializeField, Range(0.5f, 1f)] private float leadShare = 0.8f;
        [Tooltip("How many kinds come as guests: a random number between these, chosen again every time the night is played, from the kinds " +
                 "that led a night up to this one, and the plain wolfbot. With fewer kinds than that, all of them come.")]
        [SerializeField, Range(0, 4)] private int fewestGuests = 2;
        [SerializeField, Range(0, 4)] private int mostGuests = 3;

        [Tooltip("They come in groups instead of one by one (#167).")]
        [SerializeField] private WolfbotGroups groups = new WolfbotGroups();

        [Header("Hours until dawn")]
        [Tooltip("Score thresholds, rising (5 = five hours). Crossing one starts the next hour — a higher score multiplier, " +
                 "a stone refill and a peg-placement round. Crossing the last one is dawn: the night is won. " +
                 "A value not above the one before is raised to it + 1.")]
        [SerializeField] private int[] thresholds = { 500, 1500, 3000, 5000, 8000 };
        [Tooltip("HOUR: what chains thrown in hour 1 are multiplied by (at least 1). Balanced against the thresholds above — " +
                 "a later night can start higher (e.g. 1.5). Fixed when the stone is thrown; never applied to the dawn sweep.")]
        [SerializeField, Min(1f)] private float firstHourMultiplier = 1f;
        [Tooltip("HOUR: each hour after the first adds this: 1 / 0.5 → hour 1 ×1, hour 2 ×1.5, hour 3 ×2… " +
                 "(Moved here from the Scoring asset, R2.)")]
        [SerializeField, Min(0f)] private float hourMultiplierStep = 0.5f;
        [Tooltip("How long a placement round lasts when nothing can be placed (empty shelf, no valid socket): " +
                 "long enough to watch the refill land on the pile.")]
        [SerializeField, Min(0f)] private float refillPauseSeconds = 1f;

        [Header("Tower (TowerBuilder)")]
        [Tooltip("How many slices tall tonight's tower is (one per 1.6 units above the bottom piece): more = a longer climb. " +
                 "Which slices fill it is the player's choice in the day phase, from what the Campaign has unlocked.")]
        [SerializeField, Min(1)] private int towerHeight = 2;

        [Header("Learning the game (#190)")]
        [Tooltip("On = no pegs on this night: the shelf over the pig is empty and a new hour only brings stones. For the first night, which " +
                 "teaches the throw and nothing else.")]
        [SerializeField] private bool noPegs;
        [Tooltip("The campaign's first peg type has at least this many copies on this night, however few it has earned: one peg can't be thrown on " +
                 "its own kind. 0 = what was earned.")]
        [SerializeField, Min(0)] private int fewestFirstPegs;

        public string Id => id;
        public int TowerHeight => towerHeight;
        /// <summary>Nothing to place on this night (#190).</summary>
        public bool NoPegs => noPegs;
        /// <summary>The first peg type has at least this many copies here (#190).</summary>
        public int FewestFirstPegs => fewestFirstPegs;
        /// <summary>The plain wolfbot (its value is every wolfbot's). Who leads the night is Lead.</summary>
        public RobotDefinition Robot => robot;
        /// <summary>The kind that leads the night (#163).</summary>
        public RobotDefinition Lead => lead != null ? lead : robot;
        public float LeadShare => leadShare;
        public int FewestGuests => fewestGuests;
        public int MostGuests => mostGuests;
        /// <summary>In groups or one by one (#167). Ask NightSession.GroupsTonight in play: the debug panel can change it.</summary>
        public WolfbotGroups Groups => groups;
        public WallMaterialDefinition Wall => wall;
        public float SpawnInterval => spawnInterval;
        public IReadOnlyList<int> Thresholds => thresholds;
        public float FirstHourMultiplier => firstHourMultiplier;
        public float HourMultiplierStep => hourMultiplierStep;
        public float RefillPauseSeconds => refillPauseSeconds;
    }
}
