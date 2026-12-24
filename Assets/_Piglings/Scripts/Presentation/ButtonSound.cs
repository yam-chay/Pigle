using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Piglings.Presentation
{
    /// <summary>
    /// A button's hover and press sounds (#123). Sits next to the Button; Piglings ▸ Audio ▸ 2 puts one on every button in the
    /// scene. A component on the button, not a list on the AudioDirector: the pickers clone their row, and a clone brings
    /// this along. It answers the press, not the click: Retry reloads the scene on the click, which would cut the sound off.
    /// A greyed-out button is silent.
    /// </summary>
    public sealed class ButtonSound : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, ISubmitHandler
    {
        [SerializeField] private AudioDirector director;
        [SerializeField] private Button button;

        private bool Ready => director != null && button != null && button.IsActive() && button.IsInteractable();

        public void OnPointerEnter(PointerEventData e) { if (Ready) director.PlayUiHover(); }
        public void OnPointerDown(PointerEventData e) { if (Ready && e.button == PointerEventData.InputButton.Left) director.PlayUiClick(); }
        public void OnSubmit(BaseEventData e) { if (Ready) director.PlayUiClick(); }
    }
}
