using System.Collections.Generic;
using Piglings.Definitions;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>One kind the pig can throw, in the stone choice (#107, #159).</summary>
    public readonly struct WeaponPickerEntry
    {
        /// <summary>Null = a locked sack: something is in it, nobody says what.</summary>
        public readonly ThrowableDefinition Weapon;
        /// <summary>Its numbers, from the save (null for a sack).</summary>
        public readonly StoneFacts Facts;
        public bool Owned => Weapon != null;

        public WeaponPickerEntry(ThrowableDefinition weapon, StoneFacts facts) { Weapon = weapon; Facts = facts; }
    }

    /// <summary>
    /// The rules behind the stone choice (#107), opened by the stone pile on the rug: the campaign's weapons, and which one the pig takes.
    /// StoneChoice is the hand on it (#159). The Campaign's own weapon (the stone) and its More Weapons (#149: gravel, on trial) are all owned
    /// for now; Locked Sacks only shows how a longer row looks, until the design says what is won and when.
    ///
    /// Choosing changes nothing by itself: the pig holds the new kind, and the player may change his mind. NightFlow asks for it
    /// (HasNewWeapon) when he leaves, and Take saves it and reloads the scene (NightSession.PickWeapon).
    /// </summary>
    public sealed class WeaponPicker : BarnPicker
    {
        [Tooltip("Locked sacks after the owned kinds. 0 = only what the player has.")]
        [SerializeField, Range(0, 6)] private int lockedSacks = 0;

        private readonly List<WeaponPickerEntry> _entries = new List<WeaponPickerEntry>();

        /// <summary>The owned kinds first, then the sacks.</summary>
        public IReadOnlyList<WeaponPickerEntry> Entries => _entries;
        public override int Count => _entries.Count;
        public int Owned { get; private set; }

        /// <summary>The pig holds another kind than the one tonight was set up with.</summary>
        public bool HasNewWeapon => Selected >= 0 && Selected < _entries.Count && _entries[Selected].Owned && _entries[Selected].Weapon != session.Weapon;

        public override bool CanChoose(int index) => index >= 0 && index < _entries.Count && _entries[index].Owned;

        /// <summary>Saves the new kind and reloads the scene with it. False = nothing changed.</summary>
        public bool Take() => HasNewWeapon && session.PickWeapon(_entries[Selected].Weapon);

        protected override void Refresh()
        {
            // The choice hasn't been saved while the pig is still trying: opening again doesn't forget it.
            var chosen = Selected >= 0 && Selected < _entries.Count ? _entries[Selected].Weapon : null;
            _entries.Clear();
            Selected = -1;
            Owned = 0;
            if (session == null || session.Weapon == null) return;
            if (chosen == null) chosen = session.Weapon;
            foreach (var weapon in session.Campaign.Weapons())
            {
                if (weapon == chosen) Selected = _entries.Count;
                _entries.Add(new WeaponPickerEntry(weapon, FactsOf(weapon)));
            }
            Owned = _entries.Count;
            for (int i = 0; i < lockedSacks; i++) _entries.Add(default);
        }

        private StoneFacts FactsOf(ThrowableDefinition weapon)
        {
            var pieces = new int[weapon.EvolutionCount];
            var radius = new float[weapon.EvolutionCount];
            for (int e = 0; e < pieces.Length; e++) { pieces[e] = weapon.StonesPerThrowAt(e + 1); radius[e] = weapon.RadiusAt(e + 1); }
            return new StoneFacts(session.RuleOf(weapon), session.HitsOf(weapon), pieces, radius, weapon.Mass);
        }

        // The kind he already holds: nothing changes, so it isn't answered like a choice.
        protected override PickAnswer Chosen(int index)
        {
            if (index == Selected) return PickAnswer.Rejected;
            Selected = index;
            return PickAnswer.Picked;
        }
    }
}
