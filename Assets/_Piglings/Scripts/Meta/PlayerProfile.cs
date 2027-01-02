using System;
using System.Collections.Generic;
using System.Text;

namespace Piglings.Meta
{
    /// <summary>
    /// The player's progress across nights and app restarts — the save. Stores CAUSES only (what was done), never results
    /// (levels, unlocks): those are derived from the causes by rules, so a rule can change without breaking a save.
    /// Keyed by definition id ("stone", "wolfbot_basic"), which is why those ids must never be renamed.
    /// Written only by Progression (banking) and ProfileJson (loading).
    /// </summary>
    public sealed class PlayerProfile
    {
        /// <summary>The save format this build writes and reads. Bump it (and add a migration) when the format changes meaning.</summary>
        public const int CurrentVersion = 1;

        public readonly SortedDictionary<string, WeaponRecord> Weapons = new SortedDictionary<string, WeaponRecord>(StringComparer.Ordinal);
        public readonly SortedDictionary<string, RobotRecord> Robots = new SortedDictionary<string, RobotRecord>(StringComparer.Ordinal);
        public readonly SortedDictionary<string, PegRecord> Pegs = new SortedDictionary<string, PegRecord>(StringComparer.Ordinal);

        // The campaign (v2 scene). Night index: where the player is (navigation, not a result). Dawns: the cause behind
        // unlocks — how many times each night (by NightDefinition id) was won. Tower (R3): THE player's tower, bottom → top,
        // by slice id — one tower that carries over from night to night (a taller night adds slots on top; a shorter one
        // uses the bottom part and keeps the rest). A choice, like CurrentNight, not a result.
        public int CurrentNight;
        // The same night by its id (#135): nights can be added or reordered between two versions, and the player stays on theirs. Empty =
        // a save from before this, which only has the index (CampaignPlan.CurrentNight reads both).
        public string CurrentNightId = "";
        public readonly SortedDictionary<string, int> Dawns = new SortedDictionary<string, int>(StringComparer.Ordinal);
        public readonly List<string> Tower = new List<string>();

        // The peg types picked for the shelf (#107), by peg id. A choice, like Tower. Empty = never picked: ShelfPick.For gives
        // the default. Read it through CampaignPlan.ShelfFor, never raw.
        public readonly List<string> Shelf = new List<string>();

        // The weapon picked at the stone pile (#149), by its id. A choice, like Tower. Empty = the campaign's own.
        public string EquippedWeapon = "";

        // The unlocked peg types the player has seen in the peg picker (#107): the others carry the "new" mark. A cause, like
        // Dawns (which types are new is derived, CampaignPlan.NewPegs).
        public readonly List<string> SeenPegs = new List<string>();

        // Apples the player has seen come to the basket (#164): the ones won since then come down on the night map, once.
        public int SeenApples;

        // The oak (#164): the abilities hung, by id, in the order they were hung. A choice, like Tower; it may hold ids this build doesn't know.
        // Read it through OakTree.Hung, never raw. The apples aren't here: they are counted from Dawns.
        public readonly List<string> Oak = new List<string>();
        // Apples from the debug panel, on top of the earned ones. Saved in the debug section. The game never writes it.
        public int GiftApples;

        // The wolf's tree (#164). Read it through WolfTree, never raw.
        public readonly WolfTreeSave Wolf = new WolfTreeSave();

        // The little wooden tags (#162) are switched off, by the TIPS sign in the barn. A setting; a new save starts with them on.
        public bool TipsOff;

        // How loud the whole game and its music are (#182), 0..100. Settings; a new save starts with both full, which is the mix as it was made.
        public int SoundLevel = 100, MusicLevel = 100;

        // Fast Retry only (#182): where the night's music was when the scene was left, so it goes on from there. One-shot, like StartInNight.
        public int MusicPass, MusicMilliseconds;

        // What the player has done himself, so its tag doesn't come any more (#181): ids from Ways. Read it through Ways.Knows.
        public readonly SortedSet<string> Learned = new SortedSet<string>(StringComparer.Ordinal);

        // The onboarding (#190). Begun = this save has had its start (Lessons.Begin): false in a save from before it, and in a brand new one.
        // Again = the player asked to learn it all once more, so nothing is inferred from old nights. Read both through Lessons.
        public bool LessonsBegun, LessonsAgain;
        // What a save from before #190 already had, and the new order gives later: slices by id, and the shelf's last place.
        public readonly SortedSet<string> KeptSlices = new SortedSet<string>(StringComparer.Ordinal);
        public bool KeptShelfPlace;

        // Fast Retry (M10.E): the next scene load starts straight in the night — no barn room. Navigation like CurrentNight,
        // one-shot: the scene that reads it clears it (and saves) as it boots.
        public bool StartInNight;

        // Where this save came from (M11.T3), for the balance log: "" = normal flow; set by the debug panel ("scenario X",
        // "debug edit"). A label, not a cause — nothing in the game reads it. A new save (reset) starts as normal flow.
        public string Origin = "";

        // The all-time records (M10.E). Results, not causes — the exception to the rule above: they can't be derived from
        // anything saved (no per-night history is kept). A scoring retune doesn't rewrite them.
        public readonly NightRecords Records = new NightRecords();

        // How each night went the last time it was played, by NightDefinition id (#154): the summary compares with it. A result like the records:
        // nothing else saved can give it. Missing = never played since this was added.
        public readonly SortedDictionary<string, LastNight> LastNights = new SortedDictionary<string, LastNight>(StringComparer.Ordinal);

        /// <summary>Robots knocked off the wall over every banked night, all types together (the post-run's all-time total).</summary>
        public int TotalDropped()
        {
            long sum = 0;
            foreach (var r in Robots) sum += r.Value.Dropped;
            return sum > int.MaxValue ? int.MaxValue : (int)sum;
        }

        /// <summary>
        /// Something worth continuing (the title screen: Continue + Reset save instead of Play): a banked night or a choice
        /// made. A tower picked or a night moved to counts too — resetting them is still a loss the player should confirm.
        /// </summary>
        public bool HasProgress =>
            Weapons.Count > 0 || Robots.Count > 0 || Pegs.Count > 0 || CurrentNight > 0 || Dawns.Count > 0 || Tower.Count > 0 ||
            Shelf.Count > 0 || Oak.Count > 0 || !string.IsNullOrEmpty(EquippedWeapon) ||
            Records.Any;

        /// <summary>How many times this night was won (reached dawn). 0 = never.</summary>
        public int DawnsOn(string nightId) => nightId != null && Dawns.TryGetValue(nightId, out int n) ? n : 0;

        /// <summary>Total robots this weapon knocked loose itself, over every banked night. 0 for a weapon never used.</summary>
        public int DirectHits(string weaponId) =>
            weaponId != null && Weapons.TryGetValue(weaponId, out var w) ? w.DirectHits : 0;

        public WeaponRecord Weapon(string weaponId)
        {
            if (!Weapons.TryGetValue(weaponId, out var w)) Weapons[weaponId] = w = new WeaponRecord();
            return w;
        }

        public RobotRecord Robot(string robotType)
        {
            if (!Robots.TryGetValue(robotType, out var r)) Robots[robotType] = r = new RobotRecord();
            return r;
        }

        public PegRecord Peg(string pegId)
        {
            if (!Pegs.TryGetValue(pegId, out var p)) Pegs[pegId] = p = new PegRecord();
            return p;
        }

        /// <summary>One line for the save/load log: "stone 137 hits · wolfbot_basic 412 ball knocks / 300 knocked by a ball".</summary>
        public string Describe()
        {
            var parts = new List<string>();
            foreach (var w in Weapons) parts.Add($"{w.Key} {w.Value.DirectHits} hits");
            foreach (var r in Robots) parts.Add($"{r.Key} {r.Value.BallKnocks} ball knocks / {r.Value.KnockedByBall} knocked by a ball / {r.Value.Dropped} dropped ({r.Value.Swept} swept)");
            foreach (var p in Pegs) parts.Add($"{p.Key} {p.Value.Knocks} knocks, triggers [{string.Join(", ", p.Value.Triggers)}]");
            if (CurrentNight > 0 || Dawns.Count > 0)
            {
                var dawns = new List<string>();
                foreach (var d in Dawns) dawns.Add($"{d.Key}×{d.Value}");
                parts.Add($"campaign night {CurrentNight + 1}, dawns {(dawns.Count == 0 ? "none" : string.Join(" ", dawns))}");
            }
            if (Shelf.Count > 0) parts.Add($"shelf {string.Join(" ", Shelf)}");
            if (Oak.Count > 0) parts.Add($"oak {string.Join(" ", Oak)}");
            if (!string.IsNullOrEmpty(Origin)) parts.Add($"origin: {Origin}");
            if (Records.Any) parts.Add($"records: throw {Records.BestThrow}, chain {Records.LongestChain} wolves, depth {Records.DeepestChain}, night {Records.BestNightScore}");
            return parts.Count == 0 ? "empty (no banked nights)" : string.Join(" · ", parts);
        }
    }

    /// <summary>One weapon's saved use.</summary>
    public sealed class WeaponRecord
    {
        public int DirectHits;   // robots this weapon knocked loose itself (not through a ball)
    }

    /// <summary>One peg type's saved stats. Recorded for later (peg mastery?); nothing reads them yet.</summary>
    public sealed class PegRecord
    {
        public int Knocks;   // robots this peg type knocked loose itself (a Bomb's explosion), whatever set it off

        // Times its effect fired, per merged level (index 0 = level 1). Peg mastery = these weighted by level (PegProgression),
        // derived, so the weights can be retuned.
        public readonly List<int> Triggers = new List<int>();

        public int TriggersAt(int level) => level >= 1 && level <= Triggers.Count ? Triggers[level - 1] : 0;
    }

    /// <summary>What the wolf's tree saves (#164). The falls themselves are RobotRecord's; no level is saved.</summary>
    public sealed class WolfTreeSave
    {
        /// <summary>This save has had its start (WolfTree.Begin). False = from before the tree, or brand new.</summary>
        public bool Begun;
        /// <summary>Kind → falls that don't count for the tree: most of the ones from before there was one.</summary>
        public readonly SortedDictionary<string, int> Before = new SortedDictionary<string, int>(StringComparer.Ordinal);
        /// <summary>Night id → who was invited to it. A choice; it may hold what isn't allowed any more.</summary>
        public readonly SortedDictionary<string, List<string>> Guests = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
    }

    /// <summary>One robot type's saved ball stats. What was knocked off in play is what the wolf's tree grows from (#164).</summary>
    public sealed class RobotRecord
    {
        public int BallKnocks;      // robots this type's ball knocked loose
        public int KnockedByBall;   // times this type was knocked loose by a ball
        public int Dropped;         // robots of this type knocked off the wall, whatever did it (the sweep too) — M10.E
        public int Swept;           // the part of Dropped the end-of-night sweep took

        /// <summary>Knocked loose by play (a stone, a ball, a bomb): Dropped without the sweep's share.</summary>
        public int KnockedInPlay => Dropped > Swept ? Dropped - Swept : 0;
    }

    /// <summary>How one night ended the last time it was played (#154). Written only by Progression.RecordLastNight.</summary>
    public sealed class LastNight
    {
        public bool Won;
        public int StonesLeft;       // on the pile at the end
        public int Hour;             // the hour it ended in
        public readonly List<int> Stones = new List<int>();   // what each hour cost, thrown and stolen together; index 0 = hour 1
    }

    /// <summary>The all-time records (M10.E): the best of every banked night. Written only by Progression.RecordNight.</summary>
    public sealed class NightRecords
    {
        public int BestThrow;        // the most points one throw (a closed chain) scored
        public int LongestChain;     // the most robots one throw dropped
        public int DeepestChain;     // the deepest depth one chain reached
        public int BestNightScore;   // the highest score a night ended with (the live score: dawn with its sweep)
        public int MostWolves;       // the most wolves one night dropped (any cause, the sweep too — the post-run's "+N")

        public bool Any => BestThrow > 0 || LongestChain > 0 || DeepestChain > 0 || BestNightScore > 0 || MostWolves > 0;

        public NightRecords Copy() => new NightRecords
        {
            BestThrow = BestThrow, LongestChain = LongestChain, DeepestChain = DeepestChain, BestNightScore = BestNightScore,
            MostWolves = MostWolves,
        };
    }
}
