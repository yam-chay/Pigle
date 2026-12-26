using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// The night map's picture (#125): the sky, the hills and the ground behind the barn, the moon's halo, and how quiet the barn gets under
    /// the moon. In one asset, so tuning survives a new run of the barn tool. The values are the approved sketch's.
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Night Sky Definition", fileName = "NightSky")]
    public sealed class NightSkyDefinition : ScriptableObject
    {
        [System.Serializable]
        public struct Sky
        {
            public Color top, bottom;
            public Sky(Color top, Color bottom) { this.top = top; this.bottom = bottom; }
        }

        [Tooltip("Each night's sky; after the last one they start again. Between two nights the moon blends them.")]
        [SerializeField] private Sky[] skies =
        {
            new Sky(new Color(0.098f, 0.078f, 0.188f), new Color(0.290f, 0.184f, 0.369f)),
            new Sky(new Color(0.063f, 0.106f, 0.227f), new Color(0.184f, 0.290f, 0.459f)),
            new Sky(new Color(0.114f, 0.063f, 0.149f), new Color(0.478f, 0.176f, 0.298f)),
            new Sky(new Color(0.043f, 0.122f, 0.176f), new Color(0.122f, 0.373f, 0.400f)),
            new Sky(new Color(0.110f, 0.071f, 0.220f), new Color(0.357f, 0.227f, 0.573f)),
            new Sky(new Color(0.129f, 0.063f, 0.102f), new Color(0.541f, 0.251f, 0.188f)),
        };
        [SerializeField] private Color farHills = new Color(0.122f, 0.098f, 0.212f);
        [SerializeField] private Color nearHills = new Color(0.090f, 0.071f, 0.165f);
        [SerializeField] private Color ground = new Color(0.071f, 0.051f, 0.125f);
        [Tooltip("Small stars, besides the nights' own.")]
        [SerializeField, Range(0, 120)] private int smallStars = 60;
        [Tooltip("The moon's halo: how far it reaches, × the moon's radius, and how strong it is at the moon.")]
        [SerializeField, Min(1f)] private float haloReach = 2.8f;
        [SerializeField, Range(0f, 1f)] private float halo = 0.55f;
        [Tooltip("The danger line's, the floor lines' and the yard fire's light on the night map, × their light at night.")]
        [SerializeField, Range(0f, 1f)] private float barnLights = 0.15f;

        [Header("Hold the moon to start the night (#148)")]
        [Tooltip("Seconds from the press until the moon is full and the night starts (Yam: 2).")]
        [SerializeField, Min(0.1f)] private float holdSeconds = 2f;
        [Tooltip("Let go early: a full moon would take this long to empty again.")]
        [SerializeField, Min(0.05f)] private float letGoSeconds = 0.7f;

        public float HoldSeconds => holdSeconds;
        public float LetGoSeconds => letGoSeconds;
        public int Skies => skies.Length;
        public Color FarHills => farHills;
        public Color NearHills => nearHills;
        public Color Ground => ground;
        public int SmallStars => smallStars;
        public float HaloReach => haloReach;
        public float Halo => halo;
        public float BarnLights => barnLights;

        /// <summary>The sky at a place on the moon's way (0 = night 1).</summary>
        public Sky At(float position)
        {
            if (skies.Length == 0) return new Sky(ground, ground);
            int from = Mathf.FloorToInt(Mathf.Max(0f, position));
            float t = Mathf.Max(0f, position) - from;
            Sky a = skies[from % skies.Length], b = skies[(from + 1) % skies.Length];
            return new Sky(Color.Lerp(a.top, b.top, t), Color.Lerp(a.bottom, b.bottom, t));
        }
    }
}
