using System;
using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Piglings.Presentation
{
    /// <summary>
    /// The way a pathfinder shows before he runs (#173): dots to an X where he stops next, and a ring on the special peg that turned him away.
    /// So that a full wall stays readable a line is there only shortly before he runs and while he runs, and it is fainter the lower he is.
    /// Three renderers on the wall, under every wolfbot, made once with him: the dots are one tiled sprite. Owned by RobotGear.
    /// </summary>
    public sealed class PathLine : IDisposable
    {
        private const float Clear = 0.12f;   // nothing nearer than this to the X's middle, nor to him (world units)

        private const float FadeIn = 0.05f;  // quick: the whole tell is short

        private readonly RobotController _robot;
        private readonly PathfinderTrick _trick;
        private readonly GameObject _all;
        private readonly SpriteRenderer _dots, _cross, _ring;
        private readonly float _low, _high;
        private float _shown;

        /// <summary>Null when a picture is missing: he climbs without showing it, and the setup tool says which one.</summary>
        public static PathLine For(RobotController robot, PathfinderTrick trick) =>
            trick.dot != null && trick.cross != null && trick.ring != null ? new PathLine(robot, trick) : null;

        private PathLine(RobotController robot, PathfinderTrick trick)
        {
            _robot = robot;
            _trick = trick;
            var tower = robot.Session != null ? robot.Session.Tower : null;
            _low = tower != null ? tower.SliceBottom(0) : 0f;
            _high = tower != null ? tower.TopY : 0f;
            _all = new GameObject("Way");
            _all.transform.SetParent(robot.transform.parent, false);
            _dots = Make("Dots", trick.dot);
            _dots.drawMode = SpriteDrawMode.Tiled;
            _cross = Make("Cross", trick.cross);
            _ring = Make("Turned away", trick.ring);
        }

        private SpriteRenderer Make(string name, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_all.transform, false);
            var look = go.AddComponent<SpriteRenderer>();
            look.sprite = sprite;
            look.enabled = false;
            // The wolfbots' own light and layer, just under all of them.
            var group = _robot.GetComponentInChildren<SortingGroup>();
            var like = _robot.GetComponentInChildren<SpriteRenderer>();
            if (like != null) look.sharedMaterial = like.sharedMaterial;
            look.sortingLayerID = group != null ? group.sortingLayerID : like != null ? like.sortingLayerID : 0;
            look.sortingOrder = (group != null ? group.sortingOrder : 0) - 1;
            return look;
        }

        /// <param name="alpha">The robot's own fade (a placement round).</param>
        public void Update(PathClimb way, bool climbing, float alpha, float seconds)
        {
            if (!climbing) { _dots.enabled = _cross.enabled = _ring.enabled = false; _shown = 0f; return; }

            bool on = way.HasWay && (way.Runs || way.GoesIn <= _trick.showSeconds);
            _shown = on ? Mathf.MoveTowards(_shown, 1f, seconds / FadeIn) : 0f;
            Vector2 at = _robot.transform.position, to = new Vector2(way.ToX, way.ToY), back = at - to;
            float height = _high > _low ? Mathf.Clamp01((at.y - _low) / (_high - _low)) : 1f;
            var colour = new Color(1f, 1f, 1f, _shown * alpha * Mathf.Lerp(_trick.strengthLow, 1f, height));

            _cross.enabled = on;
            if (on) { _cross.transform.position = to; _cross.color = colour; }

            // From the X toward him, so that as he runs the dots go one by one at his end.
            float far = back.magnitude, length = far - 2f * Clear;
            bool line = on && length > 0.05f;
            _dots.enabled = line;
            if (line)
            {
                _dots.transform.SetPositionAndRotation(to + back / far * Clear, Quaternion.Euler(0f, 0f, Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg));
                var size = new Vector2(length, _trick.dot.bounds.size.y);
                if (_dots.size != size) _dots.size = size;
                _dots.color = colour;
            }

            float shy = way.ShyFor / _trick.ringSeconds;
            _ring.enabled = shy < 1f;
            if (shy < 1f)
            {
                _ring.transform.position = new Vector3(way.ShyX, way.ShyY, 0f);
                _ring.transform.localScale = Vector3.one * (1f + 0.3f * shy);
                _ring.color = new Color(1f, 1f, 1f, (1f - shy) * alpha);
            }
        }

        public void Dispose() { if (_all != null) Object.Destroy(_all); }
    }
}
