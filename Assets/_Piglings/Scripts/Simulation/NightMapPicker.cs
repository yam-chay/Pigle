using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Meta;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>One night on the night map (#108): its place in the campaign, its content and what a dawn on it gives.</summary>
    public readonly struct NightMapEntry
    {
        public readonly int Index;               // 0-based; the player reads Index + 1
        public readonly NightDefinition Night;   // hours, tower height, the wolfbots — its own content
        public readonly CampaignNight Unlocks;   // what a dawn on it unlocks (a peg type, slices)
        public readonly NightStatus Status;      // Locked / Open / Won, from the save (CampaignPlan.StatusOf)
        public readonly bool Tonight;            // the night the save is on: the barn room behind the map is its day phase

        public NightMapEntry(int index, NightDefinition night, CampaignNight unlocks, NightStatus status, bool tonight)
        {
            Index = index; Night = night; Unlocks = unlocks; Status = status; Tonight = tonight;
        }
    }

    /// <summary>
    /// The night map (#108), opened by clicking the pig in the barn room (#107): every night of the campaign — locked, open
    /// or won — with what it contains, read from the Campaign and each NightDefinition, never typed into the UI. Picking an
    /// open or won night plays its confirm beat first (Visuals ▸ Picking ▸ Confirm Seconds), then goes to its day phase
    /// (NightFlow.PlayNight: tonight → back to the barn room; another night → the tower changes in view, then its barn room). Replaces the debug panel's night select (M10.H / M11.T4) for players;
    /// the F2 panel keeps its own shortcut.
    /// </summary>
    public sealed class NightMapPicker : BarnPicker
    {
        private readonly List<NightMapEntry> _entries = new List<NightMapEntry>();
        private int _going = -1;   // the night chosen, its beat still playing; -1 = none
        private float _goAt;

        public IReadOnlyList<NightMapEntry> Entries => _entries;
        public override int Count => _entries.Count;

        public override bool CanChoose(int index) =>
            index >= 0 && index < _entries.Count && _entries[index].Status != NightStatus.Locked && _going < 0
            && flow != null && flow.CanPlayNight;

        protected override void Refresh()
        {
            _entries.Clear();
            Selected = -1;
            var campaign = session != null ? session.Campaign : null;
            var plan = session != null ? session.Plan : null;
            if (campaign == null || plan == null) return;
            for (int i = 0; i < campaign.Nights.Count && i < plan.NightCount; i++)
            {
                var entry = campaign.Nights[i];
                _entries.Add(new NightMapEntry(i, entry != null ? entry.night : null, entry, plan.StatusOf(session.Profile, i),
                                               i == session.NightIndex));
            }
            // The map opens on tonight's night, so the player sees where they are first.
            Selected = session.NightIndex >= 0 && session.NightIndex < _entries.Count ? session.NightIndex : -1;
        }

        /// <summary>
        /// The moon came down on a night (#125): it's the night now, right here, with the tower rebuilt to it; the map stays open. Tonight again
        /// counts as a choice too. False = refused, nothing changed. (Choose is the other way in: it leaves the map, and the tower
        /// changes by itself.)
        /// </summary>
        public bool Take(int index)
        {
            if (!IsOpen || session == null || _going >= 0 || index < 0 || index >= _entries.Count || _entries[index].Status == NightStatus.Locked) return false;
            if (index != session.NightIndex && !session.ChangeNight(index))
            {
                Debug.LogError($"NightMapPicker: couldn't change to night {index + 1} — still night {session.NightIndex + 1}.", this);
                return false;
            }
            Refresh();
            Answer(index, PickAnswer.Picked);
            return true;
        }

        protected override PickAnswer Chosen(int index)
        {
            Selected = index;
            _going = index;
            _goAt = Time.unscaledTime + session.Visuals.Picking.confirmSeconds;
            return PickAnswer.Picked;
        }

        // The beat is over: go. (Back or Esc during the beat closes the picker, and the choice with it.)
        private void Update()
        {
            if (_going < 0 || Time.unscaledTime < _goAt || session.GameplayInputBlocked) return;
            int night = _going;
            _going = -1;
            flow.PlayNight(night);
        }

        protected override void Opened() => _going = -1;
        protected override void Closed() => _going = -1;
    }
}
