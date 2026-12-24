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
    /// (the click itself is Simulation's). A choice is answered on its row (Visuals ▸ Picking): it gives under the press, then pops
    /// and flashes. So the rows stay the same objects while the picker is open — only their words change. Each picker's view fills its own rows' words. Reads only.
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

        private sealed class Row
        {
            public PickerRow Click; public Graphic Background; public Color Colour;
            public float Press = 1f;                                // its size under the pointer, eased
            public float PickedAt = float.NegativeInfinity;         // unscaled time of its last answer…
            public PickAnswer Answer;                               // …and what it was
        }

        private List<TemplateSlot> _rows = new List<TemplateSlot>();
        private readonly List<Row> _looks = new List<Row>();        // the same order as _rows
        private bool _dirty = true;
        private float _alpha, _alphaVelocity;

        /// <summary>The picker this panel shows.</summary>
        protected abstract BarnPicker Picker { get; }
        /// <summary>The panel's title key in UI Texts.</summary>
        protected abstract UiLabel TitleKey { get; }
        /// <summary>Is this entry locked (shown, greyed, not pressable)?</summary>
        protected abstract bool IsLocked(int index);
        /// <summary>Is this entry marked as chosen? One entry by default; the peg picker marks everything on the shelf.</summary>
        protected virtual bool IsChosen(int index) => index == Picker.Selected;
        /// <summary>The title's words, when they carry a number ({title} filled in by the view). Default: the label as it is.</summary>
        protected virtual string Heading(string label, UiTextsDefinition texts) => label;
        /// <summary>The rows are being filled again: anything on the panel beside them.</summary>
        protected virtual void Refilled(UiTextsDefinition texts) { }
        /// <summary>Write one row's words, icon and tag.</summary>
        protected abstract void Fill(TemplateSlot slot, int index, UiTextsDefinition texts);

        protected virtual void OnEnable() { if (Picker != null) { Picker.Changed += MarkDirty; Picker.Picked += OnPicked; Picker.TakenBack += OnTakenBack; Picker.Rejected += OnRejected; } }
        protected virtual void OnDisable() { if (Picker != null) { Picker.Changed -= MarkDirty; Picker.Picked -= OnPicked; Picker.TakenBack -= OnTakenBack; Picker.Rejected -= OnRejected; } }

        private void MarkDirty() => _dirty = true;

        private void OnPicked(int entry) => Answer(entry, PickAnswer.Picked);
        private void OnTakenBack(int entry) => Answer(entry, PickAnswer.TakenBack);
        private void OnRejected(int entry) => Answer(entry, PickAnswer.Rejected);

        private void Answer(int entry, PickAnswer answer)
        {
            if (entry < 0 || entry >= _looks.Count) return;
            _looks[entry].PickedAt = Time.unscaledTime;
            _looks[entry].Answer = answer;
        }

        private void Start()
        {
            if (title != null && session != null)
            {
                string text = session.Texts.Label(TitleKey);
                if (!string.IsNullOrEmpty(text)) title.text = Heading(text, session.Texts);
            }
            Apply(0f);
        }

        private void LateUpdate()
        {
            bool open = Picker != null && Picker.IsOpen;
            if (open && _dirty) Rebuild();
            AnimateRows();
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
            Refilled(session.Texts);
            if (_rows.Count != Picker.Count)
            {
                TemplateList.Clear(_rows);
                _rows = TemplateList.Build(row, null, Picker.Count);
                _looks.Clear();
                foreach (var built in _rows)
                {
                    var look = new Row();
                    built.TryGetComponent(out look.Click);
                    built.TryGetComponent(out look.Background);
                    _looks.Add(look);
                }
            }
            var texts = session.Texts;
            for (int i = 0; i < _rows.Count; i++)
            {
                var slot = _rows[i];
                bool locked = IsLocked(i);
                Fill(slot, i, texts);
                _looks[i].Colour = locked ? lockedColour : IsChosen(i) ? selectedColour : rowColour;
                if (locked) slot.SetAlpha(lockedIconAlpha);
                // Pressable by what the entry is, not by the moment: during a choice's beat the picker refuses clicks itself, and
                // greying every row then would hide the beat.
                if (_looks[i].Click != null) _looks[i].Click.Bind(i, !locked);
            }
        }

        // Hover, press and the answer: a choice pops and flashes, taking back dips, a refusal shakes its head. Scale and tilt only: the
        // layout group keeps placing the rows as laid out.
        private void AnimateRows()
        {
            if (session == null || _rows.Count == 0) return;
            var feel = session.Visuals.Picking;
            for (int i = 0; i < _rows.Count; i++)
            {
                var look = _looks[i];
                float wanted = look.Click == null ? 1f : look.Click.Held ? feel.pressScale : look.Click.Hovered ? feel.hoverScale : 1f;
                look.Press = Mathf.Lerp(look.Press, wanted, 1f - Mathf.Exp(-Time.unscaledDeltaTime / feel.pressSeconds));
                float since = Time.unscaledTime - look.PickedAt;
                _rows[i].transform.localScale = Vector3.one * (look.Press * (look.Answer == PickAnswer.Picked ? feel.PopAt(since)
                                                                                   : look.Answer == PickAnswer.TakenBack ? feel.DipAt(since) : 1f));
                _rows[i].transform.localRotation = Quaternion.Euler(0f, 0f, look.Answer == PickAnswer.Rejected ? feel.RefuseAt(since) : 0f);
                if (look.Background == null) continue;
                var flash = feel.flashColour;
                flash.a = look.Colour.a;
                look.Background.color = Color.Lerp(look.Colour, flash, look.Answer == PickAnswer.Picked ? feel.FlashAt(since) : 0f);
            }
        }
    }
}
