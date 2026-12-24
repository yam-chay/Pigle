using System.Collections.Generic;
using Piglings.Definitions;

namespace Piglings.Simulation
{
    /// <summary>One peg type in the peg picker (#107).</summary>
    public readonly struct PegPickerEntry
    {
        public readonly PegDefinition Peg;
        public readonly bool Owned;        // a starting type, or unlocked by a dawn
        public readonly int Copies;        // owned copies (0 when locked)
        public readonly int UnlockNight;   // the night (1-based) whose dawn unlocks it; 0 = owned from the start

        public PegPickerEntry(PegDefinition peg, bool owned, int copies, int unlockNight)
        {
            Peg = peg; Owned = owned; Copies = copies; UnlockNight = unlockNight;
        }
    }

    /// <summary>
    /// The peg picker (#107), opened by clicking the pegboard in the barn room: every peg type of the campaign in the order
    /// the player meets them (NightSession.CampaignPegTypes — the pegboard's own order), owned ones with their copies, the
    /// rest under a lock with the night that unlocks them. Choosing an owned type selects it so its details show.
    /// It doesn't change tonight's shelf yet: which pegs go onto the perch (up to 3 special types — TASKS.md ▸ R3 "Later")
    /// is still a design question, so the choice isn't saved. When that's decided, Chosen is where it goes.
    /// </summary>
    public sealed class PegPicker : BarnPicker
    {
        private readonly List<PegPickerEntry> _entries = new List<PegPickerEntry>();

        public IReadOnlyList<PegPickerEntry> Entries => _entries;
        public override int Count => _entries.Count;

        public override bool CanChoose(int index) => index >= 0 && index < _entries.Count && _entries[index].Owned;

        protected override void Refresh()
        {
            _entries.Clear();
            int keep = Selected;
            Selected = -1;
            if (session == null || session.Plan == null) return;
            foreach (var peg in session.CampaignPegTypes())
            {
                bool owned = session.IsPegUnlocked(peg);
                _entries.Add(new PegPickerEntry(peg, owned, owned ? session.CopiesOwned(peg) : 0, session.Plan.UnlockNightOf(peg.Id)));
            }
            // Keep the last choice across visits; otherwise the first owned type.
            if (CanChoose(keep)) { Selected = keep; return; }
            for (int i = 0; i < _entries.Count; i++) if (_entries[i].Owned) { Selected = i; break; }
        }

        protected override void Chosen(int index) => Selected = index;
    }
}
