using System.Collections.Generic;
using Piglings.Events;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// The pig's ammo as real stones on the perch: what you see is exactly what you have.
    ///
    /// It MIRRORS the count, it never decides it. NightState.StonesLeft (written only by NightReferee) is the
    /// one truth; this listens to StonesChanged — Thrown, Stolen, Added — and makes the stones
    /// match. So theft, refills and "empty" all come from the Rules, and CoreCheck can test them.
    ///
    /// - Stones sit in fixed slots on the rag, no physics, no collider (Throwable.Park): a pyramid laid by hand (PileLayout.Loose,
    ///   #147), as wide as tonight's count needs. Top stone = the last slot filled. A stone's turn and size belong to its slot:
    ///   once it leaves the pile it is upright and its real size.
    /// - When the hand is empty and the pig may throw, the top stone hops in an arc to the hand and waits.
    ///   ThrowController takes it on release (ReleaseHeld) and it becomes a normal dynamic Throwable.
    ///   The hop is shorter than the throw cooldown, so the next stone is in the hand when you can throw.
    /// - A robot that breaches takes the top stone: the stone hops from the pile to the robot (the same arc as the
    ///   hop to the hand), timed to land at BreachTiming.StoneLands of the robot's BreachSeconds, so the robot
    ///   always visibly holds it before it jumps off. Then it's parented to the robot, stays parked (never a
    ///   weapon) and leaves with it.
    /// - Added stones drop onto the next free slots. When a view flies them there (HourGifts sets Arrival), each one is on the pile only from the
    ///   moment its flight lands; until then it's on its way, and counts.
    /// - The night is over (#148, RoofNews): the pile fills up to what the next night starts with. Nothing can be thrown any more.
    /// - Mastery level: every stone looks and is sized for the night's level (NightSession.WeaponLevel), and the slots
    ///   spread by that level's Radius Scale so bigger stones don't overlap. When the night ends (banked), the pile
    ///   switches to the level the next night will play at — a level earned tonight shows here, never mid-night.
    ///
    /// Lives in Simulation because it hands out the real throwables. Put it on the perch piece; its position
    /// is the centre of the bottom row.
    /// </summary>
    public sealed class StonePile : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [Tooltip("The stone prefab — the same one ThrowController throws.")]
        [SerializeField] private Throwable stonePrefab;
        [Tooltip("Where the stone waits to be thrown: ThrowOrigin, placed as a child of the pig's throwing-hand bone " +
                 "so it moves with the animation. The stone follows it (it isn't parented to it), so the rig's scale never touches the stone.")]
        [SerializeField] private Transform hand;
        [Tooltip("To find the robot that steals a stone.")]
        [SerializeField] private RobotSpawner spawner;

        [Header("Layout (pyramid, bottom row first)")]
        [Tooltip("The widest bottom row. Fewer stones get a shorter one, so they still look like a pile (PileLayout.BottomRow).")]
        [SerializeField, Min(1)] private int bottomRow = 8;
        [SerializeField] private float spacing = 0.17f;     // between stone centres in a row
        [SerializeField] private float rowHeight = 0.14f;

        [Header("Motion")]
        [Tooltip("Pile → hand. Keep it shorter than ThrowController's cooldown, or it reads as input lag.")]
        [SerializeField, Min(0.05f)] private float hopSeconds = 0.25f;
        [SerializeField] private float hopHeight = 0.45f;
        [Tooltip("Added stones fall into their slot from this high.")]
        [SerializeField] private float dropHeight = 0.6f;
        [SerializeField, Min(0.05f)] private float dropSeconds = 0.3f;
        [Tooltip("Where a stolen stone sits on the robot that took it (world offset from the robot's centre). " +
                 "Its hop there is timed from the robot's Breach Seconds, and arcs as high as Hop Height.")]
        [SerializeField] private Vector3 stolenOffset = new Vector3(0f, 0.25f, 0f);

        // The shared pile pieces (ItemPile, HopMover, PileLayout); the peg shelf is built from the same ones.
        private ItemPile<Throwable> _pile;
        private HopMover _hops;
        private readonly Dictionary<GameId, RobotController> _robots = new Dictionary<GameId, RobotController>();

        private readonly Dictionary<GameId, Throwable> _stolen = new Dictionary<GameId, Throwable>();   // thief → the stone he has, or that hops to him
        private readonly List<float> _coming = new List<float>();   // stones on their way: when each one lands (Time.time)
        private Throwable _held;          // in the hand, or hopping there
        private int _row = 1;             // the bottom row now: only ever grows during a night
        private int _shownLevel = 1;      // the mastery level the stones look like (the night's; the next night's once banked)

        /// <summary>The stones sitting on the pile (bottom row first), for views (glints, the gold pulse). Read only.</summary>
        public IReadOnlyList<Throwable> Stones => _pile.Items;

        /// <summary>
        /// Set by the view that flies new stones here: how long after they're added the n-th one (from 0) lands, in seconds. Nobody set it = they
        /// drop from above at once. Simulation can't read Presentation, so the view answers.
        /// </summary>
        public System.Func<int, float> Arrival { get; set; }

        /// <summary>Where the next stone will lie (world).</summary>
        public Vector3 NextPlace => SlotPosition(_pile.Count);

        /// <summary>
        /// After the night only: the pile as the next night will start it (or on its way there, one more at a time). New stones drop in.
        /// Returns how many were added.
        /// </summary>
        public int ShowForNextNight(int count)
        {
            if (session.State == null || !session.State.Ended) return 0;
            _coming.Clear();
            while (Total > count && _pile.Count > 0) Destroy(_pile.TakeTop().gameObject);
            MakeRoom(count);
            int added = 0;
            for (; Total < count; added++) _pile.Add(animate: true);
            return added;
        }

        /// <summary>The stone in the hand or hopping there; null when none.</summary>
        public Throwable Held => _held;

        /// <summary>Pile → hand, in seconds. ThrowController warns when it isn't shorter than its throw cooldown.</summary>
        public float HopSeconds => hopSeconds;

        /// <summary>A stone is waiting in the hand (not still hopping). ThrowController won't aim without one.</summary>
        public bool HasStoneInHand => _held != null && !_hops.IsHopping(_held.transform);

        private void Awake()
        {
            _pile = new ItemPile<Throwable>(CreateStone, s => Destroy(s.gameObject), SlotPosition, Seat);
            // A stone whose target is gone mid-hop (a thief destroyed early) just goes.
            _hops = new HopMover(t => Destroy(t.gameObject));
            ApplyTuning();
        }

        private void OnEnable() { if (spawner != null) spawner.Spawned += OnSpawned; }
        private void OnDisable() { if (spawner != null) spawner.Spawned -= OnSpawned; }

        // Start, not Awake: the session's bus and state are created in its Awake.
        private void Start()
        {
            session.Bus.Subscribe<StonesChanged>(OnStonesChanged);
            session.Bus.Subscribe<RobotRemoved>(OnRobotRemoved);
            session.Bus.Subscribe<NightEnded>(OnNightEnded);
            _shownLevel = session.WeaponLevel;
            _row = PileLayout.BottomRow(session.State.StonesLeft, bottomRow);
            for (int i = 0; i < session.State.StonesLeft; i++) _pile.Add(animate: false);
        }

        private void OnDestroy()
        {
            if (session == null || session.Bus == null) return;
            session.Bus.Unsubscribe<StonesChanged>(OnStonesChanged);
            session.Bus.Unsubscribe<RobotRemoved>(OnRobotRemoved);
            session.Bus.Unsubscribe<NightEnded>(OnNightEnded);
        }

        /// <summary>
        /// The stone in the hand × this size (the oak's WIND-UP, #164: it grows while the aim is held). A look: the throw sizes it again. Nothing
        /// while the hand is empty.
        /// </summary>
        public void SwellHeld(float size)
        {
            if (HasStoneInHand) _held.ApplyLevel(session.Weapon, _shownLevel, size);
        }

        /// <summary>Hands the stone in the hand to ThrowController, which launches it. Null if none is ready.</summary>
        public Throwable ReleaseHeld(Transform newParent)
        {
            if (!HasStoneInHand) return null;
            var stone = _held;
            _held = null;
            stone.transform.SetParent(newParent, worldPositionStays: true);
            return stone;
        }

        private int Total => _pile.Count + _coming.Count + (_held != null ? 1 : 0);

        private void OnStonesChanged(StonesChanged e)
        {
            switch (e.Cause)
            {
                case StoneChange.Stolen:
                    GiveTopStoneTo(e.Robot);
                    break;
                case StoneChange.Added:
                    // The stone in the hand too: it comes back for the round, and making room then would cut these falls short.
                    // Total has the ones still on their way (#148), so there is room when they land.
                    MakeRoom(Total + e.Delta);
                    for (int i = 0; i < e.Delta; i++)
                    {
                        float wait = Arrival != null ? Arrival(i) : 0f;
                        if (wait > 0f) _coming.Add(Time.time + wait);
                        else _pile.Add(animate: true);
                    }
                    break;
                case StoneChange.Returned:
                    TakeBackFrom(e.Robot);
                    break;
                // Thrown: ThrowController already took the stone out of the hand (ReleaseHeld).
            }
            Reconcile(e.Count);
        }

        // Whatever happened, the stones on screen must equal the count. Normally a no-op. Not ItemPile.Reconcile:
        // the stone in the hand counts too, and goes last (only once the pile itself is empty).
        private void Reconcile(int count)
        {
            while (Total > count)
            {
                if (_coming.Count > 0) _coming.RemoveAt(_coming.Count - 1);
                else Destroy(TakeTop().gameObject);
            }
            if (Total < count) MakeRoom(_pile.Count + _coming.Count + count - Total);
            while (Total < count) _pile.Add(animate: false);
        }

        // More stones than the pyramid holds: they'd stand in a column. The pile settles on a wider row first.
        private void MakeRoom(int count)
        {
            if (count <= PileLayout.Capacity(_row)) return;
            _row = PileLayout.BottomRow(count, bottomRow);
            _pile.Relayout();
        }

        private void GiveTopStoneTo(GameId robot)
        {
            if (Total == 0) return;
            var stone = TakeTop();
            // Parked (no collider, no physics) the whole way: it can never start a chain. It lands at
            // BreachTiming.StoneLands of the thief's breach, then rides on it: parented, so it follows the jump off.
            // worldPositionStays keeps the stone's own size — the robot is scaled 0.3.
            if (_robots.TryGetValue(robot, out var thief) && thief != null)
            {
                _stolen[robot] = stone;
                _hops.Start(stone.transform, thief.transform, stolenOffset, BreachTiming.StoneHopSeconds(thief.BreachSeconds),
                            landed => landed.SetParent(thief.transform, worldPositionStays: true));
            }
            else Destroy(stone.gameObject);
        }

        // STOP THIEF (#164): the same stone he took hops back, from him or from the middle of its way to him.
        private void TakeBackFrom(GameId robot)
        {
            MakeRoom(_pile.Count + _coming.Count + 1);
            if (_stolen.TryGetValue(robot, out var stone) && stone != null)
            {
                stone.transform.SetParent(transform, worldPositionStays: true);
                _hops.StartTo(stone.transform, _pile.PutBack(stone), hopSeconds);
            }
            else _pile.Add(animate: true);
            _stolen.Remove(robot);
        }

        // The top of the pile; the stone in the hand only when the pile itself is empty.
        private Throwable TakeTop()
        {
            if (_pile.Count == 0 && _held == null) LandAll();   // a thief is faster than the flight: it takes one all the same
            if (_pile.Count > 0) return Upright(_pile.TakeTop());
            var held = _held;
            _held = null;
            _hops.Cancel(held.transform);
            return held;
        }

        private void LandAll()
        {
            for (int i = 0; i < _coming.Count; i++) _pile.Add(animate: false);
            _coming.Clear();
        }

        // The ones whose flight is over lie where it ended.
        private void Land()
        {
            for (int i = 0; i < _coming.Count;)
            {
                if (Time.time < _coming[i]) { i++; continue; }
                _coming.RemoveAt(i);
                _pile.Add(animate: false);
            }
        }

        private Throwable CreateStone()
        {
            var stone = Instantiate(stonePrefab, transform.position, Quaternion.identity, transform);
            stone.Park();
            stone.ApplyLevel(session.Weapon, _shownLevel);
            return stone;
        }

        // The night is banked: if it earned a level, the stones take on the next night's look now (the reward moment).
        // Only the look — no stone can be thrown after the night ends; the next night's NightSession fixes its own level.
        private void OnNightEnded(NightEnded e)
        {
            int level = session.BankedWeaponLevel;
            if (level == _shownLevel) return;
            _shownLevel = level;
            var def = session.Weapon;
            foreach (var stone in _pile.Items) if (stone != null) stone.ApplyLevel(def, level);
            if (_held != null) _held.ApplyLevel(def, level);
            _pile.Relayout();   // the slots spread with the new size
        }

        // Spacing and row height are for level-1 stones; in diameters they are the same for every level, so the pile grows with the stone.
        private PileSpot Spot(int index)
        {
            var def = session.Weapon;
            float first = 2f * def.Radius;
            return PileLayout.Loose(index, _row, spacing / first, rowHeight / first, 2f * def.RadiusAt(_shownLevel));
        }

        // Each stone a hair nearer the camera than the one before: they overlap, and the later one is drawn on top.
        private Vector3 SlotPosition(int index)
        {
            var spot = Spot(index);
            return transform.position + new Vector3(spot.X, spot.Y, -0.001f * index);
        }

        // Its slot's turn and size. Looks only: it's parked, and Launch sizes it again from the definition.
        private void Seat(Throwable stone, int index)
        {
            var spot = Spot(index);
            stone.transform.rotation = Quaternion.Euler(0f, 0f, spot.Turn);
            stone.Variant = index;
            stone.ApplyLevel(session.Weapon, _shownLevel, spot.Size);
        }

        // Out of the pile: straight, and its real size.
        private Throwable Upright(Throwable stone)
        {
            stone.transform.rotation = Quaternion.identity;
            stone.ApplyLevel(session.Weapon, _shownLevel);
            return stone;
        }

        // Read every frame, so the Inspector values can be tuned in play.
        private void ApplyTuning()
        {
            _pile.DropHeight = dropHeight;
            _pile.DropSeconds = dropSeconds;
            _hops.Height = hopHeight;
        }

        private void Update()
        {
            ApplyTuning();
            Land();

            // An empty hand and the pig allowed to throw: the next stone comes up.
            if (_held == null && _pile.Count > 0 && session.State.CanThrow && hand != null)
            {
                _held = Upright(_pile.TakeTop());
                _hops.Start(_held.transform, hand, Vector3.zero, hopSeconds);
            }
            // A placement round needs the hand for pegs: the stone hops back onto the pile, and comes up again after.
            else if (_held != null && session.State.Phase == NightPhase.PegPlacement)
            {
                var stone = _held;
                _held = null;
                MakeRoom(_pile.Count + 1);
                _hops.StartTo(stone.transform, _pile.PutBack(stone), hopSeconds);
            }

            _pile.UpdateDrops(Time.deltaTime);
        }

        // LateUpdate: runs after the Animator has posed the pig this frame, so the hand is where it's drawn.
        // The stone FOLLOWS the hand instead of becoming its child — parented to the rig it would inherit the
        // pig's scale (0.26) and every bone's scale. Following keeps its own size and still tracks the hand
        // through idle, aim and throw.
        private void LateUpdate()
        {
            _hops.Update(Time.deltaTime);
            if (HasStoneInHand && hand != null) _held.transform.position = hand.position;
        }

        private void OnSpawned(RobotController robot) => _robots[robot.Id] = robot;

        // The theft happens at RobotBreached, while the thief is still alive (and in the map). It's removed at the
        // end of its breach sequence, taking the parented stone with it; a stone still mid-hop goes with it too.
        private void OnRobotRemoved(RobotRemoved e)
        {
            if (_robots.TryGetValue(e.Robot, out var robot) && robot != null) _hops.LoseTarget(robot.transform);
            _robots.Remove(e.Robot);
            _stolen.Remove(e.Robot);
        }
    }
}
