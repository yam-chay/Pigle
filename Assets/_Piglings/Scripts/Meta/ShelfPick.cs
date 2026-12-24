using System.Collections.Generic;

namespace Piglings.Meta
{
    /// <summary>What a click on a peg type did to the shelf.</summary>
    public enum ShelfPickKind
    {
        Refused,   // not owned, or no shelf: nothing changed
        Kept,      // already on the shelf and everything owned fits: nothing to change
        Swapped,   // it's on the shelf now, In; the one that had been there longest left, Out
        NextOut,   // already on the shelf: it's now the one that leaves on the next swap
    }

    /// <summary>One click's result: the shelf after it, and who came and went (null = nobody).</summary>
    public readonly struct ShelfPickResult
    {
        public readonly ShelfPickKind Kind;
        public readonly IReadOnlyList<string> Shelf;
        public readonly string In, Out;

        public ShelfPickResult(ShelfPickKind kind, IReadOnlyList<string> shelf, string pegIn = null, string pegOut = null)
        {
            Kind = kind; Shelf = shelf; In = pegIn; Out = pegOut;
        }
    }

    /// <summary>
    /// The rule for which peg types go on the shelf (#107; Yam, December 2026: the player chooses the types per night).
    /// Plain ids and a capacity (Campaign ▸ Peg Types On Shelf), so Tools/CoreCheck can check it.
    ///
    /// The shelf is always as full as it can be, like the tower is always whole: there is no gap to fill and no way to walk
    /// into the night with fewer types by mistake. The list's order is the swap order: the first one (the longest on the
    /// shelf) leaves next. Clicking a type that's off the shelf swaps it in at once; clicking one that's on it makes that one
    /// the next to leave, so the player decides who goes. The picker's rows say both before the click.
    /// </summary>
    public static class ShelfPick
    {
        /// <summary>
        /// The shelf from a saved pick: the saved types still owned, in their order, then owned types (campaign order) until
        /// it's full. An older save has no pick: it gets the first owned types.
        /// </summary>
        public static List<string> For(IReadOnlyList<string> owned, IReadOnlyList<string> saved, int capacity)
        {
            var shelf = new List<string>();
            if (owned == null) return shelf;
            if (saved != null)
                foreach (var id in saved)
                    if (shelf.Count < capacity && Contains(owned, id) && !shelf.Contains(id)) shelf.Add(id);
            foreach (var id in owned)
                if (shelf.Count < capacity && !shelf.Contains(id)) shelf.Add(id);
            return shelf;
        }

        /// <summary>Who leaves when another type comes in: the longest on the shelf. Null when everything owned fits (nothing ever leaves).</summary>
        public static string NextOut(IReadOnlyList<string> shelf, IReadOnlyList<string> owned) =>
            shelf != null && owned != null && shelf.Count > 0 && owned.Count > shelf.Count ? shelf[0] : null;

        /// <summary>A click on a type. <paramref name="shelf"/> is what For gave; it isn't changed, the result carries the new one.</summary>
        public static ShelfPickResult Pick(IReadOnlyList<string> shelf, IReadOnlyList<string> owned, string id)
        {
            var now = shelf != null ? new List<string>(shelf) : new List<string>();
            if (now.Count == 0 || owned == null || !Contains(owned, id)) return new ShelfPickResult(ShelfPickKind.Refused, now);
            if (now.Contains(id))
            {
                if (NextOut(now, owned) == null) return new ShelfPickResult(ShelfPickKind.Kept, now);
                now.Remove(id);
                now.Insert(0, id);
                return new ShelfPickResult(ShelfPickKind.NextOut, now);
            }
            string leaving = now[0];
            now.RemoveAt(0);
            now.Add(id);
            return new ShelfPickResult(ShelfPickKind.Swapped, now, id, leaving);
        }

        private static bool Contains(IReadOnlyList<string> list, string id)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == id) return true;
            return false;
        }
    }
}
