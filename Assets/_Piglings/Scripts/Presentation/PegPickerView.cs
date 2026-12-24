using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The peg picker's panel (#107): one row per campaign peg type — its sprite, its name, the copies owned; a locked
    /// type shows faded with the night whose dawn unlocks it (the same rule as the pegboard's ghosts). The types on the shelf
    /// are marked and tagged. While something would have to leave, every row says what a click does before it's made: "Takes the
    /// place of Bouncy" on a type that's off, "Next to leave the shelf" on the one that goes; and after a swap, who is out.
    /// </summary>
    public sealed class PegPickerView : PickerPanelView
    {
        [SerializeField] private PegPicker picker;

        protected override BarnPicker Picker => picker;
        protected override UiLabel TitleKey => UiLabel.PegPickerTitle;
        protected override bool IsLocked(int index) => !picker.Entries[index].Owned;
        protected override bool IsChosen(int index) => picker.Entries[index].OnShelf;
        protected override string Heading(string label, UiTextsDefinition texts) =>
            UiText.Fill(texts.pegPickerHeading, ("title", label), ("count", picker.ShelfSize.ToString()));

        protected override void Fill(TemplateSlot slot, int index, UiTextsDefinition texts)
        {
            var e = picker.Entries[index];
            slot.SetLabel(e.Peg.DisplayName);
            if (e.Peg.Sprite != null) slot.SetSprite(e.Peg.Sprite);
            else slot.Tint(e.Peg.FallbackTint);
            if (e.Owned)
            {
                slot.SetDetail(UiText.Fill(e.Copies == 1 ? texts.pickerOneCopy : texts.pickerCopies, ("count", e.Copies.ToString())));
                slot.SetNote(Note(e, texts));
            }
            else
            {
                slot.SetDetail(texts.pickerLocked);
                slot.SetNote(e.UnlockNight > 0 ? UiText.Fill(texts.pickerUnlockOn, ("night", e.UnlockNight.ToString())) : "");
            }
            slot.ShowBadge(e.OnShelf);
        }

        private string Note(PegPickerEntry e, UiTextsDefinition texts)
        {
            if (e.Peg == picker.LastIn && picker.LastOut != null)
                return UiText.Fill(texts.pegSwappedIn, ("peg", picker.LastOut.DisplayName));
            if (picker.NextOut == null) return "";
            if (!e.OnShelf) return UiText.Fill(texts.pegTakesPlace, ("peg", picker.NextOut.DisplayName));
            return e.Peg == picker.NextOut ? texts.pegNextOut : "";
        }
    }
}
