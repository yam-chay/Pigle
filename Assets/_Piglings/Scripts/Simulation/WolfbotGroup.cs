using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Rules;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// The wolfbots that climb together (#167): one kind, one place on the wall. It holds what they share, so they stay a bunch: the jumpers'
    /// clock (they leap together) and the dishes' fan. Made by RobotSpawner; its wolfbots step it.
    /// </summary>
    public sealed class WolfbotGroup
    {
        public RobotDefinition Kind { get; }
        public int Size { get; }
        /// <summary>How many have come in so far.</summary>
        public int Came => _members.Count;
        /// <summary>Null = not jumpers.</summary>
        public JumpClock Jump { get; }
        /// <summary>× the climb speed in this step, for all of them (a leap, a crouch).</summary>
        public float ClimbShare { get; private set; } = 1f;
        /// <summary>Null = no dishes: it never opens.</summary>
        public GroupFan Fan { get; }

        private readonly WolfbotGroups _numbers;
        private readonly IReadOnlyList<Throwable> _stones;   // the spawner's own list of the stones in the air
        private readonly float _x, _half, _left, _right, _startY;
        private readonly List<RobotController> _members = new List<RobotController>();
        private readonly List<float> _below = new List<float>();
        private float _steppedAt = -1f;

        public WolfbotGroup(RobotDefinition kind, int size, float x, float startY, float left, float right,
                            WolfbotGroups numbers, IReadOnlyList<Throwable> stones)
        {
            Kind = kind; Size = size;
            _x = x; _startY = startY; _left = left; _right = right;
            _numbers = numbers; _stones = stones;
            _half = GroupShape.HalfWidth(size);
            if (kind.Trick is JumperTrick j) Jump = new JumpClock(j.climbSeconds, j.climbShare, j.crouchSeconds, j.leapSeconds, j.leapShare);
            if (kind.Trick is DishTrick) Fan = new GroupFan(numbers.listenSeconds, numbers.openSeconds, numbers.staySeconds, numbers.closeSeconds);
        }

        /// <summary>
        /// Where the next one comes in. They come one a frame (eight rigs in one frame could be a hitch), so it is measured from one that is
        /// already climbing, or the bunch would be uneven.
        /// </summary>
        public Vector2 NextPlace(out float side)
        {
            GroupShape.Place(Came, Size, out side, out float below);
            float top = _startY;
            for (int i = 0; i < _members.Count; i++)
                if (IsClimbing(_members[i])) { top = _members[i].transform.position.y + _below[i]; break; }
            return new Vector2(XFor(side), top - below);
        }

        public void Add(RobotController robot)
        {
            GroupShape.Place(Came, Size, out _, out float below);
            _members.Add(robot);
            _below.Add(below);
        }

        /// <summary>Where one that belongs this far to the side of the middle is now.</summary>
        public float XFor(float side)
        {
            if (Fan == null) return _x + side;
            float wider = 1f + (Mathf.Max(1f, _numbers.opensTo) - 1f) * Fan.Open;
            return Mathf.Clamp(GroupShape.Middle(_x, _half * wider, _left, _right) + side * wider, _left, _right);
        }

        /// <summary>
        /// One physics step on. Every climbing member calls it and only the first call in a step counts, so it goes on whoever is knocked off,
        /// and all of them move by the same numbers.
        /// </summary>
        public void Step()
        {
            if (Time.fixedTime == _steppedAt) return;
            _steppedAt = Time.fixedTime;
            if (Jump != null) ClimbShare = Jump.Step(Time.fixedDeltaTime);
            if (Fan != null) Fan.Step(Time.fixedDeltaTime, HeardSide());
        }

        // The side of the nearest stone in the air: -1 left, 1 right, 0 = none near. Not before the group's middle is in the picture (it comes
        // in about half a unit under it): it would arrive already open, and nobody would have seen the dishes turn.
        private int HeardSide()
        {
            Vector2 middle = Vector2.zero;
            int n = 0;
            foreach (var one in _members)
                if (IsClimbing(one)) { middle += (Vector2)one.transform.position; n++; }
            if (n == 0) return 0;
            middle /= n;
            if (middle.y < _startY + 0.6f) return 0;
            float best = _numbers.hears * _numbers.hears;
            int side = 0;
            for (int i = 0; i < _stones.Count; i++)
            {
                var stone = _stones[i];
                if (stone == null || !stone.InFlight) continue;
                Vector2 to = (Vector2)stone.transform.position - middle;
                if (to.sqrMagnitude >= best) continue;
                best = to.sqrMagnitude;
                side = to.x > 0f ? 1 : -1;
            }
            return side;
        }

        private static bool IsClimbing(RobotController one) => one != null && one.CanLoseGrip;   // destroyed ones compare equal to null
    }
}
