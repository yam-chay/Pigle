using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Meta;

namespace Piglings.Simulation
{
    /// <summary>One weapon in the main-weapon picker (#107).</summary>
    public readonly struct WeaponPickerEntry
    {
        public readonly ThrowableDefinition Weapon;
        public readonly bool Owned;
        public readonly bool Equipped;        // the one the pig throws tonight
        public readonly StoneStatus Status;   // stones, evolution — from the save (owned weapons only)

        public WeaponPickerEntry(ThrowableDefinition weapon, bool owned, bool equipped, StoneStatus status)
        {
            Weapon = weapon; Owned = owned; Equipped = equipped; Status = status;
        }
    }

    /// <summary>
    /// The main-weapon picker (#107), opened by clicking the stone pile on the rug: the campaign's weapons, owned ones with
    /// their stones and evolution, the equipped one marked. Today the Campaign has ONE weapon (Campaign ▸ Weapon, the
    /// stone), owned from the start — so the list has one row and nothing locked yet. When the Campaign gets a weapon
    /// list with unlocks (a design question — TASKS.md ▸ R3 "Later"), Refresh reads it and locked ones show under a lock;
    /// the view needs no change.
    /// </summary>
    public sealed class WeaponPicker : BarnPicker
    {
        private readonly List<WeaponPickerEntry> _entries = new List<WeaponPickerEntry>();

        public IReadOnlyList<WeaponPickerEntry> Entries => _entries;
        public override int Count => _entries.Count;

        public override bool CanChoose(int index) => index >= 0 && index < _entries.Count && _entries[index].Owned;

        protected override void Refresh()
        {
            _entries.Clear();
            Selected = -1;
            if (session == null || session.Weapon == null) return;
            // The night hasn't begun (day phase): StoneAtStart is the save's stone — what the pig takes into the night.
            _entries.Add(new WeaponPickerEntry(session.Weapon, true, true, session.StoneAtStart));
            Selected = 0;
        }

        // The equipped weapon again: nothing changes, so it isn't answered like a choice. (With one weapon that's every click.)
        protected override PickAnswer Chosen(int index)
        {
            Selected = index;
            return _entries[index].Equipped ? PickAnswer.Rejected : PickAnswer.Picked;
        }
    }
}
