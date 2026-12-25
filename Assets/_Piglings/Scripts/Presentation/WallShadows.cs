using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Events;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The shadow on the wall behind everything that stands off it (#128, step 1; Yam 2026-12-25): climbing robots, falling
    /// balls, flying stones and the holds. The light comes from the upper left, so shadows fall to the right and down. Fixed
    /// parts (the roof's edge, the hole's ring, the shelves) have theirs drawn into the art by Tools/Art/polish_art.py.
    ///
    /// A plain class owned by NightLighting (like the combo's sprites), so there is nothing to wire. Not children of the
    /// robots: a robot is one SortingGroup drawn over the wall, and the offset must not turn with a spinning ball. No lights
    /// and no second camera (WebGL). A robot's shadow has the robot's pose, whatever it does (#138): RobotShadowMesh draws
    /// them all at once. A stone has one round sprite. So has a hold, but its shadow never moves, so it is a child of the
    /// hold and costs nothing per frame.
    /// </summary>
    public sealed class WallShadows
    {
        private sealed class Follower
        {
            public Transform Target; public RobotController Robot; public RobotShadowMesh.Rig Rig;   // both null = a stone
            public float Radius, Off;   // Off: 0 = holding the wall, 1 = in the air (its shadow is further away)
            public SpriteRenderer Look;   // a stone's; a robot has its Rig
        }

        private readonly NightLightingDefinition _definition;
        private readonly NightSession _session;
        private readonly RobotSpawner _spawner;
        private readonly TowerBuilder _tower;
        private readonly PolishArt _art;
        private readonly Material _unlit;
        private readonly Transform _root;
        private readonly List<Follower> _followers = new List<Follower>();
        private readonly Stack<SpriteRenderer> _spare = new Stack<SpriteRenderer>();   // a landed stone's shadow, for the next one
        private readonly List<SpriteRenderer> _holds = new List<SpriteRenderer>();      // the holds' shadows, only to switch them
        private bool _holdsOn = true;
        private readonly RobotShadowMesh _robots;
        private readonly List<SpriteRenderer> _slices = new List<SpriteRenderer>();     // the slices whose holds have shadows

        public WallShadows(NightLightingDefinition definition, NightSession session, RobotSpawner spawner, TowerBuilder tower,
                           PolishArt art, Material unlit, Transform parent)
        {
            _definition = definition; _session = session; _spawner = spawner; _tower = tower; _art = art; _unlit = unlit;
            _root = new GameObject("Wall shadows").transform;
            _root.SetParent(parent, false);
            _robots = new RobotShadowMesh(_root, definition.WallShadowLayer, definition.WallShadowOrder);
            if (_spawner != null) _spawner.Spawned += OnRobot;
            if (_session != null) _session.StoneLaunched += OnStone;
        }

        public void Dispose()
        {
            if (_spawner != null) _spawner.Spawned -= OnRobot;
            if (_session != null) _session.StoneLaunched -= OnStone;
            _robots.Dispose();
        }

        private void OnRobot(RobotController robot) =>
            _followers.Add(new Follower { Target = robot.transform, Robot = robot, Rig = _robots.RigOf(robot.gameObject), Off = 0f });

        private void OnStone(Throwable stone)
        {
            float radius = stone.TryGetComponent(out CircleCollider2D circle) ? circle.radius * Mathf.Abs(stone.transform.lossyScale.x) : 0f;
            if (radius <= 0f) return;
            var look = _spare.Count > 0 ? _spare.Pop() : NewShadow(_root, "Shadow");
            look.sprite = _art[PolishShape.BallShadow];
            _followers.Add(new Follower { Target = stone.transform, Radius = radius, Off = 1f, Look = look });
        }

        /// <summary>After everything has moved (LateUpdate).</summary>
        public void Update()
        {
            ShadeNewSlices();
            var colour = _definition.WallShadowColour;
            // A placement round fades the robots so the pegs read first: their shadows go with them.
            if (_session != null && _session.State.Phase == NightPhase.PegPlacement) colour.a *= _definition.WallShadowInPlacement;
            bool on = _definition.WallShadowsOn;
            _robots.Begin();
            for (int i = _followers.Count - 1; i >= 0; i--)
            {
                var f = _followers[i];
                if (f.Target == null)   // landed, or the breach is over
                {
                    if (f.Look != null) { f.Look.enabled = false; _spare.Push(f.Look); }
                    _followers.RemoveAt(i);
                    continue;
                }
                bool ball = f.Robot == null || f.Robot.State == RobotState.Falling;
                // Letting go moves its shadow away from it over a moment: it comes off the wall.
                f.Off = Mathf.MoveTowards(f.Off, ball ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, _definition.WallShadowLiftSeconds));
                var offset = Vector2.Lerp(_definition.WallShadowOffset, _definition.WallShadowAirOffset, f.Off);
                if (f.Rig != null)
                {
                    if (on) _robots.Draw(f.Rig, offset, colour);
                    continue;
                }
                var at = f.Target.position;
                f.Look.transform.position = new Vector3(at.x + offset.x, at.y + offset.y, 0f);
                f.Look.transform.localScale = Vector3.one * (2f * PolishShapes.Reach * f.Radius);
                f.Look.color = colour;
                if (f.Look.enabled != on) f.Look.enabled = on;
            }
            _robots.End();
        }

        // The holds are built at runtime and rebuilt when a slice changes: a slice seen for the first time gets its shadows
        // once. The old ones go with their holds. Up to four comparisons a frame, never a search of the scene.
        private void ShadeNewSlices()
        {
            if (_tower == null) return;
            if (_holdsOn != _definition.WallShadowsOn)
            {
                _holdsOn = _definition.WallShadowsOn;
                foreach (var look in _holds) if (look != null) look.enabled = _holdsOn;
            }
            while (_slices.Count < _tower.SliceCount) _slices.Add(null);
            for (int i = 0; i < _tower.SliceCount; i++)
            {
                var slice = _tower.SliceLook(i);
                if (slice == null || slice == _slices[i]) continue;
                _slices[i] = slice;
                _holds.RemoveAll(h => h == null);   // a rebuilt tower took its old holds with it
                foreach (var hold in slice.GetComponentsInChildren<Hold>())
                {
                    var look = NewShadow(hold.transform, "Wall shadow");
                    var offset = _definition.WallShadowOffset;
                    look.transform.position = hold.transform.position + new Vector3(offset.x, offset.y, 0f) * _definition.WallShadowPegShare;
                    look.transform.localScale = Vector3.one * (2f * PolishShapes.Reach * _definition.WallShadowPegRadius);
                    look.sprite = _art[PolishShape.BallShadow];
                    look.color = _definition.WallShadowColour;
                    look.enabled = _holdsOn;
                    _holds.Add(look);
                }
            }
        }

        private SpriteRenderer NewShadow(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = _unlit;   // a shadow is not lit: the night's lights already darken the wall under it
            sr.sortingLayerName = _definition.WallShadowLayer;
            sr.sortingOrder = _definition.WallShadowOrder;
            sr.enabled = false;
            return sr;
        }
    }
}
