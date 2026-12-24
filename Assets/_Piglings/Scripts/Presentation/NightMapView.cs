using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Meta;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The night map's panel (#108): one row per campaign night — "Night 2", what's in it (hours, slices, wolfbots — from
    /// its NightDefinition), and what its dawn gives or gave (from the Campaign); locked nights say which night to win
    /// first; tonight's night carries the Tonight tag. Every number comes from the data, never typed here.
    /// </summary>
    public sealed class NightMapView : PickerPanelView
    {
        [SerializeField] private NightMapPicker picker;
        [Tooltip("The row marker's colour per status (placeholder until the art direction, #106).")]
        [SerializeField] private Color openMarkerColour = new Color(1f, 0.85f, 0.45f, 1f);
        [SerializeField] private Color wonMarkerColour = new Color(1f, 0.7f, 0.2f, 1f);
        [SerializeField] private Color lockedMarkerColour = new Color(0.5f, 0.5f, 0.5f, 1f);
        [Tooltip("The marker's sprite on a locked night (icon_lock). Empty = the laid-out marker, tinted.")]
        [SerializeField] private Sprite lockSprite;

        protected override BarnPicker Picker => picker;
        protected override UiLabel TitleKey => UiLabel.NightMapTitle;
        protected override bool IsLocked(int index) => picker.Entries[index].Status == NightStatus.Locked;

        protected override void Fill(TemplateSlot slot, int index, UiTextsDefinition texts)
        {
            var e = picker.Entries[index];
            slot.SetLabel(UiText.Fill(texts.nightMapName, ("night", (e.Index + 1).ToString())));
            if (e.Night != null)
                slot.SetDetail(UiText.Fill(texts.nightMapContents,
                    ("hours", e.Night.Thresholds.Count.ToString()), ("slices", e.Night.TowerHeight.ToString()),
                    ("wolfbots", e.Night.Robot != null ? e.Night.Robot.DisplayName : texts.nothing)));
            else slot.SetDetail(texts.nothing);

            string rewards = Rewards(e.Unlocks, texts);
            switch (e.Status)
            {
                case NightStatus.Locked:
                    slot.SetNote(UiText.Fill(texts.nightMapLocked, ("night", e.Index.ToString())));   // the night before it, 1-based
                    if (lockSprite != null) slot.SetSprite(lockSprite);
                    slot.Tint(lockedMarkerColour);
                    break;
                case NightStatus.Won:
                    slot.SetNote(rewards.Length == 0 ? texts.nightMapWon : UiText.Fill(texts.nightMapRewardWon, ("rewards", rewards)));
                    slot.Tint(wonMarkerColour);
                    break;
                default:
                    slot.SetNote(rewards.Length == 0 ? texts.nightMapNothingNew : UiText.Fill(texts.nightMapRewardOpen, ("rewards", rewards)));
                    slot.Tint(openMarkerColour);
                    break;
            }
            slot.ShowBadge(e.Tonight);
        }

        // "Bomb + 2 slices": the peg type and the slices a dawn on this night unlocks, from the Campaign.
        private static string Rewards(CampaignNight unlocks, UiTextsDefinition texts)
        {
            if (unlocks == null) return "";
            var parts = new List<string>();
            if (unlocks.unlocksOnDawn != null) parts.Add(UiText.Fill(texts.rewardPeg, ("peg", unlocks.unlocksOnDawn.DisplayName)));
            int slices = 0;
            if (unlocks.slicesOnDawn != null) foreach (var s in unlocks.slicesOnDawn) if (s != null) slices++;
            if (slices > 0) parts.Add(UiText.Fill(slices == 1 ? texts.rewardOneSlice : texts.rewardSlices, ("count", slices.ToString())));
            return string.Join(texts.rewardJoin, parts);
        }
    }
}
