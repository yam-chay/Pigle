using Piglings.Definitions;
using Piglings.Events;
using Piglings.Rules;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// A splinter or a brick a wall threw (#149). It knocks climbing wolfbots loose, credited to the peg that threw it, and bounces
    /// on the holds without setting off any peg or scoring on them (a Hold only knows stones and balls). Its chain waits for it,
    /// so it always ends: on the ground, after Piece Seconds, or when it lies still.
    /// Made in code from the wall's own picture: no prefab to wire.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class WallPiece : MonoBehaviour
    {
        private const float StillSpeed = 0.1f, StillSeconds = 1f;   // as a resting ball: it must not hold the chain open

        private readonly GravityLift _lift = new GravityLift();
        private NightSession _session;
        private Rigidbody2D _body;
        private CircleCollider2D _circle;
        private Sprite _cut;          // made here, so destroyed here
        private WallAnswer _answer;
        private GameId _id;
        private ChainId _chain;
        private float _life, _still;
        private bool _removed;

        /// <param name="gravity">Not null: it goes up to the golden line first, the way that peg lifts everything else.</param>
        /// <param name="ignore">What set the peg off is still touching it: the piece starts clear of it.</param>
        public static void Launch(NightSession session, WallSliceDefinition wall, WallAnswer answer, ChainId chain, Vector2 at, Vector2 velocity,
                                  GravityEffect gravity, int level, Collider2D ignore)
        {
            var go = new GameObject("Wall piece") { layer = LayerMask.NameToLayer(PhysicsLayers.Throwable) };
            go.transform.position = at;
            go.AddComponent<WallPiece>().Begin(session, wall, answer, chain, velocity, gravity, level, ignore);
        }

        private void Begin(NightSession session, WallSliceDefinition wall, WallAnswer answer, ChainId chain, Vector2 velocity,
                           GravityEffect gravity, int level, Collider2D ignore)
        {
            var combo = wall.Combo;
            _session = session; _answer = answer; _chain = chain; _life = combo.pieceSeconds;
            _body = GetComponent<Rigidbody2D>();       // both added by RequireComponent
            _circle = GetComponent<CircleCollider2D>();
            _circle.radius = combo.pieceRadius;
            if (ignore != null) Physics2D.IgnoreCollision(_circle, ignore);
            _body.mass = combo.pieceMass;
            _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;   // small and quick, like a stone
            _body.linearVelocity = velocity;
            _body.angularVelocity = velocity.x < 0f ? 500f : -500f;
            if (gravity != null)
            {
                _body.gravityScale = GravityLift.FlippedScale(_body.gravityScale, gravity.StrengthAt(level));
                _lift.Start(gravity.maxSeconds, gravity.stuckSeconds, gravity.stuckSpeed);
            }
            Draw(wall, combo);
            _id = session.Ids.Next();
            session.Bus.Publish(new WallPieceLaunched(chain, _id));
        }

        // A piece of the wall's own picture, on the stones' sorting layer, so the night's actors light keeps it readable.
        private void Draw(WallSliceDefinition wall, WallCombo combo)
        {
            var from = wall.Sprite;
            if (from == null || from.packed) return;
            var cut = new Rect(from.rect.x + combo.pieceCut.x * from.rect.width, from.rect.y + combo.pieceCut.y * from.rect.height,
                               combo.pieceCut.width * from.rect.width, combo.pieceCut.height * from.rect.height);
            if (cut.width < 1f || cut.height < 1f || cut.xMax > from.texture.width || cut.yMax > from.texture.height) return;
            _cut = Sprite.Create(from.texture, cut, new Vector2(0.5f, 0.5f), cut.width / combo.pieceWidth, 0, SpriteMeshType.FullRect);
            var look = gameObject.AddComponent<SpriteRenderer>();
            look.sprite = _cut;
            look.sortingLayerName = "Pig";
            look.sortingOrder = 54;   // just under the stones (55), over the wolfbots (50)
        }

        private void FixedUpdate()
        {
            if (_removed || !_lift.IsActive) return;
            if (_lift.Step(Time.fixedDeltaTime, _body.position.y, _session.GoldenLineY, _body.linearVelocity.magnitude, out _))
                _body.gravityScale = 1f;   // a new body's own
        }

        private void Update()
        {
            if (_removed) return;
            _life -= Time.deltaTime;
            bool still = !_lift.IsActive && _body.linearVelocity.sqrMagnitude < StillSpeed * StillSpeed;
            _still = still ? _still + Time.deltaTime : 0f;
            if (_life <= 0f || _still >= StillSeconds) Remove(0f);
        }

        private void OnCollisionEnter2D(Collision2D c)
        {
            if (_removed) return;
            if (c.collider.TryGetComponent(out RobotController robot) && robot.CanLoseGrip)
                robot.LoseGrip(_chain, Attribution.FromPeg(_answer.Source, _answer.VictimDepth), RobotImpact.FromCollision(c, _body.position, _body.mass));
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out GroundZone ground)) Remove(ground.FallOutSeconds);
        }

        // Landed: it falls on out of the picture, out of play, like a stone (#144).
        private void Remove(float fallOut)
        {
            if (_removed) return;
            _removed = true;
            _circle.enabled = false;
            _session.Bus.Publish(new WallPieceRemoved(_chain, _id));
            Destroy(gameObject, fallOut);
        }

        private void OnDestroy() { if (_cut != null) Destroy(_cut); }
    }
}
