using System.Collections.Generic;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// Where a thing in the barn room is drawn (#107): the union of every enabled renderer under it — the pegboard and its
    /// pegs, the rug and its stones, the pig's parts. The barn room has no colliders (nothing in the physics may meet it),
    /// so hover, click and the camera's picker spots all use the art's bounds, like the materials pile always did.
    /// No cache here (no static state): callers read it when something changes, not every frame.
    /// </summary>
    public static class BarnBounds
    {
        /// <summary>False when nothing under <paramref name="root"/> is drawn (no renderer, or all hidden).</summary>
        public static bool TryOf(Transform root, out Bounds bounds)
        {
            bounds = default;
            if (root == null) return false;
            var found = new List<Renderer>();
            root.GetComponentsInChildren(false, found);
            bool any = false;
            foreach (var r in found)
            {
                // Particle and trail renderers can stretch far from the thing; the art is what's pointed at.
                if (r == null || !r.enabled || !(r is SpriteRenderer || r is MeshRenderer)) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return any;
        }

        /// <summary>Is <paramref name="point"/> inside <paramref name="bounds"/> grown by <paramref name="padding"/> on every side (2D)?</summary>
        public static bool Contains(Bounds bounds, Vector2 point, float padding)
        {
            bounds.Expand(padding * 2f);
            return point.x >= bounds.min.x && point.x <= bounds.max.x && point.y >= bounds.min.y && point.y <= bounds.max.y;
        }
    }
}
