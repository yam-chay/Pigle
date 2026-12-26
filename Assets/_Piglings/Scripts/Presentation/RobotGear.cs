using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// What a special wolfbot wears (#163): springs, plungers or a dish, hung on the bones of the usual rig, and the tell before it acts:
    /// the jumper crouches, the dish turns to a sound, the free arm hangs. A plain class owned by RobotView; the pictures and how far
    /// things move are on the kind's definition (RobotTrick). A plain wolfbot has none.
    ///
    /// Every piece follows one part of the art, its "host": the same alpha and the same on / off. So the Break clip, the breach and the
    /// placement round fade and drop it with its limb, and nothing here has to know about them.
    /// </summary>
    public sealed class RobotGear
    {
        // The art's canvas (wolfbot_parts.json): 900 pixels, the ball's centre at 450, 480, 300 pixels to a unit of the rig. The gear's
        // pictures are drawn on the same canvas and imported at the same size, so its numbers are places on that canvas.
        private const float CanvasX = 450f, CanvasY = 480f, PixelsPerUnit = 300f;

        private struct Piece { public SpriteRenderer Look, Host; }

        /// <summary>A bone turned on top of what the clips do with it.</summary>
        private sealed class Turned
        {
            public Transform Bone;
            private Quaternion _own, _written;
            private bool _any;

            public void Turn(float degrees)
            {
                // The Animator writes the bone every frame it plays. If it didn't this time (the wall is paused), what is there is ours:
                // turning that again would spin the arm round and round.
                if (!_any || Bone.localRotation != _written) _own = Bone.localRotation;
                _any = true;
                Bone.localRotation = _own * Quaternion.Euler(0f, 0f, degrees);
                _written = Bone.localRotation;
            }
        }

        private readonly RobotController _robot;
        private readonly RobotTrick _trick;
        private readonly Transform _rig;        // everything drawn; no clip moves it
        private readonly Vector3 _rigScale;
        private readonly List<Piece> _pieces = new List<Piece>();
        private readonly Transform[] _springs = new Transform[2], _feet = new Transform[2], _plungers = new Transform[2];
        private readonly Turned[] _arms = { new Turned(), new Turned() };
        private Vector3 _springScale;   // as it was hung; the springs only get longer and shorter from it
        private Transform _dish;
        private float _springLength = 1f, _height = 1f;   // now, eased toward the part's own
        private float _dishAngle, _armAngle;
        private bool _handOff;

        /// <summary>Null for a plain wolfbot, or when the rig isn't the one we know. Call it before the first clip plays (the rest pose).</summary>
        public static RobotGear For(RobotController robot, SpriteRenderer[] parts)
        {
            var trick = robot.Definition != null ? robot.Definition.Trick : null;
            if (trick == null) return null;
            var byName = new Dictionary<string, Transform>();
            foreach (var t in robot.GetComponentsInChildren<Transform>(true)) byName[t.name] = t;
            if (!byName.TryGetValue("body_1", out var body)) return null;
            var looks = new Dictionary<string, SpriteRenderer>();
            foreach (var part in parts) if (part) looks[part.name] = part;
            return new RobotGear(robot, trick, body, byName, looks);
        }

        private RobotGear(RobotController robot, RobotTrick trick, Transform body, Dictionary<string, Transform> bones,
                          Dictionary<string, SpriteRenderer> looks)
        {
            _robot = robot;
            _trick = trick;
            _rig = body;
            while (_rig.parent != null && _rig.parent != robot.transform) _rig = _rig.parent;
            _rigScale = _rig.localScale;

            switch (trick)
            {
                case JumperTrick jumper:
                    for (int i = 0; i < 2; i++)
                    {
                        string side = i == 0 ? "L" : "R";
                        float x = i == 0 ? 357f : 543f;
                        // Its top under the knee: the spring gets longer downward. The foot rides on its end.
                        _springs[i] = Hang("Spring", jumper.spring, $"leg_{side}_upper", x, 690f, true);
                        _feet[i] = Hang("Spring foot", jumper.foot, $"leg_{side}_upper", x, 690f + SpringPixels, true);
                        if (_springs[i] != null) Hide($"leg_{side}_lower");
                    }
                    break;
                case PlungerTrick plunger:
                    for (int i = 0; i < 2; i++)
                    {
                        string side = i == 0 ? "L" : "R";
                        _plungers[i] = Hang("Plunger", plunger.plunger, $"arm_{side}_lower", i == 0 ? 248f : 652f, 300f, true);
                        bones.TryGetValue($"arm_{side}_upper_1", out _arms[i].Bone);
                    }
                    break;
                case DishTrick dish:
                    // In the antenna's place and on its bone, behind the ears. The dish turns about the end of the pole.
                    Hang("Dish pole", dish.pole, "antenna", 450f, 320f, false);
                    _dish = Hang("Dish", dish.dish, "antenna", 450f, 165f, false);
                    if (_dish != null)
                    {
                        _dish.position += new Vector3(0f, 0f, -0.005f);   // over its pole
                        Hide("antenna");
                    }
                    break;
            }

            Transform Hang(string name, Sprite sprite, string part, float x, float y, bool inFront)
            {
                if (sprite == null || !looks.TryGetValue(part, out var host) || !bones.TryGetValue(part + "_1", out var bone)) return null;
                var go = new GameObject(name);
                // Placed by the robot's own upright first, then handed to the bone, which lies along its limb.
                go.transform.SetParent(robot.transform, false);
                go.transform.position = body.position + robot.transform.TransformVector((x - CanvasX) / PixelsPerUnit, (CanvasY - y) / PixelsPerUnit, 0f);
                go.transform.SetParent(bone, true);
                var look = go.AddComponent<SpriteRenderer>();
                look.sprite = sprite;
                look.sharedMaterial = host.sharedMaterial;   // lit like the rest of it
                look.sortingLayerID = host.sortingLayerID;
                look.sortingOrder = host.sortingOrder;
                // The same order as its host, so it stays between the same parts; within one order the nearer to the camera is on top.
                go.transform.position += new Vector3(0f, 0f, inFront ? -0.01f : 0.01f);
                _pieces.Add(new Piece { Look = look, Host = host });
                if (_springScale == Vector3.zero) _springScale = go.transform.localScale;
                return go.transform;
            }

            void Hide(string part) { if (looks.TryGetValue(part, out var look)) look.enabled = false; }
        }

        /// <summary>The spring's length in its picture (canvas pixels), as it climbs.</summary>
        private const float SpringPixels = 78f;

        /// <summary>Each frame, after the Animator and after RobotView has set the parts' fades.</summary>
        public void Update(float seconds)
        {
            bool climbing = _robot.State == RobotState.Climbing;
            switch (_trick)
            {
                case JumperTrick jumper: Jump(jumper, climbing, seconds); break;
                case PlungerTrick plunger: Hold(plunger, climbing, seconds); break;
                case DishTrick dish: Listen(dish, climbing, seconds); break;
            }
            foreach (var piece in _pieces)
            {
                if (!piece.Look || !piece.Host) continue;
                float alpha = piece.Host.color.a;
                piece.Look.enabled = alpha > 0.001f && piece.Host.gameObject.activeInHierarchy;
                piece.Look.color = new Color(1f, 1f, 1f, alpha);
            }
        }

        // Down slowly over the crouch, up at once in the leap, and back to its own height while it climbs. Only the picture: the ball that
        // stones hit stays as it is.
        private void Jump(JumperTrick jumper, bool climbing, float seconds)
        {
            float height = 1f, spring = 1f, ease = 10f;
            if (climbing && _robot.Jump != null)
                switch (_robot.Jump.Part)
                {
                    case JumpPart.Crouch: height = jumper.crouchHeight; spring = jumper.springCrouch; ease = 9f; break;
                    case JumpPart.Leap: height = jumper.leapHeight; spring = jumper.springLeap; ease = 40f; break;
                }
            float t = 1f - Mathf.Exp(-ease * seconds);
            // A ball is round at once: it leaves the wall on the frame of the hit.
            _height = climbing ? Mathf.Lerp(_height, height, t) : 1f;
            _springLength = climbing ? Mathf.Lerp(_springLength, spring, t) : 1f;
            // The rig stands on its own bottom, so it sinks toward its feet. As much wider as it is lower.
            _rig.localScale = new Vector3(_rigScale.x * (2f - _height), _rigScale.y * _height, _rigScale.z);
            for (int i = 0; i < 2; i++)
            {
                if (_springs[i] == null) continue;
                _springs[i].localScale = new Vector3(_springScale.x, _springScale.y * _springLength, _springScale.z);
                if (_feet[i] != null)
                    _feet[i].position = _springs[i].TransformPoint(0f, -SpringPixels / PixelsPerUnit, 0f) + new Vector3(0f, 0f, -0.001f);
            }
        }

        private void Hold(PlungerTrick plunger, bool climbing, float seconds)
        {
            int side = _robot.HandLost;
            if (side == 0) return;
            int i = side < 0 ? 0 : 1;
            if (!_handOff)
            {
                _handOff = true;
                LeaveOnWall(i, plunger.leftOnWall);
            }
            if (!climbing || _arms[i].Bone == null) return;   // off the wall the Break clip has the arms
            // Falls open quickly, then swings a little: you see from far away that one hand is gone.
            _armAngle = Mathf.Lerp(_armAngle, plunger.armDrop, 1f - Mathf.Exp(-12f * seconds));
            _arms[i].Turn(-side * (_armAngle + 8f * Mathf.Sin(Time.time * 5f)));
        }

        // The plunger stays stuck where it was: the hand let go, not the plunger. It is no longer the robot's, so it isn't moved with it.
        private void LeaveOnWall(int i, float seconds)
        {
            var plunger = _plungers[i];
            _plungers[i] = null;
            if (plunger == null) return;
            _pieces.RemoveAll(p => p.Look == null || p.Look.transform == plunger);
            plunger.SetParent(_robot.transform.parent, true);
            Object.Destroy(plunger.gameObject, seconds);
        }

        private void Listen(DishTrick dish, bool climbing, float seconds)
        {
            if (_dish == null || !climbing) return;
            int side = _robot.Ear != null ? _robot.Ear.Side : 0;
            bool still = _robot.Session != null && !_robot.Session.WallMoving;
            float to = side != 0 ? -side * dish.turn : still ? _dishAngle : dish.sweep * Mathf.Sin(Time.time * 2.4f + _robot.Id.Value);
            _dishAngle = Mathf.Lerp(_dishAngle, to, 1f - Mathf.Exp(-(side != 0 ? 14f : 6f) * seconds));
            // Its own bone lies along the antenna; the angle is the picture's, from upright.
            _dish.rotation = _robot.transform.rotation * Quaternion.Euler(0f, 0f, _dishAngle);
        }
    }
}
