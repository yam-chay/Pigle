using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Piglings.Simulation
{
    /// <summary>
    /// A picker row's click (#107): sits on the row template next to its TemplateSlot. The view (Presentation) clones the
    /// template and tells each clone its index; the click goes to the picker here, in Simulation, so no view ever calls
    /// something that changes the game. The click is wired in code — no On Click entry in the Inspector.
    /// </summary>
    public sealed class PickerRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private BarnPicker picker;
        [SerializeField] private Button button;

        public int Index { get; private set; } = -1;

        // The pointer on this row, for the view's press and hover look (views read, they take no input themselves).
        private bool _over, _down;
        public bool Hovered => _over && Pressable;
        public bool Held => _down && _over && Pressable;
        private bool Pressable => button != null && button.interactable;

        /// <summary>Which entry this row is, and whether it can be pressed (locked rows show, but greyed).</summary>
        public void Bind(int index, bool pressable)
        {
            Index = index;
            if (button != null) button.interactable = pressable;
        }

        private void Awake()
        {
            if (button == null) TryGetComponent(out button);
            if (button != null) button.onClick.AddListener(Click);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(Click);
        }

        public void OnPointerEnter(PointerEventData e) => _over = true;
        public void OnPointerExit(PointerEventData e) => _over = false;
        public void OnPointerDown(PointerEventData e) => _down = true;
        public void OnPointerUp(PointerEventData e) => _down = false;
        private void OnDisable() => _over = _down = false;

        private void Click()
        {
            if (picker != null && Index >= 0) picker.Choose(Index);
        }
    }
}
