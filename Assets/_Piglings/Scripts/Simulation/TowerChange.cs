using System;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// Plays the tower turning into another night's tower (#108), in view: the roof lifts, floors slide out or in, the roof
    /// lands. NightFlow says WHEN (the camera has pulled back) and what the change is; this owns HOW it looks and calls the
    /// change at the one moment the tower can be rebuilt. In Simulation because it moves the real slice looks and the tower
    /// top, like the SlicePicker does in the day phase: nothing physical runs before the night. The maths is TowerChangeTimeline.
    /// </summary>
    public sealed class TowerChange : MonoBehaviour
    {
        [SerializeField] private TowerBuilder tower;
        [Tooltip("How far the roof lifts off the tower (world units), and how long that takes.")]
        [SerializeField, Min(0f)] private float roofLift = 0.45f;
        [SerializeField, Min(0.01f)] private float liftSeconds = 0.2f;
        [Tooltip("One floor's slide in or out (seconds); each next floor starts this much later.")]
        [SerializeField, Min(0.01f)] private float floorSeconds = 0.4f;
        [SerializeField, Min(0f)] private float floorStagger = 0.14f;
        [Tooltip("How far to the side a floor starts or ends: outside the picture (world units). Floors take turns, left and right.")]
        [SerializeField, Min(0f)] private float slideDistance = 15f;
        [Tooltip("The roof dropping back on (seconds).")]
        [SerializeField, Min(0.01f)] private float landSeconds = 0.16f;

        private TowerChangeTimeline _line;
        private Action _swap;
        private bool _swapped;
        private float _elapsed;
        private int _oldFloors, _newFloors;

        public bool IsPlaying { get; private set; }

        /// <summary>The roof landed on the new tower: the sound hook (and a camera shake's, later).</summary>
        public event Action Landed;

        /// <summary>Start: from the tower as built to one of <paramref name="floors"/> floors. <paramref name="swap"/> does the rebuild, once.</summary>
        public void Play(int floors, Action swap)
        {
            if (tower == null || floors < 1) { swap?.Invoke(); return; }
            _oldFloors = tower.SliceCount;
            _newFloors = floors;
            _line = new TowerChangeTimeline(tower.TopY, tower.TopFor(floors), Mathf.Max(0, _oldFloors - floors), Mathf.Max(0, floors - _oldFloors),
                                            roofLift, liftSeconds, floorSeconds, floorStagger, landSeconds);
            _swap = swap;
            _swapped = false;
            _elapsed = 0f;
            IsPlaying = true;
        }

        private void Update()
        {
            if (!IsPlaying) return;
            _elapsed += Time.deltaTime;

            if (!_swapped)
            {
                for (int i = _newFloors; i < _oldFloors; i++) Slide(i, _line.OutAt(_elapsed, _oldFloors - 1 - i));
                if (_elapsed >= _line.SwapAt)
                {
                    _swapped = true;
                    var swap = _swap;
                    _swap = null;
                    swap?.Invoke();
                }
            }
            // After the rebuild in the same frame too, so a new floor is never drawn in its place before it slides in.
            if (_swapped)
                for (int i = _oldFloors; i < tower.SliceCount; i++) Slide(i, _line.InAt(_elapsed, i - _oldFloors));
            tower.PoseRoof(_line.RoofY(_elapsed));

            if (_elapsed < _line.Duration) return;
            IsPlaying = false;
            for (int i = 0; i < tower.SliceCount; i++) tower.ResetSlice(i);
            tower.PoseRoof(tower.TopY);
            Landed?.Invoke();
        }

        private void Slide(int floor, float away)
        {
            var look = tower.SliceLook(floor);
            if (look != null) look.transform.position = tower.SliceHome(floor) + Vector3.right * (slideDistance * away * (floor % 2 == 0 ? -1f : 1f));
        }
    }
}
