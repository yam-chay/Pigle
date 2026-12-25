using System;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// The tower turning into another night's tower (#108), in view: the roof lifts, floors slide out or in, the roof lands. It moves the
    /// real slice looks and the tower top, like the SlicePicker does in the day phase: nothing physical runs before the night.
    /// The maths is TowerChangeTimeline. Two ways to drive it, never both at once:
    ///  - by itself: Play. NightFlow says when, the time does the rest;
    ///  - by hand (#125): Take, then Hold(floors) every frame with any height (2.5 = the third floor halfway in), then Drop. The moon does it;
    ///    anything else that gives a height can too (pulling the roof, say).
    /// Both call the rebuild at the one moment it can't be seen, with the roof still up.
    /// </summary>
    public sealed class TowerChange : MonoBehaviour
    {
        [SerializeField] private TowerBuilder tower;
        [Tooltip("How far the roof lifts off the tower (world units), and how long that takes.")]
        [SerializeField, Min(0f)] private float roofLift = 0.45f;
        [SerializeField, Min(0.01f)] private float liftSeconds = 0.2f;
        [Tooltip("One floor's slide in or out (seconds); each next floor starts this much later. By hand: how long the moon takes from " +
                 "one night to the next when it goes by itself.")]
        [SerializeField, Min(0.01f)] private float floorSeconds = 0.4f;
        [SerializeField, Min(0f)] private float floorStagger = 0.14f;
        [Tooltip("How far to the side a floor starts or ends: outside the picture (world units). Floors take turns, left and right.")]
        [SerializeField, Min(0f)] private float slideDistance = 15f;
        [Tooltip("The roof dropping back on (seconds).")]
        [SerializeField, Min(0.01f)] private float landSeconds = 0.16f;
        [Tooltip("A taller tower is also a wider one (#129): how long the barn takes to grow or shrink by one hold column.")]
        [SerializeField, Min(0.01f)] private float widthSeconds = 0.15f;

        [Header("By hand: the landing")]
        [Tooltip("The floors wobble as the roof lands: degrees, and for how long (the slice picker's landing, smaller: it's the whole tower).")]
        [SerializeField, Min(0f)] private float wobbleDegrees = 2f;
        [SerializeField, Min(0.01f)] private float wobbleSeconds = 0.4f;
        [SerializeField, Min(0f)] private float wobbleHz = 6f;

        private enum Hand { None, Holding, Dropping, Wobbling }

        private TowerChangeTimeline _line;
        private Action _swap;
        private bool _swapped;
        private float _elapsed;
        private int _oldFloors, _newFloors;

        private Hand _hand;
        private float _floors;         // by hand: the height, in floors
        private Definitions.BarnWidth _width;   // by hand: how wide
        private float _lift;           // 0..1 of Roof Lift
        private float _dropFrom;

        /// <summary>It's changing by itself (Play).</summary>
        public bool IsPlaying { get; private set; }
        /// <summary>The tower isn't standing: changing by itself, held, or its roof still in the air. The flow waits for it.</summary>
        public bool IsBusy => IsPlaying || _hand == Hand.Holding || _hand == Hand.Dropping;
        /// <summary>How long one floor (one night, for the moon) takes to move by itself.</summary>
        public float FloorSeconds => floorSeconds;

        /// <summary>The roof landed on the new tower: the sound hook (and a camera shake's, later).</summary>
        public event Action Landed;

        /// <summary>Start: from the tower as built to one of <paramref name="floors"/> floors. <paramref name="swap"/> does the rebuild, once.</summary>
        public void Play(int floors, Action swap)
        {
            if (tower == null || floors < 1 || IsBusy) { swap?.Invoke(); return; }
            StandStill();
            _oldFloors = tower.SliceCount;
            _newFloors = floors;
            _line = new TowerChangeTimeline(tower.TopY, tower.TopFor(floors), Mathf.Max(0, _oldFloors - floors), Mathf.Max(0, floors - _oldFloors),
                                            roofLift, liftSeconds, floorSeconds, floorStagger, landSeconds);
            _swap = swap;
            _swapped = false;
            _elapsed = 0f;
            IsPlaying = true;
        }

        // ---------- by hand ----------

        /// <summary>
        /// A hand takes the tower: the roof lifts. <paramref name="tallest"/> is the tallest tower it may pull it to, bottom first.
        /// Taking it again while it's held is fine (caught on its way). False = not now (it's changing by itself, or the roof is falling).
        /// </summary>
        public bool Take(System.Collections.Generic.IReadOnlyList<Definitions.WallSliceDefinition> tallest)
        {
            if (tower == null || IsPlaying || _hand == Hand.Dropping) return false;
            if (_hand == Hand.Holding) return true;
            StandStill();
            tower.ShowSpare(tallest);
            _floors = tower.SliceCount;
            _width = tower.Width;
            _lift = 0f;
            _hand = Hand.Holding;
            Pose();
            return true;
        }

        /// <summary>The height the hand holds the tower at, in floors, and how wide it is there (the nearest night's width).</summary>
        public void Hold(float floors, Definitions.BarnWidth width)
        {
            if (_hand != Hand.Holding) return;
            _floors = floors;
            _width = width;
        }

        /// <summary>Let go: <paramref name="swap"/> rebuilds the tower as it now looks (it may leave it as it was), and the roof drops on.</summary>
        public void Drop(Action swap)
        {
            if (_hand != Hand.Holding) { swap?.Invoke(); return; }
            tower.HoldWidth();
            swap?.Invoke();
            tower.ClearSpare();
            _floors = tower.SliceCount;   // the rebuild has the last word: whatever stands now is what the roof lands on
            _dropFrom = _lift;
            _elapsed = 0f;
            _hand = Hand.Dropping;
            Pose();
        }

        private void Update()
        {
            if (_hand != Hand.None) { UpdateHand(); return; }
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
                    tower.HoldWidth();
                    swap?.Invoke();
                }
            }
            // After the rebuild in the same frame too, so a new floor is never drawn in its place before it slides in.
            if (_swapped)
                for (int i = _oldFloors; i < tower.SliceCount; i++) Slide(i, _line.InAt(_elapsed, i - _oldFloors));
            tower.EaseWidth(Time.deltaTime, widthSeconds);
            tower.PoseRoof(_line.RoofY(_elapsed));

            if (_elapsed < _line.Duration) return;
            IsPlaying = false;
            StandStill();
            Landed?.Invoke();
        }

        private void UpdateHand()
        {
            _elapsed += Time.deltaTime;
            tower.EaseWidth(Time.deltaTime, widthSeconds);
            switch (_hand)
            {
                case Hand.Holding:
                    _lift = Mathf.MoveTowards(_lift, 1f, Time.deltaTime / liftSeconds);
                    Pose();
                    break;
                case Hand.Dropping:
                    _lift = _dropFrom * TowerChangeTimeline.LiftLeft(_elapsed / landSeconds);
                    Pose();
                    if (_elapsed < landSeconds) break;
                    _elapsed = 0f;
                    _hand = Hand.Wobbling;
                    Landed?.Invoke();
                    break;
                case Hand.Wobbling:
                    float left = Mathf.Clamp01(1f - _elapsed / wobbleSeconds);
                    if (left <= 0f) { StandStill(); break; }
                    float angle = SliceDrag.Jiggle(_elapsed, wobbleDegrees, wobbleHz) * left * left;
                    for (int i = 0; i < tower.SliceCount; i++) Tilt(i, i % 2 == 0 ? angle : -angle);
                    break;
            }
        }

        private void Pose()
        {
            // The width changes halfway to the next night, with the roof up.
            if (_hand == Hand.Holding) tower.DrawWidth(_width);
            for (int i = 0; i < tower.FloorsDrawn; i++) Slide(i, TowerChangeTimeline.AwayAt(_floors, i));
            tower.PoseRoof(tower.TopFor(_floors) + roofLift * Mathf.SmoothStep(0f, 1f, _lift));
        }

        // Everything exactly where the build put it.
        private void StandStill()
        {
            _hand = Hand.None;
            for (int i = 0; i < tower.SliceCount; i++) tower.ResetSlice(i);
            tower.PoseRoof(tower.TopY);
            tower.SettleWidth();
        }

        private void Slide(int floor, float away)
        {
            var look = tower.FloorLook(floor);
            if (look != null) look.position = tower.SliceHome(floor) + Vector3.right * (slideDistance * away * (floor % 2 == 0 ? -1f : 1f));
        }

        // About the slice's middle (its pivot is its bottom edge), like the slice picker's wobble.
        private void Tilt(int floor, float angle)
        {
            var look = tower.FloorLook(floor);
            if (look == null) return;
            var home = tower.SliceHome(floor);
            var middle = home + new Vector3(0f, tower.SliceHeight / 2f, 0f);
            var turn = Quaternion.Euler(0f, 0f, angle);
            look.SetPositionAndRotation(middle + turn * (home - middle), turn);
        }
    }
}
