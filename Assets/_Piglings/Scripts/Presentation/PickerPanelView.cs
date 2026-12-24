using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Piglings.Presentation
{
    /// <summary>
    /// What every barn picker's panel shares (#107): it fades in once the camera has reached the spot (the picker's
    /// Begin) and out when the player goes back; one row per entry, cloned from a laid-out TemplateSlot (TemplateList),
    /// rebuilt whenever the picker changes; the chosen row and the locked rows tinted; each row's PickerRow told its index
    /// (the click itself is Simulation's). Each picker's view fills its own rows' words. Reads only.
    /// Placeholder look until the art direction (#106): the rows are plain tinted panels.
    /// </summary>
    public abstract class PickerPanelView : MonoBehaviour
    {
        [SerializeField] protected NightSession session;
        [Tooltip("The whole panel: faded in while the picker is open, and only clickable then.")]
        [SerializeField] private CanvasGroup group;
        [Tooltip("The panel's title (its words come from UI Texts).")]
        [SerializeField] private TMP_Text title;
        [Tooltip("The row laid out once: a TemplateSlot with a PickerRow (and a Button) on it. Cloned per entry; hidden itself.")]
        [SerializeField] private TemplateSlot row;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.2f;

        [Header("Row tints (the row's own background Image)")]
        [SerializeField] private Color rowColour = new Color(0.16f, 0.12f, 0.09f, 0.85f);
        [SerializeField] private Color selectedColour = new Color(0.55f, 0.38f, 0.12f, 0.95f);
        [SerializeField] private Color lockedColour = new Color(0.1f, 0.1f, 0.1f, 0.6f);
        [Tooltip("A locked row's marker (its icon) at this alpha — shown, not hidden.")]
        [SerializeField, Range(0f, 1f)] private float lockedIconAlpha = 0.35f;

        private List<TemplateSlot> _rows = new List<TemplateSlot>();
        private bool _dirty = true;
        private float _alpha, _alphaVelocity;

        /// <summary>The picker this panel shows.</summary>
        protected abstract BarnPicker Picker { get; }
        /// <summary>The panel's title key in UI Texts.</summary>
        protected abstract UiLabel TitleKey { get; }
        /// <summary>Is this entry locked (shown, greyed, not pressable)?</summary>
        protected abstract bool IsLocked(int index);
        /// <summary>Write one row's words, icon and tag.</summary>
        protected abstract void Fill(TemplateSlot slot, int index, UiTextsDefinition texts);

        protected virtual void OnEnable() { if (Picker != null) Picker.Changed += MarkDirty; }
        protected virtual void OnDisable() { if (Picker != null) Picker.Changed -= MarkDirty; }

        private void MarkDirty() => _dirty = true;

        private void Start()
        {
            if (title != null && session != null)
            {
                string text = session.Texts.Label(TitleKey);
                if (!string.IsNullOrEmpty(text)) title.text = text;
            }
            Apply(0f);
        }

        private void LateUpdate()
        {
            bool open = Picker != null && Picker.IsOpen;
            if (open && _dirty) Rebuild();
            _alpha = Mathf.SmoothDamp(_alpha, open ? 1f : 0f, ref _alphaVelocity, fadeSeconds);
            if (!open && _alpha < 0.01f) _alpha = 0f;
            Apply(_alpha);
            if (group != null) group.interactable = group.blocksRaycasts = open;
        }

        private void Apply(float alpha)
        {
            if (group != null) group.alpha = alpha;
        }

        private void Rebuild()
        {
            _dirty = false;
            if (row == null || session == null) return;
            TemplateList.Clear(_rows);
            _rows = TemplateList.Build(row, null, Picker.Count);
            var texts = session.Texts;
            for (int i = 0; i < _rows.Count; i++)
            {
                var slot = _rows[i];
                bool locked = IsLocked(i);
                Fill(slot, i, texts);
                if (slot.TryGetComponent(out Graphic background))
                    background.color = locked ? lockedColour : i == Picker.Selected ? selectedColour : rowColour;
                if (locked) slot.SetAlpha(lockedIconAlpha);
                if (slot.TryGetComponent(out PickerRow click)) click.Bind(i, Picker.CanChoose(i));
            }
        }
    }
}
