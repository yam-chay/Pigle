using Piglings.Definitions;
using Piglings.Events;
using Piglings.Rules;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// A climbing hold — and a peg socket. Its collider sits on the Holds layer, which only collides with RobotBall and
    /// Throwable, so it acts as a pin for falling balls, not for climbers.
    ///
    /// Every hit of a flying stone or a falling ball is reported to the Rules (NightSession.HitPeg), which decide what it
    /// does and publish the facts: a plain hold (no peg) adds the plain-peg score to the chain (M10.S, once per hold per
    /// stone / ball), a placed peg its effect.
    /// This does the physical half of what they decide: split the stone (Splitter), blow the climbing robots in range
    /// loose and push what's falling (Bomb), or flip the hitter's gravity (Gravity).
    /// Its socket number and session come from PegBoard.Bind (NightSession calls it in Awake) — no lookups.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Hold : MonoBehaviour
    {
        private NightSession _session;
        private int _socket = -1;

        public int Socket => _socket;
        /// <summary>The wall it is on (#149), and that floor's foot and height (world units). Set by TowerBuilder as it builds.</summary>
        public WallSliceDefinition Wall { get; private set; }
        public float FloorBottom { get; private set; }
        public float FloorHeight { get; private set; }

        public void SetWall(WallSliceDefinition wall, float floorBottom, float floorHeight)
        {
            Wall = wall; FloorBottom = floorBottom; FloorHeight = floorHeight;
        }

        public Collider2D Collider { get; private set; }

        public void Bind(NightSession session, int socket)
        {
            _session = session;
            _socket = socket;
            Collider = GetComponent<Collider2D>();
        }

        private void OnCollisionEnter2D(Collision2D c)
        {
            if (_session == null || _socket < 0) return;

            if (c.collider.TryGetComponent(out Throwable stone))
            {
                if (!stone.InFlight) return;
                var result = _session.HitPeg(_socket, PegHitter.Stone, stone.Id, stone.Chain, stone.transform.position.y);
                if (result.Outcome == PegOutcome.Split) SplitStone(stone, result.NewPieces);
                else if (result.Outcome == PegOutcome.Exploded) Explode(result, stone.Chain);
                else if (result.Outcome == PegOutcome.Flipped && GravityHere(out var gravity, out int level)) stone.FallUp(gravity, level);
                AnswerOfTheWall(result, stone.Chain);
            }
            else if (c.collider.TryGetComponent(out RobotController robot) && robot.State == RobotState.Falling)
            {
                var result = _session.HitPeg(_socket, PegHitter.Ball, robot.Id, robot.Chain, robot.transform.position.y);
                if (result.Outcome == PegOutcome.Exploded) Explode(result, robot.Chain);
                else if (result.Outcome == PegOutcome.Flipped && GravityHere(out var gravity, out int level)) robot.FallUp(gravity, level);
                AnswerOfTheWall(result, robot.Chain);
            }
        }

        // The physics half of a Bomb the Rules set off: a push to whatever is already falling or flying nearby; then every
        // climbing robot in the level's radius loses its grip — and falls as a normal ball (gravity is still the weapon) —
        // attributed to the explosion.
        private void Explode(PegHitResult result, ChainId chain)
        {
            var placed = _session.State.Sockets[_socket];
            var peg = _session.FindPeg(placed.PegId);
            if (peg == null) return;
            Vector2 centre = transform.position;
            float radius = peg.BombRadiusAt(placed.Level);

            float impulse = peg.ImpulseAt(placed.Level);
            // The push on what is already loose goes first: the victims below leave at once now (no Break hold, #83
            // round 2 option (d)), so they'd already be falling balls here and would get this impulse on top of their own push.
            if (impulse > 0f)
            {
                var loose = Physics2D.OverlapCircleAll(centre, radius, LayerMask.GetMask(PhysicsLayers.RobotBall, PhysicsLayers.Throwable));
                foreach (var hit in loose)
                {
                    var body = hit.attachedRigidbody;
                    if (body == null || body.bodyType != RigidbodyType2D.Dynamic) continue;
                    Vector2 away = body.position - centre;
                    // Strongest at the bomb, nothing at the edge; straight up if it sits exactly on the bomb.
                    float falloff = 1f - Mathf.Clamp01(away.magnitude / Mathf.Max(0.0001f, radius));
                    body.AddForce((away.sqrMagnitude > 1e-6f ? away.normalized : Vector2.up) * (impulse * falloff), ForceMode2D.Impulse);
                }
            }

            var climbing = Physics2D.OverlapCircleAll(centre, radius, LayerMask.GetMask(PhysicsLayers.RobotClimbing));
            foreach (var hit in climbing)
                if (hit.TryGetComponent(out RobotController robot) && robot.CanLoseGrip)
                {
                    // Thrown clear of the bomb (#83, #98): harder the closer it was, but even the edge gets its share, and bent
                    // upward so nobody just drops. Plus the robot's Knock Min Speed. Physics only: the attribution is unchanged.
                    Vector2 away = (Vector2)robot.transform.position - centre;
                    float falloff = KnockPush.BlastFalloff(away.magnitude / Mathf.Max(0.0001f, radius), peg.FlingEdgeShare);
                    // Exactly below the bomb: toward the middle of the wall, where there's room to fly.
                    KnockPush.BlastDirection(away.x, away.y, peg.FlingLift, -centre.x, out float dx, out float dy);
                    robot.LoseGrip(chain, Attribution.FromPeg(result.Explosion, result.VictimDepth),
                        RobotImpact.Blast(new Vector2(dx, dy), Mathf.Max(0f, impulse) * falloff));
                }
        }

        // The physics half of what the wall adds to its peg (#149).
        private void AnswerOfTheWall(PegHitResult result, ChainId chain)
        {
            if (Wall == null || result.Wall == WallEffect.None) return;
            if (result.Wall == WallEffect.Burns) { BurnFloor(result, chain); return; }
            // Bricks fall up with the body the peg just lifted; splinters just fly.
            GravityEffect up = null;
            int level = 1;
            if (result.Wall == WallEffect.BricksUp && !GravityHere(out up, out level)) return;
            for (int i = 0; i < result.WallPieces; i++) WallPiece.Launch(_session, this, Wall, i, chain, result.WallDepth, up, level);
        }

        // After Explode: whoever the blast itself reached is already falling. The rest of the floor lets go where it is: no push but the
        // robot's own Knock Min Speed, a little away from the bomb. They belong to the same explosion.
        private void BurnFloor(PegHitResult result, ChainId chain)
        {
            var middle = new Vector2(transform.position.x, FloorBottom + FloorHeight / 2f);
            foreach (var hit in Physics2D.OverlapBoxAll(middle, new Vector2(100f, FloorHeight), 0f, LayerMask.GetMask(PhysicsLayers.RobotClimbing)))
            {
                // By its centre: one that only touches the floor from below isn't on it yet.
                if (!hit.TryGetComponent(out RobotController robot) || !robot.CanLoseGrip) continue;
                float y = robot.transform.position.y;
                if (y < FloorBottom || y >= FloorBottom + FloorHeight) continue;
                float away = robot.transform.position.x < transform.position.x ? -1f : 1f;
                robot.LoseGrip(chain, Attribution.FromPeg(result.Explosion, result.VictimDepth), RobotImpact.Blast(new Vector2(away, 0.3f), 0f));
            }
        }

        // The gravity peg in this socket: its settings and level (the body flips itself, BodyLift).
        private bool GravityHere(out GravityEffect gravity, out int level)
        {
            var placed = _session.State.Sockets[_socket];
            gravity = _session.FindPeg(placed.PegId)?.Settings as GravityEffect;
            level = placed.Level;
            return gravity != null;
        }

        // The physics half of a split the Rules decided: the fan and the pieces' size come from the peg's definition.
        private void SplitStone(Throwable stone, int newPieces)
        {
            var placed = _session.State.Sockets[_socket];
            var peg = _session.FindPeg(placed.PegId);
            if (peg == null) return;
            stone.Split(newPieces, peg.FanAngleAt(placed.Level), peg.PieceScale, _socket);
        }
    }
}
