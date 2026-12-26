using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>One thing a dawn opens (#148): its picture, and its name (null = a wall: walls have no names, the UI Texts say it).</summary>
    public readonly struct DawnGift
    {
        public readonly Sprite Picture;
        public readonly string Name;
        public DawnGift(Sprite picture, string name) { Picture = picture; Name = name; }
    }
}
