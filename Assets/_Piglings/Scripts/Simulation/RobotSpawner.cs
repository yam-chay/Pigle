using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Events;
using Piglings.Rules;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// Spawns robots along the bottom of the wall at the night's interval, and sweeps the wall when the
    /// night ends (every robot still climbing lets go). It spawned them, so it's the one that knows them.
    /// </summary>
    public sealed class RobotSpawner : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private RobotController robotPrefab;
        [SerializeField] private Transform container;
        [SerializeField] private float minX = -2.5f;
        [SerializeField] private float maxX = 2.5f;

        private float _timer;
        private NightMix _mix;                   // who comes tonight (#163); made as the first wolfbot does
        private RobotDefinition _mixLead;        // the lead it was made for: the debug panel can change it
        private readonly List<RobotDefinition> _kinds = new List<RobotDefinition>();   // the mix's kinds, by id
        private readonly List<RobotController> _spawned = new List<RobotController>();
        private readonly List<RobotController> _holding = new List<RobotController>();   // swept on a loss, not let go yet

        /// <summary>
        /// On a loss, the swept robots keep holding on until LetGoSwept (M11.T1): NightFlow plays the beat and the wolf first.
        /// Set by NightFlow; off (no flow) = they let go at once, as at dawn.
        /// </summary>
        public bool HoldSweepOnLoss { get; set; }

        // Views that need to find a robot by its GameId (e.g. score popups) listen here.
        // Raised after Initialize, so the robot already has its Id.
        public event System.Action<RobotController> Spawned;

        /// <summary>
        /// The world y of the highest robot still climbing (it can lose its grip), or -infinity if none. Read by the
        /// night lighting's danger-line warning. A loop over this spawner's own robots (a dozen or two), not a scene search.
        /// </summary>
        public float HighestClimbingY
        {
            get
            {
                float top = float.NegativeInfinity;
                foreach (var robot in _spawned)
                    if (robot != null && robot.CanLoseGrip && robot.transform.position.y > top) top = robot.transform.position.y;
                return top;
            }
        }

        /// <summary>
        /// True while a climbing robot touches the warning line or is past it (#143): the line is lit. Knocked off, swept or
        /// already breaching = no longer.
        /// </summary>
        public bool AnyPastLine
        {
            get
            {
                foreach (var robot in _spawned) if (robot != null && robot.CanLoseGrip && robot.PastLine) return true;
                return false;
            }
        }

        /// <summary>
        /// The heights of the robots still climbing, into the caller's list (cleared first). Read by the sound: how many are up
        /// near the line. Same robots as HighestClimbingY.
        /// </summary>
        public void ClimbingHeights(List<float> heights)
        {
            heights.Clear();
            foreach (var robot in _spawned)
                if (robot != null && robot.CanLoseGrip) heights.Add(robot.transform.position.y);
        }

        // Start, not Awake: the session's bus is created in its Awake.
        private void Start() => session.Bus.Subscribe<NightPhaseChanged>(OnPhaseChanged);

        private void OnDestroy()
        {
            if (session != null && session.Bus != null) session.Bus.Unsubscribe<NightPhaseChanged>(OnPhaseChanged);
        }

        // Runs inside the referee's phase change (the bus is synchronous): every RobotSwept is scored
        // before the night banks its mastery and publishes NightEnded. Holding on changes only when they fall,
        // not what's counted — so the Rules see the same sweep either way.
        private void OnPhaseChanged(NightPhaseChanged e)
        {
            if (e.To != NightPhase.Ended) return;
            bool hold = HoldSweepOnLoss && session.State.Result == NightResult.Lost;
            foreach (var robot in _spawned)
                // destroyed robots compare equal to null; Sweep skips non-climbers
                if (robot != null && robot.Sweep(!hold) && hold) _holding.Add(robot);
            _spawned.Clear();
        }

        /// <summary>The swept robots still holding on let go (NightFlow, after the wolf's beat). Nothing if none are.</summary>
        public void LetGoSwept()
        {
            foreach (var robot in _holding)
                if (robot != null) robot.LetGo();
            _holding.Clear();
        }

        private void Update()
        {
            if (!session.WallMoving) return;   // frozen for peg placement, or the night is over
            var night = session.Night;
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            // The Balance Knobs' spawn rate: 2 = twice as often (half the interval).
            _timer = session.Campaign.SpawnIntervalOf(night) / session.SpawnRateMultiplier;

            // Min X / Max X are the narrow barn's: a wider one moves both out.
            float grow = session.Tower != null ? session.Tower.Width.Grow : 0f;
            float left = minX - grow, right = maxX + grow;
            var pos = new Vector3(Random.Range(left, right), transform.position.y, 0f);
            var robot = Instantiate(robotPrefab, pos, Quaternion.identity, container);
            float climb = (night.Wall != null ? night.Wall.ClimbSpeedMultiplier : 1f) * session.ClimbSpeedMultiplier * session.Campaign.ClimbSpeedOf(night);
            robot.Initialize(session, NextKind(night), climb, _spawned, left, right);
            _spawned.RemoveAll(r => r == null);   // forget destroyed robots so the list stays small
            _spawned.Add(robot);
            Spawned?.Invoke(robot);
        }

        // The guests are drawn once, with the night's first wolfbot: every try reloads the scene, so every try gets its own.
        private RobotDefinition NextKind(NightDefinition night)
        {
            var lead = session.DebugLead != null ? session.DebugLead : night.Lead;
            if (_mix == null || lead != _mixLead)
            {
                _mixLead = lead;
                _kinds.Clear();
                // A lead picked in the debug panel may bring any guest: that is how to look at them all.
                _kinds.AddRange(session.Campaign.KindsUpTo(session.DebugLead != null ? int.MaxValue : session.NightIndex));
                if (lead != null && !_kinds.Contains(lead)) _kinds.Add(lead);
                var ids = new List<string>();
                foreach (var kind in _kinds) ids.Add(kind.Id);
                int seed = Random.Range(0, int.MaxValue);
                _mix = new NightMix(lead != null ? lead.Id : null, ids, night.LeadShare, night.FewestGuests, night.MostGuests, seed);
                Debug.Log($"Piglings wolfbots: {_mix.Lead} leads, guests: {(_mix.Guests.Count == 0 ? "none" : string.Join(", ", _mix.Guests))} (seed {seed})", this);
            }
            string id = _mix.Next();
            foreach (var kind in _kinds) if (kind.Id == id) return kind;
            return night.Robot;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            var y = transform.position.y;
            Gizmos.DrawLine(new Vector3(minX, y), new Vector3(maxX, y));
        }
    }
}
