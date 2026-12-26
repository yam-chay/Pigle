using System;
using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// One night's wolfbots in groups instead of one by one (#167, to try on night 9). Off = one by one, as always. The dish's fan is here and
    /// not on the dish, because it only has one inside a group.
    /// </summary>
    [Serializable]
    public sealed class WolfbotGroups
    {
        [Tooltip("On: they come in groups. One kind in a group; the guests come as groups of their own, by the night's Lead Share.")]
        public bool on;
        [Tooltip("About how long between two groups (seconds). 0 = 6.")]
        [Min(0f)] public float seconds;
        [Tooltip("Wolfbots in a group (at most 16). 0 = as many as the night's Spawn Interval sends in that time, so the number a minute stays.")]
        [Range(0, 16)] public int size;

        [Header("A group of dishes opens when a stone comes")]
        [Tooltip("How near the group's middle a stone is heard (world units; a floor is 1.6).")]
        [Min(0f)] public float hears = 3f;
        [Tooltip("The dishes turn to the stone this long before the group opens (seconds): the tell.")]
        [Min(0f)] public float listenSeconds = 0.25f;
        [Tooltip("× its width when it is open.")]
        [Min(1f)] public float opensTo = 2.4f;
        [Tooltip("Opens in, stays open after the last sound, closes in (seconds).")]
        [Min(0.02f)] public float openSeconds = 0.3f;
        [Min(0f)] public float staySeconds = 1.2f;
        [Min(0.02f)] public float closeSeconds = 1f;

        public float Seconds => seconds > 0f ? seconds : 6f;
        /// <summary>One to change without changing the night's (the debug panel).</summary>
        public WolfbotGroups Copy() => (WolfbotGroups)MemberwiseClone();
    }
}
