using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// The landing line. A falling ball or stone that touches it has landed: its chain counts it as gone. It keeps its top edge a
    /// little above the bottom of the night's picture (#144), so the chain ends, scores and sounds on screen. What landed is out of
    /// play but falls on out of the picture (Fall Out Seconds), so nothing blinks out in view.
    /// Climbers pass through it: only a robot that is Falling reacts.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class GroundZone : MonoBehaviour
    {
        [Tooltip("The camera whose Night frame this follows. Empty = the zone stays where the scene has it.")]
        [SerializeField] private CameraDirector director;
        [Tooltip("How far above the bottom of the night's picture things land (world units). The lowest holds end about 0.45 above the " +
                 "wall's foot: keep it well under that, or balls land before their last bounce.")]
        [SerializeField, Min(0f)] private float margin = 0.1f;
        [Tooltip("How long a landed ball or stone keeps falling, out of play, before it is destroyed.")]
        [SerializeField, Min(0f)] private float fallOutSeconds = 0.5f;

        private Collider2D _zone;

        public float FallOutSeconds => fallOutSeconds;

        private void Awake()
        {
            _zone = GetComponent<Collider2D>();
            if (director == null)
                Debug.LogWarning("GroundZone: no Camera Director, so chains end where the scene has this zone (maybe under the picture). " +
                                 "Run Piglings ▸ Test build ▸ Set up open scene.", this);
        }

        // Read again every step, not once: the frame follows tonight's tower, and the night can change without a reload.
        // PoseOf is only arithmetic.
        private void FixedUpdate()
        {
            if (director == null) return;
            float move = LandingLine.Y(director.PoseOf(CameraFrame.Night), margin) - _zone.bounds.max.y;
            if (Mathf.Abs(move) > 0.001f) transform.position += new Vector3(0f, move, 0f);
        }
    }
}
