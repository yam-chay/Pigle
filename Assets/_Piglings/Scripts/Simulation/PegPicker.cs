using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Meta;

namespace Piglings.Simulation
{
    /// <summary>One peg type in the peg picker (#107).</summary>
    public readonly struct PegPickerEntry
    {
        public readonly PegDefinition Peg;
        public readonly bool Owned;        // a starting type, or unlocked by a dawn
        public readonly int Copies;        // owned copies (0 when locked)
        public readonly int UnlockNight;   // the night (1-based) whose dawn unlocks it; 0 = owned from the start
        public readonly bool OnShelf;      // picked for the coming night
        public readonly bool New;          // unlocked, and the player hasn't been in the picker since

        public PegPickerEntry(PegDefinition peg, bool owned, int copies, int unlockNight, bool onShelf, bool isNew)
        {
            Peg = peg; Owned = owned; Copies = copies; UnlockNight = unlockNight; OnShelf = onShelf; New = isNew;
        }
    }

    /// <summary>
    /// The peg picker (#107; since #125 the player's hand on it is the drum, PegDrum), opened by clicking the drum in the barn room: every peg type of the campaign in the order
    /// the player meets them (NightSession.CampaignPegTypes — the pegboard's own order), owned ones with their copies, the
    /// rest under a lock with the night that unlocks them. It picks which types go on the shelf for the coming night
    /// (Campaign ▸ Peg Types On Shelf). Each type is a switch: a click takes it off or puts it in; with no room, nothing changes and
    /// the row says to take one off first. The rule is Meta's ShelfPick; NightSession.PickPeg applies and saves it.
    /// A visit makes the new types seen (when it ends, so their marks stay up while the player is looking at them).
    /// </summary>
    public sealed class PegPicker : BarnPicker
    {
        private readonly List<PegPickerEntry> _entries = new List<PegPickerEntry>();

        public IReadOnlyList<PegPickerEntry> Entries => _entries;
        public override int Count => _entries.Count;

        /// <summary>How many places the shelf has for this player (ShelfPick.Places), filled or empty.</summary>
        public int Places => session != null ? session.ShelfPlaces : 0;
        /// <summary>The last click that changed nothing, and why; the row says it until the next click. -1 = none.</summary>
        public int RefusedEntry { get; private set; } = -1;
        public ShelfPickKind RefusedWhy { get; private set; }

        public override bool CanChoose(int index) => index >= 0 && index < _entries.Count && _entries[index].Owned;

        protected override void Opened() => RefusedEntry = -1;
        protected override void Closed() { if (session != null) session.MarkPegsSeen(); }

        protected override void Refresh()
        {
            _entries.Clear();
            _entries.AddRange(EntriesOf(session));
        }

        /// <summary>Every peg type of the campaign, as it is now. The drum hangs them in the barn room before the picker is ever opened.</summary>
        public static List<PegPickerEntry> EntriesOf(NightSession session)
        {
            var entries = new List<PegPickerEntry>();
            if (session == null || session.Plan == null) return entries;
            var shelf = new List<string>(session.ShelfTypes);
            var fresh = session.Plan.NewPegs(session.Profile);
            foreach (var peg in session.CampaignPegTypes())
            {
                bool has = session.IsPegUnlocked(peg);
                entries.Add(new PegPickerEntry(peg, has, has ? session.CopiesOwned(peg) : 0, session.Plan.UnlockNightOf(peg.Id), shelf.Contains(peg.Id),
                                               fresh.Contains(peg.Id)));
            }
            return entries;
        }

        /// <summary>
        /// The drum (#125): an entry put on a place of the shelf by hand, instead of the type standing there (null = an empty place), in one move.
        /// False = nothing changed.
        /// </summary>
        public bool Put(int index, string instead)
        {
            if (!IsOpen || session == null || session.GameplayInputBlocked || !CanChoose(index)) return false;
            Selected = index;
            var result = session.PutPeg(_entries[index].Peg, instead);
            RefusedEntry = -1;
            Refresh();
            Answer(index, result.Changed ? PickAnswer.Picked : PickAnswer.Rejected);
            return result.Changed;
        }

        /// <summary>A peg off the shelf, by hand (#125): its place stays empty. False = nothing changed (the last one stays, the night needs one).</summary>
        public bool TakeOff(int index)
        {
            if (!IsOpen || session == null || session.GameplayInputBlocked || !CanChoose(index) || !_entries[index].OnShelf) return false;
            Choose(index);
            return !_entries[index].OnShelf;
        }

        /// <summary>The shelf's pegs in another order, by hand (#125). Nothing is chosen, so no answer; it's saved, and the shelf over the pig stands the same way.</summary>
        public void Arrange(IReadOnlyList<string> order)
        {
            if (IsOpen && session != null) session.ArrangeShelf(order);
        }

        protected override PickAnswer Chosen(int index)
        {
            Selected = index;
            var result = session.PickPeg(_entries[index].Peg);
            RefusedEntry = result.Changed ? -1 : index;
            RefusedWhy = result.Kind;
            Refresh();
            return result.Kind == ShelfPickKind.PutIn ? PickAnswer.Picked
                : result.Kind == ShelfPickKind.TakenOff ? PickAnswer.TakenBack : PickAnswer.Rejected;
        }
    }
}
