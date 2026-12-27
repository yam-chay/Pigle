using System;
using System.Collections.Generic;

namespace Piglings.Meta
{
    /// <summary>One limb of the oak: AIM, BUILD, DARE.</summary>
    public sealed class OakGroup
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>It opens when this many apples hang on the oak, and stays open while anything of its own hangs.</summary>
        public int OpensAtHung { get; }

        public OakGroup(string id, string name, int opensAtHung) { Id = id; Name = name; OpensAtHung = opensAtHung; }
    }

    /// <summary>One ability on the oak. Its effect isn't here: the rules of the tree never need it.</summary>
    public sealed class OakNode
    {
        public string Id { get; }            // a save key: never rename one that players have
        public string Group { get; }
        public int Step { get; }             // its place on the limb; two abilities on one step are one choice
        public int Price { get; }            // in apples
        public string OrElse { get; }        // the other half of an either/or; "" = none
        public IReadOnlyList<string> NeedsAnyOf { get; }   // one of these hangs already; empty = none needed
        public string Name { get; }
        public string Line { get; }          // one sentence for the player

        public OakNode(string id, string group, int step, int price, string orElse = null, IReadOnlyList<string> needsAnyOf = null,
                       string name = null, string line = null)
        {
            Id = id ?? ""; Group = group ?? ""; Step = step; Price = Math.Max(0, price); OrElse = orElse ?? "";
            NeedsAnyOf = needsAnyOf ?? Array.Empty<string>(); Name = name ?? Id; Line = line ?? "";
        }
    }

    /// <summary>
    /// Locked: its step isn't reached, or its limb isn't open: never drawn. Open: can be hung, if there are apples for it. Hung.
    /// PassedOver: the other half of its either/or hangs.
    /// </summary>
    public enum OakState { Locked, Open, Hung, PassedOver }

    /// <summary>Why an ability can't be hung. None = it can.</summary>
    public enum OakRefusal { None, Unknown, Locked, AlreadyHung, OtherHangs, NotEnoughApples, NightIsOn }

    /// <summary>
    /// The oak's rules (#164) over plain data: what may hang together, what opens, what comes back. Knows no ability by name, so new ones are
    /// new data only. Stateless: every question gets the list of hung ids, in the order they were hung.
    ///
    /// A legal oak: every ability is known and hangs once, one of its needs hangs, the other half of its either/or doesn't, and the apples
    /// cover the prices. A limb's opening is a gate for hanging only: with something of its own up, it stays (so AIM can be taken back whole).
    /// </summary>
    public sealed class OakPlan
    {
        /// <summary>At most this many choices are open at once (Yam). An either/or is one choice.</summary>
        public const int MostOpenChoices = 3;

        private readonly List<OakGroup> _groups = new List<OakGroup>();
        private readonly List<OakNode> _nodes = new List<OakNode>();
        private readonly Dictionary<string, OakNode> _byId = new Dictionary<string, OakNode>(StringComparer.Ordinal);

        public IReadOnlyList<OakGroup> Groups => _groups;
        public IReadOnlyList<OakNode> Nodes => _nodes;

        /// <summary>Nodes with no id, a repeated one, or a group that isn't there are left out (Problems says so).</summary>
        public OakPlan(IEnumerable<OakGroup> groups = null, IEnumerable<OakNode> nodes = null)
        {
            if (groups != null) foreach (var g in groups) if (g != null && !string.IsNullOrEmpty(g.Id) && FindGroup(g.Id) == null) _groups.Add(g);
            if (nodes == null) return;
            foreach (var n in nodes)
            {
                if (n == null || n.Id.Length == 0 || _byId.ContainsKey(n.Id) || FindGroup(n.Group) == null) { _leftOut++; continue; }
                _nodes.Add(n);
                _byId[n.Id] = n;
            }
        }
        private readonly int _leftOut;

        public OakNode Find(string id) => id != null && _byId.TryGetValue(id, out var n) ? n : null;
        public OakGroup FindGroup(string id) { foreach (var g in _groups) if (g.Id == id) return g; return null; }

        public int PriceOf(IEnumerable<string> ids)
        {
            int sum = 0;
            foreach (var id in ids) { var n = Find(id); if (n != null) sum += n.Price; }
            return sum;
        }

        /// <summary>
        /// The legal part of a saved list, for these apples: what this build doesn't know, what misses its need, the second half of an either/or
        /// and what the apples don't reach are dropped; the first ones hung win. A legal list comes back as it is.
        /// </summary>
        public List<string> Keep(IEnumerable<string> hung, int apples)
        {
            var kept = new List<string>();
            if (hung == null) return kept;
            var saved = new List<string>(hung);
            int spent = 0;
            // Again until nothing more fits: a hand-edited list may have a need after what needs it.
            for (bool more = true; more;)
            {
                more = false;
                foreach (var id in saved)
                {
                    var n = Find(id);
                    if (n == null || kept.Contains(id) || !NeedMet(n, kept) || OtherHangs(n, kept) || n.Price > apples - spent) continue;
                    kept.Add(id);
                    spent += n.Price;
                    more = true;
                }
            }
            return kept;
        }

        /// <summary>The abilities that are open now: at most three choices, one a limb, in the limbs' order.</summary>
        public List<OakNode> Open(IReadOnlyCollection<string> hung)
        {
            var open = new List<OakNode>();
            int choices = 0, apples = PriceOf(hung);
            foreach (var g in _groups)
            {
                if (choices == MostOpenChoices) break;
                bool own = false;
                foreach (var id in hung) { var h = Find(id); own |= h != null && h.Group == g.Id; }
                if (!own && apples < g.OpensAtHung) continue;
                // The lowest step with something to take is the limb's one choice.
                int step = int.MaxValue;
                foreach (var n in _nodes) if (n.Group == g.Id && n.Step < step && Takeable(n, hung)) step = n.Step;
                if (step == int.MaxValue) continue;
                foreach (var n in _nodes) if (n.Group == g.Id && n.Step == step && Takeable(n, hung)) open.Add(n);
                choices++;
            }
            return open;
        }

        public OakState StateOf(string id, IReadOnlyCollection<string> hung)
        {
            var n = Find(id);
            if (n == null) return OakState.Locked;
            if (Has(hung, id)) return OakState.Hung;
            if (OtherHangs(n, hung)) return OakState.PassedOver;
            return Open(hung).Contains(n) ? OakState.Open : OakState.Locked;
        }

        public OakRefusal CanHang(string id, IReadOnlyCollection<string> hung, int apples)
        {
            var n = Find(id);
            if (n == null) return OakRefusal.Unknown;
            switch (StateOf(id, hung))
            {
                case OakState.Hung: return OakRefusal.AlreadyHung;
                case OakState.PassedOver: return OakRefusal.OtherHangs;
                case OakState.Locked: return OakRefusal.Locked;
                default: return n.Price > apples - PriceOf(hung) ? OakRefusal.NotEnoughApples : OakRefusal.None;
            }
        }

        /// <summary>What comes back when this one is taken back: itself first, then everything that hangs only because of it.</summary>
        public List<string> ComingBack(string id, IReadOnlyCollection<string> hung)
        {
            var back = new List<string>();
            if (!Has(hung, id)) return back;
            var left = new List<string>(hung);
            left.Remove(id);
            var kept = Keep(left, int.MaxValue);
            back.Add(id);
            foreach (var h in left) if (!kept.Contains(h)) back.Add(h);
            return back;
        }

        private bool Takeable(OakNode n, IReadOnlyCollection<string> hung) => !Has(hung, n.Id) && NeedMet(n, hung) && !OtherHangs(n, hung);

        private static bool NeedMet(OakNode n, IReadOnlyCollection<string> hung)
        {
            if (n.NeedsAnyOf.Count == 0) return true;
            foreach (var need in n.NeedsAnyOf) if (Has(hung, need)) return true;
            return false;
        }

        // Either one may name the other.
        private bool OtherHangs(OakNode n, IReadOnlyCollection<string> hung)
        {
            foreach (var id in hung)
            {
                if (id == n.Id) continue;
                if (id == n.OrElse || Find(id)?.OrElse == n.Id) return true;
            }
            return false;
        }

        private static bool Has(IReadOnlyCollection<string> ids, string id)
        {
            foreach (var one in ids) if (one == id) return true;
            return false;
        }

        /// <summary>What is wrong with the data, for a warning as it loads. Empty = nothing.</summary>
        public List<string> Problems()
        {
            var bad = new List<string>();
            if (_leftOut > 0) bad.Add($"{_leftOut} left out: no id, an id used twice, or no such group");
            if (_groups.Count > MostOpenChoices) bad.Add($"{_groups.Count} groups: only {MostOpenChoices} choices are ever open at once");
            foreach (var n in _nodes)
            {
                if (n.OrElse.Length > 0 && Find(n.OrElse) == null) bad.Add($"{n.Id}: its other half {n.OrElse} isn't there");
                if (n.OrElse.Length > 0 && Find(n.OrElse) is OakNode o && (o.Step != n.Step || o.Group != n.Group)) bad.Add($"{n.Id}: its other half {o.Id} is on another step");
                bool any = n.NeedsAnyOf.Count == 0;
                foreach (var need in n.NeedsAnyOf) any |= Find(need) is OakNode of && of.Group == n.Group && of.Step < n.Step;
                if (!any) bad.Add($"{n.Id}: nothing earlier on its limb opens it");
            }
            return bad;
        }
    }
}
