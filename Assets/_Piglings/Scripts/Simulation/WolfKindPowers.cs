using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Meta;
using Piglings.Rules;

namespace Piglings.Simulation
{
    /// <summary>Between the wolf's tree's asset (#164) and the plain values Meta and the Rules work with.</summary>
    public static class WolfKindPowers
    {
        /// <summary>No asset = an empty tree: nobody has levels and there is no tyre.</summary>
        public static WolfTreePlan PlanOf(CampaignDefinition campaign)
        {
            var tree = campaign.WolfTree;
            if (tree == null) return new WolfTreePlan();
            var kinds = new List<WolfKind>();
            foreach (var k in tree.Kinds)
            {
                if (k == null || k.robot == null) continue;
                var levels = new List<WolfLevel>();
                foreach (var l in k.levels) if (l != null) levels.Add(new WolfLevel(l.falls, l.knockHimOff, l.letHimClimb));
                kinds.Add(new WolfKind(k.robot.Id, k.title, k.place, k.climbs, FirstLed(campaign, k.robot), levels));
            }
            var nights = new List<string>();
            foreach (var night in tree.InviteNights) if (night != null) nights.Add(night.Id);
            return new WolfTreePlan(kinds, nights, tree.Places, tree.HeadStart);
        }

        private static int FirstLed(CampaignDefinition campaign, RobotDefinition robot)
        {
            for (int i = 0; i < campaign.Nights.Count; i++)
            {
                var night = campaign.Nights[i] != null ? campaign.Nights[i].night : null;
                if (night != null && night.Lead == robot) return i;
            }
            return -1;
        }

        /// <summary>What a kind at this level changes. Level 1 without an effect, or a level with none = nothing.</summary>
        public static KindPowers For(WolfTreeDefinition tree, string id, int level)
        {
            var powers = new KindPowers { Level = level };
            if (tree == null) return powers;
            foreach (var kind in tree.Kinds)
            {
                if (kind == null || kind.robot == null || kind.robot.Id != id || level < 1 || level > kind.levels.Count) continue;
                if (kind.levels[level - 1] != null) Set(powers, kind.levels[level - 1].effect);
                break;
            }
            return powers;
        }

        private static void Set(KindPowers to, WolfLevelEffect effect)
        {
            switch (effect)
            {
                case PlainWolfLevel e: to.ClimbTimes = e.climb; to.GoesThrough = e.goesThrough; to.MassTimes = e.mass; to.SizeTimes = e.size; break;
                case JumperWolfLevel e: to.LeapTimes = e.leap; to.WaitTimes = e.wait; to.Bounce = e.bounce; to.HopUp = e.hopUp; break;
                case DodgerWolfLevel e: to.OffBalanceTimes = e.offBalance; to.LeapsInARow = e.leaps; to.Swing = e.swing; break;
                case PlungerWolfLevel e: to.SlipTimes = e.slip; to.Hits = e.hits; to.PegLevel = e.pegLevel; to.PegsAtMost = e.pegsAtMost; break;
                case PathfinderWolfLevel e: to.ClimbTimes = e.climb; to.RestTimes = e.rest; to.PegsHeHits = e.pegsHeHits; break;
            }
        }
    }
}
