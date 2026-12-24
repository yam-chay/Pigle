using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// Keeps a screen-space UI area exactly on the game's 16:9 frame (#107 review): a Screen Space - Overlay canvas covers
    /// the whole window, black bars included (FixedAspect draws the game into a centred 16:9 camera rect). Put this on a
    /// child RectTransform of the canvas; lay the panels out inside it at the Reference size (1920×1080, the same as the
    /// game's other canvases). Every frame it sits on the camera's rect and scales to it — so the panels keep one layout
    /// and one type scale in landscape, portrait or any window, and never run over the bars. Reads only.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class GameFrameRect : MonoBehaviour
    {
        [Tooltip("The game camera (the one with FixedAspect): its rect is the game frame.")]
        [SerializeField] private Camera cam;
        [Tooltip("The size the panels inside are laid out at (reference units). Match the canvases' Reference Resolution.")]
        [SerializeField] private Vector2 reference = new Vector2(1920f, 1080f);

        private RectTransform _rect;
        private Canvas _canvas;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>();
        }

        private void LateUpdate()
        {
            if (cam == null || _canvas == null) return;
            var root = _canvas.rootCanvas;
            float canvasScale = root != null && root.scaleFactor > 0f ? root.scaleFactor : 1f;
            Rect pixels = cam.pixelRect;   // the 16:9 frame inside the window, in screen pixels

            // Fit the reference box into the frame (both are 16:9, so width and height agree; min keeps any mismatch inside).
            float scale = Mathf.Min(pixels.width / reference.x, pixels.height / reference.y) / canvasScale;
            _rect.anchorMin = _rect.anchorMax = _rect.pivot = new Vector2(0.5f, 0.5f);
            _rect.sizeDelta = reference;
            _rect.localScale = new Vector3(scale, scale, 1f);
            Vector2 screenCentre = new Vector2(Screen.width, Screen.height) * 0.5f;
            _rect.anchoredPosition = (pixels.center - screenCentre) / canvasScale;
        }
    }
}
