using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Piglings.Presentation
{
    /// <summary>
    /// One hour on the ladder (#139): a bar that fills upward, a line at its top, its name (or target) and its multiplier. NightScoreboard
    /// clones one per hour, places it and fills it. It only holds the parts.
    /// </summary>
    public sealed class HourRung : MonoBehaviour
    {
        [Tooltip("Stretched inside the bar's track from its foot: the code sets its top (anchor Max Y).")]
        [SerializeField] private Graphic fill;
        [SerializeField] private Graphic line;
        [Tooltip("\"Hour 1\" once passed; while ahead, the points it takes.")]
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text mult;

        public RectTransform Rect => (RectTransform)transform;

        public void SetTexts(string left, string right)
        {
            if (label != null) label.text = left;
            if (mult != null) mult.text = right;
        }

        /// <summary>
        /// The night's result (#148): the right text gets more room, for a throw's points. <paramref name="whole"/>: the left text takes the whole
        /// rung (the missing points). 0 = the night's own layout.
        /// </summary>
        public void Open(float result, bool whole)
        {
            if (label == null || mult == null) return;
            if (!_read) { _read = true; _labelRight = label.rectTransform.offsetMax.x; _multLeft = mult.rectTransform.offsetMin.x; }
            float width = Rect.rect.width;
            label.rectTransform.offsetMax = new Vector2(Mathf.Lerp(_labelRight, whole ? 0f : -width * 0.44f, result), label.rectTransform.offsetMax.y);
            mult.rectTransform.offsetMin = new Vector2(Mathf.Lerp(_multLeft, width * 0.54f, result), mult.rectTransform.offsetMin.y);
        }

        private bool _read;
        private float _labelRight, _multLeft;

        public void Paint(float filled, Color bar, Color text, Color multColour, Color rule)
        {
            if (fill != null)
            {
                var max = fill.rectTransform.anchorMax;
                max.y = Mathf.Clamp01(filled);
                fill.rectTransform.anchorMax = max;
                fill.enabled = filled > 0.001f;
                fill.color = bar;
            }
            if (label != null) label.color = text;
            if (mult != null) mult.color = multColour;
            if (line != null) line.color = rule;
        }
    }
}
