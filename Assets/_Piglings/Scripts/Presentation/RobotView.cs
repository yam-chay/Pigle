using Piglings.Events;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// Visual side of a wolf-bot: reacts to RobotController state, never changes it.
    /// Rig hierarchy comes from wolfbot_rig.psd (PSD Importer).
    /// </summary>
    public sealed class RobotView : MonoBehaviour
    {
        [SerializeField] private RobotController robot;
        [SerializeField] private Animator animator;          // clips: Climb (default loop), ClimbDanger, Break
        [SerializeField] private GameObject[] detachables;   // arms, legs, antenna, tail roots
        [Tooltip("Breaching = out of play: the robot is drawn at this opacity, so nobody aims at it. Its stolen stone stays fully opaque.")]
        [SerializeField, Range(0f, 1f)] private float breachOpacity = 0.7f;
        [Tooltip("During a placement round every robot fades to this (× its breach opacity if breaching), so the pegs read first.")]
        [SerializeField, Range(0f, 1f)] private float placementOpacity = 0.4f;

        [Header("Worth a bonus: past the warning line (#143)")]
        [Tooltip("A gold disc behind the ball, so a rim of it shows: its size as it touches the line and just before the roof, × the ball.")]
        [SerializeField, Min(1f)] private float lineMarkFrom = 1.2f;
        [SerializeField, Min(1f)] private float lineMarkTo = 1.4f;
        [SerializeField, Range(0f, 1f)] private float lineMarkOpacity = 0.9f;

        private SpriteRenderer _lineMark;   // made when the robot first touches the line: most never do

        private static readonly int BreakTrigger = Animator.StringToHash("Break");
        private static readonly int InDangerBool = Animator.StringToHash("InDanger");

        private EventBus _bus;   // the robot's session bus, known once the robot is initialized
        private SpriteRenderer[] _renderers;
        private Color[] _breachColors;   // each part's colour when the breach started, already faded; null until then
        private Color[] _placementColors; // each part's colour when a placement round started; null outside a round
        private float _limbsLeft = -1f;   // a ball breaking in flight: seconds until its limbs go (< 0 = nothing pending)

        // The angry face (#128). The art's face is the cute one; close to the danger line two brows come down over the eyes,
        // the eyes go from blue to red and the smile becomes a snarl. NightLighting hands over the sprites and the line.
        private PolishArt _faceArt;
        private Material _unlit;       // for the line mark: the red danger light must not turn its gold red
        private Transform _dangerLine;
        private SpriteRenderer _clipRed, _clipX;          // the art's own eyes, switched on and off by the clips
        private SpriteRenderer _redEyes, _brows, _snarl;   // ours, on top
        private Transform _faceBone;
        private float _faceTurn;    // from the bone's axes to the robot's upright, degrees
        private float _faceUnit;    // the ball's radius in the rig's own units
        private float _anger;       // 0 = cute, 1 = angry
        private float _markUnit;    // the line mark's scale at the ball's own size

        // Cached before anything is parented to the robot, so a stolen stone riding on it is never faded.
        private void Awake()
        {
            _renderers = GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
            foreach (var r in _renderers)
            {
                if (r.name == "eye_red") _clipRed = r;
                else if (r.name == "eye_x") _clipX = r;
            }
        }

        /// <summary>From the night's start: the face's sprites and the line that makes it angry. Without it, the clips' own eyes show.</summary>
        public void WearAngryFace(PolishArt art, Transform dangerLine, Material unlit)
        {
            _faceArt = art;
            _unlit = unlit;
            _dangerLine = dangerLine;
        }

        private void OnEnable() => robot.StateChanged += OnState;

        private void OnDisable()
        {
            robot.StateChanged -= OnState;
            if (_bus != null) _bus.Unsubscribe<RobotEnteredDangerZone>(OnEnteredDanger);
            _bus = null;
        }

        // The wall freezes for peg placement: freeze the climb animation with it,
        // so frozen robots don't keep pedalling in place. A breaching robot isn't paused (it finishes its sequence).
        private void Update()
        {
            // A knocked ball breaks while it flies: its limbs go when the Break clip has collapsed them, not when it leaves
            // the wall. Scaled time, like the Animator, so an impact freeze holds the crack and the limbs together.
            if (_limbsLeft >= 0f)
            {
                _limbsLeft -= Time.deltaTime;
                if (_limbsLeft < 0f) HideLimbs();
            }

            if (animator == null || robot.Session == null) return;
            bool paused = !robot.Session.WallMoving && robot.State == RobotState.Climbing;
            animator.speed = paused ? 0f : 1f;
        }

        // After the Animator: the climb clips animate every part's colour (alpha, red eyes), so a fade set once would
        // be overwritten next frame. Re-applied each frame instead, from the colours the parts had when the breach
        // started (so parts hidden at that moment stay hidden). A future breach clip should move bones, not colours.
        // The placement fade works the same way: the colours the parts had when the round started, faded, re-applied
        // each frame; the climb animation is paused then anyway. After the round the parts get those colours back
        // (animated ones are rewritten by the Animator next frame regardless).
        private void LateUpdate()
        {
            bool placing = robot.Session != null && robot.Session.State.Phase == NightPhase.PegPlacement;
            ApplyAnger(placing);
            ApplyLineMark(placing);
            if (placing && _placementColors == null)
            {
                _placementColors = new Color[_renderers.Length];
                for (int i = 0; i < _renderers.Length; i++) if (_renderers[i]) _placementColors[i] = _renderers[i].color;
            }
            else if (!placing && _placementColors != null)
            {
                if (_breachColors == null)
                    for (int i = 0; i < _renderers.Length; i++) if (_renderers[i]) _renderers[i].color = _placementColors[i];
                _placementColors = null;
            }

            var colors = _breachColors ?? _placementColors;
            if (colors == null) return;
            float fade = placing ? placementOpacity : 1f;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (!_renderers[i]) continue;
                var c = colors[i];
                c.a *= fade;
                _renderers[i].color = c;
            }
        }

        private void HideLimbs()
        {
            _limbsLeft = -1f;
            foreach (var d in detachables) if (d) d.SetActive(false);
        }

        // By distance to the danger line, never by an event, so it grows on the face. The clips switch the art's eyes on and
        // off as objects (blue in Climb, red in ClimbDanger), so those can't fade: our own red eyes fade in on top of them.
        // A hit keeps the face as it is until the Break clip shows its X eyes, whether the robot still holds the wall or
        // is already flying.
        private void ApplyAnger(bool placing)
        {
            var def = robot.Definition;
            if (_faceArt == null || _dangerLine == null || def == null) return;
            bool climbing = robot.State == RobotState.Climbing, breaching = robot.State == RobotState.Breaching;
            if (climbing)
            {
                float target = PolishShapes.Anger(_dangerLine.position.y, transform.position.y, def.AngerStartDistance, def.AngerFullDistance);
                _anger = Mathf.MoveTowards(_anger, target, Time.deltaTime / Mathf.Max(0.05f, def.AngerSeconds));
            }
            else if (!breaching && (_clipX == null || _clipX.gameObject.activeSelf)) _anger = 0f;

            if (_anger <= 0f)
            {
                if (_brows != null) _redEyes.enabled = _brows.enabled = _snarl.enabled = false;
                return;
            }
            if (_brows == null && !MakeFace()) return;

            // The brows come down first (solid at once: half-transparent they look like dirt), the teeth last.
            float fade = (breaching ? breachOpacity : 1f) * (placing ? placementOpacity : 1f);
            float teeth = Mathf.Clamp01((_anger - 0.45f) / 0.35f), open = Mathf.Lerp(0.35f, 1f, teeth);
            const float mouth = -0.32f;   // the snarl's middle, in ball radii (PolishShapes): it opens from there
            _redEyes.color = new Color(1f, 1f, 1f, _anger * fade);
            _redEyes.enabled = true;
            Place(_brows, 0.2f * (1f - _anger), 1f, Mathf.Clamp01(_anger / 0.05f) * fade);
            Place(_snarl, mouth * (1f - open), open, teeth * fade);
        }

        // The rim widens with the climb exactly as the bonus grows, so the widest one is the one to take. Gone the moment the
        // robot is knocked off or breaches. Its own sprite is the polish art's plain disc, in the dawn's gold.
        private void ApplyLineMark(bool placing)
        {
            bool on = _faceArt != null && robot.Session != null && robot.CanLoseGrip && robot.PastLine && robot.Session.PaysLineBonus;
            if (!on)
            {
                if (_lineMark != null) _lineMark.enabled = false;
                return;
            }
            if (_lineMark == null)
            {
                if (!TryGetComponent(out CircleCollider2D ball) || _renderers.Length == 0) return;
                var go = new GameObject("Line bonus mark");
                go.transform.SetParent(transform, false);
                _lineMark = go.AddComponent<SpriteRenderer>();
                if (_unlit != null) _lineMark.sharedMaterial = _unlit;   // the default one is lit in URP 2D
                _lineMark.sprite = _faceArt[PolishShape.BallShadow];
                SpriteRenderer back = null;
                foreach (var r in _renderers) if (r && (back == null || r.sortingOrder < back.sortingOrder)) back = r;
                if (back != null) { _lineMark.sortingLayerID = back.sortingLayerID; _lineMark.sortingOrder = back.sortingOrder - 1; }
                _markUnit = 2f * PolishShapes.Reach * ball.radius;
            }
            _lineMark.enabled = true;
            _lineMark.transform.localScale = Vector3.one * (_markUnit * Mathf.Lerp(lineMarkFrom, lineMarkTo, robot.LineShare));
            var gold = robot.Session.DawnColour;
            gold.a = lineMarkOpacity * (placing ? placementOpacity : 1f);
            _lineMark.color = gold;
        }

        // Children of the body's bone, so they tilt and squash with it. Made the first time a robot gets angry: most never do.
        private bool MakeFace()
        {
            foreach (var t in GetComponentsInChildren<Transform>()) if (t.name == "body_1") { _faceBone = t; break; }
            if (_faceBone == null || _clipRed == null || !TryGetComponent(out CircleCollider2D ball)) return false;
            _faceUnit = ball.radius;
            // The PSD Importer's bone lies along the body (a quarter turn). It may be mid-tilt now, so take the nearest quarter.
            _faceTurn = Mathf.Round(Mathf.DeltaAngle(_faceBone.eulerAngles.z, transform.eulerAngles.z) / 90f) * 90f;
            _redEyes = NewPart("Red eyes", _clipRed.sprite, 1);
            // Where the art has them, from the ball's centre (wolfbot_parts.json), in ball radii. Its own size: same art, same scale.
            var eyes = new Vector3(-0.017f, 0.454f, 0f) * _faceUnit - _clipRed.sprite.bounds.center;
            _redEyes.transform.localPosition = Quaternion.Euler(0f, 0f, _faceTurn) * eyes;
            _brows = NewPart("Angry brows", _faceArt[PolishShape.Brows], 2);
            _snarl = NewPart("Snarl", _faceArt[PolishShape.Snarl], 2);
            return true;
        }

        private SpriteRenderer NewPart(string partName, Sprite sprite, int above)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(_faceBone, false);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, _faceTurn);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = _clipRed.sharedMaterial;   // lit like the rest of the robot
            sr.sortingLayerID = _clipRed.sortingLayerID;
            int top = 0;
            foreach (var r in _renderers) if (r) top = Mathf.Max(top, r.sortingOrder);
            sr.sortingOrder = top + above;
            return sr;
        }

        // up: in ball radii; tall: 1 = its full height.
        private void Place(SpriteRenderer part, float up, float tall, float alpha)
        {
            float size = 2f * PolishShapes.Reach * _faceUnit;
            part.transform.localPosition = Quaternion.Euler(0f, 0f, _faceTurn) * new Vector3(0f, up * _faceUnit, 0f);
            part.transform.localScale = new Vector3(size, size * tall, 1f);
            part.color = new Color(1f, 1f, 1f, alpha);
            part.enabled = alpha > 0.001f;
        }

        // Every robot hears every danger event; it only reacts to its own. A few dozen a night.
        private void OnEnteredDanger(RobotEnteredDangerZone e)
        {
            if (e.Robot == robot.Id && animator) animator.SetBool(InDangerBool, true);
        }

        private void OnState(RobotController r, RobotState s)
        {
            switch (s)
            {
                case RobotState.Climbing:
                    // Initialize has just given the robot its session — the first moment the bus exists.
                    if (_bus == null && robot.Session != null)
                    {
                        _bus = robot.Session.Bus;
                        _bus.Subscribe<RobotEnteredDangerZone>(OnEnteredDanger);
                    }
                    break;
                case RobotState.LosingGrip:
                    if (animator) animator.SetTrigger(BreakTrigger);   // the clip itself swaps eyes to X at the crack
                    break;
                case RobotState.Falling:
                    // Knocked loose (#83 round 2, option (d)): no hold on the wall, so the Break clip starts here and plays
                    // on the flying, spinning ball (it animates the rig's children, which ride on the ball). The sweep
                    // already played it during its hold, so its limbs go now, as before.
                    if (r.BreaksInFlight)
                    {
                        if (animator) animator.SetTrigger(BreakTrigger);
                        _limbsLeft = r.BreakSeconds;
                    }
                    else HideLimbs();
                    break;
                case RobotState.Breaching:
                    // "Not a target": the robot is already out of play (no collider); fading it says so.
                    _breachColors = new Color[_renderers.Length];
                    for (int i = 0; i < _renderers.Length; i++)
                    {
                        if (!_renderers[i]) continue;
                        var c = _renderers[i].color;
                        c.a *= breachOpacity;   // multiplied, so parts already hidden (alpha 0) stay hidden
                        _breachColors[i] = c;
                    }
                    break;
            }
        }
    }
}
