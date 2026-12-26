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
    /// their stones and evolution, the equipped one marked. The Campaign's own weapon (the stone) and its
    /// More Weapons (#149: gravel, on trial) are all owned for now. When dawns give weapons, locked ones show under a lock;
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
            // A trial (#149): every weapon of the campaign is owned. The night hasn't begun, so the save's numbers are what the pig takes.
            foreach (var weapon in session.Campaign.Weapons())
            {
                bool equipped = weapon == session.Weapon;
                if (equipped) Selected = _entries.Count;
                _entries.Add(new WeaponPickerEntry(weapon, true, equipped, equipped ? session.StoneAtStart : session.StatusOf(weapon)));
            }
        }

        // The equipped weapon again: nothing changes, so it isn't answered like a choice. (With one weapon that's every click.)
        protected override PickAnswer Chosen(int index)
        {
            Selected = index;
            // Another one: the scene starts again with it in the pig's hand.
            return !_entries[index].Equipped && session.PickWeapon(_entries[index].Weapon) ? PickAnswer.Picked : PickAnswer.Rejected;
        }
    }
}
