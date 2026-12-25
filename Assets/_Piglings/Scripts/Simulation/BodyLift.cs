using Piglings.Definitions;
using Piglings.Events;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// The physics half of a gravity peg, shared by stones and falling balls: flips the body's gravity and puts it back when
    /// GravityLift says the trip is over. Plain class owned by the body's own component, which steps it in FixedUpdate.
    /// Only the gravity scale changes: the body keeps its speed, so it slows, turns and falls up the way it would fall down.
    /// </summary>
    public sealed class BodyLift
    {
        private readonly Rigidbody2D _body;
        private readonly GravityLift _lift = new GravityLift();
        private float _normalScale;

        public BodyLift(Rigidbody2D body) { _body = body; }

        public bool IsActive => _lift.IsActive;

        public void Start(GravityEffect peg, int level)
        {
            // Already going up (the Rules refuse this, so it can't come from a peg): the scale now isn't the normal one.
            if (!_lift.IsActive) _normalScale = _body.gravityScale;
            _body.gravityScale = GravityLift.FlippedScale(_normalScale, peg.StrengthAt(level));
            _lift.Start(peg.maxSeconds, peg.stuckSeconds, peg.stuckSpeed);
        }

        /// <summary>A Splitter's piece: it leaves with whatever gravity its stone has now.</summary>
        public void ContinueFrom(BodyLift stone)
        {
            _normalScale = stone._normalScale;
            _lift.ContinueFrom(stone._lift);
            _body.gravityScale = stone._body.gravityScale;
        }

        /// <summary>Call every FixedUpdate. The Rules hear about the end (GravityRestored), so another gravity peg can lift it again.</summary>
        public void Step(NightSession session, PegHitter kind, GameId id, ChainId chain)
        {
            if (!_lift.Step(Time.fixedDeltaTime, _body.position.y, session.GoldenLineY, _body.linearVelocity.magnitude, out var reason)) return;
            _body.gravityScale = _normalScale;
            session.Bus.Publish(new GravityRestored(kind, id, chain, reason));
        }
    }
}
