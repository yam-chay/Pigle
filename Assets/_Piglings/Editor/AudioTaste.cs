namespace Piglings.EditorTools
{
    /// <summary>
    /// The audio-checker's two suggestions that are taste (#182, rows 4 and 5 of his table): today's value and the new one, field by field on the AudioDefinition. Piglings ▸ Audio
    /// ▸ 5 and 6 switch between them. Today's are the seeds in AudioDefinition.cs; CoreCheck compares the two.
    /// </summary>
    internal static class AudioTaste
    {
        public static readonly (string Field, float Today, float New)[] Values =
        {
            // The boom ends half of all throws late in the campaign: a chain of 10 gets a smaller one, 25 the same as ever.
            ("boomVolumeAtTop", 0.85f, 0.6f),
            // Balls ticking on holds, 77 to 156 plays of each file in 15 minutes: fewer and softer.
            ("ballOnHold.volume", 0.4f, 0.3f),
            ("ballOnHold.maxVoices", 3f, 2f),
            ("ballOnHold.cooldown", 0.04f, 0.09f),
        };
    }
}
