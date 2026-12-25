using System.Collections.Generic;
using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// The night's sky over the barn (#139): a star per hour, and the moon that goes from star to star as the score rises. Places are on a
    /// 1920×1080 picture, from its top left corner. In the last hour the moon goes from the last star down to Moon Sets At. The starting values
    /// are the approved sketch's (StarPlaces). Made by Piglings ▸ Night ▸ Set up the board and the stars, never written over.
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Night Stars Definition", fileName = "NightStars")]
    public sealed class NightStarsDefinition : ScriptableObject
    {
        [System.Serializable]
        public sealed class StarSet
        {
            [Tooltip("One per hour, left to right. A night uses the set with as many stars as it has hours.")]
            public Vector2[] stars = new Vector2[0];
        }

        [SerializeField] private List<StarSet> sets = new List<StarSet> { Drawn(3), Drawn(4), Drawn(5), Drawn(6), Drawn(7) };
        [Tooltip("Where the moon is at the end of the last hour: low on the right. At dawn it fades there.")]
        [SerializeField] private Vector2 moonSetsAt = new Vector2(1802f, 880f);
        [Tooltip("Its way down bends toward this point.")]
        [SerializeField] private Vector2 moonSetsBy = new Vector2(1866f, 500f);

        [Header("Sizes (on the same picture)")]
        [SerializeField, Min(1f)] private float moonRadius = 46f;
        [SerializeField, Min(1f)] private float haloSize = 210f;
        [Tooltip("The halo is this much bigger while the hour turns.")]
        [SerializeField, Min(0f)] private float haloGrows = 90f;
        [SerializeField, Min(1f)] private float starRadius = 17f;
        [Tooltip("The next hour's star, a bit bigger.")]
        [SerializeField, Min(1f)] private float nextStarRadius = 21f;
        [SerializeField, Min(0.5f)] private float lineWidth = 3f;

        [Header("Colours")]
        [Tooltip("Stars and line the moon has passed.")]
        [SerializeField] private Color passed = new Color(1f, 0.85f, 0.42f, 0.9f);
        [SerializeField] private Color next = new Color(0.95f, 0.93f, 0.87f);
        [SerializeField] private Color ahead = new Color(0.58f, 0.56f, 0.72f);
        [SerializeField] private Color lineAhead = new Color(0.95f, 0.93f, 0.87f, 0.34f);
        [SerializeField, Range(0f, 1f)] private float haloStrength = 0.6f;
        [Tooltip("Dawn: seconds the moon and the stars take to fade, while the sun on the board has its moment.")]
        [SerializeField, Min(0.01f)] private float dawnFadeSeconds = 1.2f;

        public Vector2 MoonSetsAt => moonSetsAt;
        public Vector2 MoonSetsBy => moonSetsBy;
        public float MoonRadius => moonRadius;
        public float HaloSize => haloSize;
        public float HaloGrows => haloGrows;
        public float StarRadius => starRadius;
        public float NextStarRadius => nextStarRadius;
        public float LineWidth => lineWidth;
        public Color Passed => passed;
        public Color Next => next;
        public Color Ahead => ahead;
        public Color LineAhead => lineAhead;
        public float HaloStrength => haloStrength;
        public float DawnFadeSeconds => dawnFadeSeconds;

        /// <summary>The stars of a night this long. No set for it = spread along the same line (StarPlaces).</summary>
        public Vector2[] StarsFor(int hours)
        {
            foreach (var set in sets)
                if (set != null && set.stars != null && set.stars.Length == hours) return set.stars;
            return Drawn(hours).stars;
        }

        private static StarSet Drawn(int hours)
        {
            var at = StarPlaces.For(hours);
            var stars = new Vector2[at.Length / 2];
            for (int i = 0; i < stars.Length; i++) stars[i] = new Vector2(at[i * 2], at[i * 2 + 1]);
            return new StarSet { stars = stars };
        }
    }
}
