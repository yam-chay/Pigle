using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// What a special wolfbot wears (#163, #173): springs, plungers, a dish, a lamp and a map, or a headband, hung on the bones of the usual rig,
    /// and the tell before it acts: the jumper crouches, the dish turns to a sound, the free arm hangs, the pathfinder shows his way (PathLine),
    /// the dodger leans. A plain class owned by RobotView; the pictures and how far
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
        private readonly Vector3 _rigPlace;
        private readonly Quaternion _rigTurn;
        private readonly PathLine _line;
        private readonly Transform _map, _tails;
        private readonly Quaternion _mapTurn;
        private readonly Vector3 _tailsScale;
        private readonly SpriteRenderer _face;   // the body: its fade is everything's
        private readonly SpriteRenderer _arrow, _dizzy;
        private readonly SpriteRenderer[] _stars = new SpriteRenderer[3];
        private readonly List<SpriteRenderer> _eyes = new List<SpriteRenderer>();   // the art's own, off while it is dizzy
        private float _tip;

        /// <summary>× the climb animation: some kinds rest and run.</summary>
        public float Pace { get; private set; } = 1f;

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
            _rigPlace = _rig.localPosition;
            _rigTurn = _rig.localRotation;
            looks.TryGetValue("body", out _face);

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
                    // In the antenna's place and on its bone, behind the ears. The dish turns a little under the end of the pole.
                    Hang("Dish pole", dish.pole, "antenna", 450f, 320f, false);
                    _dish = Hang("Dish", dish.dish, "antenna", 450f, 190f, false);
                    if (_dish != null)
                    {
                        _dish.position += new Vector3(0f, 0f, -0.005f);   // over its pole
                        Hide("antenna");
                    }
                    break;
                case PathfinderTrick path:
                    // The lamp in the antenna's place. The map in front of him; it goes with the antenna when he breaks.
                    if (Hang("Lamp", path.lamp, "antenna", 450f, 310f, false) != null) Hide("antenna");
                    _map = Wear("Map", path.map, 450f, 560f, 0.01f);
                    if (_map != null) _mapTurn = _map.localRotation;
                    _line = PathLine.For(robot, path);
                    break;
                case DodgerTrick dodger:
                    Wear("Headband", dodger.band, 450f, 345f, 0.01f);
                    _tails = Hang("Headband tails", dodger.tails, "antenna", 450f, 345f, false);
                    if (_tails != null)
                    {
                        _tails.SetParent(body, true);   // on the head, not on the antenna's bone: it only fades with it
                        _tailsScale = _tails.localScale;
                    }
                    _arrow = Beside("Lean arrow", dodger.arrow, 5);
                    for (int i = 0; i < _stars.Length; i++) _stars[i] = Beside("Dizzy star", dodger.star, 5);
                    foreach (string eyes in new[] { "eye_on", "eye_red" }) if (looks.TryGetValue(eyes, out var eye)) _eyes.Add(eye);
                    if (looks.TryGetValue("eye_x", out var cross) && cross.sprite != null)
                    {
                        // The art's own X eyes, where the art has them (wolfbot_parts.json).
                        _dizzy = Beside("Dizzy eyes", cross.sprite, 4);
                        _dizzy.transform.position = body.position + robot.transform.TransformVector(-3f / PixelsPerUnit, 75f / PixelsPerUnit, 0f)
                                                    - robot.transform.TransformVector(cross.sprite.bounds.center);
                        _dizzy.transform.SetParent(body, true);
                    }
                    break;
            }

            // On the head or the belly, over the whole face, and gone with the antenna once he breaks.
            Transform Wear(string name, Sprite sprite, float x, float y, float nearer)
            {
                var piece = Hang(name, sprite, "antenna", x, y, true);
                if (piece == null) return null;
                piece.SetParent(body, true);
                piece.position += new Vector3(0f, 0f, -nearer);
                if (looks.TryGetValue("eye_on", out var top)) piece.GetComponent<SpriteRenderer>().sortingOrder = top.sortingOrder;
                return piece;
            }

            // Not on a bone: it stays upright beside him. Over everything he has, the angry face too (RobotView: 2 over the art).
            SpriteRenderer Beside(string name, Sprite sprite, int over)
            {
                if (sprite == null || _face == null) return null;
                int top = 0;
                foreach (var part in looks.Values) top = Mathf.Max(top, part.sortingOrder);
                var go = new GameObject(name);
                go.transform.SetParent(robot.transform, false);
                var look = go.AddComponent<SpriteRenderer>();
                look.sprite = sprite;
                look.sharedMaterial = _face.sharedMaterial;
                look.sortingLayerID = _face.sortingLayerID;
                look.sortingOrder = top + over;
                look.enabled = false;
                return look;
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
        private const float SpringPixels = 105f;

        /// <summary>Each frame, after the Animator and after RobotView has set the parts' fades.</summary>
        public void Update(float seconds)
        {
            bool climbing = _robot.State == RobotState.Climbing;
            switch (_trick)
            {
                case JumperTrick jumper: Jump(jumper, climbing, seconds); break;
                case PlungerTrick plunger: Hold(plunger, climbing, seconds); break;
                case DishTrick dish: Listen(dish, climbing, seconds); break;
                case PathfinderTrick path: Follow(path, climbing, seconds); break;
                case DodgerTrick dodger: Lean(dodger, climbing, seconds); break;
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
            _springLength = climbing ? Mathf.Lerp(_springLength, spring, t) : 1f;
            Stretch(climbing ? Mathf.Lerp(_height, height, t) : 1f);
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
            int side = _robot.HeardSide;
            bool still = _robot.Session != null && !_robot.Session.WallMoving;
            float to = side != 0 ? -side * dish.turn : still ? _dishAngle : dish.sweep * Mathf.Sin(Time.time * 2.4f + _robot.Id.Value);
            _dishAngle = Mathf.Lerp(_dishAngle, to, 1f - Mathf.Exp(-(side != 0 ? 14f : 6f) * seconds));
            // Its own bone lies along the antenna; the angle is the picture's, from upright.
            _dish.rotation = _robot.transform.rotation * Quaternion.Euler(0f, 0f, _dishAngle);
        }

        // Nearly still while he rests, quick while he runs, and his way on the wall.
        private void Follow(PathfinderTrick path, bool climbing, float seconds)
        {
            var way = _robot.Way;
            if (way == null) return;
            Pace = !climbing ? 1f : way.Runs ? path.runPace : way.HasWay ? path.restPace : 1f;
            if (_map != null && climbing) _map.localRotation = _mapTurn * Quaternion.Euler(0f, 0f, 3f * Mathf.Sin(Time.time * 3f + _robot.Id.Value));
            // Into the run, so that it reads as one quick move.
            float to = climbing && way.Runs ? -Mathf.Clamp((way.ToX - _robot.transform.position.x) * 4f, -1f, 1f) * path.runLean : 0f;
            Tip(climbing ? Mathf.Lerp(_tip, to, 1f - Mathf.Exp(-25f * seconds)) : 0f);
            _line?.Update(way, climbing, _face != null ? _face.color.a : 1f, seconds);
        }

        // Leans to the side he will leap to, crouches, flies there long and flat, lands low, then sways with X eyes and stars round his head until he stands again.
        private void Lean(DodgerTrick dodger, bool climbing, float seconds)
        {
            var dodge = _robot.Dodge;
            if (dodge == null) return;
            bool leans = climbing && dodge.Part == DodgePart.Leans, off = climbing && dodge.Part == DodgePart.OffBalance;
            bool crouches = climbing && dodge.Part == DodgePart.Crouches, leaps = climbing && dodge.Part == DodgePart.Leaps;
            // Low for a moment as he lands, then up again.
            float height = crouches ? dodger.crouchHeight : leaps ? dodger.leapHeight : off && dodge.OffFor < 0.12f ? dodger.landHeight : 1f;
            Stretch(climbing ? Mathf.Lerp(_height, height, 1f - Mathf.Exp(-(leans || off ? 18f : 35f) * seconds)) : 1f);
            Pace = off ? 3f : 1f;
            if (!climbing) Tip(0f);   // a ball is round at once
            else if (off)
            {
                float left = dodge.OffLeft / Mathf.Max(0.05f, dodger.offBalanceSeconds);
                Tip(-dodger.sway * Mathf.Sin(dodge.OffFor * 15f) * (0.4f + left));
            }
            else
            {
                // To the right is a turn to below 0.
                float to = -dodge.Side * (leaps ? dodger.hopLean : dodger.lean);
                Tip(Mathf.Lerp(_tip, to, 1f - Mathf.Exp(-(leans ? 12f : 40f) * seconds)));
            }
            // The tails fly on the other side. Drawn to the left.
            if (_tails != null && climbing)
                _tails.localScale = new Vector3(_tailsScale.x * dodge.Side * (1f + 0.06f * Mathf.Sin(Time.time * 7f + _robot.Id.Value)), _tailsScale.y, _tailsScale.z);

            float alpha = _face != null ? _face.color.a : 1f;
            var white = new Color(1f, 1f, 1f, alpha);
            if (_arrow != null)
            {
                _arrow.enabled = leans || crouches;
                if (_arrow.enabled)
                {
                    _arrow.flipX = dodge.Side < 0;
                    _arrow.color = white;
                    AtWorld(_arrow, dodge.Side * (crouches ? 0.5f : 0.36f + 0.03f * Mathf.Sin(Time.time * 6f)), 0f);
                }
            }
            foreach (var eye in _eyes) if (eye.enabled == off) eye.enabled = !off;
            if (_dizzy != null) { _dizzy.enabled = off; _dizzy.color = white; }
            for (int i = 0; i < _stars.Length; i++)
            {
                if (_stars[i] == null) continue;
                _stars[i].enabled = off;
                if (!off) continue;
                float turn = dodge.OffFor * 7f + i * 2.1f;
                _stars[i].color = white;
                AtWorld(_stars[i], 0.23f * Mathf.Cos(turn), 0.3f - 0.07f * Mathf.Sin(turn));
            }
        }

        // World units from the ball's middle, whatever the robot's scale.
        private void AtWorld(SpriteRenderer look, float x, float y) => look.transform.position = _robot.transform.position + new Vector3(x, y, 0f);

        // The whole drawing, about the middle of the ball. The ball that stones hit stays where it is.
        private void Tip(float degrees)
        {
            if (degrees == _tip) return;
            _tip = degrees;
            var turn = Quaternion.Euler(0f, 0f, degrees);
            _rig.localPosition = turn * _rigPlace;
            _rig.localRotation = turn * _rigTurn;
        }

        // The rig stands on its own bottom, so it sinks toward its feet. As much wider as it is lower. Only the picture.
        private void Stretch(float height)
        {
            if (height == _height) return;
            _height = height;
            _rig.localScale = new Vector3(_rigScale.x * (2f - height), _rigScale.y * height, _rigScale.z);
        }

        /// <summary>With its robot: what it drew on the wall goes too.</summary>
        public void Dispose() => _line?.Dispose();
    }
}
