using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The peg picker's panel (#107): one row per campaign peg type — its sprite, its name, the copies owned; a locked
    /// type shows faded with the night whose dawn unlocks it (the same rule as the pegboard's ghosts).
    /// </summary>
    public sealed class PegPickerView : PickerPanelView
    {
        [SerializeField] private PegPicker picker;

        protected override BarnPicker Picker => picker;
        protected override UiLabel TitleKey => UiLabel.PegPickerTitle;
        protected override bool IsLocked(int index) => !picker.Entries[index].Owned;

        protected override void Fill(TemplateSlot slot, int index, UiTextsDefinition texts)
        {
            var e = picker.Entries[index];
            slot.SetLabel(e.Peg.DisplayName);
            if (e.Peg.Sprite != null) slot.SetSprite(e.Peg.Sprite);
            else slot.Tint(e.Peg.FallbackTint);
            if (e.Owned)
            {
                slot.SetDetail(UiText.Fill(e.Copies == 1 ? texts.pickerOneCopy : texts.pickerCopies, ("count", e.Copies.ToString())));
                slot.SetNote("");
            }
            else
            {
                slot.SetDetail(texts.pickerLocked);
                slot.SetNote(e.UnlockNight > 0 ? UiText.Fill(texts.pickerUnlockOn, ("night", e.UnlockNight.ToString())) : "");
            }
            slot.ShowBadge(false);
        }
    }
}
