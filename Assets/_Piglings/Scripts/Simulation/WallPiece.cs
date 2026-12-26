using Piglings.Definitions;
using Piglings.Events;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// A splinter (wood + needle) or a brick (brick wall + gravity peg) in the air (#149). It flies on the stones' layer, so it bounces off
    /// holds and knocks climbing wolfbots loose in the chain that made it, but a hold only reports stones and wolfbots: it never sets off a
    /// peg. A brick first falls up with the body the peg lifted, until the golden line, then comes down on everyone.
    /// Made by the Hold; its numbers and look are the wall's (WallSliceDefinition).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class WallPiece : MonoBehaviour
    {
        private NightSession _session;
        private Rigidbody2D _body;
        private CircleCollider2D _circle;
        private BodyLift _lift;
        private GameId _id;
        private ChainId _chain;
        private int _depth;
        private float _life;
        private bool _removed;
        private Sprite _block;   // the plain block made for this piece: destroyed with it

        public static void Launch(NightSession session, Hold hold, WallSliceDefinition wall, int index, ChainId chain, int depth, GravityEffect up, int level)
        {
            var go = new GameObject($"Wall piece ({wall.Id})", typeof(Rigidbody2D), typeof(CircleCollider2D));
            go.layer = LayerMask.NameToLayer(PhysicsLayers.Throwable);
            go.transform.position = hold.transform.position + new Vector3(0f, 0.1f, 0f);   // clear of the peg it comes out of
            go.AddComponent<WallPiece>().Begin(session, hold, wall, index, chain, depth, up, level);
        }

        private void Begin(NightSession session, Hold hold, WallSliceDefinition wall, int index, ChainId chain, int depth, GravityEffect up, int level)
        {
            _session = session;
            _chain = chain;
            _depth = depth;
            _life = wall.PieceSeconds;
            _id = session.Ids.Next();
            _body = GetComponent<Rigidbody2D>();
            _circle = GetComponent<CircleCollider2D>();
            _circle.radius = wall.PieceRadius;
            _body.mass = wall.PieceMass;
            // It leaves from inside the peg's reach: without this the first step would throw it off at random.
            if (hold.Collider != null) Physics2D.IgnoreCollision(_circle, hold.Collider);
            // Left and right by turns; every pair after the first a little wider.
            float side = index % 2 == 0 ? -1f : 1f;
            _body.linearVelocity = new Vector2(side * wall.PieceSpeed.x * (1f + 0.2f * (index / 2)), wall.PieceSpeed.y);
            _body.angularVelocity = -side * 360f;
            _lift = new BodyLift(_body);
            if (up != null) _lift.Start(up, level);
            Look(wall, hold);
            session.Bus.Publish(new WallPieceLaunched(chain, _id, hold.Socket));
        }

        private void Look(WallSliceDefinition wall, Hold hold)
        {
            var look = new GameObject("Look").AddComponent<SpriteRenderer>();
            look.transform.SetParent(transform, worldPositionStays: false);
            float across = 2f * wall.PieceRadius;
            if (wall.PieceSprite != null)
            {
                look.sprite = wall.PieceSprite;
                look.transform.localScale = Vector3.one * (across / Mathf.Max(0.0001f, wall.PieceSprite.bounds.size.x));
            }
            else
            {
                var white = Texture2D.whiteTexture;
                _block = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), new Vector2(0.5f, 0.5f), white.width);
                look.sprite = _block;
                look.color = wall.PieceColour;
                look.transform.localScale = new Vector3(across * wall.PieceShape.x, across * wall.PieceShape.y, 1f);
            }
            var beside = hold.GetComponentInChildren<SpriteRenderer>();
            if (beside == null) return;
            look.sharedMaterial = beside.sharedMaterial;   // lit like the wall it came out of
            look.sortingLayerID = beside.sortingLayerID;
            look.sortingOrder = beside.sortingOrder + 5;
        }

        private void FixedUpdate()
        {
            // Neither a stone nor a wolfbot, but nothing else asks: the Rules only forget an id they never knew.
            if (!_removed) _lift.Step(_session, PegHitter.Ball, _id, _chain);
        }

        private void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f) Remove(landed: false);
        }

        private void OnCollisionEnter2D(Collision2D c)
        {
            if (_removed) return;
            if (c.collider.TryGetComponent(out RobotController robot) && robot.CanLoseGrip)
                robot.LoseGrip(_chain, Attribution.FromPeg(_id, _depth), RobotImpact.FromCollision(c, _body.position, _body.mass));
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out GroundZone ground)) Remove(landed: true, ground.FallOutSeconds);
        }

        private void Remove(bool landed, float fallOut = 0f)
        {
            if (_removed) return;
            _removed = true;
            Vector2 at = _body.position, velocity = _body.linearVelocity;
            _circle.enabled = false;
            _session.Bus.Publish(new ChainBodyLeft(_id, _chain, landed, at.x, at.y, velocity.x, velocity.y));
            _session.Bus.Publish(new WallPieceRemoved(_chain, _id));
            Destroy(gameObject, fallOut);
        }

        private void OnDestroy() { if (_block != null) Destroy(_block); }
    }
}
