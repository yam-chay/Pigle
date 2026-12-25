using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// The global scoring formula and the warning line's bonus, and nothing else (the tuning refactor, R2): a chain's SCORE × MULT × the hour multiplier,
    /// with MULT growing by depth. What things are worth lives on the things — a robot's value on its RobotDefinition, a
    /// plain hold's on Peg_Plain, the stone's base per evolution on the Throwable — and the hour multipliers on each
    /// NightDefinition, next to the score targets they're balanced against. Depth stays here: it's a property of the chain,
    /// not of one robot.
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Scoring Definition", fileName = "Scoring_")]
    public sealed class ScoringDefinition : ScriptableObject
    {
        [Tooltip("MULT: added each time a chain reaches a NEW depth (1, 2, 3…) — once per level, never per robot, so going wide " +
                 "doesn't add mult. Chains start at ×1.")]
        [SerializeField, Min(0f)] private float multPerNewDepth = 1f;

        // On the line, not on the robot: it's the price of the risk, the same for every robot type.
        [Header("A wolfbot knocked off past the warning line (#143)")]
        [Tooltip("Off: no bonus and no mark on the wolfbot.")]
        [SerializeField] private bool lineBonusOn = true;
        [Tooltip("Added to the chain's SCORE (so its mult and hour multiply it) for a wolfbot that has just touched the line. A plain one is worth 10.")]
        [SerializeField, Min(0)] private int lineBonusAtLine = 10;
        [Tooltip("The same just before it breaches. In between it rises evenly with the climb, so the one that waited longest pays most.")]
        [SerializeField, Min(0)] private int lineBonusAtRoof = 30;

        public int LineBonusAtLine => lineBonusOn ? lineBonusAtLine : 0;
        public int LineBonusAtRoof => lineBonusOn ? lineBonusAtRoof : 0;

        public float MultPerNewDepth => multPerNewDepth;
    }
}