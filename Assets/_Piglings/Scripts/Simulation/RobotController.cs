using System;
using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Events;
using Piglings.Rules;
using UnityEngine;

namespace Piglings.Simulation
{
    public enum RobotState
    {
        Spawned,     // instantiated, not initialized
        Climbing,    // kinematic, moving up the wall
        LosingGrip,  // the sweep / a swept robot letting go: break clip playing (flail -> crack -> collapse); still kinematic
        Falling,     // dynamic ball, bouncing through the holds; can knock others loose. Knocked loose = straight here,
                     // the Break clip plays in flight (BreaksInFlight)
        Breaching,   // got to the roof: climbs onto the perch, takes the stone, jumps off; collider off, hard time limit
        Removed      // landed (it still falls out of the picture, collider off) / timed out / breach over; about to be destroyed
    }

    /// <summary>
    /// How a robot was hit, for its knock-loose reaction (KnockPush). Only physics: it never changes the chain, the
    /// attribution or the score. Built by the hitter from its collision (stone, piece, falling ball) or its blast (bomb).
    /// </summary>
    public readonly struct RobotImpact
    {
        public readonly bool IsBlast;
        /// <summary>A contact: where it touched the robot (world). A blast: unused.</summary>
        public readonly Vector2 Point;
        /// <summary>A contact: Collision2D.relativeVelocity (its sign doesn't matter). A blast: the push direction.</summary>
        public readonly Vector2 Velocity;
        /// <summary>A contact: the hitter's mass. A blast: the blast's impulse (N·s), divided by the robot's mass.</summary>
        public readonly float MassOrImpulse;

        private RobotImpact(bool isBlast, Vector2 point, Vector2 velocity, float massOrImpulse)
        {
            IsBlast = isBlast; Point = point; Velocity = velocity; MassOrImpulse = massOrImpulse;
        }

        /// <summary>
        /// From the hitter's own OnCollisionEnter2D. relativeVelocity is the speed before the bounce (the hitter's own
        /// velocity is already the bounced one there). No contact point reported: the hitter's centre stands in for it.
        /// </summary>
        public static RobotImpact FromCollision(Collision2D c, Vector2 hitterCentre, float hitterMass) =>
            new RobotImpact(false, c.contactCount > 0 ? c.GetContact(0).point : hitterCentre, c.relativeVelocity, hitterMass);

        /// <summary>A bomb: pushed along <paramref name="direction"/> by <paramref name="impulse"/> (0 = Knock Min Speed only).</summary>
        public static RobotImpact Blast(Vector2 direction, float impulse) => new RobotImpact(true, default, direction, impulse);
    }

    /// <summary>
    /// One wolf-bot. State is the single source of truth (ported from CCTD's SpiderController):
    /// EnterState is the ONLY place a state becomes physics/layer changes.
    /// Visuals subscribe to StateChanged; this class never touches sprites or animators.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class RobotController : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private CircleCollider2D ballCollider;

        public GameId Id { get; private set; }
        public Vector2 Position => body.position;
        public Vector2 Velocity => body.linearVelocity;
        public RobotState State { get; private set; } = RobotState.Spawned;
        public ChainId Chain { get; private set; } = ChainId.None;
        public int Depth { get; private set; }
        // A swept robot still holding on (a loss: it lets go after the wolf's beat) is already counted — nothing may knock it again.
        public bool CanLoseGrip => State == RobotState.Climbing && !_swept;

        /// <summary>Its design data, for views (null until Initialize).</summary>
        public RobotDefinition Definition => _def;

        /// <summary>The breach sequence's length (RobotDefinition). StonePile times the stolen stone's hop from it.</summary>
        public float BreachSeconds => _def == null ? 0f : _session != null && _session.Abilities.CatchesThieves ? _def.BreachSeconds * _session.Abilities.ThiefTimes : _def.BreachSeconds;

        /// <summary>He is stealing on the roof and a stone can still knock him off (the oak's STOP THIEF, #164). Never without it.</summary>
        public bool CanBeCaught => State == RobotState.Breaching && _session.Abilities.CatchesThieves && !_session.State.Ended;

        /// <summary>
        /// True when this ball was knocked loose by a hit and went straight to Falling with no hold (#83 round 2, Yam's
        /// option (d)): RobotView plays the Break clip on the flying ball. False for the sweep and a swept robot letting
        /// go — they hold on for the Break clip first (LosingGrip), as before.
        /// </summary>
        public bool BreaksInFlight { get; private set; }

        /// <summary>The Break clip's length (RobotDefinition ▸ Break Duration). RobotView hides the limbs after it in flight.</summary>
        public float BreakSeconds => _def != null ? _def.BreakDuration : 0f;

        /// <summary>It touched the warning line and is still climbing (#143). It keeps the mark until it is knocked off or breaches.</summary>
        public bool PastLine { get; private set; }
        /// <summary>How close it is to the roof since the line: 0 at the line, 1 at the roof (LineRisk).</summary>
        public float LineShare => PastLine ? LineRisk.Share(body.position.y - _lineY, _lineToRoof) : 0f;

        // What only its kind does (#163, RobotTrick): one of these, or none on a plain wolfbot. Views read them for the tell.
        /// <summary>The jumper's clock. Null = not a jumper.</summary>
        public JumpClock Jump { get; private set; }
        /// <summary>The plungers' hold. Null = no plungers: it drops to one hit.</summary>
        public PlungerGrip Grip { get; private set; }
        /// <summary>The dish's ear. Null = no dish, or it climbs in a group, which hears for all of them.</summary>
        public DishEar Ear { get; private set; }
        /// <summary>The pathfinder's way up (#173). Null = not a pathfinder.</summary>
        public PathClimb Way { get; private set; }
        /// <summary>The dodger's leap. Null = not a dodger.</summary>
        public HopDodge Dodge { get; private set; }
        /// <summary>The side a dish turns to: -1 left, 1 right, 0 = it hears nothing.</summary>
        public int HeardSide => Ear != null ? Ear.Side : _group != null && _group.Fan != null ? _group.Fan.Side : 0;
        /// <summary>The hand the first hit pulled off the wall: -1 left, 1 right, 0 = both hold.</summary>
        public int HandLost { get; private set; }

        // For views on the robot prefab: they can't hold a scene reference to the NightSession,
        // so they reach the bus through their robot. Null until Initialize.
        public NightSession Session => _session;

        public event Action<RobotController, RobotState> StateChanged;

        private NightSession _session;
        private RobotDefinition _def;
        private float _lineY, _lineToRoof;   // where it touched the warning line, and the climb from there to the roof
        private float _fallOut;        // landed: seconds it still falls, out of play (GroundZone); 0 = gone at once
        private bool _swept;           // counted by the end-of-night sweep (RobotSwept); may still be holding on (LetGo)
        private KindPowers _powers;    // what his kind's level changes tonight (#164)
        private bool _gives;           // knocked off, not swept: his fall has his level's gift
        private Vector2 _fallSpeed;    // as the physics step began: a hit has already changed the body's own by the time it is told
        private PegAim _aim;           // a pathfinder's way down; null = he just falls
        private float _climbSpeed;     // without the session's multiplier, which can change while it climbs (the debug panel)
        private WolfbotGroup _group;   // the ones it climbs with (#167); null = it came alone
        private float _groupSide;      // its place in the group, to the side of the middle
        private float _startY;         // where it came in: a slide never takes it lower
        private WallAround _wall;      // the others, the stones and the pegs, and how far to the sides it may go: where wolfbots come in
        private JumpPart _jumped;      // the parts already told (WolfbotTells)
        private DodgePart _dodged;
        private bool _marked;
        private float _targetSize = 1f;   // × its ball, for what hits it: a dodger off balance is easier to hit
        private float _breakTimer;
        private float _fallTimer;
        private float _stuckTimer;     // how long a falling ball has been (nearly) still
        private BodyLift _lift;        // a gravity peg's trip up (#120); made in Initialize
        private float _breachElapsed;
        private Vector2 _breachFrom;   // where it touched the breach line
        private Vector2 _perch;        // its breach slot on the perch (BarnTopZone)
        private BarnTopZone _breachZone;  // holds that slot until this robot is removed
        private float _jumpAway;       // +1 / -1: the side it jumps off
        private KnockResult _knock;    // the hit's push and spin, worked out at the hit; default = no hitter (sweep, let go)

        private void Reset()
        {
            body = GetComponent<Rigidbody2D>();
            ballCollider = GetComponent<CircleCollider2D>();
        }

        public void Initialize(NightSession session, RobotDefinition def, float climbSpeedMultiplier,
                               WallAround wall, WolfbotGroup group = null, float groupSide = 0f)
        {
            _group = group; _groupSide = groupSide;
            _session = session; _def = def;
            _powers = session.PowersOf(def.Id);
            _wall = wall;
            _startY = transform.position.y;
            HandLost = 0;
            Jump = group != null ? group.Jump : def.Trick is JumperTrick j ? ClockOf(j, _powers) : null;
            Grip = def.Trick is PlungerTrick p ? new PlungerGrip(p.slipDistance * _powers.SlipTimes, p.slipSeconds, p.safeSeconds, _powers.Hits) : null;
            Ear = group == null && def.Trick is DishTrick d ? new DishEar(d.listenSeconds) : null;
            Way = def.Trick is PathfinderTrick w ? new PathClimb(w.runSpeed, w.restSeconds * _powers.RestTimes, w.restsUnder, w.keepsAway, w.startleSeconds) : null;
            Dodge = def.Trick is DodgerTrick h
                ? new HopDodge(UnityEngine.Random.value < 0.5f ? -1 : 1, transform.position.x, h.leapNearest, h.leapFarthest, h.crouchSeconds, h.leapSeconds,
                               h.offBalanceSeconds * _powers.OffBalanceTimes, wall.Left, wall.Right, _powers.LeapsInARow) : null;
            _jumped = Jump != null ? Jump.Part : JumpPart.Climb;
            _dodged = DodgePart.Leans;
            _marked = false;
            _climbSpeed = def.ClimbSpeed * climbSpeedMultiplier * _powers.ClimbTimes;
            Id = session.Ids.Next();
            _targetSize = 0f;   // whatever the prefab has
            BeTarget(1f);
            body.mass = def.BallMass;
            _lift = new BodyLift(body);
            if (def.BallMaterial != null) ballCollider.sharedMaterial = def.BallMaterial;
            session.Bus.Publish(new RobotSpawned(Id, def.Id));
            SetState(RobotState.Climbing);
        }

        /// <summary>A jumper's clock, with his level's leaps and waits. A group has one for all of them.</summary>
        public static JumpClock ClockOf(JumperTrick j, KindPowers powers) =>
            new JumpClock(j.climbSeconds * powers.WaitTimes, j.climbShare, j.crouchSeconds, j.leapSeconds * powers.LeapTimes, j.leapShare);

        /// <summary>
        /// Called by whatever hit this robot (a throwable, another robot's ball, a bomb). <paramref name="impact"/> is only
        /// physics: where and how hard it was hit, which decides the push and spin its ball starts falling with
        /// (KnockPush) and the impact hit-stop (RobotKnocked). It never changes the chain, the attribution or the score.
        /// No hold (#83 round 2, Yam's option (d), 2026-12-22): the ball leaves on the hit frame with the full push and spin,
        /// and the Break clip plays while it flies. Every hitter goes this way — stone, piece, falling ball and bomb.
        /// </summary>
        public void LoseGrip(ChainId chain, Attribution cause, in RobotImpact impact)
        {
            if (!CanLoseGrip) return;
            if (Grip != null)
            {
                // The first hit only frees one hand (#163): it isn't in the chain, the Rules hear nothing, and the stone bounces off.
                bool both = !Grip.Slipped;
                if (Grip.Holds(impact.IsBlast))
                {
                    if (both)
                    {
                        HandLost = impact.Point.x < body.position.x ? -1 : 1;
                        _session.Bus.Publish(new PlungerPulled(Id, cause.Source, body.position.x, body.position.y));
                    }
                    return;
                }
            }
            Chain = chain;
            Depth = cause.Depth;
            // Worked out now, at the hit, while the contact point is still on the robot; applied as the ball starts to fall.
            _knock = KnockFor(impact);
            BreaksInFlight = true;
            // The events first, as before the hold was removed: the chain counts this robot (RobotLostGrip) and the impact
            // hit-stop starts (RobotKnocked) before the ball moves. Neither depends on how long the robot held on.
            _session.Bus.Publish(new RobotLostGrip(Id, chain, cause));
            // After it: the wolfbot is in the chain by now, so the Rules can pay its bonus into it.
            if (PastLine) _session.Bus.Publish(new RobotHitPastLine(Id, chain, LineShare, body.position.x, body.position.y));
            _session.Bus.Publish(new RobotKnocked(Id, chain, _knock.ImpactSpeed, _knock.Speed,
                                                  impact.IsBlast ? body.position.x : impact.Point.x,
                                                  impact.IsBlast ? body.position.y : impact.Point.y,
                                                  impact.IsBlast));
            // Straight to the ball. Usually called from the hitter's OnCollisionEnter2D, which Unity runs after the physics
            // step, so changing the body type here is safe. Through an impact freeze (time scale 0) the ball waits at the
            // contact with its velocity set and leaves on the first physics step after it.
            _gives = true;
            SetState(RobotState.Falling);
            if (_powers.PegLevel > 0) _session.LendPeg(body.position, _powers);   // after the fall began: the peg is there for his own ball too
        }

        /// <summary>
        /// A stone hit him in the middle of his theft (#164): he falls like any other, in the stone's chain. The breach was counted already; the
        /// Rules give the stone back (ThiefCaught). No line bonus and no landslide: those are for one who hasn't reached the roof.
        /// </summary>
        public void Catch(ChainId chain, Attribution cause, in RobotImpact impact)
        {
            if (!CanBeCaught) return;
            Chain = chain;
            Depth = cause.Depth;
            _knock = KnockFor(impact);
            BreaksInFlight = true;
            if (_breachZone != null) _breachZone.Release(Id);
            _session.Bus.Publish(new RobotLostGrip(Id, chain, cause));
            _session.Bus.Publish(new ThiefCaught(Id, chain));
            _session.Bus.Publish(new RobotKnocked(Id, chain, _knock.ImpactSpeed, _knock.Speed, impact.Point.x, impact.Point.y, false));
            _gives = true;
            SetState(RobotState.Falling);
        }

        /// <summary>It touched the warning line (DangerZone). <paramref name="toRoof"/>: the climb left from here to the roof.</summary>
        public void TouchLine(float toRoof)
        {
            if (PastLine || !CanLoseGrip) return;
            PastLine = true;
            _lineY = body.position.y;
            _lineToRoof = toRoof;
        }

        private KnockResult KnockFor(in RobotImpact impact)
        {
            var settings = new KnockSettings(_def.KnockShare, _def.KnockTangentRatio, _def.KnockMinSpeed, _def.KnockKneeSpeed,
                                             _def.KnockCeilingSpeed, _def.KnockSpinShare, _def.KnockMaxSpin);
            if (impact.IsBlast)
                return KnockPush.FromBlast(impact.Velocity.x, impact.Velocity.y,
                                           impact.MassOrImpulse / Mathf.Max(0.0001f, _def.BallMass), settings);
            Vector2 centre = body.worldCenterOfMass;
            return KnockPush.FromContact(impact.Point.x, impact.Point.y, centre.x, centre.y,
                                         impact.Velocity.x, impact.Velocity.y, impact.MassOrImpulse, _def.BallMass,
                                         _def.BallRadius, settings);
        }

        /// <summary>
        /// The end-of-night sweep: a robot still climbing lets go and falls. Not part of any chain — the Rules
        /// score it flat (RobotSwept). Called by RobotSpawner when the night ends. A breaching robot is skipped:
        /// its breach already counted, and its time limit removes it.
        /// <paramref name="letGo"/> false (a loss in the campaign, M11.T1): it's counted now, inside the night's end like
        /// every sweep, but keeps holding on (the wall is still in Ended) until LetGo — after the wolf's beat.
        /// True = it was swept (false: not climbing, nothing done).
        /// </summary>
        public bool Sweep(bool letGo = true)
        {
            if (!CanLoseGrip) return false;
            _swept = true;
            _session.Bus.Publish(new RobotSwept(Id));
            if (letGo) SetState(RobotState.LosingGrip);
            return true;
        }

        /// <summary>A swept robot still holding on lets go now (RobotSpawner.LetGoSwept). Any other robot: nothing.</summary>
        public void LetGo()
        {
            if (_swept && State == RobotState.Climbing) SetState(RobotState.LosingGrip);
        }

        /// <summary>
        /// A climbing robot touched the breach line. It starts its breach sequence and the breach counts NOW
        /// (RobotBreached) — the stone theft or the catch. Removed(EnteredBarn) at the end is only cleanup.
        /// </summary>
        public void ReachTop(BarnTopZone zone)
        {
            if (State != RobotState.Climbing) return;
            _breachFrom = body.position;
            _breachZone = zone;
            if (zone != null) _perch = zone.Claim(Id, _breachFrom, _def.BallRadius, out _jumpAway);
            else { _perch = _breachFrom; _jumpAway = 1f; }
            // State first, then the event: if this breach ends the night, the sweep runs inside the publish
            // (the bus is synchronous) and must already see this robot as not climbing, or it would sweep it.
            // The stolen stone starts its hop to this robot inside the publish too (StonePile).
            SetState(RobotState.Breaching);
            _session.Bus.Publish(new RobotBreached(Id));
        }

        /// <summary>A gravity peg flipped this falling ball (the Rules decided it): it falls up until the golden line or the peg's limits.</summary>
        public void FallUp(GravityEffect peg, int level)
        {
            if (State == RobotState.Falling) _lift.Start(peg, level);
        }

        public void Remove(RemovalReason reason)
        {
            if (State == RobotState.Removed) return;
            Vector2 at = body.position, velocity = body.linearVelocity;   // before SetState: Removed stops the body
            SetState(RobotState.Removed);
            if (_breachZone != null) _breachZone.Release(Id);
            if (!Chain.IsNone)
                _session.Bus.Publish(new ChainBodyLeft(Id, Chain, reason == RemovalReason.HitGround, at.x, at.y, velocity.x, velocity.y));
            _session.Bus.Publish(new RobotRemoved(Id, Chain, reason));
            Destroy(gameObject, _fallOut);
        }

        // Landed (#144): the line is inside the picture now, so the ball falls on out of it instead of vanishing in view.
        private void Land(GroundZone ground)
        {
            _fallOut = ground.FallOutSeconds;
            Remove(RemovalReason.HitGround);
        }

        private void SetState(RobotState next)
        {
            if (State == next) return;
            State = next;
            EnterState(next);
            StateChanged?.Invoke(this, next);
        }

        // × its own ball, for what hits it while it climbs. A ball that falls always has its own size.
        private void BeTarget(float size)
        {
            if (size == _targetSize) return;
            _targetSize = size;
            ballCollider.radius = _def.BallRadius * size / Mathf.Max(0.0001f, transform.lossyScale.x);
        }

        private void EnterState(RobotState s)
        {
            if (s != RobotState.Climbing) BeTarget(1f);
            switch (s)
            {
                case RobotState.Climbing:
                    body.bodyType = RigidbodyType2D.Kinematic;
                    gameObject.layer = LayerMask.NameToLayer(PhysicsLayers.RobotClimbing);
                    break;
                case RobotState.LosingGrip:
                    _breakTimer = _def.BreakDuration;
                    body.linearVelocity = Vector2.zero;
                    break;
                case RobotState.Falling:
                    _fallTimer = _def.MaxFallSeconds;
                    _stuckTimer = 0f;
                    gameObject.layer = LayerMask.NameToLayer(PhysicsLayers.RobotBall);
                    body.bodyType = RigidbodyType2D.Dynamic;
                    if (_gives) BecomeBall();
                    StartFall();
                    if (_gives) Launch();
                    break;
                case RobotState.Breaching:
                    // Collider off: it can't be hit, can't hit anything and touches no zone, so it can never start
                    // or join a chain. Kinematic: FixedUpdate moves it along the breach path (BreachTiming).
                    // Except with the oak's STOP THIEF: then he stays a target, on the climbers' layer, until he jumps off.
                    ballCollider.enabled = CanBeCaught;
                    body.bodyType = RigidbodyType2D.Kinematic;
                    body.linearVelocity = Vector2.zero;
                    _breachElapsed = 0f;
                    break;
                case RobotState.Removed:
                    // Off, so a ball falling out of the picture can't hit the wolfbots that have only just started to climb.
                    ballCollider.enabled = false;
                    if (_fallOut > 0f) break;
                    body.bodyType = RigidbodyType2D.Kinematic;
                    body.linearVelocity = Vector2.zero;
                    break;
            }
        }

        // His level's gifts to the player (#164). At level 1 nothing here changes anything. The drawing hangs under this object, so it grows with the ball.
        private void BecomeBall()
        {
            if (_powers.MassTimes != 1f) body.mass = _def.BallMass * _powers.MassTimes;
            if (_powers.SizeTimes != 1f) transform.localScale *= _powers.SizeTimes;
            if (_powers.Bounce > 0f) ballCollider.sharedMaterial = _wall.Bouncy(_def.BallMaterial, _powers.Bounce);
            _aim = _powers.PegsHeHits > 0 ? new PegAim(_powers.PegsHeHits) : null;
        }

        private void Launch()
        {
            Vector2 speed = body.linearVelocity;
            float x = speed.x, y = speed.y;
            KindLaunch.Apply(ref x, ref y, _powers.HopUp, _powers.Swing, Dodge != null ? Dodge.Side : 0);
            if (x != speed.x || y != speed.y) body.linearVelocity = new Vector2(x, y);
            _fallSpeed = new Vector2(x, y);
        }

        private void StepFall()
        {
            _lift.Step(_session, PegHitter.Ball, Id, Chain);
            if (_aim != null && !_lift.IsActive)
            {
                Vector2 at = body.position, speed = body.linearVelocity;
                float x = _aim.Step(Time.fixedDeltaTime, at.x, at.y, speed.x, speed.y, -Physics2D.gravity.y * body.gravityScale, _wall.Pegs);
                if (x != speed.x) body.linearVelocity = new Vector2(x, speed.y);
            }
            _fallSpeed = body.linearVelocity;
        }

        // The ball leaves the wall with the hit's push and spin (KnockPush, #83 round 2). Without a hitter (the sweep, a
        // swept robot letting go) or with the asset's push at 0, the velocity isn't touched and the spin is the old random
        // one — the fall before #83. A knocked robot gets here on the hit frame itself (no hold); the sweep after its hold.
        private void StartFall()
        {
            float random = _def.RandomSpinOnFall ? UnityEngine.Random.Range(-360f, 360f) : 0f;
            // No push: it just drops. Zeroed because a robot knocked straight off the wall may still carry its kinematic
            // climb velocity (the sweep's hold already zeroed it).
            if (!_knock.HasPush) { body.linearVelocity = Vector2.zero; body.angularVelocity = random; return; }

            body.linearVelocity = new Vector2(_knock.VelocityX, _knock.VelocityY);
            body.angularVelocity = _knock.SpinDegrees + random * _def.KnockRandomSpinShare;
        }

        private void Update()
        {
            if (State == RobotState.LosingGrip)
            {
                _breakTimer -= Time.deltaTime;
                if (_breakTimer <= 0f) SetState(RobotState.Falling);
            }
            else if (State == RobotState.Falling)
            {
                // A ball resting on a hold or wedged between pegs would keep its chain open — and the next hour with
                // it. Two limits: still for StuckSeconds (the usual case, quick), or MaxFallSeconds in the air at all.
                // A ball just starting to fall is still for a moment too, but gravity gets it past StuckSpeed in a
                // few frames, well inside StuckSeconds.
                _fallTimer -= Time.deltaTime;
                _stuckTimer = body.linearVelocity.sqrMagnitude < _def.StuckSpeed * _def.StuckSpeed ? _stuckTimer + Time.deltaTime : 0f;
                // Going up, the gravity peg's own limits come first: held against a hold it should fall again, not vanish.
                if (_lift.IsActive) _stuckTimer = 0f;
                if (_fallTimer <= 0f || _stuckTimer >= _def.StuckSeconds) Remove(RemovalReason.TimedOut);
            }
        }

        private void FixedUpdate()
        {
            if (State == RobotState.Breaching)
            {
                StepBreach();
                return;
            }

            if (State == RobotState.Falling) StepFall();

            if (State == RobotState.Climbing) StepClimb();
        }

        private void StepClimb()
        {
            Vector2 at = body.position, to = at;
            // The plungers' slide is part of a hit, so it also plays while the wall is paused: a chain can still fall then.
            bool sliding = Grip != null && Grip.Sliding;
            if (Grip != null) to.y = Mathf.Max(Mathf.Min(_startY, at.y), at.y - Grip.Step(Time.fixedDeltaTime));

            // Paused while the player chooses (no Time.timeScale: only the wall stops), and the kinds' clocks with it.
            if (_session.WallMoving && !sliding)
            {
                if (_group != null) _group.Step();
                float share = _group != null ? _group.ClimbShare : Jump != null ? Jump.Step(Time.fixedDeltaTime) : 1f;
                // The group's clock is stepped by whoever comes first; each of them sees the change once.
                if (Jump != null && Jump.Part != _jumped)
                {
                    _jumped = Jump.Part;
                    if (_jumped != JumpPart.Climb) Tell(_jumped == JumpPart.Crouch ? WolfbotTell.Crouches : WolfbotTell.Leaps);
                }
                float climb = _climbSpeed * _session.ClimbSpeedMultiplier;
                if (PastLine) climb *= _session.Abilities.GreaseShare;   // the oak's GREASE (#164); 1 without it
                if (Dodge != null)
                {
                    // In its leap and off balance it doesn't climb.
                    var trick = (DodgerTrick)_def.Trick;
                    if (Dodge.Part == DodgePart.Leans && (_wall.StoneComesAt(at, trick.seesSeconds, trick.near) ||
                                                          _wall.WolfbotFallsAt(at, trick.seesSeconds, trick.near, out _)))
                        Dodge.Go(at.x, at.y, _wall.ClimbersBut(this));
                    to.x += Dodge.Step(Time.fixedDeltaTime, at.x);
                    if (Dodge.Part != DodgePart.Leans) share = 0f;
                    if (Dodge.Part != _dodged)
                    {
                        _dodged = Dodge.Part;
                        if (_dodged == DodgePart.Leaps) Tell(WolfbotTell.Dodges);
                    }
                    BeTarget(Dodge.Part == DodgePart.OffBalance ? trick.offBalanceTarget : 1f);
                }
                if (Way != null)
                {
                    var trick = (PathfinderTrick)_def.Trick;
                    if (Way.CanSave && _wall.WolfbotFallsAt(at, trick.seesSeconds, trick.near, out int away)) Way.Save(at.x, at.y, away, _wall.Pegs);
                    Way.Step(Time.fixedDeltaTime, at.x, at.y, climb, _wall.Pegs, out float moveX, out float moveY);
                    to.x += moveX;
                    to.y += moveY;
                    bool marks = Way.HasWay && (Way.Runs || Way.GoesIn <= trick.showSeconds);   // as PathLine draws it
                    if (marks && !_marked) Tell(WolfbotTell.MarksWay);
                    _marked = marks;
                }
                else to.y += climb * share * Time.fixedDeltaTime;
                if (_group != null && _group.Fan != null) to.x = _group.XFor(_groupSide);
                if (Ear != null && _def.Trick is DishTrick dish)
                {
                    int way = Ear.Step(Time.fixedDeltaTime, NearestSide(dish.hears));
                    if (way != 0) to.x = Mathf.Clamp(at.x + way * dish.sideSpeed * Time.fixedDeltaTime, _wall.Left, _wall.Right);
                }
            }
            if (to.x != at.x || to.y != at.y) body.MovePosition(to);
        }

        private void Tell(WolfbotTell what) => _session.Bus.Publish(new WolfbotTells(Id, what, body.position.x, body.position.y));

        // The side of the nearest wolfbot still climbing within reach: -1 left, 1 right, 0 = none. A loop over the spawner's own list, a
        // dozen or two, and only for a wolfbot with a dish.
        private int NearestSide(float reach)
        {
            float best = reach * reach;
            int side = 0;
            Vector2 at = body.position;
            foreach (var other in _wall.Others)
            {
                if (other == null || other == this || !other.CanLoseGrip) continue;
                Vector2 to = (Vector2)other.transform.position - at;
                if (to.sqrMagnitude >= best) continue;
                best = to.sqrMagnitude;
                side = to.x > 0f ? 1 : -1;
            }
            return side;
        }

        // The breach sequence, all timed from BreachSeconds (BreachTiming): up onto the perch, hold the stolen
        // stone (StonePile hops it over), jump off. Runs while the wall is paused for peg placement too — a breaching
        // robot isn't climbing, it finishes its sequence — and after the night ends (the sweep skips it).
        // The removal is a hard limit, not "when the animation ends": an animation event that never fires would
        // leave the robot here forever. Moving a kinematic body is not a physics change, so EnterState stays the
        // only place that changes body type, layer and collider.
        private void StepBreach()
        {
            _breachElapsed += Time.fixedDeltaTime;
            float phase = BreachTiming.Phase(_breachElapsed, BreachSeconds);

            var pos = Vector2.Lerp(_breachFrom, _perch, BreachTiming.ClimbProgress(phase));
            BreachTiming.JumpOffset(BreachTiming.JumpProgress(phase), _jumpAway, _def.BallRadius, out float dx, out float dy);
            body.MovePosition(pos + new Vector2(dx, dy));

            if (phase >= 1f) Remove(RemovalReason.EnteredBarn);
        }

        private void OnCollisionEnter2D(Collision2D c)
        {
            // Only a falling ball carries a chain forward.
            if (State != RobotState.Falling) return;
            ReportImpact(c);
            if (c.collider.TryGetComponent(out RobotController other) && other.CanLoseGrip)
            {
                other.LoseGrip(Chain, Attribution.FromRobotBall(Id, Depth), RobotImpact.FromCollision(c, body.position, body.mass));
                // A heavy one goes on through whoever let go; one that still holds on (the plungers) stops him like a wall.
                if (_gives && _powers.GoesThrough > 0f && !other.CanLoseGrip)
                    body.linearVelocity = Vector2.Lerp(body.linearVelocity, _fallSpeed, _powers.GoesThrough);
            }
        }

        // The sound of the hit (#109), one report per contact pair: a stone reports its own hits on balls, and of two
        // falling balls the one with the smaller id reports, so a ball-on-ball knock isn't heard twice.
        private void ReportImpact(Collision2D c)
        {
            if (c.collider.TryGetComponent(out Throwable _)) return;
            if (c.collider.TryGetComponent(out RobotController other) && other.State == RobotState.Falling && other.Id.Value < Id.Value) return;
            ImpactReport.Publish(_session, c, Id, Chain, ImpactBody.Ball, body.mass);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // Zones are triggers. Robot-vs-robot hits are real collisions (see OnCollisionEnter2D).
            if (other.TryGetComponent(out BarnTopZone zone)) ReachTop(zone);
            else if (other.TryGetComponent(out GroundZone ground) && State == RobotState.Falling) Land(ground);
        }

        // Knocked off while it is already inside the landing zone, under the picture (#168): it entered as a climber, so this is where it lands.
        private void OnTriggerStay2D(Collider2D other)
        {
            if (State == RobotState.Falling && other.TryGetComponent(out GroundZone ground)) Land(ground);
        }
    }
}
