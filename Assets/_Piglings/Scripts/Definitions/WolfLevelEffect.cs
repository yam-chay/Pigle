using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// What one level of a kind on the wolf's tree changes (#164), with ONLY that kind's numbers: one class per kind, held by the
    /// WolfTreeDefinition through [SerializeReference], like a peg's effect. None = nothing changes: he is as his RobotDefinition says. So
    /// everything here is "× his own" or "on top of it", and his own numbers stay in one place. A level says all it does, not what it adds to the
    /// one before. The numbers here change nothing; the starting ones are in WolfTreeTool. WolfKindPowers (Simulation) turns them into
    /// KindPowers: a new kind is a class here, a line there, and its hook in play. Plain [Serializable] types, so they share this file.
    /// </summary>
    [System.Serializable]
    public abstract class WolfLevelEffect { }

    /// <summary>The plain WOLFBOT.</summary>
    [System.Serializable]
    public sealed class PlainWolfLevel : WolfLevelEffect
    {
        [Header("Let him climb")]
        [Tooltip("× his climb speed.")]
        [Range(1f, 2f)] public float climb = 1f;
        [Header("Knock him off")]
        [Tooltip("How much of its speed his ball keeps when it knocks another one off. 0 = it bounces off, as always. 1 = right through.")]
        [Range(0f, 1f)] public float goesThrough;
        [Tooltip("× his ball's mass: how hard it pushes.")]
        [Range(1f, 5f)] public float mass = 1f;
        [Tooltip("× his ball's size, and the drawing with it.")]
        [Range(1f, 1.5f)] public float size = 1f;
    }

    /// <summary>SPRINGS.</summary>
    [System.Serializable]
    public sealed class JumperWolfLevel : WolfLevelEffect
    {
        [Header("Let him climb")]
        [Tooltip("× how long a leap lasts, and so how far it goes.")]
        [Range(1f, 3f)] public float leap = 1f;
        [Tooltip("× how long he climbs slowly between two leaps.")]
        [Range(0.2f, 1f)] public float wait = 1f;
        [Header("Knock him off")]
        [Tooltip("His ball's bounciness. 0 = its own (0.3).")]
        [Range(0f, 1f)] public float bounce;
        [Tooltip("He springs up with this speed first (units a second; 5 is about 1.3 up, a floor is 1.6).")]
        [Min(0f)] public float hopUp;
    }

    /// <summary>DODGER.</summary>
    [System.Serializable]
    public sealed class DodgerWolfLevel : WolfLevelEffect
    {
        [Header("Let him climb")]
        [Tooltip("× how long he is off balance after a leap.")]
        [Range(0.1f, 1f)] public float offBalance = 1f;
        [Tooltip("Leaps before he is off balance.")]
        [Range(1, 4)] public int leaps = 1;
        [Header("Knock him off")]
        [Tooltip("He swings off to the side he leans to, this much faster (units a second).")]
        [Min(0f)] public float swing;
    }

    /// <summary>PLUNGERS.</summary>
    [System.Serializable]
    public sealed class PlungerWolfLevel : WolfLevelEffect
    {
        [Header("Let him climb")]
        [Tooltip("× how far he slips when a hit takes one hand off.")]
        [Range(0f, 1f)] public float slip = 1f;
        [Tooltip("Hits he takes. A blast always takes him at once.")]
        [Range(1, 4)] public int hits = 2;
        [Header("Knock him off")]
        [Tooltip("He leaves a peg of this level (Wolf Tree ▸ Leaves Peg) on the nearest empty hold, until the next hour. 0 = none.")]
        [Range(0, 3)] public int pegLevel;
        [Tooltip("At most this many of them on the wall. With so many up, nobody leaves another until the next hour.")]
        [Range(1, 6)] public int pegsAtMost = 1;
    }

    /// <summary>PATHFINDER.</summary>
    [System.Serializable]
    public sealed class PathfinderWolfLevel : WolfLevelEffect
    {
        [Header("Let him climb")]
        [Tooltip("× his climb speed over the whole way: he rests that much less.")]
        [Range(1f, 2f)] public float climb = 1f;
        [Tooltip("× the least he rests under a hold. He always shows his way at least 0.1 s before he runs.")]
        [Range(0.2f, 1f)] public float rest = 1f;
        [Header("Knock him off")]
        [Tooltip("He falls into this many of the special pegs under him, one after the other.")]
        [Range(0, 5)] public int pegsHeHits;
    }
}
