using System.Collections.Generic;

namespace Piglings.Meta
{
    /// <summary>Where a night stands on the night map (#108): can't be played yet, can be played, or dawn was reached on it.</summary>
    public enum NightStatus { Locked, Open, Won }

    /// <summary>
    /// The campaign as plain values (Meta can't read the CampaignDefinition asset; NightSession builds this from it):
    /// the nights in order (by NightDefinition id), what a dawn on each night unlocks (a peg type; slices — R3), and what's
    /// owned from the start (peg types, slices). Unlocks are DERIVED from the profile's dawns, never stored — so the unlock
    /// table can change freely.
    /// </summary>
    public sealed class CampaignPlan
    {
        private readonly string[] _nights;
        private readonly string[] _unlocks;        // per night: the peg type a dawn on it unlocks (null = none)
        private readonly List<string> _starting;
        private readonly List<string> _startingSlices = new List<string>();
        private readonly List<string>[] _sliceUnlocks;   // per night: the slices a dawn on it unlocks
        private readonly string[] _before;               // the nights' old order, for saves that only have an index (#135)
        private readonly string _lastPlaceNight;         // the night whose dawn opens the shelf's last place; null = open from the start (#190)
        private readonly List<(string slice, string night)> _slicesBefore = new List<(string, string)>();   // how slices were given before (#190)

        public int NightCount => _nights.Length;
        public IReadOnlyList<string> StartingPegs => _starting;

        /// <param name="startingSlices">Slice ids owned from the start (R3).</param>
        /// <param name="nightsBefore">The night ids in the order they had before the campaign was reordered; null = never reordered.</param>
        /// <param name="lastPlaceNight">The night whose dawn opens the last of the shelf's places (#190); null = all from the start.</param>
        /// <param name="slicesBefore">How the slices were given before #190: the slice, and the night whose dawn gave it (null = the start).</param>
        /// <param name="slicesOnDawn">Per night (same order as the nights): the slice ids a dawn on it unlocks; null = none.</param>
        public CampaignPlan(IReadOnlyList<string> nightIds, IReadOnlyList<string> unlocksOnDawn = null, IReadOnlyList<string> startingPegs = null,
                            IReadOnlyList<string> startingSlices = null, IReadOnlyList<IReadOnlyList<string>> slicesOnDawn = null,
                            IReadOnlyList<string> nightsBefore = null, string lastPlaceNight = null,
                            IEnumerable<(string slice, string night)> slicesBefore = null)
        {
            _lastPlaceNight = string.IsNullOrEmpty(lastPlaceNight) ? null : lastPlaceNight;
            if (slicesBefore != null) foreach (var s in slicesBefore) if (!string.IsNullOrEmpty(s.slice)) _slicesBefore.Add(s);
            _before = new string[nightsBefore?.Count ?? 0];
            for (int i = 0; i < _before.Length; i++) _before[i] = nightsBefore[i];
            _nights = new string[nightIds?.Count ?? 0];
            _unlocks = new string[_nights.Length];
            for (int i = 0; i < _nights.Length; i++)
            {
                _nights[i] = nightIds[i];
                _unlocks[i] = unlocksOnDawn != null && i < unlocksOnDawn.Count && !string.IsNullOrEmpty(unlocksOnDawn[i]) ? unlocksOnDawn[i] : null;
            }
            _starting = new List<string>();
            if (startingPegs != null) foreach (var p in startingPegs) if (!string.IsNullOrEmpty(p) && !_starting.Contains(p)) _starting.Add(p);
            if (startingSlices != null)
                foreach (var s in startingSlices) if (!string.IsNullOrEmpty(s) && !_startingSlices.Contains(s)) _startingSlices.Add(s);
            _sliceUnlocks = new List<string>[_nights.Length];
            for (int i = 0; i < _nights.Length; i++)
            {
                _sliceUnlocks[i] = new List<string>();
                if (slicesOnDawn == null || i >= slicesOnDawn.Count || slicesOnDawn[i] == null) continue;
                foreach (var s in slicesOnDawn[i]) if (!string.IsNullOrEmpty(s) && !_sliceUnlocks[i].Contains(s)) _sliceUnlocks[i].Add(s);
            }
        }

        public string NightId(int index) => index >= 0 && index < _nights.Length ? _nights[index] : null;

        /// <summary>
        /// The saved night: by its id; a save from before the ids, by the index in the order the nights had then. Otherwise the index itself,
        /// kept inside the campaign (a save from a longer campaign lands on the last night). A new player starts on night 1.
        /// </summary>
        public int CurrentNight(PlayerProfile profile)
        {
            if (_nights.Length == 0) return 0;
            int i = profile.CurrentNight;
            string id = profile.CurrentNightId;
            bool played = i > 0 || profile.Dawns.Count > 0;
            if (string.IsNullOrEmpty(id) && played && i >= 0 && _before.Length > 0) id = _before[i < _before.Length ? i : _before.Length - 1];
            if (!string.IsNullOrEmpty(id))
                for (int k = 0; k < _nights.Length; k++) if (_nights[k] == id) return k;
            return i < 0 ? 0 : i >= _nights.Length ? _nights.Length - 1 : i;
        }

        public bool HasDawn(PlayerProfile profile, int nightIndex) => profile.DawnsOn(NightId(nightIndex)) > 0;

        /// <summary>"Next night" is offered after a dawn on this night, when there is a next night.</summary>
        public bool CanGoNext(PlayerProfile profile, int nightIndex) => HasDawn(profile, nightIndex) && nightIndex + 1 < _nights.Length;

        /// <summary>
        /// The night map's rule (#108): night 1 is always open; a night opens with a dawn on the night before it (the same
        /// rule as Next night) or on any later one (nights added before a night the player has already won, #135), and the night the save is on is always open (a debug edit can put the player anywhere —
        /// they must never be stuck on a night they can't pick). Won = a dawn saved on it. Outside the campaign: Locked.
        /// </summary>
        public NightStatus StatusOf(PlayerProfile profile, int nightIndex)
        {
            if (nightIndex < 0 || nightIndex >= _nights.Length) return NightStatus.Locked;
            if (HasDawn(profile, nightIndex)) return NightStatus.Won;
            bool open = nightIndex == 0 || nightIndex == CurrentNight(profile);
            for (int i = nightIndex - 1; !open && i < _nights.Length; i++) open = HasDawn(profile, i);
            return open ? NightStatus.Open : NightStatus.Locked;
        }

        /// <summary>Can this night be picked on the night map (open or won)?</summary>
        public bool CanPlay(PlayerProfile profile, int nightIndex) => StatusOf(profile, nightIndex) != NightStatus.Locked;

        public bool IsUnlocked(PlayerProfile profile, string pegId)
        {
            if (string.IsNullOrEmpty(pegId)) return false;
            if (_starting.Contains(pegId)) return true;
            for (int i = 0; i < _nights.Length; i++)
                if (_unlocks[i] == pegId && HasDawn(profile, i)) return true;
            return false;
        }

        /// <summary>Every peg type the player owns: the starting ones, then those unlocked, in campaign order.</summary>
        public List<string> UnlockedPegs(PlayerProfile profile)
        {
            var list = new List<string>(_starting);
            for (int i = 0; i < _nights.Length; i++)
                if (_unlocks[i] != null && !list.Contains(_unlocks[i]) && HasDawn(profile, i)) list.Add(_unlocks[i]);
            return list;
        }

        /// <summary>The night (1-based) whose dawn unlocks this peg type — the first one, if several do; 0 = none (starting or unknown).</summary>
        public int UnlockNightOf(string pegId)
        {
            if (string.IsNullOrEmpty(pegId) || _starting.Contains(pegId)) return 0;
            for (int i = 0; i < _unlocks.Length; i++)
                if (_unlocks[i] == pegId) return i + 1;
            return 0;
        }

        /// <summary>The next peg type still locked, and the night (1-based, for "dawn on night n") whose dawn unlocks it.</summary>
        public bool TryNextLocked(PlayerProfile profile, out string pegId, out int nightNumber)
        {
            for (int i = 0; i < _nights.Length; i++)
                if (_unlocks[i] != null && !IsUnlocked(profile, _unlocks[i]))
                {
                    pegId = _unlocks[i];
                    nightNumber = i + 1;
                    return true;
                }
            pegId = null;
            nightNumber = 0;
            return false;
        }

        /// <summary>
        /// The peg types on the shelf for the coming night, in campaign order (ShelfPick): the player's saved pick, kept to what's
        /// owned and what fits; the first owned types if they never picked. A player who is still to learn it hangs his first new type
        /// himself (#190): until then only the starting ones are there.
        /// </summary>
        public List<string> ShelfFor(PlayerProfile profile, int capacity) =>
            ShelfPick.For(profile.Shelf.Count == 0 && profile.LessonsBegun && !profile.LessonsAgain && _starting.Count > 0 && !Lessons.Knows(profile, Lessons.HangPeg) ? _starting : UnlockedPegs(profile),
                          profile.Shelf, capacity);

        /// <summary>
        /// The peg types a dawn unlocked that the player hasn't seen in the peg picker yet. They aren't put on a full shelf by
        /// themselves (that's the player's choice), so they have to say they're there. Starting types are never new.
        /// </summary>
        public List<string> NewPegs(PlayerProfile profile)
        {
            var list = UnlockedPegs(profile);
            list.RemoveAll(id => _starting.Contains(id) || profile.SeenPegs.Contains(id));
            return list;
        }

        /// <summary>
        /// How many places the shelf has for this player (#190): the last one opens with a dawn, or stayed open in a save that already had it.
        /// Never under 2 (ShelfPick). <paramref name="most"/>: Campaign ▸ Peg Types On Shelf.
        /// </summary>
        public int ShelfPlacesOpen(PlayerProfile profile, int most) =>
            _lastPlaceNight == null || most <= 2 || profile.KeptShelfPlace || profile.DawnsOn(_lastPlaceNight) > 0 ? most : most - 1;

        /// <summary>
        /// A save from before #190 keeps what it had and the new order gives later: its slices, and the shelf's last place once it had the types
        /// to fill it. Called once for a save, by Lessons.Begin.
        /// </summary>
        public void KeepFromBefore(PlayerProfile profile, int most)
        {
            foreach (var (slice, night) in _slicesBefore)
                if ((string.IsNullOrEmpty(night) || profile.DawnsOn(night) > 0) && !IsSliceUnlocked(profile, slice)) profile.KeptSlices.Add(slice);
            if (UnlockedPegs(profile).Count >= most && ShelfPlacesOpen(profile, most) < most) profile.KeptShelfPlace = true;
        }

        // ---------- slices (R3) ----------

        public bool IsSliceUnlocked(PlayerProfile profile, string sliceId)
        {
            if (string.IsNullOrEmpty(sliceId)) return false;
            if (_startingSlices.Contains(sliceId) || profile.KeptSlices.Contains(sliceId)) return true;
            for (int i = 0; i < _nights.Length; i++)
                if (_sliceUnlocks[i].Contains(sliceId) && HasDawn(profile, i)) return true;
            return false;
        }

        /// <summary>Every slice the player owns: the starting ones, then those unlocked, in campaign order.</summary>
        public List<string> UnlockedSlices(PlayerProfile profile)
        {
            var list = new List<string>(_startingSlices);
            for (int i = 0; i < _nights.Length; i++)
                if (HasDawn(profile, i))
                    foreach (var s in _sliceUnlocks[i]) if (!list.Contains(s)) list.Add(s);
            foreach (var s in profile.KeptSlices) if (!list.Contains(s)) list.Add(s);
            return list;
        }

        /// <summary>Every slice the campaign has, in its order (starting first, then by the night that unlocks it).</summary>
        public List<string> AllSlices()
        {
            var list = new List<string>(_startingSlices);
            foreach (var night in _sliceUnlocks) foreach (var s in night) if (!list.Contains(s)) list.Add(s);
            return list;
        }

        /// <summary>The night (1-based) whose dawn unlocks this slice; 0 = a starting slice or unknown.</summary>
        public int SliceUnlockNightOf(string sliceId)
        {
            if (string.IsNullOrEmpty(sliceId) || _startingSlices.Contains(sliceId)) return 0;
            for (int i = 0; i < _sliceUnlocks.Length; i++)
                if (_sliceUnlocks[i].Contains(sliceId)) return i + 1;
            return 0;
        }

        /// <summary>
        /// Tonight's tower, bottom → top, <paramref name="height"/> slices: the player's tower (one for the campaign, carried
        /// over from night to night), slot by slot. A slot past what was built, or holding a slice that isn't owned (any more),
        /// gets the first owned slice. No owned slice at all → an empty list (nothing to build with).
        /// </summary>
        public List<string> TowerFor(PlayerProfile profile, int height)
        {
            var result = new List<string>();
            var owned = UnlockedSlices(profile);
            if (owned.Count == 0 || height < 1) return result;
            for (int i = 0; i < height; i++)
            {
                string saved = i < profile.Tower.Count ? profile.Tower[i] : null;
                result.Add(saved != null && owned.Contains(saved) ? saved : owned[0]);
            }
            return result;
        }
    }
}
