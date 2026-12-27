using System.Collections.Generic;
using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// The oak as data (#164): its limbs, and on each step of a limb one ability or an either/or of two. On Campaign ▸ Oak. Read by NightSession,
    /// which gives Meta's OakPlan the plain values. A new ability is a new entry here with its own OakAbilityDefinition.
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Oak", fileName = "Oak")]
    public sealed class OakDefinition : ScriptableObject
    {
        [System.Serializable]
        public sealed class Group
        {
            public string id;
            [Tooltip("What the player reads.")]
            public string title;
            [Tooltip("The limb opens when this many apples hang on the oak. It stays open while something of its own hangs.")]
            [Min(0)] public int opensAtHung;
        }

        [System.Serializable]
        public sealed class Node
        {
            [Tooltip("A save key: never rename one that players have. Also the key for its picture.")]
            public string id;
            [Tooltip("Its effect. Empty = not in the game yet: it isn't on the oak.")]
            public OakAbilityDefinition ability;
            [Tooltip("The limb, by id.")]
            public string group;
            [Tooltip("Its place on the limb, 1 = nearest the trunk. Two on the same step are one choice.")]
            [Min(1)] public int step = 1;
            [Tooltip("In apples.")]
            [Min(0)] public int price = 1;
            [Tooltip("The other half of an either/or, by id. Empty = none.")]
            public string orElse;
            [Tooltip("One of these must hang already, by id. Empty = none needed.")]
            public string[] needsAnyOf = new string[0];
            [Tooltip("What the player reads: its name, and one line.")]
            public string title;
            public string line;
        }

        [SerializeField] private List<Group> groups = new List<Group>();
        [SerializeField] private List<Node> nodes = new List<Node>();

        public IReadOnlyList<Group> Groups => groups;
        public IReadOnlyList<Node> Nodes => nodes;
    }
}
