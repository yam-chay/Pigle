using Piglings.Definitions;
using Piglings.Events;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Piglings.Simulation
{
    /// <summary>
    /// What the pig is aiming at right now. A snapshot for views: reading it changes nothing.
    /// Velocity is the ideal arc (the one <see cref="ThrowSolver"/> solved), which is also the path
    /// the stone flies — so a view can draw it with ThrowSolver.OffsetAt and trust the line.
    /// </summary>
    public readonly struct ThrowAim
    {
        public readonly bool IsAiming;      // false = nothing to draw
        public readonly Vector2 From;
        public readonly Vector2 Target;
        public readonly Vector2 Velocity;
        public readonly float Gravity;      // downward acceleration, positive
        public readonly float Duration;     // seconds of arc worth drawing
        public readonly bool InRange;       // false = drawn as refused (the peg thrower: no valid socket); the stone is always true

        // The oak (#164). All of it "nothing" without the ability.
        public readonly bool Joins;             // ONE MORE: thrown now it goes into the chain that is falling
        public readonly bool HasBounce;         // GOGGLES: the line ends at the first thing it hits and goes on from there
        public readonly Vector2 BounceFrom;
        public readonly Vector2 BounceVelocity;
        public readonly float BounceDuration;

        public ThrowAim(Vector2 from, Vector2 target, Vector2 velocity, float gravity, float duration, bool inRange, bool joins = false,
                        bool hasBounce = false, Vector2 bounceFrom = default, Vector2 bounceVelocity = default, float bounceDuration = 0f)
        {
            Joins = joins;
            HasBounce = hasBounce;
            BounceFrom = bounceFrom;
            BounceVelocity = bounceVelocity;
            BounceDuration = bounceDuration;
            IsAiming = true;
            From = from;
            Target = target;
            Velocity = velocity;
            Gravity = gravity;
            Duration = duration;
            InRange = inRange;
        }
    }

    /// <summary>
    /// Press to aim, release to throw — ported from CCTD ThrowController. The stone always leaves
    /// at the same speed; only the angle is solved (ThrowSolver) so its arc passes through the
    /// point where the pointer was released.
    ///
    /// Why press-and-release instead of throw-on-click: without a held "aiming" moment there's no
    /// time for the trajectory line to help, and on touch there's no hover at all. A quick tap
    /// still throws exactly where you tapped.
    ///
    /// Input is read from Pointer.current, which covers mouse and touch with the same code.
    ///
    /// The right mouse button (Yam, 2026-10-09) — read here because what it means depends on the aim:
    ///  - while aiming: cancels the throw. The stone stays in the hand; let go of the left button and aim again.
    ///  - otherwise, held: fast-forward — Time.timeScale = Fast Forward Speed, so waiting on the wolves goes quicker. Game
    ///    time, so every rule, timer and the balance log stay as they are (only the wall gets there sooner). Not in a peg
    ///    placement round (there the right button swaps the peg in the hand — PegThrower), and never while the F2 panel is
    ///    open (it pauses with the time scale). Outside those, this is the time scale's one owner.
    ///
    /// The stops and freezes live here for the same reason: they are time-scale writes, and two writers would fight every
    /// frame. A hard hit that knocks a robot loose (RobotKnocked, Feel ▸ Impact hit-stop), a bomb (BombExploded, then a slow
    /// return), the big combo's freeze (Yam's director, 2026-12-22: since #185 as a chain becomes big for this night)
    /// and, if switched on, a deep chain closing (Feel ▸ Hit-stop). TimeBeats says what share of normal speed they leave,
    /// also when they overlap; the right button's speed is multiplied in, so fast-forward comes back by itself. Input keeps
    /// working during them: an aim still shows, and a stone thrown in a freeze leaves the hand when time runs again.
    /// </summary>
    public sealed class ThrowController : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private Throwable throwablePrefab;
        [Tooltip("ThrowOrigin: a child of the pig's throwing-hand bone, so the aim line and the launch start from the hand as it animates.")]
        [SerializeField] private Transform origin;
        [SerializeField] private Transform container;
        [SerializeField] private Camera cam;
        [Tooltip("The pile on the perch. Its stone in the pig's hand is the one thrown. Empty = the old way " +
                 "(a new stone from the prefab each throw), so the scene works before the pile is wired.")]
        [SerializeField] private StonePile pile;

        [Tooltip("Launch speed. Fixed — the player picks the target, never the power.\n" +
                 "Too low and the far corners of the wall can't be reached on the direct arc (the stone lobs at 45° instead).")]
        [SerializeField, Min(0.1f)] private float throwSpeed = 7f;

        [Tooltip("Hold the right mouse button (not aiming) to run the game this many times faster. 1 = off.")]
        [SerializeField, Range(1f, 5f)] private float fastForwardSpeed = 3f;

        [Tooltip("The night lighting asset: its combo milestones and Big combo freeze values. Wired by Piglings ▸ Lighting ▸ 3. " +
                 "Empty = no combo freeze.")]
        [SerializeField] private NightLightingDefinition comboDefinition;

        public event System.Action<Vector2> Thrown;       // Presentation hooks the pig's throw anim here

        private bool _cancelled;        // this left press was cancelled: no aim, no throw until it's released
        private bool _rightCancelled;   // this right press cancelled a throw: it doesn't also fast-forward

        private readonly TimeBeats _beats = new TimeBeats();             // every stop and freeze, and what they add up to
        private readonly ImpactStopGate _impactGate = new ImpactStopGate();
        private float _baseFixedStep;   // the physics step at normal speed while slow motion shrinks it; 0 = untouched
        private float _lastScale = 1f;  // the scale this component last wrote, so OnDestroy undoes only its own

        /// <summary>The current aim, for TrajectoryView. Default (IsAiming false) when not aiming.</summary>
        public ThrowAim CurrentAim { get; private set; }

        private float _wound;   // seconds the aim has been held with a stone in the hand (WIND-UP, #164); 0 = not aiming

        /// <summary>WIND-UP: 0 to 1, how far the stone in the hand has grown; at 1 it leaves big. Always 0 without the ability.</summary>
        public float WindUp => session.Abilities.WindUpSeconds > 0f ? Mathf.Clamp01(_wound / session.Abilities.WindUpSeconds) : 0f;

        private void Update()
        {
            float held = _wound;
            _wound = 0f;
            Aim(held);
            // The aim ended without a throw (cancelled, a round, the night's end): the stone shrinks again.
            if (held > 0f && _wound <= 0f && pile != null) pile.SwellHeld(1f);

            float full = session.Abilities.WindUpSeconds;
            if (full <= 0f) return;   // no WIND-UP: _wound never moves
            if (held <= 0f && _wound > 0f) session.Bus.Publish(new WindUpChanged(WindUpPart.Starts));
            if (held < full && _wound >= full) session.Bus.Publish(new WindUpChanged(WindUpPart.Ready));
            if (held > 0f && _wound <= 0f) session.Bus.Publish(new WindUpChanged(WindUpPart.Ends));
        }

        private void Aim(float held)
        {
            CurrentAim = default;

            var pointer = Pointer.current;
            UpdateRightButton(pointer);
            if (pointer == null || cam == null) return;
            if (!session.State.CanThrow) return;   // out of stones, target reached, or night over (NightReferee)
            if (session.GameplayInputBlocked) return;   // the F2 debug panel is open: its clicks aren't throws
            // Cooling down: no aim, so no line and no raised arm. Holding the button through the
            // cooldown still works — the aim appears the moment it ends and release throws as usual.
            if (Time.time < readyAt) return;
            // The next stone is still hopping up from the pile: nothing in the hand to aim with yet.
            if (pile != null && !pile.HasStoneInHand) return;

            // Released this frame counts as "still aiming" so the throw uses the same aim the
            // player saw on the last frame of the drag.
            bool released = pointer.press.wasReleasedThisFrame;
            if (!pointer.press.isPressed && !released) return;
            if (_cancelled) return;   // cancelled with the right button: nothing until the left one is let go

            Vector2 target = cam.ScreenToWorldPoint(pointer.position.ReadValue());
            if (session.Abilities.WindUpSeconds > 0f)
            {
                // Game time, so a hit-stop holds it too. It grows half way while he waits and jumps to full: that is the moment to let go.
                _wound = held + Time.deltaTime;
                if (pile != null) pile.SwellHeld(WindUp >= 1f ? session.Abilities.WindUpSize : 1f + (session.Abilities.WindUpSize - 1f) * 0.5f * WindUp);
            }
            CurrentAim = Solve(origin.position, target);

            if (released) Throw(CurrentAim);
        }

        private void Throw(ThrowAim aim)
        {
            // The physics body gets a slightly higher start so its stepped flight matches the
            // ideal arc (see ThrowSolver.CompensateForFixedStep). Everything else uses the ideal.
            Vector2 launch = new Vector2(
                aim.Velocity.x,
                ThrowSolver.CompensateForFixedStep(aim.Velocity.y, aim.Gravity, Time.fixedDeltaTime));

            // The stone in the hand (from the pile) is the one that flies; without a pile, make one.
            var t = pile != null ? pile.ReleaseHeld(container) : Instantiate(throwablePrefab, aim.From, Quaternion.identity, container);
            if (t == null) return;
            t.transform.position = aim.From;
            bool big = WindUp >= 1f;
            session.ChainToJoin(out var joins, out int depth);
            t.Launch(session, session.Weapon, launch, big ? session.Abilities.WindUpSize : 1f, big ? session.Abilities.WindUpMass : 1f, joins, depth);
            if (big) session.Bus.Publish(new HeavyStoneThrown(t.Chain, t.Id));
            _wound = 0f;
            t.Scatter(session.Weapon.StonesPerThrowAt(session.WeaponLevel), session.Weapon.HandfulDegrees, session.Weapon.HandfulSpeedSpread);
            Thrown?.Invoke(aim.Velocity.normalized);
            readyAt = Time.time + throwCooldown;

            CurrentAim = default;
        }

        // The right button: cancel while aiming, fast-forward while held otherwise (see the class comment).
        private void UpdateRightButton(Pointer pointer)
        {
            bool leftHeld = pointer != null && pointer.press.isPressed;
            // Cleared the frame AFTER the release: on the release frame itself it must still block the throw.
            if (_cancelled && !leftHeld && !(pointer != null && pointer.press.wasReleasedThisFrame)) _cancelled = false;

            var mouse = Mouse.current;
            bool rightHeld = mouse != null && mouse.rightButton.isPressed;
            if (!rightHeld) _rightCancelled = false;
            // Aiming = the left button is down and an aim would show (the checks Update makes before drawing it).
            if (mouse != null && mouse.rightButton.wasPressedThisFrame && leftHeld && !_cancelled && IsAimAllowed())
            {
                _cancelled = true;
                _rightCancelled = true;
            }

            // The F2 panel pauses through the time scale: leave it alone. The beats' clocks wait too (the panel restores the
            // scale it found, and they go on from there).
            if (session.GameplayInputBlocked) return;

            // Leaving Running (a peg round, the night's end) ends the combo's freeze at once: never a freeze over a menu.
            if (session.State.Phase != NightPhase.Running) _beats.EndCombo();
            float share = _beats.Tick(Time.unscaledDeltaTime);

            bool fast = rightHeld && !_rightCancelled && !leftHeld && session.State.Phase != NightPhase.PegPlacement;
            float scale = (fast ? fastForwardSpeed : 1f) * share;
            SetPhysicsStep(share);
            if (Time.timeScale != scale) Time.timeScale = scale;
            _lastScale = scale;
        }

        // A falling chain just became good, big or the night's record (#185): if that step has a freeze, the game stops for a
        // beat. Once per step, so a long chain can't freeze over and over.
        private void OnChainStep(ChainStepReached e)
        {
            var d = comboDefinition;
            if (d == null || !d.ComboFreezeOn) return;
            // Only in play: never at dawn (the night is won, the sweep runs), in a peg round, after the end or with F2 open.
            if (session.State.Phase != NightPhase.Running || session.State.Dawn || session.GameplayInputBlocked) return;
            int tier = ComboMilestones.Tier(e.Step, d.ComboMilestones);
            if (tier < 0) return;
            _beats.TryStartCombo(Time.unscaledTime, d.ComboFreezeSeconds(tier), d.ComboFreezeEaseSeconds,
                                 d.ComboFreezeTimeScale, d.ComboFreezeMinGap);
        }

        // A deep chain lands with a beat (Issue #76) — optional since round 2 (Feel ▸ Chain Close Stop). How deep and how
        // long are the Feel asset's; overlapping stops keep the longest left, never the sum. No Feel asset = no stop.
        private void OnChainClosed(ChainClosed e)
        {
            var f = session.Feel;
            if (f == null || !f.ChainCloseStop) return;
            _beats.StartStop(HitStopTimer.DurationFor(e.MaxDepth, f.HitStopMinDepth, f.HitStopBaseSeconds,
                                               f.HitStopSecondsPerDepth, f.HitStopMaxSeconds), f.HitStopTimeScale);
        }

        // A hard hit stops time for a moment, longer the harder it was (Issue #76 round 2). The gate keeps a chain of hits
        // from stuttering: a cooldown after each stop and a cap per second. A refused hit just plays on. A bomb's victims never ask.
        private void OnRobotKnocked(RobotKnocked e)
        {
            var f = session.Feel;
            // During the combo's freeze and its ease back: that is the big moment, and a small stop inside it would stutter.
            if (f == null || _beats.ComboActive) return;
            float seconds = ImpactStopGate.DurationFor(e, f.ImpactStopMinSpeed, f.ImpactStopFullSpeed,
                                                       f.ImpactStopMinSeconds, f.ImpactStopMaxSeconds);
            if (_impactGate.TryStart(Time.unscaledTime, seconds, f.ImpactStopCooldown, f.ImpactStopMaxPerSecond))
                _beats.StartStop(seconds, f.ImpactStopTimeScale);
        }

        // A bomb gets its own stop (Yam, 2026-12-22): one per explosion, the same length whatever it catches.
        private void OnBombExploded(BombExploded e)
        {
            var f = session.Feel;
            if (f == null) return;
            // The cooldown covers the slow return too, so the hits it causes don't cut it up with stops of their own.
            if (!_impactGate.TryStart(Time.unscaledTime, f.BombStopSeconds, f.ImpactStopCooldown + f.BombReturnSeconds,
                                      f.ImpactStopMaxPerSecond, bomb: true)) return;
            _beats.StartStop(f.BombStopSeconds, f.ImpactStopTimeScale);
            _beats.StartReturn(f.BombReturnSeconds, f.BombReturnFrom);
        }

        // Bodies move once per physics step. In slow motion (a freeze easing back, a bomb's return) the usual step comes only every
        // few frames and the balls would jerk, so the step shrinks with the speed and goes back to normal after. At a dead
        // stop (0) nothing steps anyway, so it's left alone.
        private void SetPhysicsStep(float share)
        {
            if (share > 0f && share < 1f)
            {
                if (_baseFixedStep <= 0f) _baseFixedStep = Time.fixedDeltaTime;
                Time.fixedDeltaTime = _baseFixedStep * Mathf.Max(0.1f, share);
            }
            else if (_baseFixedStep > 0f && share >= 1f)
            {
                Time.fixedDeltaTime = _baseFixedStep;
                _baseFixedStep = 0f;
            }
        }

        private bool IsAimAllowed() =>
            session.State.CanThrow && Time.time >= readyAt && (pile == null || pile.HasStoneInHand);

        // The time scale outlives the scene: a reload (Retry, Next night) mid fast-forward or mid stop must not start fast or
        // frozen. Only a scale this component wrote is undone (the F2 panel restores its own pause).
        private void OnDestroy()
        {
            if (session != null && session.Bus != null)
            {
                session.Bus.Unsubscribe<ChainStepReached>(OnChainStep);
                session.Bus.Unsubscribe<ChainClosed>(OnChainClosed);
                session.Bus.Unsubscribe<RobotKnocked>(OnRobotKnocked);
                session.Bus.Unsubscribe<BombExploded>(OnBombExploded);
            }
            if (_lastScale != 1f && Time.timeScale == _lastScale) Time.timeScale = 1f;
            SetPhysicsStep(1f);
        }

        /// <summary>Where the stone leaves from.</summary>
        public Vector2 Hand => origin != null ? (Vector2)origin.position : Vector2.zero;
        /// <summary>The aim a hand at this point would have. Shows only: nothing is thrown (the lessons' ghost hand, #190).</summary>
        public ThrowAim AimAt(Vector2 target) => Solve(origin.position, target);

        private ThrowAim Solve(Vector2 from, Vector2 target)
        {
            // The gravity the stone will actually feel: world gravity times the prefab's scale.
            float gravity = Mathf.Abs(Physics2D.gravity.y) * throwablePrefab.GravityScale;
            Vector2 delta = target - from;

            // Out of reach, TrySolve gives the farthest throw toward the target (45°). That's fine: the roof keeps the
            // stone in, so there's no "can't throw there" state and no red line — the line just shows where it goes.
            ThrowSolver.TrySolve(delta.x, delta.y, throwSpeed, gravity, out float vx, out float vy);

            // Stop the line where the arc passes the target's x, so the player sees where the stone will be. Straight
            // up/down has no horizontal travel (TimeToCross is 0): draw to the top of the arc instead.
            float duration = ThrowSolver.TimeToCross(vx, delta.x);
            if (duration <= 0f) duration = Mathf.Max(0.1f, vy / Mathf.Max(0.0001f, gravity));

            var velocity = new Vector2(vx, vy);
            bool joins = session.ChainToJoin(out _, out _);
            // GOGGLES (#164): up to the first thing in the way, as it stands now, and on from there.
            if (session.Abilities.BounceSeconds > 0f)
            {
                float radius = session.Weapon.RadiusAt(session.WeaponLevel) * (WindUp >= 1f ? session.Abilities.WindUpSize : 1f);
                if (BounceSight.Look(from, velocity, gravity, radius, 3f, session.Weapon.Material, out var at, out float reached, out var after))
                {
                    float left = session.Abilities.BounceSeconds;
                    if (BounceSight.Look(at, after, gravity, radius, left, session.Weapon.Material, out _, out float next, out _)) left = next;
                    return new ThrowAim(from, target, velocity, gravity, reached, true, joins, true, at, after, left);
                }
            }
            return new ThrowAim(from, target, velocity, gravity, duration, true, joins);
        }

        [Tooltip("Seconds after a throw before the pig can aim again. Any value works — the pig's Animator restarts the throw on every release.")]
        [SerializeField, Min(0f)] private float throwCooldown = 0.4f;

        private float readyAt;   // Time.time when the next aim is allowed

        // Start, not Awake: NightSession creates the bus in its Awake.
        private void Start()
        {
            CheckHop();
            session.Bus.Subscribe<ChainStepReached>(OnChainStep);
            session.Bus.Subscribe<ChainClosed>(OnChainClosed);
            session.Bus.Subscribe<RobotKnocked>(OnRobotKnocked);
            session.Bus.Subscribe<BombExploded>(OnBombExploded);
            if (session.Feel == null)
                Debug.LogWarning($"{name}: NightSession has no Feel asset — the hit-stops are off. Create one " +
                                 "(Create ▸ Piglings ▸ Feel) and assign it to NightSession ▸ Feel.", session);
        }

        // The hidden coupling (audit): the next stone hops to the hand after a throw; a hop as long as the cooldown or
        // longer means the cooldown ends with an empty hand, and the wait reads as input lag. Warned in the editor (on
        // this component's edit — the hop lives on the StonePile) and once at play start.
        private void OnValidate() => CheckHop();

        private void CheckHop()
        {
            if (pile != null && pile.HopSeconds >= throwCooldown)
                Debug.LogWarning($"{name}: the Stone Pile's Hop Seconds ({pile.HopSeconds:0.##} s) should be shorter than Throw " +
                                 $"Cooldown ({throwCooldown:0.##} s) — otherwise the pig waits for the next stone after every " +
                                 "throw, which reads as input lag.", this);
        }
    }
}
