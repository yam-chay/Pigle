using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// One ability of the oak: its effect and that effect's numbers (#164). Where it hangs, its price and its words are the OakDefinition's.
    /// Made by Piglings ▸ Oak ▸ Set up the oak, never by hand: the effect's kind is picked there.
    /// </summary>
    public sealed class OakAbilityDefinition : ScriptableObject
    {
        [SerializeReference] private OakEffect effect;

        /// <summary>Null = not made yet: the ability is left off the oak.</summary>
        public OakEffect Effect => effect;
    }
}
