using System.Collections.Generic;
using Piglings.Events;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The straw floor catching fire (#149): the whole floor flares up in the wall's colour for a moment, so it's clear why everyone on it fell.
    /// It waits out the bomb's own frozen frame by itself, because it runs on game time. Flat on purpose, until the fire is drawn.
    /// Reads only.
    /// </summary>
    public sealed class WallFireView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private PegBoard board;
        [Tooltip("A sprite material the night's lights don't dim (Sprite-Unlit-Default). Empty = the default.")]
        [SerializeField] private Material material;
        [SerializeField, Min(0.05f)] private float seconds = 0.6f;
        [SerializeField, Range(0f, 1f)] private float strength = 0.7f;
        [Tooltip("Over the wall and its pegs, under the wolfbots.")]
        [SerializeField] private int orderOverTheWall = 1;

        private sealed class Flare { public SpriteRenderer Look; public float Left; public Color Colour; }

        private readonly List<Flare> _flares = new List<Flare>();

        private void Start() => session.Bus.Subscribe<WallFired>(OnWallFired);
        private void OnDestroy() { if (session != null && session.Bus != null) session.Bus.Unsubscribe<WallFired>(OnWallFired); }

        private void OnWallFired(WallFired e)
        {
            if (e.Effect != WallEffect.Burns || board == null || e.Socket < 0 || e.Socket >= board.SocketCount) return;
            var hold = board.HoldAt(e.Socket);
            // The floor's own picture again, painted over in one colour: exactly its shape and size, in the wide barn too.
            var floor = hold.transform.parent != null ? hold.transform.parent.GetComponent<SpriteRenderer>() : null;
            if (floor == null || hold.Wall == null) return;
            var look = new GameObject("Fire").AddComponent<SpriteRenderer>();
            look.transform.SetParent(floor.transform, worldPositionStays: false);
            look.sprite = floor.sprite;
            if (material != null) look.sharedMaterial = material;
            look.sortingLayerID = floor.sortingLayerID;
            look.sortingOrder = floor.sortingOrder + orderOverTheWall;
            var flare = new Flare { Look = look, Left = seconds, Colour = hold.Wall.PieceColour };
            _flares.Add(flare);
            Paint(flare);
        }

        private void Update()
        {
            for (int i = _flares.Count - 1; i >= 0; i--)
            {
                var flare = _flares[i];
                flare.Left -= Time.deltaTime;
                if (flare.Look == null) { _flares.RemoveAt(i); continue; }
                if (flare.Left <= 0f) { Destroy(flare.Look.gameObject); _flares.RemoveAt(i); continue; }
                Paint(flare);
            }
        }

        // Quick up, slow down, with a flicker.
        private void Paint(Flare flare)
        {
            float gone = 1f - Mathf.Clamp01(flare.Left / seconds);
            float glow = Mathf.Clamp01(gone / 0.12f) * (1f - Mathf.Clamp01((gone - 0.12f) / 0.88f));
            float flicker = 0.85f + 0.15f * Mathf.Sin(gone * 60f);
            var c = flare.Colour;
            flare.Look.color = new Color(c.r, c.g, c.b, strength * glow * flicker);
        }
    }
}
