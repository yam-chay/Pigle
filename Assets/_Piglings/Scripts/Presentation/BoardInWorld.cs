using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The ladder board is on the screen's canvas, but it stands in the world (#148): when the camera leaves the Night frame after the night, the
    /// board stays where it was, beside the barn, and its post reaches the ground. During the night it doesn't move at all.
    /// Put it on the board (inside the 16:9 frame). Reads only.
    /// </summary>
    public sealed class BoardInWorld : MonoBehaviour
    {
        [SerializeField] private NightFlow flow;
        [SerializeField] private CameraDirector director;
        [SerializeField] private Camera cam;
        [Tooltip("The board's post: it hangs from its top, so only its height changes.")]
        [SerializeField] private RectTransform post;
        [SerializeField] private float groundY = -0.05f;

        private RectTransform Rect => (RectTransform)transform;
        private Vector2 _home, _postSize;
        private bool _away;

        private void Awake()
        {
            _home = Rect.anchoredPosition;
            if (post != null) _postSize = post.sizeDelta;
        }

        private void LateUpdate()
        {
            if (flow == null || director == null || cam == null) return;
            // Leaving too: the doors are still in the picture while the scene reloads. Not a retry, which never left the night.
            bool away = (FlowSteps.IsAfterNight(flow.State) && flow.State != FlowState.PostRun) || flow.State == FlowState.Descending
                        || (flow.State == FlowState.Leaving && !flow.Retrying);
            if (!away && !_away) return;
            _away = away;
            var frame = (RectTransform)Rect.parent;
            Vector2 size = frame.rect.size;
            if (!away)
            {
                Rect.anchoredPosition = _home;
                Rect.localScale = Vector3.one;
                if (post != null) post.sizeDelta = _postSize;
                return;
            }
            // Its top left corner, from the picture's middle (it's laid out from the frame's top left).
            float half = size.y / 2f;
            var night = director.PoseOf(CameraFrame.Night);
            Vector3 eye = cam.transform.position;
            var (x, y, scale) = BoardPlace.At(_home.x - size.x / 2f, _home.y + half, half, night, eye.x - director.HomeX, eye.y, cam.orthographicSize);
            Rect.anchoredPosition = new Vector2(x + size.x / 2f, y - half);
            Rect.localScale = new Vector3(scale, scale, 1f);
            if (post != null) post.sizeDelta = new Vector2(_postSize.x, Mathf.Max(_postSize.y, BoardPlace.PostLength(_home.y + half + post.anchoredPosition.y, half, night, groundY)));
        }
    }
}
