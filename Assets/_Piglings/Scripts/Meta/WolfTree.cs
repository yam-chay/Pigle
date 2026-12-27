using System;
using System.Collections.Generic;

namespace Piglings.Meta
{
    /// <summary>What the tree must know of tonight.</summary>
    public readonly struct WolfTonight
    {
        public readonly string NightId, Leader; public readonly int NightIndex;
        public WolfTonight(string nightId, int nightIndex, string leader) { NightId = nightId; NightIndex = nightIndex; Leader = leader; }
    }

    /// <summary>
    /// The wolf's tree (#164): the one thing a screen needs. Who is on it, how far each kind is, who leads tonight and who is in the tyre; Invite and
    /// SendHome change it, save it and raise Changed. NightSession.WolfTree; never null (an empty tree when the campaign has none).
    ///
    /// Only causes are saved. The falls are the ones the save already counts for each kind (knocked off in play; what the night's end sweeps down
    /// doesn't count), less the ones that don't count for the tree (WolfTreeSave.Before). Levels are never saved. The invitations are a choice,
    /// kept for each night, and never trusted: Invited is always the legal part of them.
    /// </summary>
    public sealed class WolfTree
    {
        private readonly Func<PlayerProfile> _profile;   // asked every time: a reset puts another one in its place
        private readonly Func<WolfTonight> _tonight;
        private readonly Func<bool> _canChange;

        public WolfTreePlan Plan { get; }

        /// <summary>Somebody was invited or sent home. Already saved, and tonight already plays with it.</summary>
        public event Action Changed;

        /// <param name="canChange">Between nights only: false once the night is on.</param>
        public WolfTree(WolfTreePlan plan, Func<PlayerProfile> profile, Func<WolfTonight> tonight, Func<bool> canChange)
        {
            Plan = plan ?? new WolfTreePlan();
            _profile = profile; _tonight = tonight; _canChange = canChange;
        }

        // ---------- the kinds ----------

        /// <summary>He was met: he leads tonight or led a night before it, or some of his kind already fell.</summary>
        public bool IsMet(string id)
        {
            var kind = Plan.Find(id);
            if (kind == null) return false;
            return kind.MetOnNight >= 0 && kind.MetOnNight <= _tonight().NightIndex || Record(id).KnockedInPlay > 0 || Leader == id;
        }

        /// <summary>The first kind that wasn't met yet: the dark shape with a question mark. Null = all were.</summary>
        public WolfKind NextToMeet { get { foreach (var k in Plan.Kinds) if (!IsMet(k.Id)) return k; return null; } }

        /// <summary>Falls that count for the tree. After a night they are there once it is banked (NightEnded).</summary>
        public int FallsOf(string id) => FallsIn(_profile(), id);
        /// <summary>1 and up. What is reached tonight plays from the next night.</summary>
        public int LevelOf(string id) { var k = Plan.Find(id); return k == null ? 1 : k.LevelAt(FallsOf(id)); }
        /// <summary>The falls his next level starts at. 0 = he is at the last one.</summary>
        public int NextLevelAt(string id)
        {
            var k = Plan.Find(id);
            int level = LevelOf(id);
            return k == null || level >= k.Levels.Count ? 0 : k.Levels[level].Falls;
        }
        /// <summary>0 to 1 from this level to the next; 1 at the last one.</summary>
        public float ProgressOf(string id)
        {
            int next = NextLevelAt(id);
            if (next <= 0) return 1f;
            int from = Plan.Find(id).Levels[LevelOf(id) - 1].Falls;
            return Math.Max(0f, Math.Min(1f, (FallsOf(id) - from) / (float)(next - from)));
        }
        /// <summary>The two lines of the level he is at now, or of any other.</summary>
        public string KnockHimOff(string id, int level = 0) => LineOf(id, level)?.KnockHimOff ?? "";
        public string LetHimClimb(string id, int level = 0) => LineOf(id, level)?.LetHimClimb ?? "";

        private WolfLevel LineOf(string id, int level)
        {
            var k = Plan.Find(id);
            if (k == null) return null;
            if (level <= 0) level = LevelOf(id);
            return k.Levels[Math.Min(level, k.Levels.Count) - 1];
        }

        // ---------- the tyre ----------

        /// <summary>Who leads tonight (id). Never a guest.</summary>
        public string Leader => _tonight().Leader;
        /// <summary>Tonight has a tyre at all.</summary>
        public bool IsInviteNight => InviteAnyNight || Plan.IsInviteNight(_tonight().NightId);
        /// <summary>False while the night is on.</summary>
        public bool CanChange => _canChange();
        public int Places => IsInviteNight ? Plan.Places : 0;
        /// <summary>The debug panel: a tyre on every night. Not saved.</summary>
        public bool InviteAnyNight { get; set; }

        /// <summary>Who is invited tonight, in the order they came.</summary>
        public IReadOnlyList<string> Invited
        {
            get
            {
                var guests = new List<string>();
                if (Places > 0 && _profile().Wolf.Guests.TryGetValue(_tonight().NightId ?? "", out var saved))
                    foreach (var id in saved)
                        if (guests.Count < Places && MayCome(id) == InviteRefusal.None && !guests.Contains(id)) guests.Add(id);
                return guests;
            }
        }

        /// <summary>None = Invite would work. Full = only in somebody's place.</summary>
        public InviteRefusal CanInvite(string id)
        {
            var may = MayCome(id);
            if (may != InviteRefusal.None) return may;
            if (!CanChange) return InviteRefusal.NightIsOn;
            var invited = Invited;
            if (Contains(invited, id)) return InviteRefusal.AlreadyInvited;
            return invited.Count >= Places ? InviteRefusal.Full : InviteRefusal.None;
        }

        private InviteRefusal MayCome(string id) =>
            Plan.Find(id) == null ? InviteRefusal.Unknown : !IsMet(id) ? InviteRefusal.NotMet : !IsInviteNight ? InviteRefusal.NotAnInviteNight :
            Leader == id ? InviteRefusal.LeadsTonight : InviteRefusal.None;

        /// <param name="instead">He takes this one's place, who goes home (dropped on a full tyre). Null = a free place.</param>
        public bool Invite(string id, string instead = null)
        {
            var guests = new List<string>(Invited);
            int at = instead != null ? guests.IndexOf(instead) : -1;
            var may = CanInvite(id);
            if (may == InviteRefusal.Full && at >= 0) guests[at] = id;
            else if (may == InviteRefusal.None) { if (at >= 0) guests[at] = id; else guests.Add(id); }
            else return false;
            return Write(guests);
        }

        public bool SendHome(string id)
        {
            var guests = new List<string>(Invited);
            return CanChange && guests.Remove(id) && Write(guests);
        }

        /// <summary>The save or the night was changed around it: everyone looks again.</summary>
        public void Refresh() => Changed?.Invoke();

        private bool Write(List<string> guests)
        {
            string night = _tonight().NightId ?? "";
            if (guests.Count == 0) _profile().Wolf.Guests.Remove(night);
            else _profile().Wolf.Guests[night] = guests;
            Changed?.Invoke();
            return true;
        }

        // ---------- the save ----------

        /// <summary>
        /// Called once as a scene loads: a save the tree hasn't seen yet gets its start (Plan.FallsToStartWith). True = it did now.
        /// </summary>
        public static bool Begin(PlayerProfile profile, WolfTreePlan plan)
        {
            if (profile.Wolf.Begun || plan == null || plan.Kinds.Count == 0) return false;
            foreach (var r in profile.Robots) SetFalls(profile, r.Key, plan.FallsToStartWith(r.Key, r.Value.KnockedInPlay));
            profile.Wolf.Begun = true;
            return true;
        }

        public static int FallsIn(PlayerProfile profile, string id)
        {
            if (id == null || !profile.Robots.TryGetValue(id, out var record)) return 0;
            profile.Wolf.Before.TryGetValue(id, out int before);
            return Math.Max(0, record.KnockedInPlay - before);
        }

        /// <summary>So many of his falls count from here on. More than the save has = the missing ones are added to it (the debug panel only).</summary>
        public static void SetFalls(PlayerProfile profile, string id, int falls)
        {
            falls = Math.Max(0, falls);
            if (falls > 0 || profile.Robots.ContainsKey(id))
            {
                var record = profile.Robot(id);
                if (record.KnockedInPlay < falls) record.Dropped = record.Swept + falls;
            }
            int before = profile.Robots.TryGetValue(id, out var r) ? r.KnockedInPlay - falls : 0;
            if (before > 0) profile.Wolf.Before[id] = before; else profile.Wolf.Before.Remove(id);
        }

        private RobotRecord Record(string id) => _profile().Robots.TryGetValue(id, out var r) ? r : Nobody;
        private static readonly RobotRecord Nobody = new RobotRecord();   // never written

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            for (int i = 0; i < ids.Count; i++) if (ids[i] == id) return true;
            return false;
        }
    }
}
