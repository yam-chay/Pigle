using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Meta;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The peg picker's panel (#107). On top, the shelf itself: one box per place, with the peg type in it or "Empty" — so a place
    /// left open is seen before the night starts. Below, one row per campaign peg type: its sprite, its name, the copies owned;
    /// types that go into the night are marked and tagged "In", new ones say "New", and a locked type shows faded with the night
    /// whose dawn unlocks it (the same rule as the pegboard's ghosts). A click that couldn't change anything says why on its row.
    /// </summary>
    public sealed class PegPickerView : PickerPanelView
    {
        [SerializeField] private PegPicker picker;
        [Tooltip("One place on the shelf, laid out once (marker = the peg's icon, label = its name or \"Empty\"). Cloned per place.")]
        [SerializeField] private TemplateSlot place;
        [Tooltip("A place's own background: with a peg type in it, and empty.")]
        [SerializeField] private Color filledColour = new Color(0.55f, 0.38f, 0.12f, 0.95f);
        [SerializeField] private Color emptyColour = new Color(0f, 0f, 0f, 0.45f);

        private List<TemplateSlot> _places = new List<TemplateSlot>();

        protected override BarnPicker Picker => picker;
        protected override UiLabel TitleKey => UiLabel.PegPickerTitle;
        protected override bool IsLocked(int index) => !picker.Entries[index].Owned;
        protected override bool IsChosen(int index) => picker.Entries[index].OnShelf;
        protected override string Heading(string label, UiTextsDefinition texts) =>
            UiText.Fill(texts.pegPickerPick, ("title", label), ("count", picker.Places.ToString()));

        protected override void Refilled(UiTextsDefinition texts)
        {
            if (place == null) return;
            if (_places.Count != picker.Places)
            {
                TemplateList.Clear(_places);
                _places = TemplateList.Build(place, null, picker.Places);
            }
            int next = 0;
            foreach (var e in picker.Entries)
                if (e.OnShelf && next < _places.Count) Show(_places[next++], e.Peg, texts);
            while (next < _places.Count) Show(_places[next++], null, texts);
        }

        private void Show(TemplateSlot slot, PegDefinition peg, UiTextsDefinition texts)
        {
            slot.SetLabel(peg != null ? peg.DisplayName : texts.pegPlaceEmpty);
            slot.Tint(peg != null && peg.Sprite == null ? peg.FallbackTint : Color.white);
            if (peg != null) slot.SetSprite(peg.Sprite);
            else slot.SetAlpha(0f);
            if (slot.TryGetComponent(out UnityEngine.UI.Graphic box)) box.color = peg != null ? filledColour : emptyColour;
        }

        protected override void Fill(TemplateSlot slot, int index, UiTextsDefinition texts)
        {
            var e = picker.Entries[index];
            slot.SetLabel(e.Peg.DisplayName);
            if (e.Peg.Sprite != null) slot.SetSprite(e.Peg.Sprite);
            else slot.Tint(e.Peg.FallbackTint);
            if (e.Owned)
            {
                slot.SetDetail(UiText.Fill(e.Copies == 1 ? texts.pickerOneCopy : texts.pickerCopies, ("count", e.Copies.ToString())));
                slot.SetNote(Note(e, index, texts));
            }
            else
            {
                slot.SetDetail(texts.pickerLocked);
                slot.SetNote(e.UnlockNight > 0 ? UiText.Fill(texts.pickerUnlockOn, ("night", e.UnlockNight.ToString())) : "");
            }
            slot.ShowBadge(e.OnShelf);
        }

        private string Note(PegPickerEntry e, int index, UiTextsDefinition texts)
        {
            if (index == picker.RefusedEntry && picker.RefusedWhy == ShelfPickKind.Full) return texts.pegShelfFull;
            if (index == picker.RefusedEntry && picker.RefusedWhy == ShelfPickKind.LastOne) return texts.pegLastOne;
            return e.New ? texts.pegNew : "";
        }
    }
}
