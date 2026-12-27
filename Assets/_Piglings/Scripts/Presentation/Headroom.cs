using System;

namespace Piglings.Presentation
{
    /// <summary>
    /// The Web has no limiter (#182): what adds up past full scale crackles. Sounds are loudest as they start, so this counts what started in the last
    /// moments, and one that would go over the room that is left starts quieter. The important ones ask first (MixTiers.MostImportantFirst),
    /// so it is the wall or the small ones that give way. Most sounds never meet it. Engine-free, checked by CoreCheck.
    /// </summary>
    public sealed class Headroom
    {
        private float _full;       // what the last starts still take of the room
        private float _at = float.NegativeInfinity;

        /// <summary>
        /// A sound starts at this volume (its second layer included). Returns × its volume: 1 = there is room, and never under Least.
        /// Seconds: how fast a start stops counting (its attack). Room 0 = off.
        /// </summary>
        public float Ask(float volume, float now, float room, float seconds, float least)
        {
            if (room <= 0f || volume <= 0f) return 1f;
            _full = seconds <= 0f || now - _at > seconds * 20f ? 0f : _full * (float)Math.Exp(-Math.Max(0f, now - _at) / seconds);
            _at = now;
            float share = _full + volume <= room ? 1f : Math.Max(least, (room - _full) / volume);
            _full += volume * share;
            return share;
        }
    }
}
