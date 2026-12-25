namespace Piglings.Simulation
{
    /// <summary>
    /// How far a wolfbot past the warning line has come toward its breach (#143): 0 as it touches the line, 1 at the roof.
    /// The bonus for knocking it down and the mark on it both grow with this. Engine-free, for CoreCheck.
    /// </summary>
    public static class LineRisk
    {
        /// <param name="climbed">World units climbed since it touched the line.</param>
        /// <param name="toRoof">World units from touching the line to touching the roof. 0 = unknown: the bonus stays at its smallest.</param>
        public static float Share(float climbed, float toRoof)
        {
            if (toRoof <= 0f || climbed <= 0f) return 0f;
            return climbed >= toRoof ? 1f : climbed / toRoof;
        }
    }
}
