using Piglings.Definitions;
using Piglings.Events;
using Piglings.Rules;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// The physics half of what a wall adds to its partner peg (#149); the Rules decided it (PegEffects, WallAnswer).
    /// Burn: every wolfbot climbing on that floor loses its grip, credited to the bomb's explosion like the ones in its radius.
    /// ThrowPieces: splinters or bricks leave the peg (WallPiece). Stateless: the Hold that was hit calls it.
    /// </summary>
    public static class WallAnswers
    {
        public static void Act(NightSession session, Hold hold, WallAnswer answer, ChainId chain, Collider2D hitter)
        {
            if (answer.Reaction == WallReaction.None || hold.Wall == null) return;
            if (answer.Reaction == WallReaction.Burn) Burn(session, hold, answer, chain);
            else if (answer.Reaction == WallReaction.ThrowPieces) Throw(session, hold, answer, chain, hitter);
        }

        // Called after the bomb's own blast: whoever was in its radius is already falling, and this takes the rest of the floor.
        private static void Burn(NightSession session, Hold hold, WallAnswer answer, ChainId chain)
        {
            var tower = session.Tower;
            if (tower == null) return;
            var combo = hold.Wall.Combo;
            float bottom = tower.SliceBottom(hold.Floor), top = bottom + tower.SliceHeight;
            float half = tower.Width.Wall / 2f, reach = combo.burnReach * tower.Width.Wall;   // from the bomb: 1 gets to both ends from anywhere
            float fromX = hold.transform.position.x;
            var found = Physics2D.OverlapAreaAll(new Vector2(tower.CentreX - half, bottom), new Vector2(tower.CentreX + half, top),
                                                 LayerMask.GetMask(PhysicsLayers.RobotClimbing));
            foreach (var hit in found)
            {
                if (!hit.TryGetComponent(out RobotController robot) || !robot.CanLoseGrip) continue;
                Vector2 at = robot.transform.position;
                // Its middle decides which floor it is on, so nobody burns on two floors.
                if (at.y < bottom || at.y >= top || Mathf.Abs(at.x - fromX) > reach) continue;
                var away = new Vector2(at.x < fromX ? -0.6f : 0.6f, 0.8f);
                robot.LoseGrip(chain, Attribution.FromPeg(answer.Source, answer.VictimDepth), RobotImpact.Blast(away, combo.burnPush));
            }
        }

        private static void Throw(NightSession session, Hold hold, WallAnswer answer, ChainId chain, Collider2D hitter)
        {
            var combo = hold.Wall.Combo;
            GravityEffect gravity = null;
            int level = 1;
            if (combo.piecesRise) hold.GravityHere(out gravity, out level);
            Vector2 centre = hold.transform.position;
            float clear = (hold.Collider != null ? hold.Collider.bounds.extents.x : 0.07f) + combo.pieceRadius + 0.02f;
            float middle = session.Tower != null ? session.Tower.CentreX : 0f;
            float first = centre.x > middle ? -1f : 1f;
            for (int i = 0; i < answer.Pieces; i++)
            {
                float side = i % 2 == 0 ? first : -first;
                float angle = Mathf.Min(90f, combo.pieceAngle + 15f * (i / 2)) * Mathf.Deg2Rad;   // the second pair flies a little steeper
                var direction = new Vector2(side * Mathf.Cos(angle), Mathf.Sin(angle));
                WallPiece.Launch(session, hold.Wall, answer, chain, centre + direction * clear, direction * combo.pieceSpeed, gravity, level, hitter);
            }
        }
    }
}
