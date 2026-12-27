using Piglings.Definitions;
using Piglings.Events;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Piglings.Simulation
{
    /// <summary>
    /// Something the pig threw. Starts a chain; every robot it knocks loose directly is depth 0.
    /// It keeps flying after a hit, so one stone can knock several robots.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class Throwable : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private CircleCollider2D circle;
        [Tooltip("The stone's sprite. Its size follows the collider (ApplyLevel). Empty = the one on this object.")]
        [SerializeField] private SpriteRenderer look;

        public GameId Id { get; private set; }
        public ChainId Chain { get; private set; }

        /// <summary>The mastery level this stone looks like / flies as (1 until ApplyLevel). Views read it (trail colour).</summary>
        public int Level { get; private set; } = 1;

        /// <summary>× its level's size: 1 for a thrown stone, smaller for a Splitter piece (PegDefinition.PieceScale).</summary>
        public float SizeScale { get; private set; } = 1f;

        /// <summary>Which of its level's drawings it wears (ThrowableDefinition.SpriteFor). Looks only; set it before ApplyLevel.</summary>
        public int Variant { get; set; }

        /// <summary>How deep its own hits are in the chain: 0, or more when it joined one that was already falling (ONE MORE, #164).</summary>
        public int Depth { get; private set; }

        /// <summary>The definition its level came from (null until ApplyLevel). Views read the trail colour from it.</summary>
        public ThrowableDefinition Definition { get; private set; }

        /// <summary>Thrown and flying (not on the pile, in the hand, or riding a thief). Views start the trail on it.</summary>
        public bool InFlight => _launched && !_removed;

        /// <summary>It comes straight from the pig: it has touched nothing yet (#173, the dodger only sees one that has not).</summary>
        public bool Untouched { get; private set; }
        public Vector2 Position => body.position;
        public Vector2 Velocity => body.linearVelocity;

        /// <summary>The stone's sprite, for views that tint it (the pile's gold pulse). Never resized by a view.</summary>
        public SpriteRenderer Look => look != null ? look : (look = GetComponent<SpriteRenderer>());

        // ThrowController reads this on the prefab to aim with the gravity the stone will really feel.
        public float GravityScale => body.gravityScale;

        private NightSession _session;
        private BodyLift _lift;   // a gravity peg's trip up (#120); made at launch
        private float _life;
        private bool _removed;
        private bool _launched;   // false while it sits on the pile, hops to the hand, or is carried off by a thief

        private void Reset()
        {
            body = GetComponent<Rigidbody2D>();
            circle = GetComponent<CircleCollider2D>();
            look = GetComponent<SpriteRenderer>();
        }

        /// <summary>
        /// Looks and sizes the stone for a mastery level: the level's sprite (if it has one), and a scale that makes the
        /// sprite exactly as wide as the collider — so what you see is what hits. The pile calls it on each stone; Launch
        /// calls it again with the night's level, which is the one that counts for play.
        /// </summary>
        public void ApplyLevel(ThrowableDefinition def, int level, float sizeScale = 1f)
        {
            Level = level;
            Definition = def;
            SizeScale = sizeScale;
            if (look == null) look = GetComponent<SpriteRenderer>();   // prefabs saved before this field existed
            float worldRadius = def.RadiusAt(level) * sizeScale;

            var sprite = def.SpriteFor(level, Variant);
            if (look != null && sprite != null) look.sprite = sprite;

            // Size from the sprite itself (whatever its pixels-per-unit): its width at scale 1 → the diameter we want.
            // Uniform scale, and the parent's scale divided out, so it's right on the pile, in the hand or in flight.
            if (look != null && look.sprite != null && look.sprite.bounds.size.x > 0f)
            {
                float worldScale = 2f * worldRadius / look.sprite.bounds.size.x;
                float parentScale = transform.parent != null ? transform.parent.lossyScale.x : 1f;
                transform.localScale = Vector3.one * (worldScale / Mathf.Max(0.0001f, parentScale));
            }
            circle.radius = worldRadius / Mathf.Max(0.0001f, transform.lossyScale.x);
        }

        /// <summary>
        /// Not a weapon (yet): no physics, no collider. Used while the stone sits on the pile, rides to the
        /// pig's hand, or is carried off by a robot — so it can never hit anything or start a chain.
        /// </summary>
        public void Park()
        {
            body.simulated = false;
            circle.enabled = false;
        }

        /// <param name="size">× its radius, and <paramref name="mass"/> × its mass: a stone wound up (the oak's WIND-UP, #164).</param>
        /// <param name="joins">The chain it goes into instead of starting one (ONE MORE); None = its own. <paramref name="depth"/>: how deep its hits are there.</param>
        public void Launch(NightSession session, ThrowableDefinition def, Vector2 velocity, float size = 1f, float mass = 1f,
                           ChainId joins = default, int depth = 0)
        {
            _session = session;
            _launched = true;
            Untouched = true;
            body.simulated = true;
            circle.enabled = true;
            Id = session.Ids.Next();
            Chain = joins.IsNone ? new ChainId(session.Ids.Next()) : joins;
            Depth = joins.IsNone ? 0 : depth;
            _life = def.Lifetime;
            gameObject.layer = LayerMask.NameToLayer(PhysicsLayers.Throwable);
            body.bodyType = RigidbodyType2D.Dynamic;
            body.mass = def.Mass * mass;
            // The level was fixed when the night started (a level earned tonight applies next night), whatever the pile shows.
            ApplyLevel(def, session.WeaponLevel, size);
            if (def.Material != null) circle.sharedMaterial = def.Material;
            body.linearVelocity = velocity;
            _lift = new BodyLift(body);
            if (joins.IsNone) session.Bus.Publish(new ThrowReleased(Chain, Id, def.Id));
            else session.Bus.Publish(new StoneJoinedChain(Chain, Id, def.Id, Depth));
            session.AnnounceStone(this);
        }

        /// <summary>
        /// Splitter: launches newPieces more stones from this one, fanned around its velocity (just after the bounce off
        /// the needle) at the same speed, in its chain. This stone keeps flying as the middle one of the fan. Called by
        /// the Hold once the Rules decided the split (StoneSplit); each piece then announces itself (StonePieceLaunched).
        /// Pieces don't touch the pile: they come from the throw.
        /// </summary>
        public void Split(int newPieces, float fanDegrees, float pieceScale, int socket)
        {
            if (!InFlight || newPieces <= 0) return;
            Vector2 velocity = body.linearVelocity;
            int total = newPieces + 1;
            int keep = total / 2;   // this stone takes a middle direction, so its own course changes least
            for (int i = 0; i < total; i++)
            {
                float angle = -fanDegrees / 2f + fanDegrees * i / (total - 1);
                Vector2 direction = Quaternion.Euler(0f, 0f, angle) * velocity;
                if (i == keep) { body.linearVelocity = direction; continue; }
                var piece = Instantiate(this, transform.position, transform.rotation, transform.parent);
                piece.Variant = Variant + i + 1;
                piece.LaunchPiece(this, direction, pieceScale, socket);
            }
        }

        /// <summary>
        /// A handful (gravel, #149): the other stones of this throw leave with it, fanned around its way, each a little faster or slower. The
        /// same chain and the same throw. Call it right after Launch.
        /// </summary>
        public void Scatter(int stones, float degreesApart, float speedSpread)
        {
            if (!InFlight || stones < 2) return;
            Vector2 velocity = body.linearVelocity;
            int keep = stones / 2;
            for (int i = 0; i < stones; i++)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, degreesApart * (i - (stones - 1) / 2f)) * velocity;
                way *= 1f + Random.Range(-speedSpread, speedSpread);
                if (i == keep) { body.linearVelocity = way; continue; }
                var other = Instantiate(this, transform.position, transform.rotation, transform.parent);
                other.Variant = Variant + 1 + (i < keep ? i : i - 1);      // each its own drawing
                other.LaunchPiece(this, way, 1f, -1);
            }
        }

        // A piece: a copy of its parent (same level look, trail), a bit smaller, flying in the parent's chain with the
        // parent's remaining lifetime. No ThrowReleased — it isn't a throw, and the stone count doesn't change.
        private void LaunchPiece(Throwable parent, Vector2 velocity, float pieceScale, int socket)
        {
            _session = parent._session;
            _launched = true;
            Untouched = socket < 0;   // a handful leaves the pig together; a splitter's pieces come off its needle
            body.simulated = true;
            circle.enabled = true;
            Id = _session.Ids.Next();
            Chain = parent.Chain;
            Depth = parent.Depth;
            _life = parent._life;
            gameObject.layer = parent.gameObject.layer;
            body.bodyType = RigidbodyType2D.Dynamic;
            body.mass = parent.body.mass;
            ApplyLevel(parent.Definition, parent.Level, parent.SizeScale * pieceScale);
            circle.sharedMaterial = parent.circle.sharedMaterial;
            body.linearVelocity = velocity;
            _lift = new BodyLift(body);
            _lift.ContinueFrom(parent._lift);   // a stone split on its way up: the pieces go on up with it
            _session.Bus.Publish(new StonePieceLaunched(Chain, Id, parent.Id, socket));
            _session.AnnounceStone(this);
        }

        /// <summary>A gravity peg flipped this stone (the Rules decided it): it falls up until the golden line or the peg's limits.</summary>
        public void FallUp(GravityEffect peg, int level)
        {
            if (InFlight) _lift.Start(peg, level);
        }

        private void FixedUpdate()
        {
            if (InFlight) _lift.Step(_session, PegHitter.Stone, Id, Chain);
        }

        private void Update()
        {
            if (!_launched) return;   // a parked stone has no lifetime
            _life -= Time.deltaTime;
            if (_life <= 0f) Remove(landed: false);
        }

        private void OnCollisionEnter2D(Collision2D c)
        {
            if (!InFlight) return;   // landed in this same physics step: out of play
            Untouched = false;
            // The sound of the hit (#109) is reported first, so it's on the bus before any knock it causes.
            ImpactReport.Publish(_session, c, Id, Chain, ImpactBody.Stone, body.mass);
            // The impact is physics only (#83): where and how hard this hit decides the robot's push, spin and hit-stop.
            if (!c.collider.TryGetComponent(out RobotController robot)) return;
            if (robot.CanLoseGrip) robot.LoseGrip(Chain, Attribution.FromThrowable(Id, Depth), RobotImpact.FromCollision(c, body.position, body.mass));
            else if (robot.CanBeCaught) robot.Catch(Chain, Attribution.FromThrowable(Id, Depth), RobotImpact.FromCollision(c, body.position, body.mass));
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out GroundZone ground)) Remove(landed: true, ground.FallOutSeconds);
        }

        // fallOut: landed inside the picture (#144), it falls on out of it, out of play, before it's destroyed.
        private void Remove(bool landed, float fallOut = 0f)
        {
            if (_removed) return;
            _removed = true;
            Vector2 at = body.position, velocity = body.linearVelocity;
            _session.Bus.Publish(new ChainBodyLeft(Id, Chain, landed, at.x, at.y, velocity.x, velocity.y));
            circle.enabled = false;
            _session.Bus.Publish(new ThrowableRemoved(Id, Chain));
            Destroy(gameObject, fallOut);
        }
    }
}
