using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Events;
using Piglings.Rules;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// Spawns robots along the bottom of the wall at the night's interval, one by one or in groups (#167), and sweeps the wall when the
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
        private NightMix _mix;                   // who comes tonight (#163); made as the first wolfbot does, or when the tree on the hill asks
        private RobotDefinition _mixLead;        // the lead it was made for: the debug panel can change it
        private NightDefinition _mixNight;       // and the night: another one can be chosen before it begins
        private IReadOnlyList<string> _mixGuests;   // and who was invited (#164)
        private int _seed;                       // kept while the lead and the night stay: inviting somebody and sending him home gives the same night back
        private readonly List<RobotDefinition> _tonight = new List<RobotDefinition>();   // the lead, then the guests
        private WolfbotGroup _coming;            // the group that is coming in, one wolfbot a frame; null = all of it came
        private bool _announced;                 // the wolf pressed for the next group (WolfSends)
        private GroupPlaces _places;
        private readonly List<RobotDefinition> _kinds = new List<RobotDefinition>();   // the mix's kinds, by id
        private readonly WallAround _wall = new WallAround();   // what the wolfbots know of the wall
        private readonly List<RobotController> _holding = new List<RobotController>();   // swept on a loss, not let go yet

        /// <summary>
        /// On a loss, the swept robots keep holding on until LetGoSwept (M11.T1): NightFlow plays the beat and the wolf first.
        /// Set by NightFlow; off (no flow) = they let go at once, as at dawn.
        /// </summary>
        public bool HoldSweepOnLoss { get; set; }

        /// <summary>The wolf presses this long before his group comes (seconds): his thumb is down after 0.4.</summary>
        private const float SendSeconds = 0.8f;

        // ---------- who comes next (#170: the hill shows them walking to the barn). Reading it changes nothing: not who, when or where ----------

        /// <summary>How many came tonight so far.</summary>
        public int Came { get; private set; }
        /// <summary>Seconds of climbing time until the next one comes (one by one), and between two of them.</summary>
        public float NextIn => Mathf.Max(0f, _timer);
        // The Balance Knobs' spawn rate: 2 = twice as often (half the interval).
        public float Every => session.Campaign.SpawnIntervalOf(session.Night) / session.SpawnRateMultiplier;
        /// <summary>The kind that comes after this many others (0 = the next). One by one only: a group takes one kind for all of it.</summary>
        public RobotDefinition Coming(int ahead)
        {
            MixFor(session.Night);
            return KindOf(_mix.Peek(ahead), session.Night);
        }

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
                foreach (var robot in _wall.Others)
                    if (robot != null && robot.CanLoseGrip && robot.transform.position.y > top) top = robot.transform.position.y;
                return top;
            }
        }

        /// <summary>The highest climbing robot that this is true for. Null = none. For the lessons (#190).</summary>
        public RobotController Highest(System.Predicate<RobotController> which)
        {
            RobotController best = null;
            foreach (var robot in _wall.Others)
                if (robot != null && robot.CanLoseGrip && which(robot) && (best == null || robot.transform.position.y > best.transform.position.y)) best = robot;
            return best;
        }

        /// <summary>
        /// True while a climbing robot touches the warning line or is past it (#143): the line is lit. Knocked off, swept or
        /// already breaching = no longer.
        /// </summary>
        public bool AnyPastLine
        {
            get
            {
                foreach (var robot in _wall.Others) if (robot != null && robot.CanLoseGrip && robot.PastLine) return true;
                return false;
            }
        }

        /// <summary>The climbing robot nearest to a point, within a reach (world units). Null = none. For a tag (#162).</summary>
        public RobotController ClimbingAt(Vector2 point, float reach)
        {
            RobotController nearest = null;
            foreach (var robot in _wall.Others)
            {
                if (robot == null || !robot.CanLoseGrip) continue;
                float away = ((Vector2)robot.transform.position - point).magnitude;
                if (away < reach) { reach = away; nearest = robot; }
            }
            return nearest;
        }

        /// <summary>
        /// The heights of the robots still climbing, into the caller's list (cleared first). Read by the sound: how many are up
        /// near the line. Same robots as HighestClimbingY.
        /// </summary>
        public void ClimbingHeights(List<float> heights)
        {
            heights.Clear();
            foreach (var robot in _wall.Others)
                if (robot != null && robot.CanLoseGrip) heights.Add(robot.transform.position.y);
        }

        // Start, not Awake: the session's bus is created in its Awake.
        private void Start()
        {
            session.Bus.Subscribe<NightPhaseChanged>(OnPhaseChanged);
            session.Bus.Subscribe<PegPlaced>(OnPegPlaced);
            session.Bus.Subscribe<PegSocketSet>(OnPegSet);
            session.Bus.Subscribe<LandslideStarted>(OnLandslide);
            session.StoneLaunched += OnStone;
        }

        private void OnDestroy()
        {
            if (session != null) session.StoneLaunched -= OnStone;
            if (session == null || session.Bus == null) return;
            session.Bus.Unsubscribe<NightPhaseChanged>(OnPhaseChanged);
            session.Bus.Unsubscribe<PegPlaced>(OnPegPlaced);
            session.Bus.Unsubscribe<PegSocketSet>(OnPegSet);
            session.Bus.Unsubscribe<LandslideStarted>(OnLandslide);
        }

        // The pathfinders' map (#173). The tower itself only changes before the night runs (OnPhaseChanged, Spawn).
        private void OnPegPlaced(PegPlaced e) => _wall.ReadPegs(session);
        private void OnPegSet(PegSocketSet e) => _wall.ReadPegs(session);

        // The oak's LANDSLIDE (#164): the Rules decided it, this knows who is near. Pushed away from him like by a small blast, with no more than
        // their own Knock Min Speed; a blast also takes one with plungers at once.
        private void OnLandslide(LandslideStarted e)
        {
            var from = new Vector2(e.X, e.Y);
            var near = new List<RobotController>();
            foreach (var robot in _wall.Others)
                if (robot != null && robot.Id != e.Robot && robot.CanLoseGrip && ((Vector2)robot.transform.position - from).sqrMagnitude <= e.Reach * e.Reach)
                    near.Add(robot);
            near.Sort((a, b) => ((Vector2)a.transform.position - from).sqrMagnitude.CompareTo(((Vector2)b.transform.position - from).sqrMagnitude));
            for (int i = 0; i < near.Count && i < e.Count; i++)
            {
                Vector2 away = (Vector2)near[i].transform.position - from;
                near[i].LoseGrip(e.Chain, Attribution.FromRobotBall(e.Robot, e.Depth),
                                 RobotImpact.Blast(away.sqrMagnitude > 1e-6f ? away.normalized : Vector2.down, 0f));
            }
        }

        private void OnStone(Throwable stone)
        {
            _wall.Stones.RemoveAll(s => s == null || !s.InFlight);
            _wall.Stones.Add(stone);
        }

        // Runs inside the referee's phase change (the bus is synchronous): every RobotSwept is scored
        // before the night banks its mastery and publishes NightEnded. Holding on changes only when they fall,
        // not what's counted — so the Rules see the same sweep either way.
        private void OnPhaseChanged(NightPhaseChanged e)
        {
            if (e.To == NightPhase.Running) _wall.ReadPegs(session);
            if (e.To != NightPhase.Ended) return;
            _coming = null;
            bool hold = HoldSweepOnLoss && session.State.Result == NightResult.Lost;
            foreach (var robot in _wall.Others)
                // destroyed robots compare equal to null; Sweep skips non-climbers
                if (robot != null && robot.Sweep(!hold) && hold) _holding.Add(robot);
            _wall.Others.Clear();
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
            var groups = session.GroupsTonight;
            float interval = Every;
            float every = groups.on ? GroupSchedule.Seconds(groups.Seconds, interval, groups.size) : interval;
            // Never longer than one whole wait: the debug panel can shorten it in the middle of one.
            _timer = Mathf.Min(_timer - Time.deltaTime, every);
            if (groups.on && !_announced && _timer <= SendSeconds)
            {
                _announced = true;
                session.Bus.Publish(new WolfSends(GroupSchedule.Size(groups.Seconds, interval, groups.size), Mathf.Max(0f, _timer)));
            }
            if (_coming == null && _timer > 0f) return;

            // Min X / Max X are the narrow barn's: a wider one moves both out.
            float grow = session.Tower != null ? session.Tower.Width.Grow : 0f;
            float left = minX - grow, right = maxX + grow;
            if (_coming == null)
            {
                _timer = every;
                _announced = false;
                if (groups.on)
                {
                    int size = GroupSchedule.Size(groups.Seconds, interval, groups.size);
                    if (_places == null) _places = new GroupPlaces(Random.Range(0, int.MaxValue));
                    float x = _places.Next(left, right, GroupShape.HalfWidth(size));
                    var kind = NextKind(night);
                    _coming = new WolfbotGroup(kind, size, x, transform.position.y, left, right, groups, _wall.Stones, session.PowersOf(kind.Id));
                }
            }
            if (_coming == null) Spawn(night, NextKind(night), new Vector2(Random.Range(left, right), transform.position.y), left, right, null, 0f);
            else
            {
                var at = _coming.NextPlace(out float side);
                Spawn(night, _coming.Kind, at, left, right, _coming, side);
                if (_coming.Came >= _coming.Size) _coming = null;
            }
        }

        private void Spawn(NightDefinition night, RobotDefinition kind, Vector2 at, float left, float right, WolfbotGroup group, float side)
        {
            var robot = Instantiate(robotPrefab, new Vector3(at.x, at.y, 0f), Quaternion.identity, container);
            // The session's own multiplier isn't in here: the robot asks for it as it climbs.
            float climb = (night.Wall != null ? night.Wall.ClimbSpeedMultiplier : 1f) * session.Campaign.ClimbSpeedOf(night);
            // Running from the start (no day phase): nobody has read the wall yet.
            if (_wall.Pegs.Count == 0) _wall.ReadPegs(session);
            _wall.Left = left; _wall.Right = right;
            robot.Initialize(session, kind, climb, _wall, group, side);
            if (group != null) group.Add(robot);
            _wall.Others.RemoveAll(r => r == null);   // forget destroyed robots so the list stays small
            _wall.Others.Add(robot);
            Came++;
            Spawned?.Invoke(robot);
        }

        /// <summary>The kinds that come tonight, the lead first, then the guests (#170: they hang on the wolf's tree).</summary>
        public IReadOnlyList<RobotDefinition> KindsTonight
        {
            get
            {
                if (session.Campaign != null && session.Night != null) MixFor(session.Night);
                return _tonight;
            }
        }

        // The guests are drawn once a night: every try reloads the scene, so every try gets its own.
        private void MixFor(NightDefinition night)
        {
            var lead = session.DebugLead != null ? session.DebugLead : night.Lead;
            var invited = session.InvitedTonight;
            bool same = _mix != null && lead == _mixLead && night == _mixNight;
            if (same && ReferenceEquals(invited, _mixGuests)) return;
            if (!same) _seed = Random.Range(0, int.MaxValue);
            _mixGuests = invited;
            _mixLead = lead;
            _mixNight = night;
            _kinds.Clear();
            // A lead picked in the debug panel may bring any guest: that is how to look at them all.
            _kinds.AddRange(session.Campaign.KindsUpTo(session.DebugLead != null ? int.MaxValue : session.NightIndex));
            if (lead != null && !_kinds.Contains(lead)) _kinds.Add(lead);
            var ids = new List<string>();
            foreach (var kind in _kinds) ids.Add(kind.Id);
            // An invited one may be a kind that is met on a later night than this: the player met him, and that is enough.
            foreach (string id in invited)
            {
                var kind = session.Campaign.FindKind(id);
                if (kind != null && !_kinds.Contains(kind)) _kinds.Add(kind);
            }
            _mix = new NightMix(lead != null ? lead.Id : null, ids, night.LeadShare, night.FewestGuests, night.MostGuests, _seed, invited, session.GuestShare);
            _tonight.Clear();
            if (lead != null) _tonight.Add(lead);
            foreach (string guest in _mix.Guests) _tonight.Add(KindOf(guest, night));
            Debug.Log($"Piglings wolfbots: {_mix.Lead} leads, guests: {(_mix.Guests.Count == 0 ? "none" : string.Join(", ", _mix.Guests))}" +
                      $"{(invited.Count == 0 ? "" : $", invited: {string.Join(", ", invited)}")} (seed {_seed})", this);
        }

        private RobotDefinition NextKind(NightDefinition night)
        {
            MixFor(night);
            return KindOf(_mix.Next(), night);
        }

        private RobotDefinition KindOf(string id, NightDefinition night)
        {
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
