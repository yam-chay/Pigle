using System.Collections.Generic;

namespace Piglings.Simulation
{
    /// <summary>
    /// Which peg stands on which place of the barn's shelf while the player arranges it (#125), engine-free (CoreCheck). The save keeps
    /// their order, but not an empty place between two of them. So this keeps them where the player put them, and only follows
    /// the shelf when a type comes or goes.
    /// </summary>
    public sealed class ShelfPlaces
    {
        private string[] _ids = new string[0];

        public int Count => _ids.Length;
        public string At(int place) => place >= 0 && place < _ids.Length ? _ids[place] : null;
        public int PlaceOf(string id) => id == null ? -1 : System.Array.IndexOf(_ids, id);

        /// <summary>-1 = every place is taken.</summary>
        public int FirstEmpty => System.Array.IndexOf(_ids, null);

        /// <summary>The shelf as saved: what's still on it keeps its place, what's new takes the first empty ones.</summary>
        public void Follow(IReadOnlyList<string> shelf, int places)
        {
            var next = new string[places < 0 ? 0 : places];
            for (int i = 0; i < next.Length; i++) if (At(i) != null && Has(shelf, At(i))) next[i] = At(i);
            foreach (var id in shelf)
            {
                if (System.Array.IndexOf(next, id) >= 0) continue;
                int free = System.Array.IndexOf(next, null);
                if (free >= 0) next[free] = id;
            }
            _ids = next;
        }

        /// <summary>The types as they stand, first place first, empty places left out: what's saved.</summary>
        public List<string> InOrder()
        {
            var ids = new List<string>();
            foreach (var id in _ids) if (id != null) ids.Add(id);
            return ids;
        }

        /// <summary>A peg put on a place: what stood there is out.</summary>
        public void Put(string id, int place)
        {
            int was = PlaceOf(id);
            if (was >= 0) _ids[was] = null;
            _ids[place] = id;
        }

        /// <summary>Two places trade (one may be empty).</summary>
        public void Swap(int a, int b) { string keep = _ids[a]; _ids[a] = _ids[b]; _ids[b] = keep; }

        private static bool Has(IReadOnlyList<string> list, string id)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == id) return true;
            return false;
        }
    }
}
