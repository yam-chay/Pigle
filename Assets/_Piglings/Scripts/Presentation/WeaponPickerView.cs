using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The main-weapon picker's panel (#107): one row per weapon — its look at its evolution, its name, the stones it
    /// brings into the night and the next evolution; the equipped one carries the Equipped tag; a locked one would show
    /// faded (none today: the Campaign has one weapon).
    /// </summary>
    public sealed class WeaponPickerView : PickerPanelView
    {
        [SerializeField] private WeaponPicker picker;

        protected override BarnPicker Picker => picker;
        protected override UiLabel TitleKey => UiLabel.WeaponPickerTitle;
        protected override bool IsLocked(int index) => !picker.Entries[index].Owned;

        protected override void Fill(TemplateSlot slot, int index, UiTextsDefinition texts)
        {
            var e = picker.Entries[index];
            slot.SetLabel(e.Weapon.DisplayName);
            slot.SetSprite(e.Weapon.SpriteFor(e.Status.Level));
            if (!e.Owned)
            {
                slot.SetDetail(texts.pickerLocked);
                slot.SetNote("");
                slot.ShowBadge(false);
                return;
            }
            slot.SetDetail(UiText.Fill(texts.stoneCount, ("count", e.Status.Stones.ToString())));
            slot.SetNote(e.Status.NextEvolutionStones < 0 ? texts.fullyEvolved
                : UiText.Fill(texts.nextEvolution, ("stones", e.Status.NextEvolutionStones.ToString())));
            slot.ShowBadge(e.Equipped);
        }
    }
}
