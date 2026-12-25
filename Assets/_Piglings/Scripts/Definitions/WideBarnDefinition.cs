using System.Collections.Generic;
using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// The wide barn (#129): a taller tower is also a wider one, so it keeps its share of the screen when the camera moves away. A night
    /// can also have its own width (#135), so the barn can get taller on one night and wider on another.
    /// Everything about it is here, and <b>On</b> is its one switch: off (or no asset on the Campaign) = the narrow barn, with the
    /// nights' own spawns and scores, exactly as before. Made and filled by Piglings ▸ Wide barn ▸ Set up open scene.
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Wide Barn Definition", fileName = "WideBarn")]
    public sealed class WideBarnDefinition : ScriptableObject
    {
        [Tooltip("Off = the narrow barn on every night, and nothing below is used.")]
        [SerializeField] private bool on = true;

        [Header("How wide, for a night without its own width")]
        [Tooltip("Up to this many floors the barn is as wide as it always was.")]
        [SerializeField, Min(1)] private int narrowFloors = 2;
        [Tooltip("Every floor above that adds one hold column, up to this many (there is art for 3: a 5-floor tower). A taller tower gets no wider.")]
        [SerializeField, Range(0, 3)] private int mostExtraColumns = 3;
        [Tooltip("The space between hold columns (world units). It must be the space the slices' holds have (1.1), or balls bounce differently.")]
        [SerializeField, Min(0.1f)] private float columnWidth = 1.1f;

        [Header("Art")]
        [Tooltip("For each picture of the narrow barn: the same one, 1, 2 and 3 columns wider. Without one the narrow picture stays.")]
        [SerializeField] private WideSprite[] sprites = new WideSprite[0];

        [Header("Nights that change when they are wide")]
        [Tooltip("One throw covers less of a wider wall, so more wolfbots get through. A slower climb gives that time back. A night not listed keeps its own numbers. Not used on a narrow night.")]
        [SerializeField] private WideNight[] nights = new WideNight[0];

        [System.Serializable]
        public struct WideSprite
        {
            public Sprite narrow;
            [Tooltip("1, 2 and 3 columns wider, in this order.")]
            public Sprite[] wider;
        }

        [System.Serializable]
        public struct WideNight
        {
            public NightDefinition night;
            [Tooltip("On: this night is as wide as Extra Columns says, whatever its floors.")]
            public bool ownWidth;
            [Range(0, 3)] public int extraColumns;
            [Tooltip("How fast the wolfbots climb, × their usual speed (0.8 = a fifth slower). 0 = as usual.")]
            [Min(0f)] public float climbSpeed;
            [Tooltip("Seconds between wolfbots, instead of the night's own. 0 = the night's own.")]
            [Min(0f)] public float spawnInterval;
            [Tooltip("The hours' score targets, instead of the night's own (same number of hours). Empty = the night's own.")]
            public int[] thresholds;
        }

        private BarnWidth WidthFor(int floors) =>
            on ? new BarnWidth(BarnWidth.ExtraFor(floors, narrowFloors, mostExtraColumns), columnWidth) : default;

        /// <summary>How wide the barn is on a night: its own width, or by its floors.</summary>
        public BarnWidth WidthFor(NightDefinition night)
        {
            if (!on || night == null) return default;
            foreach (var n in nights) if (n.night == night && n.ownWidth) return new BarnWidth(n.extraColumns, columnWidth);
            return WidthFor(night.TowerHeight);
        }

        /// <summary>The same picture for a wider barn. The narrow one when there is none.</summary>
        public Sprite SpriteFor(Sprite narrow, BarnWidth width)
        {
            if (width.Extra == 0 || narrow == null) return narrow;
            foreach (var s in sprites)
                if (s.narrow == narrow)
                    return s.wider != null && s.wider.Length >= width.Extra && s.wider[width.Extra - 1] != null ? s.wider[width.Extra - 1] : narrow;
            return narrow;
        }

        public float SpawnIntervalOf(NightDefinition night)
        {
            var w = Find(night);
            return w.HasValue && w.Value.spawnInterval > 0f ? w.Value.spawnInterval : night.SpawnInterval;
        }

        /// <summary>× the wolfbots' climb speed on this night. 1 on a narrow one, and when the wide barn is off.</summary>
        public float ClimbSpeedOf(NightDefinition night)
        {
            var w = Find(night);
            return w.HasValue && w.Value.climbSpeed > 0f ? w.Value.climbSpeed : 1f;
        }

        public IReadOnlyList<int> ThresholdsOf(NightDefinition night)
        {
            var w = Find(night);
            return w.HasValue && w.Value.thresholds != null && w.Value.thresholds.Length > 0 ? w.Value.thresholds : night.Thresholds;
        }

        private WideNight? Find(NightDefinition night)
        {
            if (night == null || WidthFor(night).Extra == 0) return null;
            foreach (var n in nights) if (n.night == night) return n;
            return null;
        }
    }
}
