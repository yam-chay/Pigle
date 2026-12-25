namespace Piglings.Simulation
{
    /// <summary>
    /// When something in the barn rattles by itself (#125): a finger has no hover, so this is how a new player finds out what can be held.
    /// It goes on until the player has really moved something. A tap that hit nothing, or only wobbled a thing, doesn't end it.
    /// Engine-free (CoreCheck).
    /// </summary>
    public sealed class HintClock
    {
        private const float First = 1.2f;   // seconds after it can first be seen
        private float _next = -1f;

        /// <summary>The player has moved something: no more hints.</summary>
        public bool Done { get; private set; }
        public void Finish() => Done = true;

        /// <summary>Ask every frame while it can be touched; true = rattle now. <paramref name="every"/> 0 = never.</summary>
        public bool Due(float now, float every)
        {
            if (Done || every <= 0f) return false;
            if (_next < 0f) { _next = now + First; return false; }
            if (now < _next) return false;
            _next = now + every;
            return true;
        }
    }
}
