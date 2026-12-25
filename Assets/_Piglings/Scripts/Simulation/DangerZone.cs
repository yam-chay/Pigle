using System.Collections.Generic;
using Piglings.Events;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// Trigger a little below the roof line (BarnTopZone). A climbing robot crossing it is about
    /// to breach: publishes RobotEnteredDangerZone, once per robot, all night long.
    ///
    /// It also marks the robot (TouchLine, #143): knocked off from here on, it pays a bonus that grows until the roof.
    /// Not a phase of the robot's life: it climbs on as before, and the line never ends or changes the night.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class DangerZone : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [Tooltip("The breach line: the bonus for a wolfbot past the warning line grows until it gets there. Empty = it stays at its smallest.")]
        [SerializeField] private BarnTopZone roof;

        private Collider2D _line, _roofLine;

        // Robots already announced. Ids are unique for the night, so this only grows by one per
        // robot that ever reaches the line — a few dozen a night at most.
        private readonly HashSet<GameId> _announced = new HashSet<GameId>();

        /// <summary>
        /// The line's height, where its picture is drawn. It is also the golden line of the gravity peg (#120): falling stones
        /// and balls never touch this trigger (the Zones layer only meets climbers), so they compare their height to it.
        /// </summary>
        public float LineY => transform.position.y;

        private void Awake()
        {
            _line = GetComponent<Collider2D>();
            if (roof != null) _roofLine = roof.GetComponent<Collider2D>();
            else Debug.LogWarning("DangerZone: no Roof, so the line's bonus doesn't grow. Run Piglings ▸ Test build ▸ Set up open scene.", this);
            if (session != null) session.SetGoldenLine(this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // Only a climbing robot is "about to breach". A robot already breaking has lost its grip.
            if (!other.TryGetComponent(out RobotController robot) || !robot.CanLoseGrip) return;
            if (!_announced.Add(robot.Id)) return;   // once per robot, even if it re-enters
            // A robot touches both with the same point (its top), so the climb between is from bottom edge to bottom edge.
            robot.TouchLine(_roofLine != null ? _roofLine.bounds.min.y - _line.bounds.min.y : 0f);
            session.Bus.Publish(new RobotEnteredDangerZone(robot.Id));
        }
    }
}
