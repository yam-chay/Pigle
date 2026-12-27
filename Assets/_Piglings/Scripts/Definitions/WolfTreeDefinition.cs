using System.Collections.Generic;
using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// The wolf's tree as data (#164): the kinds on it with their levels, and the nights with a tyre. On Campaign ▸ Wolf Tree. Read by NightSession,
    /// which gives Meta's WolfTreePlan the plain values. Made by Piglings ▸ Wolfbots ▸ Set up the wolf's tree.
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Wolf Tree", fileName = "WolfTree")]
    public sealed class WolfTreeDefinition : ScriptableObject
    {
        [System.Serializable]
        public sealed class Level
        {
            [Tooltip("Falls of this kind it takes, from the first one. Knocked off in play only: what the night's end sweeps down doesn't count. Level 1 is 0.")]
            [Min(0)] public int falls;
            [Tooltip("What the player reads: what he gives when he is knocked off, and what he does if he is left to climb.")]
            public string knockHimOff;
            public string letHimClimb;
            [Tooltip("None = nothing changes.")]
            [SerializeReference] public WolfLevelEffect effect;
        }

        [System.Serializable]
        public sealed class Kind
        {
            [Tooltip("Empty = he isn't on the tree.")]
            public RobotDefinition robot;
            [Tooltip("What the player reads: his name, and how he climbs.")]
            public string title;
            public string climbs;
            [Tooltip("Where he sits on the tower: hand, side, head or inside.")]
            public string place;
            [Tooltip("Level 1 first.")]
            public List<Level> levels = new List<Level>();
        }

        [SerializeField] private List<Kind> kinds = new List<Kind>();

        [Header("Falls from before there was a tree")]
        [Tooltip("How much of the way to level 2 an older save's falls may give a kind (0.5 = half). So nobody starts above level 1.")]
        [SerializeField, Range(0f, 1f)] private float headStart = 0.5f;

        [Header("The tyre")]
        [Tooltip("The nights with a tyre: on them the player may invite.")]
        [SerializeField] private List<NightDefinition> inviteNights = new List<NightDefinition>();
        [Tooltip("How many he may invite to one night.")]
        [SerializeField, Range(0, 2)] private int places = 1;
        [Tooltip("Each invited kind's part of the swarm. It comes off the lead's, who keeps at least half.")]
        [SerializeField, Range(0.05f, 0.5f)] private float guestShare = 0.2f;

        [Header("PLUNGERS")]
        [Tooltip("The peg he leaves on the wall when he is knocked off.")]
        [SerializeField] private PegDefinition leavesPeg;

        public IReadOnlyList<Kind> Kinds => kinds;
        public float HeadStart => headStart;
        public IReadOnlyList<NightDefinition> InviteNights => inviteNights;
        public int Places => places;
        public float GuestShare => guestShare;
        public PegDefinition LeavesPeg => leavesPeg;
    }
}
