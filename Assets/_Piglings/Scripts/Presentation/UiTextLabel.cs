using Piglings.Definitions;
using TMPro;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// A fixed label (a title, a button, a NEW RECORD tag) that takes its words from the UI Texts asset instead of from what
    /// was typed into the scene — so every word the player reads lives in one asset, ready to rewrite or translate.
    /// Put it on the TMP text, pick the Key, assign the same asset as NightSession ▸ Ui Texts. It writes once, at Start.
    /// It takes the asset itself, not the NightSession, because the title scene has no NightSession.
    /// Texts empty (or the key's text empty) = the scene's own text stays.
    /// </summary>
    public sealed class UiTextLabel : MonoBehaviour
    {
        [Tooltip("The UI Texts asset — the same one as NightSession ▸ Ui Texts. Empty = the text typed in the scene stays.")]
        [SerializeField] private UiTextsDefinition texts;
        [Tooltip("Which of the asset's fixed labels this text shows.")]
        [SerializeField] private UiLabel key;
        [Tooltip("The text to write into (filled with this object's own TMP text when the component is added).")]
        [SerializeField] private TMP_Text label;

        private void Reset() => label = GetComponent<TMP_Text>();

        private void Start()
        {
            if (texts == null || label == null) return;
            string text = texts.Label(key);
            if (!string.IsNullOrEmpty(text)) label.text = text;
        }
    }
}
