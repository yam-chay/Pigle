using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// One thing with one tag (#162), set in the Inspector with no code: the id of its words in Tips.asset, and the thing itself (every sprite
    /// under it, or a canvas rect).
    /// </summary>
    public sealed class TipArea : TipSource
    {
        [Tooltip("The words in Definitions/Tips.asset.")]
        [SerializeField] private string id;
        [Tooltip("Empty = this object.")]
        [SerializeField] private Transform thing;
        [Tooltip("Only while the game is here. Empty = whenever the thing is active.")]
        [SerializeField] private NightFlow flow;
        [SerializeField] private FlowState during = FlowState.BarnRoom;
        [Tooltip("A held finger means something else on it.")]
        [SerializeField] private bool mouseOnly;

        public override bool TryTip(in TipPoint hand, out TipSpot spot)
        {
            spot = new TipSpot { Id = id, MouseOnly = mouseOnly };
            if (flow != null && flow.State != during) return false;
            var on = thing != null ? thing : transform;
            if (!on.gameObject.activeInHierarchy) return false;
            if (on is RectTransform ui) return hand.On(ui, out spot.Area);
            if (!BarnBounds.TryOf(on, out var bounds) || !hand.On(bounds)) return false;
            spot.Area = hand.Of(bounds);
            return true;
        }
    }
}
