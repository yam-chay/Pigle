using System.Collections.Generic;

namespace Piglings.Meta
{
    /// <summary>What a click on a peg type did to the shelf.</summary>
    public enum ShelfPickKind
    {
        Refused,   // not owned: nothing changed
        PutIn,     // it goes into the night now
        TakenOff,  // it stays home now, and its place is empty
        Full,      // no room: nothing changed, one has to come off first
        LastOne,   // it's the only one in: nothing changed, the night needs at least one type
        Arranged,  // the same types in another order (#125)
    }

    /// <summary>One click's result: the shelf after it, and the type that was clicked.</summary>
    public readonly struct ShelfPickResult
    {
        public readonly ShelfPickKind Kind;
        public readonly IReadOnlyList<string> Shelf;
        public readonly string Peg;
        public bool Changed => Kind == ShelfPickKind.PutIn || Kind == ShelfPickKind.TakenOff || Kind == ShelfPickKind.Arranged;

        public ShelfPickResult(ShelfPickKind kind, IReadOnlyList<string> shelf, string peg = null)
        {
            Kind = kind; Shelf = shelf; Peg = peg;
        }
    }

    /// <summary>
    /// The rule for which peg types go on the shelf (#107; Yam, December 2026: the player chooses the types per night).
    /// Plain ids and a capacity (Campaign ▸ Peg Types On Shelf), so Tools/CoreCheck can check it.
    ///
    /// Each type is a switch: a click on one that's in takes it off, a click on one that's off puts it in if there's room. So a
    /// second click always undoes the first, and nothing else on the shelf ever moves by itself. An empty place is allowed (it
    /// shows, and it's kept), an empty shelf isn't. That needs a capacity of 2 or more: with 1, the only type could never
    /// be exchanged.
    /// </summary>
    public static class ShelfPick
    {
        /// <summary>
        /// The shelf from a saved pick, in the order it was saved: the saved types still owned — places the player left empty stay empty.
        /// Nothing saved (an older save, a new one) or nothing of it owned: the first owned types, as many as fit.
        /// </summary>
        public static List<string> For(IReadOnlyList<string> owned, IReadOnlyList<string> saved, int capacity)
        {
            var picked = new List<string>();
            if (owned == null) return picked;
            if (saved != null)
                foreach (var id in saved)
                    if (picked.Count < capacity && Contains(owned, id) && !picked.Contains(id)) picked.Add(id);
            if (picked.Count == 0)
                foreach (var id in owned)
                    if (picked.Count < capacity) picked.Add(id);
            return picked;
        }

        /// <summary>How many places the shelf shows: what fits, but never more than the player could fill.</summary>
        public static int Places(IReadOnlyList<string> owned, int capacity) =>
            owned == null || capacity < 1 ? 0 : owned.Count < capacity ? owned.Count : capacity;

        /// <summary>A click on a type. <paramref name="shelf"/> is what For gave; it isn't changed, the result carries the new one.</summary>
        public static ShelfPickResult Pick(IReadOnlyList<string> shelf, IReadOnlyList<string> owned, string id, int capacity)
        {
            var now = shelf != null ? new List<string>(shelf) : new List<string>();
            if (owned == null || !Contains(owned, id)) return new ShelfPickResult(ShelfPickKind.Refused, now, id);
            if (now.Contains(id))
            {
                if (now.Count == 1) return new ShelfPickResult(ShelfPickKind.LastOne, now, id);
                now.Remove(id);
                return new ShelfPickResult(ShelfPickKind.TakenOff, now, id);
            }
            if (now.Count >= capacity) return new ShelfPickResult(ShelfPickKind.Full, now, id);
            now.Add(id);
            // A click says nothing about a place: campaign order, so a second click gives back the same shelf.
            now.Sort((a, b) => IndexOf(owned, a).CompareTo(IndexOf(owned, b)));
            return new ShelfPickResult(ShelfPickKind.PutIn, now, id);
        }

        /// <summary>
        /// A type put on a place of the shelf by hand (#125): what stood there (<paramref name="instead"/>, null = the place was empty) goes
        /// off in the same move, so the shelf is as full as before. Refused if it isn't owned, or is on the shelf already; Full if the
        /// place was empty but nothing more fits.
        /// </summary>
        public static ShelfPickResult Put(IReadOnlyList<string> shelf, IReadOnlyList<string> owned, string id, string instead, int capacity)
        {
            var now = shelf != null ? new List<string>(shelf) : new List<string>();
            if (owned == null || !Contains(owned, id) || now.Contains(id)) return new ShelfPickResult(ShelfPickKind.Refused, now, id);
            var next = new List<string>(now);
            int at = instead != null ? next.IndexOf(instead) : -1;
            if (at >= 0) next[at] = id;      // it stands where the other one stood
            else if (next.Count >= capacity) return new ShelfPickResult(ShelfPickKind.Full, now, id);
            else next.Add(id);
            return new ShelfPickResult(ShelfPickKind.PutIn, next, id);
        }

        /// <summary>The same types in the order the hand put them (#125). Refused if it isn't the same types, or nothing moved.</summary>
        public static ShelfPickResult Arrange(IReadOnlyList<string> shelf, IReadOnlyList<string> order)
        {
            var now = shelf != null ? new List<string>(shelf) : new List<string>();
            bool moved = false;
            if (order == null || order.Count != now.Count) return new ShelfPickResult(ShelfPickKind.Refused, now);
            for (int i = 0; i < order.Count; i++)
            {
                if (IndexOf(order, now[i]) < 0) return new ShelfPickResult(ShelfPickKind.Refused, now);
                moved |= order[i] != now[i];
            }
            return moved ? new ShelfPickResult(ShelfPickKind.Arranged, new List<string>(order)) : new ShelfPickResult(ShelfPickKind.Refused, now);
        }

        private static int IndexOf(IReadOnlyList<string> list, string id)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == id) return i;
            return -1;
        }

        private static bool Contains(IReadOnlyList<string> list, string id)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == id) return true;
            return false;
        }
    }
}
