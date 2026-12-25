namespace Piglings.Presentation
{
    /// <summary>
    /// What the warning line sounds like (#123). Yam wants wolfbots high: a high one is a bigger drop. So the line is a prize as
    /// much as a threat, and it must not nag. How many are up there sets a calm layer under the music (Level), slowly;
    /// the warning itself comes once, when a breach is really near, and not again until the roof has been quiet for a while.
    /// Engine-free, checked by CoreCheck.
    /// </summary>
    public sealed class LineTension
    {
        private float _lastNear = float.NegativeInfinity;

        /// <summary>0 = nobody up there, 1 = Full At or more. The layer's volume.</summary>
        public float Level { get; private set; }

        public void Step(float crowd, float fullAt, float rise, float fall, float deltaTime)
        {
            float to = fullAt <= 0f ? (crowd > 0f ? 1f : 0f) : crowd / fullAt;
            to = to < 0f ? 0f : to > 1f ? 1f : to;
            Level = AudioMath.Approach(Level, to, to > Level ? rise : fall, deltaTime);
        }

        /// <summary>
        /// Near = a climber is about to breach. True only on the first one after Quiet seconds without any: when they come in a
        /// row, the breaches speak for themselves. Call it every frame.
        /// </summary>
        public bool Warn(bool near, float now, float quiet)
        {
            if (!near) return false;
            bool first = now - _lastNear >= quiet;
            _lastNear = now;
            return first;
        }

        /// <summary>
        /// How much one climber counts, by its height: nothing until Reach below the line, all of it from the line up. So the
        /// layer swells as it climbs and does not jump at the line.
        /// </summary>
        public static float Weight(float y, float line, float reach)
        {
            if (float.IsNaN(y) || float.IsInfinity(y)) return 0f;
            if (y >= line) return 1f;
            return reach <= 0f || y <= line - reach ? 0f : 1f - (line - y) / reach;
        }
    }
}
