using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Meta;
using Piglings.Rules;

namespace Piglings.Simulation
{
    /// <summary>Between the oak's assets (#164) and the plain values Meta and the Rules work with.</summary>
    public static class OakAbilities
    {
        /// <summary>The oak without the abilities that have no effect yet. No asset = an empty oak.</summary>
        public static OakPlan PlanOf(OakDefinition oak)
        {
            if (oak == null) return new OakPlan();
            var groups = new List<OakGroup>();
            foreach (var g in oak.Groups) if (g != null) groups.Add(new OakGroup(g.id, g.title, g.opensAtHung));
            var nodes = new List<OakNode>();
            foreach (var n in oak.Nodes)
                if (n != null && n.ability != null && n.ability.Effect != null)
                    nodes.Add(new OakNode(n.id, n.group, n.step, n.price, n.orElse, n.needsAnyOf, n.title, n.line));
            return new OakPlan(groups, nodes);
        }

        /// <summary>What these abilities change, together. None hung = nothing changes.</summary>
        public static NightAbilities For(OakDefinition oak, IReadOnlyList<string> hung)
        {
            var tonight = new NightAbilities();
            if (oak == null || hung.Count == 0) return tonight;
            foreach (var id in hung)
                foreach (var node in oak.Nodes)
                    if (node != null && node.id == id && node.ability != null) Add(tonight, node.ability.Effect);
            tonight.Build = string.Join("+", hung);
            return tonight;
        }

        private static void Add(NightAbilities to, OakEffect effect)
        {
            switch (effect)
            {
                case GogglesEffect e: to.BounceSeconds = e.bounceSeconds; break;
                case WindUpEffect e: to.WindUpSeconds = e.holdSeconds; to.WindUpSize = e.size; to.WindUpMass = e.mass; break;
                case OneMoreEffect e: to.JoinsPerChain = e.stonesAChain; break;
                case BagEffect e: to.OpeningPegs = e.pegs; break;
                case SecondWindEffect e: to.PegsReadyAt = e.wolfbots; break;
                case MorePegsEffect e: to.MorePegs += e.pegs; break;
                case GreaseEffect e: to.GreaseShare = e.climbShare; break;
                case StopThiefEffect e: to.ThiefTimes = e.theftTimes; break;
                case LandslideEffect e: to.SlideRobots = e.wolfbots; to.SlideReach = e.reach; break;
            }
        }
    }
}
