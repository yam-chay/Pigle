using System;
using System.Collections.Generic;

namespace Piglings.Meta
{
    /// <summary>
    /// The player's oak (#164): the one thing a screen needs. Ask it what is open, what it costs and what would come back; Hang and TakeBack
    /// change it, save it and raise Changed. NightSession.Oak; never null (an empty oak when the campaign has none).
    ///
    /// Only causes are saved: the ids hung, in order (PlayerProfile.Oak). The apples are counted from the nights won, so an older save has all of
    /// its apples the first time it is read. What is saved is never trusted: Hung is always the legal part of it (OakPlan.Keep).
    /// </summary>
    public sealed class OakTree
    {
        private readonly Func<PlayerProfile> _profile;   // asked every time: a reset puts another one in its place
        private readonly Func<CampaignPlan> _campaign;
        private readonly Func<bool> _canChange;

        public OakPlan Plan { get; }

        /// <summary>Something was hung or taken back. Already saved, and tonight already plays with it.</summary>
        public event Action Changed;

        /// <param name="canChange">Between nights only: false once the night is on.</param>
        public OakTree(OakPlan plan, Func<PlayerProfile> profile, Func<CampaignPlan> campaign, Func<bool> canChange)
        {
            Plan = plan ?? new OakPlan();
            _profile = profile; _campaign = campaign; _canChange = canChange;
        }

        // ---------- the apples ----------

        /// <summary>One for each night won for the first time.</summary>
        public int ApplesEarned => EarnedBy(_profile(), _campaign());
        public int ApplesHung => Plan.PriceOf(Hung);
        public int ApplesFree => ApplesEarned - ApplesHung;

        /// <summary>Won, and not seen coming to the basket yet.</summary>
        public int ApplesNew => Math.Max(0, ApplesEarned - _profile().SeenApples);
        /// <summary>The player has seen them all come. True = there were new ones, so there is something to save.</summary>
        public bool SeeApples()
        {
            bool any = ApplesNew > 0;
            if (any) _profile().SeenApples = ApplesEarned;
            return any;
        }

        /// <summary>The nights of this campaign with a dawn (each counts once), and the debug panel's gift.</summary>
        public static int EarnedBy(PlayerProfile profile, CampaignPlan campaign)
        {
            int apples = profile.GiftApples;
            for (int i = 0; campaign != null && i < campaign.NightCount; i++) if (campaign.HasDawn(profile, i)) apples++;
            return apples;
        }

        // ---------- what a screen shows ----------

        /// <summary>The abilities hung, in the order they were hung.</summary>
        public IReadOnlyList<string> Hung => Plan.Keep(_profile().Oak, ApplesEarned);
        public OakState StateOf(string id) => Plan.StateOf(id, Hung);
        /// <summary>Open now, whether there are apples for them or not: at most three choices (nodes of one group and step are one).</summary>
        public IReadOnlyList<OakNode> Open => Plan.Open(Hung);
        /// <summary>False while the night is on.</summary>
        public bool CanChange => _canChange();
        /// <summary>None = Hang would work.</summary>
        public OakRefusal CanHang(string id) =>
            !CanChange ? OakRefusal.NightIsOn : Plan.CanHang(id, Hung, ApplesEarned);
        /// <summary>What TakeBack would bring back: the ability itself first. Empty = it doesn't hang.</summary>
        public IReadOnlyList<string> ComingBack(string id) => Plan.ComingBack(id, Hung);

        // ---------- the changes ----------

        public bool Hang(string id)
        {
            if (CanHang(id) != OakRefusal.None) return false;
            var hung = new List<string>(Hung) { id };
            return Write(hung);
        }

        /// <summary>Free, and with everything that hangs because of it.</summary>
        public bool TakeBack(string id)
        {
            var back = ComingBack(id);
            if (!CanChange || back.Count == 0) return false;
            var hung = new List<string>(Hung);
            hung.RemoveAll(h => Contains(back, h));
            return Write(hung);
        }

        public bool TakeAllBack() => CanChange && Hung.Count > 0 && Write(new List<string>());

        /// <summary>The save was changed around it (the debug panel's apples): everyone looks again.</summary>
        public void Refresh() => Changed?.Invoke();

        private bool Write(List<string> hung)
        {
            Set(_profile(), hung);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Puts this list in a profile (the debug panel, in the middle of a night: it saves and loads the scene again).</summary>
        public static void Set(PlayerProfile profile, IEnumerable<string> hung)
        {
            var ids = new List<string>(hung);
            profile.Oak.Clear();
            profile.Oak.AddRange(ids);
        }

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            for (int i = 0; i < ids.Count; i++) if (ids[i] == id) return true;
            return false;
        }
    }
}
