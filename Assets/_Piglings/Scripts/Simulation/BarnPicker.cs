using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>What a click on an entry came to: something was chosen, something was taken back, or nothing changed.</summary>
    public enum PickAnswer { Picked, TakenBack, Rejected }

    /// <summary>
    /// One of the barn's pickers (#107): the peg shelf, the stone pile, the night map (the materials pile has its own
    /// SlicePicker, which drags slices in the world). The same contract as the SlicePicker: NightFlow decides WHEN —
    /// Begin() once the camera has reached the spot, End() when the state is left — and the picker owns HOW (what can be
    /// chosen, what a choice does). Views (Presentation) read the entries and Selected and listen to Changed; the hand
    /// (PegDrum, NightMoon, StoneChoice) calls Choose, so input stays in Simulation.
    /// </summary>
    public abstract class BarnPicker : MonoBehaviour
    {
        [SerializeField] protected NightSession session;
        [SerializeField] protected NightFlow flow;

        /// <summary>Between Begin and End: the camera is on the spot and the panel shows.</summary>
        public bool IsOpen { get; private set; }
        /// <summary>The entry shown as chosen; -1 = none.</summary>
        public int Selected { get; protected set; } = -1;
        /// <summary>How many entries there are (owned and locked).</summary>
        public abstract int Count { get; }
        /// <summary>Begin, End, a choice: the views redraw.</summary>
        public event System.Action Changed;
        /// <summary>
        /// A choice was made (its entry): the moment to answer it — the row's beat, the hop in the world, and the sound hook.
        /// Raised after the choice has happened, never for a refused click.
        /// </summary>
        public event System.Action<int> Picked;
        /// <summary>An entry was taken back (a peg type off the shelf). Something changed, but nothing was chosen: a quieter answer.</summary>
        public event System.Action<int> TakenBack;
        /// <summary>A pressable entry was clicked and nothing changed (the shelf is full). Never looks or sounds like a choice.</summary>
        public event System.Action<int> Rejected;

        /// <summary>Can this entry be chosen? Locked entries never can — they show, under a lock.</summary>
        public abstract bool CanChoose(int index);

        public void Begin()
        {
            if (IsOpen) return;
            IsOpen = true;
            Opened();
            Refresh();
            Changed?.Invoke();
        }

        public void End()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Closed();
            Changed?.Invoke();
        }

        /// <summary>Read the entries now, before it opens: what's drawn in the world is already in the picture while the camera comes.</summary>
        public void Peek() { if (!IsOpen) Refresh(); }

        /// <summary>A row was clicked. Refused (and logged) when closed, while the debug panel is up, or for a locked entry.</summary>
        public void Choose(int index)
        {
            if (!IsOpen || session == null || session.GameplayInputBlocked || index < 0 || index >= Count || !CanChoose(index))
            {
                Debug.Log($"{GetType().Name}: entry {index + 1} clicked but refused (open {IsOpen}, can choose " +
                          $"{(index >= 0 && index < Count && CanChoose(index))}).", this);
                return;
            }
            Answer(index, Chosen(index));
        }

        /// <summary>Something happened to an entry: the views redraw, then the answer that belongs to it.</summary>
        protected void Answer(int index, PickAnswer answer)
        {
            Changed?.Invoke();
            switch (answer)
            {
                case PickAnswer.Picked: Picked?.Invoke(index); break;
                case PickAnswer.TakenBack: TakenBack?.Invoke(index); break;
                default: Rejected?.Invoke(index); break;
            }
        }

        /// <summary>Read the entries again from the Campaign and the save (on every Begin: the save can change between visits).</summary>
        protected abstract void Refresh();

        /// <summary>The picker opened or closed: forget what belonged to the last visit.</summary>
        protected virtual void Opened() { }
        protected virtual void Closed() { }

        /// <summary>What choosing does, and how it should be answered. Only called for an entry CanChoose allowed.</summary>
        protected abstract PickAnswer Chosen(int index);
    }
}
