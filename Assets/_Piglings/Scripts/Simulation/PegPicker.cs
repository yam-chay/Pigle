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

        public PegPickerEntry(PegDefinition peg, bool owned, int copies, int unlockNight, bool onShelf)
        {
            Peg = peg; Owned = owned; Copies = copies; UnlockNight = unlockNight; OnShelf = onShelf;
        }
    }

    /// <summary>
    /// The peg picker (#107), opened by clicking the pegboard in the barn room: every peg type of the campaign in the order
    /// the player meets them (NightSession.CampaignPegTypes — the pegboard's own order), owned ones with their copies, the
    /// rest under a lock with the night that unlocks them. It picks which types go on the shelf for the coming night
    /// (Campaign ▸ Peg Types On Shelf): a click on a type that's off the shelf swaps it in at once, a click on one that's on it
    /// makes that one the next to leave. The rule is Meta's ShelfPick; NightSession.PickPeg applies and saves it.
    /// </summary>
    public sealed class PegPicker : BarnPicker
    {
        private readonly List<PegPickerEntry> _entries = new List<PegPickerEntry>();

        public IReadOnlyList<PegPickerEntry> Entries => _entries;
        public override int Count => _entries.Count;

        /// <summary>How many types the shelf holds.</summary>
        public int ShelfSize => session != null && session.Campaign != null ? session.Campaign.PegTypesOnShelf : 0;
        /// <summary>The type that leaves when another comes in; null when everything owned fits.</summary>
        public PegDefinition NextOut { get; private set; }
        /// <summary>The last swap of this visit (who came in, who left), for the row that says it. Null = none yet.</summary>
        public PegDefinition LastIn { get; private set; }
        public PegDefinition LastOut { get; private set; }

        public override bool CanChoose(int index) => index >= 0 && index < _entries.Count && _entries[index].Owned;

        protected override void Opened() => LastIn = LastOut = null;

        protected override void Refresh()
        {
            _entries.Clear();
            NextOut = null;
            if (session == null || session.Plan == null) return;
            var shelf = new List<string>(session.ShelfTypes);
            var owned = session.Plan.UnlockedPegs(session.Profile);
            foreach (var peg in session.CampaignPegTypes())
            {
                bool has = session.IsPegUnlocked(peg);
                _entries.Add(new PegPickerEntry(peg, has, has ? session.CopiesOwned(peg) : 0, session.Plan.UnlockNightOf(peg.Id), shelf.Contains(peg.Id)));
            }
            var next = ShelfPick.NextOut(shelf, owned);
            if (next != null) NextOut = session.Campaign.FindPeg(next);
        }

        protected override void Chosen(int index)
        {
            Selected = index;
            var result = session.PickPeg(_entries[index].Peg);
            if (result.Kind == ShelfPickKind.Swapped)
            {
                LastIn = session.Campaign.FindPeg(result.In);
                LastOut = session.Campaign.FindPeg(result.Out);
            }
            else if (result.Kind == ShelfPickKind.NextOut) LastIn = LastOut = null;   // the rows are about the next swap now
            Refresh();
        }
    }
}
