using System;
using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The builder's heap in the barn room (#147) shows exactly the materials the player has: straw, then wood leaning on it, then
    /// bricks at its foot. A material not won yet simply isn't there. When last night's dawn brought a material that isn't on the
    /// tower yet, the heap calls for it: its rim stays lit, and every few seconds it hops and throws short rays, until the player
    /// has opened the material choice. The hover look is MaterialsPileView's, as on every barn spot. Reads only.
    /// </summary>
    public sealed class MaterialsHeapView : MonoBehaviour
    {
        /// <summary>One drawing of the heap and the materials it needs.</summary>
        [Serializable]
        public sealed class Look
        {
            [Tooltip("The player must own all of these for this drawing.")]
            public WallSliceDefinition[] materials = new WallSliceDefinition[0];
            public Sprite heap;
            [Tooltip("Its rim: white, tinted by the renderer. Same pivot as the heap.")]
            public Sprite rim;
        }

        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [Tooltip("From the fewest materials to the most: the last one the player has everything for is shown.")]
        [SerializeField] private Look[] looks = new Look[0];
        [SerializeField] private SpriteRenderer heap;
        [Tooltip("The hover rim (MaterialsPileView drives its alpha).")]
        [SerializeField] private SpriteRenderer glow;

        [Header("Something new in it")]
        [Tooltip("A second rim, lit while there's something new.")]
        [SerializeField] private SpriteRenderer newRim;
        [SerializeField] private SpriteRenderer newRays;
        [Tooltip("Seconds between two calls, and how long the rays of one stay.")]
        [SerializeField, Min(0.5f)] private float callEvery = 5f;
        [SerializeField, Min(0.1f)] private float raySeconds = 2f;
        [Tooltip("How high it hops when it calls (world units), and for how long.")]
        [SerializeField, Min(0f)] private float hopHeight = 0.05f;
        [SerializeField, Min(0.05f)] private float hopSeconds = 0.42f;

        private Vector3 _rest;
        private bool _new;
        private float _calledFor;   // seconds in the room since the first call

        private void Start()
        {
            _rest = transform.localPosition;
            if (session == null) { Debug.LogWarning("MaterialsHeapView: set Session.", this); return; }
            session.NightChanged += Refresh;
            Refresh();
        }

        private void OnDestroy() { if (session != null) session.NightChanged -= Refresh; }

        private void Refresh()
        {
            var owned = session.SlicesToChoose();
            Look shown = null;
            foreach (var look in looks)
                if (look != null && (shown == null || HasAll(owned, look.materials))) shown = look;   // the first one is the fallback
            if (shown != null)
            {
                if (heap != null) heap.sprite = shown.heap;
                if (glow != null) glow.sprite = shown.rim;
                if (newRim != null) newRim.sprite = shown.rim;
            }
            _new = HasNew(owned);
            _calledFor = 0f;
        }

        private static bool HasAll(List<WallSliceDefinition> owned, WallSliceDefinition[] needed)
        {
            foreach (var slice in needed) if (slice != null && !owned.Contains(slice)) return false;
            return true;
        }

        // New = won at the last dawn and not built with yet. NightIndex counts from 0, the unlocking night from 1: after Next night the
        // two are equal, after To the barn (the same night again) the unlocking one is 1 more. Only owned slices are asked, so it never
        // calls before the dawn. Worked out from what the profile already says, so nothing more is saved.
        private bool HasNew(List<WallSliceDefinition> owned)
        {
            foreach (var slice in owned)
            {
                int night = session.SliceUnlockNight(slice);
                if (night <= 0 || (night != session.NightIndex && night != session.NightIndex + 1)) continue;
                bool used = false;
                foreach (var on in session.TowerSlices) used |= on == slice;
                if (!used) return true;
            }
            return false;
        }

        private void LateUpdate()
        {
            if (flow != null && flow.State == FlowState.Tower) _new = false;   // seen
            bool calling = _new && (flow == null || flow.State == FlowState.BarnRoom);
            if (calling) _calledFor += Time.deltaTime;
            float t = calling ? Mathf.Repeat(_calledFor, callEvery) : callEvery;

            float hop = t < hopSeconds ? t / hopSeconds : 0f;
            transform.localPosition = _rest + Vector3.up * (4f * hopHeight * hop * (1f - hop));
            Fade(newRim, calling ? 1f : 0f);
            // The rays come up with the hop and fade at the end of their time.
            float rays = t < raySeconds ? Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((raySeconds - t) / 0.4f) : 0f;
            Fade(newRays, rays);
        }

        private static void Fade(SpriteRenderer look, float alpha)
        {
            if (look == null) return;
            look.enabled = alpha > 0f;
            var c = look.color;
            c.a = alpha;
            look.color = c;
        }
    }
}
