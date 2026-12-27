using System;
using System.Collections.Generic;

namespace Piglings.Meta
{
    /// <summary>One level of a kind on the wolf's tree: the falls it takes, and the two lines the player reads.</summary>
    public sealed class WolfLevel
    {
        /// <summary>Falls of this kind, from the first. Level 1 is 0.</summary>
        public int Falls { get; }
        public string KnockHimOff { get; }
        public string LetHimClimb { get; }

        public WolfLevel(int falls, string knockHimOff = null, string letHimClimb = null)
        {
            Falls = Math.Max(0, falls); KnockHimOff = knockHimOff ?? ""; LetHimClimb = letHimClimb ?? "";
        }
    }

    /// <summary>One kind of wolfbot on the wolf's tree. What its levels do in play isn't here: the tree's rules never need it.</summary>
    public sealed class WolfKind
    {
        public string Id { get; }            // the RobotDefinition's id, the save's key
        public string Name { get; }
        /// <summary>Where he sits on the tower, for the screen: "hand", "side", "head", "inside".</summary>
        public string Place { get; }
        /// <summary>How he climbs, in one line.</summary>
        public string Climbs { get; }
        /// <summary>The first night he leads (0 = the first): there the player meets him. Under 0 = none.</summary>
        public int MetOnNight { get; }
        /// <summary>At least one. Index 0 = level 1.</summary>
        public IReadOnlyList<WolfLevel> Levels { get; }

        public WolfKind(string id, string name, string place, string climbs, int metOnNight, IReadOnlyList<WolfLevel> levels)
        {
            Id = id ?? ""; Name = string.IsNullOrEmpty(name) ? Id : name; Place = place ?? ""; Climbs = climbs ?? ""; MetOnNight = metOnNight;
            Levels = levels != null && levels.Count > 0 ? levels : new[] { new WolfLevel(0) };
        }

        /// <summary>The level these falls have reached, 1 and up. A level asks for all the ones before it too.</summary>
        public int LevelAt(int falls)
        {
            int level = 1;
            while (level < Levels.Count && falls >= Levels[level].Falls) level++;
            return level;
        }
    }

    /// <summary>Why a kind can't be invited. None = it can. Full: he can, in somebody's place (Invite with instead).</summary>
    public enum InviteRefusal { None, Unknown, NotMet, NightIsOn, NotAnInviteNight, LeadsTonight, AlreadyInvited, Full }

    /// <summary>
    /// The wolf's tree as plain data (#164) and its rules: which level a number of falls is, and who may stand in the tyre. Knows no kind by
    /// name, so a new one is new data only. Stateless.
    /// </summary>
    public sealed class WolfTreePlan
    {
        private readonly List<WolfKind> _kinds = new List<WolfKind>();
        private readonly HashSet<string> _inviteNights = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>In the order they are met.</summary>
        public IReadOnlyList<WolfKind> Kinds => _kinds;
        /// <summary>How many guests may be invited to one night.</summary>
        public int Places { get; }
        /// <summary>How much of the way to level 2 the falls from before there was a tree may give, 0 to 1.</summary>
        public float HeadStart { get; }

        /// <summary>Kinds with no id or a repeated one are left out.</summary>
        public WolfTreePlan(IEnumerable<WolfKind> kinds = null, IEnumerable<string> inviteNights = null, int places = 1, float headStart = 0.5f)
        {
            if (kinds != null) foreach (var k in kinds) if (k != null && k.Id.Length > 0 && Find(k.Id) == null) _kinds.Add(k);
            if (inviteNights != null) foreach (var id in inviteNights) if (!string.IsNullOrEmpty(id)) _inviteNights.Add(id);
            Places = Math.Max(0, places);
            HeadStart = Math.Max(0f, Math.Min(1f, headStart));
        }

        public WolfKind Find(string id) { foreach (var k in _kinds) if (k.Id == id) return k; return null; }
        public bool IsInviteNight(string nightId) => nightId != null && _inviteNights.Contains(nightId);

        /// <summary>
        /// What a save from before the tree starts with. Its falls count up to HeadStart of the way to level 2 and no further, so whoever has
        /// thousands of them meets every new level in play, one kind at a time, and never finds three changed wolfbots on the wall at once.
        /// </summary>
        public int FallsToStartWith(string id, int fallsBefore)
        {
            var kind = Find(id);
            if (kind == null || kind.Levels.Count < 2) return 0;
            return Math.Max(0, Math.Min(fallsBefore, Math.Min((int)(kind.Levels[1].Falls * HeadStart), kind.Levels[1].Falls - 1)));
        }

        /// <summary>What is wrong with the data, in words. Empty = nothing.</summary>
        public List<string> Problems()
        {
            var wrong = new List<string>();
            foreach (var k in _kinds)
            {
                if (k.Levels[0].Falls != 0) wrong.Add($"{k.Id}: level 1 must start at 0 falls");
                for (int i = 1; i < k.Levels.Count; i++)
                    if (k.Levels[i].Falls <= k.Levels[i - 1].Falls) wrong.Add($"{k.Id}: level {i + 1} needs more falls than level {i}");
            }
            return wrong;
        }
    }
}
