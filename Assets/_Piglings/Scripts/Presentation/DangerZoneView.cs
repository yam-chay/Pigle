using Piglings.Definitions;
using Piglings.Events;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The danger line's own picture, just below the breach line, hidden once the night is over.
    /// A warning only: it never ends or changes the night. Reads only.
    /// Put it on a thin SpriteRenderer lying along the DangerZone trigger.
    ///
    /// Off and lit (#143): NightLighting decides, since the line's light and its picture are one lamp, and calls Show every
    /// frame. A scene without that lighting keeps the plain strip in Warning Color.
    /// </summary>
    public sealed class DangerZoneView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private SpriteRenderer line;

        [Tooltip("The strip's colour without the night lighting. With it: Night Lighting ▸ Danger line warning.")]
        [SerializeField] private Color warningColor = new Color(1f, 0.25f, 0.2f, 0.35f);

        private SpriteRenderer _core, _flare;   // made at the first Show, children of the strip, so they follow its length
        private bool _shown;   // Show has the colours; false = the plain strip

        private void Reset() => line = GetComponent<SpriteRenderer>();

        private void Update()
        {
            if (line == null) return;
            line.enabled = session.State.Phase != NightPhase.Ended;
            if (!_shown) line.color = warningColor;
        }

        /// <summary>
        /// One frame of the lamp. <paramref name="lit"/>: 0 = off, 1 = lit. <paramref name="flare"/>: the bonus flare's strength,
        /// running out along the line from <paramref name="flareX"/> (world) as <paramref name="flareSpread"/> goes 0 to 1.
        /// </summary>
        public void Show(NightLightingDefinition look, Material unlit, float lit, float flare, float flareX, float flareSpread, Color flareColour)
        {
            if (line == null) return;
            _shown = true;
            line.color = Color.Lerp(look.LineOffColour, look.LineLitColour, lit);
            if (unlit == null) return;   // the core would be dimmed by the night: the strip alone still says off / lit
            if (_core == null) { _core = NewPart("Lit core", unlit, -0.01f); _flare = NewPart("Bonus flare", unlit, -0.02f); }

            bool visible = session.State.Phase != NightPhase.Ended;
            var core = look.LineCoreColour;
            core.a *= lit;
            _core.color = core;
            _core.enabled = visible && core.a > 0.001f;
            _core.transform.localScale = new Vector3(1f, look.LineCoreHeight, 1f);

            flareColour.a = flare;
            _flare.color = flareColour;
            _flare.enabled = visible && flare > 0.001f;
            if (!_flare.enabled) return;
            // In the strip's own space it is 1 long. Fast at first; it starts as a short dash, so the hit's place reads.
            float x = Mathf.Clamp(transform.InverseTransformPoint(new Vector3(flareX, transform.position.y, transform.position.z)).x, -0.5f, 0.5f);
            float reach = Mathf.Lerp(0.08f, 1f, 1f - (1f - flareSpread) * (1f - flareSpread));
            float left = Mathf.Max(-0.5f, x - reach), right = Mathf.Min(0.5f, x + reach);
            _flare.transform.localPosition = new Vector3((left + right) * 0.5f, 0f, _flare.transform.localPosition.z);
            _flare.transform.localScale = new Vector3(right - left, 1f, 1f);
        }

        /// <summary>The night lighting is off, or its warning is: back to the plain strip.</summary>
        public void Release()
        {
            _shown = false;
            if (_core != null) _core.enabled = _flare.enabled = false;
        }

        // The same square, in front of the strip by a hair (the scene's camera looks along +z), in its sorting layer and order.
        private SpriteRenderer NewPart(string partName, Material unlit, float z)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(line.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, z);
            var part = go.AddComponent<SpriteRenderer>();
            part.sprite = line.sprite;
            part.sharedMaterial = unlit;
            part.sortingLayerID = line.sortingLayerID;
            part.sortingOrder = line.sortingOrder;
            return part;
        }
    }
}
