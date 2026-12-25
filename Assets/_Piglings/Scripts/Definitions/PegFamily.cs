using System;
using System.Collections.Generic;

namespace Piglings.Definitions
{
    /// <summary>
    /// What a peg does, in one word (Yam, #120, 2026-12-24): how players look for a peg of a certain kind. A peg can belong to
    /// more than one: the gold peg is Score and Manipulation. Set on the PegDefinition; no rule reads it, so it never
    /// changes play. Saved by number in the assets: don't change the values.
    /// </summary>
    [Flags]
    public enum PegFamily
    {
        None = 0,            // not sorted yet (NightSession warns)
        Score = 1,           // changes the score
        Manipulation = 2,    // changes what hits it
        Environmental = 4,   // only changes what is around it
    }

    /// <summary>Finding pegs by family. The one rule for every list, filter or search. Engine-free (CoreCheck).</summary>
    public static class PegFamilies
    {
        /// <summary>
        /// Does a peg match a search? Every family asked for must be there, so picking a second one narrows the list. Asking
        /// for nothing shows everything.
        /// </summary>
        public static bool Matches(PegFamily peg, PegFamily wanted) => (peg & wanted) == wanted;

        /// <summary>The pegs that match, in their own order, each once. Empty entries are skipped.</summary>
        public static List<T> Search<T>(IEnumerable<T> pegs, Func<T, PegFamily> familyOf, PegFamily wanted) where T : class
        {
            var found = new List<T>();
            foreach (var peg in pegs)
                if (peg != null && Matches(familyOf(peg), wanted) && !found.Contains(peg)) found.Add(peg);
            return found;
        }
    }
}
