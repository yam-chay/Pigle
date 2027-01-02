using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Events;
using Piglings.Meta;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Piglings.Simulation
{
    /// <summary>
    /// The onboarding (#190): which lesson this moment is for, what it points at, and when the player has done it. There is never more than one, it never
    /// stops the game, and it is gone for good once the thing is done (the save's "learned"). The TIPS sign has no say here.
    /// The order, and what an old save already knows, are Meta's Lessons. The words and the ghost hand are drawn by LessonTags, the ghost's line by TrajectoryView.
    /// A new lesson: its id in Lessons.All, when it fits (Fits), what it points at (Point), when it is done (an event, or Done), its words in UI Texts.
    /// </summary>
    [DefaultExecutionOrder(40)]   // after the hands of the game: what they did this frame counts
    public sealed class LessonGuide : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private RobotSpawner spawner;
        [SerializeField] private ThrowController thrower;
        [SerializeField] private PegThrower pegThrower;
        [SerializeField] private PegShelf shelf;
        [SerializeField] private CameraDirector director;
        [SerializeField] private BarnInteraction interaction;
        [SerializeField] private NightMoon moon;
        [SerializeField] private OakGarden oak;
        [SerializeField] private WolfGarden wolfTree;
        [Tooltip("The wall choice's hoist: the new floor hangs on it.")]
        [SerializeField] private SliceHoist hoist;
        [SerializeField] private WorldTouch touch;
        [Tooltip("The pig on the roof: what the throw's lesson hangs beside.")]
        [SerializeField] private Transform pig;

        [Header("Feel")]
        [Tooltip("A lesson that only says something (points, the thief) stays at least this long (seconds), so it can be read.")]
        [SerializeField, Min(0f)] private float readSeconds = 2f;
        [Tooltip("The ghost hand starts its drag this far from the pig's hand (world units).")]
        [SerializeField] private Vector2 ghostStarts = new Vector2(0.55f, -0.35f);

        private readonly GhostDrag _ghost = new GhostDrag();
        private System.Func<string, bool> _fits;
        private RobotController _who;          // the wolfbot the lesson is about
        private Bounds _pig;
        private bool _hasPig;
        private float _pigReadAt = float.NegativeInfinity, _shownFor;
        private bool _ghostOn, _ghostPeg;
        private int _socket = -1;              // the hold the lesson is about
        private bool _broughtBomb, _tookBackRead, _treeSeen, _swapRead;
        // What the barn has to say, read a few times a second.
        private float _newsAt = float.NegativeInfinity;
        private WallSliceDefinition _newFloor;
        private bool _pegWaits, _tooManyPegs;
        private Vector2 _ghostFrom, _ghostTo;

        // ---------- what the views read ----------

        /// <summary>The lesson that shows now (Lessons' id). Null = none.</summary>
        public string Showing { get; private set; }
        /// <summary>There is something in the world to hang it on.</summary>
        public bool HasPlace { get; private set; }
        /// <summary>That thing (world units).</summary>
        public Bounds Place { get; private set; }
        /// <summary>The tag stands on it. False = it hangs under it.</summary>
        public bool Above { get; private set; }
        /// <summary>The tag goes beside it, wherever there is room: on the wall, where under and over are in the way.</summary>
        public bool Beside { get; private set; }

        /// <summary>The ghost hand: how much of it is there, and the point it touches.</summary>
        public float GhostSeen => _ghostOn ? _ghost.Seen : 0f;
        public bool GhostDown => _ghostOn && _ghost.Down;
        public Vector2 GhostAt => Vector2.Lerp(_ghostFrom, _ghostTo, _ghost.Along);
        /// <summary>The line of the ghost's throw: the game's own, to where the hand is. Nothing while it isn't pressed.</summary>
        public ThrowAim GhostAim { get; private set; }

        // ---------- set-up ----------

        private void Awake() => _fits = Fits;

        // Start: the session makes its bus in Awake.
        private void Start()
        {
            if (session == null || session.Bus == null) return;
            session.ShelfChanged += OnShelf;
            session.Bus.Subscribe<RobotLostGrip>(OnLostGrip);
            session.Bus.Subscribe<HourReached>(OnHour);
            session.Bus.Subscribe<DawnReached>(OnDawn);
            session.Bus.Subscribe<PegPlaced>(OnPegPlaced);
            session.Bus.Subscribe<PegMerged>(OnPegMerged);
        }

        private void OnDestroy()
        {
            if (session == null || session.Bus == null) return;
            session.ShelfChanged -= OnShelf;
            session.Bus.Unsubscribe<RobotLostGrip>(OnLostGrip);
            session.Bus.Unsubscribe<HourReached>(OnHour);
            session.Bus.Unsubscribe<DawnReached>(OnDawn);
            session.Bus.Unsubscribe<PegPlaced>(OnPegPlaced);
            session.Bus.Unsubscribe<PegMerged>(OnPegMerged);
        }

        private void OnDisable() { Showing = null; Clear(); PointTheWay(); }

        // ---------- every frame ----------

        private void Update()
        {
            if (session == null || flow == null || session.State == null || session.Bus == null) return;
            SeenAndLeft();
            var next = session.PanelOpen ? null : Lessons.Next(session.Profile, Showing, _fits);
            if (next != Showing)
            {
                Showing = next;
                _shownFor = 0f;
                _who = null;
                _socket = -1;
                _broughtBomb = false;
                _ghost.Restart();
            }
            Clear();
            if (Showing != null)
            {
                _shownFor += Time.unscaledDeltaTime;
                Point(Showing);
                Ghost();
                if (Done(Showing)) Learn(Showing);
            }
            PointTheWay();
        }

        private void Clear()
        {
            HasPlace = Above = Beside = _ghostOn = _ghostPeg = false;
            GhostAim = default;
        }

        private bool Running => flow.State == FlowState.Night && session.State.Phase == NightPhase.Running && !session.State.Dawn;
        /// <summary>The wall waits for a peg (it waits as long as he likes), and one is in the hand or on its way to the wall.</summary>
        private bool PegRound => flow.State == FlowState.Night && session.State.Phase == NightPhase.PegPlacement && shelf != null && pegThrower != null;
        private bool InRoom => flow.State == FlowState.BarnRoom && !flow.CameraMoving;
        private bool OnMap => flow.State == FlowState.NightMap && !flow.CameraMoving && !flow.TowerChanging;
        private bool AtOak => flow.State == FlowState.Oak && !flow.CameraMoving && session.Oak != null;
        private bool AtTower => flow.State == FlowState.Tower && !flow.CameraMoving;
        private bool AtDrum => flow.State == FlowState.PegPicker && !flow.CameraMoving;
        private bool Read => _shownFor >= readSeconds;

        // Is this the moment for it? Asked for the one that shows as well: no longer = it goes, and comes back another time.
        private bool Fits(string lesson)
        {
            bool shows = Showing == lesson;
            switch (lesson)
            {
                case Lessons.PullCord: return InRoom && flow.CanOpenSky;
                case Ways.HoldMoon: return moon != null && moon.Path != null && moon.Asks;
                case Lessons.Throw: return Running && session.State.CanThrow && (shows || FirstInReach() != null);
                case Lessons.Points: return Running && session.State.Score > 0 && session.Knows(Lessons.Throw);
                case Lessons.Steals: return Running && spawner != null && (spawner.AnyPastLine || (shows && !Read));
                case Lessons.ThrowPeg: return PegRound && (shows || (shelf.HasPegInHand && FreeHold() >= 0));
                case Lessons.SamePeg: return PegRound && (shows || (shelf.HasPegInHand && SameOnTheWall() >= 0));
                case Lessons.Jumper: return Running && spawner != null && (shows || JumperInReach() != null);
                case Lessons.BombOnStraw: return PegRound && session.State.PegFollowUp == null && (shows || (shelf.HasPegInHand && BombWaits() && BombHold() >= 0));
                case Lessons.ToOak: return OnMap && oak != null && oak.HasAppleToHang && session.Oak.Hung.Count == 0;
                case Lessons.HangApple: return AtOak && (shows || (session.Oak.Hung.Count == 0 && session.Oak.ApplesFree > 0));
                case Lessons.TakeBack: return AtOak && oak != null && oak.Play != null && session.Oak.Hung.Count > 0 && !oak.Play.Pressed && oak.Play.Selected == null;
                case Lessons.ToWolfTree: return OnMap && wolfTree != null && wolfTree.Stands && wolfTree.TryTyre(out _);
                case Lessons.PlaceFloor: News(); return (InRoom || AtTower) && (shows || _newFloor != null);
                case Lessons.HangPeg: News(); return (InRoom || AtDrum) && _pegWaits;
                case Lessons.SwapPeg: News(); return (InRoom || AtDrum) && _tooManyPegs;
                default: return false;
            }
        }

        // What it points at.
        private void Point(string lesson)
        {
            switch (lesson)
            {
                case Lessons.PullCord: At(BarnSpot.Cord, above: false); break;
                case Lessons.Throw:
                    BesidePig();
                    if (!Climbs(_who)) _who = FirstInReach();
                    if (_who != null && thrower != null) Drag(_who.Position + Vector2.up * LeadsHimBy);
                    break;
                case Lessons.Steals:
                    if (!Climbs(_who) || !_who.PastLine)
                    {
                        var thief = spawner.Highest(r => r.PastLine);
                        if (thief != null) _who = thief;      // none: the tag stays where the last one was until it is read
                    }
                    BesideHim();
                    break;
                case Lessons.ThrowPeg:
                    BesidePig();
                    if (_socket < 0) _socket = FreeHold();
                    DragPeg();
                    break;
                case Lessons.SamePeg:
                    if (_socket < 0) _socket = SameOnTheWall();
                    if (_socket >= 0) Put(new Bounds(session.Board.Position(_socket), Vector3.one * 0.5f), beside: true);
                    DragPeg();
                    break;
                case Lessons.Jumper:
                    if (!Climbs(_who) && !Read) { var next = JumperInReach(); if (next != null) _who = next; }
                    BesideHim();
                    break;
                case Lessons.BombOnStraw:
                    BringBomb();
                    if (_socket < 0) _socket = BombHold();
                    int floor = _socket >= 0 ? FloorOf(_socket) : -1;
                    var look = floor >= 0 ? session.Tower.SliceLook(floor) : null;
                    if (look != null) Put(look.bounds, beside: true);
                    if (IsBomb(shelf.HeldPegId)) DragPeg();
                    break;
                case Lessons.ToOak: Put(oak.BasketPlace, above: true); break;
                case Lessons.TakeBack: if (oak.TryHung(out var flower)) Put(flower, beside: true); break;
                case Lessons.ToWolfTree: if (wolfTree.TryTyre(out var tyre)) Put(tyre); break;
                case Lessons.PlaceFloor:
                    if (!AtTower) At(BarnSpot.Materials, above: false, beside: true);
                    else if (hoist != null && hoist.IsOut)
                        for (int i = 0; hoist.SliceOf(i) != null; i++)
                            if (hoist.SliceOf(i) == _newFloor) { Put(hoist.PlaceOf(i), beside: true); break; }
                    break;
                case Lessons.HangPeg: case Lessons.SwapPeg: At(BarnSpot.PegShelf, above: false, beside: true); break;
                // HangApple: the oak says it itself. Points: its place is on the board, and that is the view's (LessonTags).
            }
        }

        // The ones that no event ends.
        private bool Done(string lesson)
        {
            switch (lesson)
            {
                case Lessons.Steals: return Read && !(Climbs(_who) && _who.PastLine);      // he was knocked off, or he took his stone
                case Lessons.Jumper: return Read && !Climbs(_who);
                case Lessons.HangApple: return session.Oak.Hung.Count > 0;
                case Lessons.PlaceFloor: return _newFloor == null;
                default: return false;
            }
        }

        // ---------- what ends them ----------

        private void OnLostGrip(RobotLostGrip e) { if (Running) Learn(Lessons.Throw); }
        private void OnHour(HourReached e) => PointsBroughtIt();
        private void OnDawn(DawnReached e) => PointsBroughtIt();
        // An hour that came before the tag could be read teaches nothing: then the next one ends it.
        private void PointsBroughtIt() { if (Showing == Lessons.Points && _shownFor >= readSeconds * 0.5f) Learn(Lessons.Points); }

        private void OnPegPlaced(PegPlaced e)
        {
            Learn(Lessons.ThrowPeg);
            if (IsBomb(e.PegId) && Burns(FloorOf(e.Socket))) Learn(Lessons.BombOnStraw);
        }
        private void OnPegMerged(PegMerged e) { Learn(Lessons.ThrowPeg); Learn(Lessons.SamePeg); }

        // A type went on the shelf by hand: he knows how, and if there were too many he has chosen.
        private void OnShelf(ShelfPickResult pick)
        {
            if (pick.Kind != ShelfPickKind.PutIn) return;
            if (_tooManyPegs) Learn(Lessons.SwapPeg);
            _newsAt = float.NegativeInfinity;
            Learn(Lessons.HangPeg);
        }

        // The ones that only say something, and don't ask for it to be done: he has read it and went on.
        private void SeenAndLeft()
        {
            _tookBackRead |= Showing == Lessons.TakeBack && Read;
            _swapRead |= Showing == Lessons.SwapPeg && Read && AtDrum;
            _treeSeen |= Showing == Lessons.ToWolfTree && Read;
            if (_tookBackRead && flow.State != FlowState.Oak) { _tookBackRead = false; Learn(Lessons.TakeBack); }
            if (_swapRead && flow.State != FlowState.PegPicker) { _swapRead = false; Learn(Lessons.SwapPeg); }
            if (_treeSeen && flow.State == FlowState.Rising) { _treeSeen = false; Learn(Lessons.ToWolfTree); }
        }

        private void Learn(string lesson) { if (!session.Knows(lesson)) session.Learn(lesson); }

        // ---------- pieces ----------

        private const float LeadsHimBy = 0.15f;      // he climbs on while the stone flies
        private static bool Climbs(RobotController robot) => robot != null && robot.CanLoseGrip;

        // High enough on the wall to be hit. The highest one, so the hand always shows the one that matters.
        private float ReachFrom => session.Tower != null ? session.Tower.SliceBottom(0) + 0.4f : float.PositiveInfinity;
        private RobotController FirstInReach() => spawner != null ? spawner.Highest(r => r.Position.y > ReachFrom) : null;
        private RobotController JumperInReach() => spawner.Highest(r => r.Jump != null && r.Position.y > ReachFrom);

        private float LowestHold => director != null ? director.NightBottomY : float.NegativeInfinity;      // the peg thrower's own limit

        // A hold in the middle of the wall that the peg in the hand can go on.
        private int FreeHold()
        {
            if (session.Board == null || session.Tower == null) return -1;
            var middle = new Vector2(session.Tower.CentreX, (session.Tower.SliceBottom(0) + session.Tower.TopY) / 2f);
            return session.Board.NearestValid(middle, shelf.HeldPegId, 99f, session, LowestHold);
        }

        // A peg on the wall that the one in the hand can be thrown on.
        private int SameOnTheWall()
        {
            var sockets = session.State.Sockets;
            var board = session.Board;
            string held = shelf.HeldPegId;
            for (int i = 0; held != null && board != null && i < sockets.Length && i < board.SocketCount; i++)
                if (!sockets[i].IsEmpty && sockets[i].PegId == held && session.IsValidPegTarget(i, held) && board.Position(i).y >= LowestHold) return i;
            return -1;
        }

        private void Put(Bounds place, bool above = false, bool beside = false) { Place = place; Above = above; Beside = beside; HasPlace = true; }

        private void At(BarnSpot spot, bool above, bool beside = false) { if (interaction != null && interaction.TryBoundsOf(spot, out var bounds)) Put(bounds, above, beside); }

        // What the barn room is about today: a floor he has and doesn't build with, a peg that isn't hung, more types than places.
        private void News()
        {
            if (Time.unscaledTime < _newsAt + 0.25f) return;
            _newsAt = Time.unscaledTime;
            _newFloor = null;
            _pegWaits = _tooManyPegs = false;
            if (session.Plan == null || session.Campaign == null) return;
            foreach (var slice in session.SlicesToChoose())
            {
                if (Has(session.Campaign.StartingSlices, slice) || Has(session.TowerSlices, slice)) continue;
                _newFloor = slice;
                break;
            }
            int owned = session.Plan.UnlockedPegs(session.Profile).Count, on = session.ShelfTypes.Count, places = session.ShelfPlaces;
            _pegWaits = owned > on && on < places;
            _tooManyPegs = owned > places && on >= places;
        }

        private static bool Has(IReadOnlyList<WallSliceDefinition> list, WallSliceDefinition slice)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == slice) return true;
            return false;
        }

        // ---------- the bomb and the floor it burns ----------

        private bool IsBomb(string pegId) { var peg = pegId != null ? session.FindPeg(pegId) : null; return peg != null && peg.Effect == PegEffect.Bomb; }

        private bool BombWaits()
        {
            foreach (var stack in session.State.Shelf) if (stack.Count > 0 && IsBomb(stack.PegId)) return true;
            return false;
        }

        private bool Burns(int floor) =>
            floor >= 0 && floor < session.TowerSlices.Count && session.TowerSlices[floor].Combo.on && session.TowerSlices[floor].Combo.partner == PegEffect.Bomb;

        private int FloorOf(int socket) =>
            session.Board != null && session.Tower != null && socket < session.Board.SocketCount ? session.Tower.SliceAt(session.Board.Position(socket), 99f) : -1;

        // An empty hold on such a floor, the nearest to its middle.
        private int BombHold()
        {
            var board = session.Board;
            int best = -1;
            float near = float.MaxValue;
            for (int i = 0; board != null && session.Tower != null && i < board.SocketCount && i < session.State.Sockets.Length; i++)
            {
                if (!session.State.Sockets[i].IsEmpty || board.Position(i).y < LowestHold || !Burns(FloorOf(i))) continue;
                float away = Mathf.Abs(board.Position(i).x - session.Tower.CentreX);
                if (away < near) { near = away; best = i; }
            }
            return best;
        }

        // The shelf's first type is in the hand by itself. Once, for this lesson, the bomb takes its place; he can still swap.
        private void BringBomb()
        {
            if (_broughtBomb || !shelf.HasPegInHand) return;
            _broughtBomb = true;
            for (int i = 0; i < session.State.Shelf.Count && !IsBomb(shelf.HeldPegId); i++) shelf.SwapNext();
        }

        private void BesideHim() { if (_who != null) Put(new Bounds(_who.transform.position, Vector3.one * 0.6f), beside: true); }

        private void BesidePig()
        {
            // He stands still but for his arm: read now and then, not every frame.
            if (Time.unscaledTime > _pigReadAt + 1f)
            {
                _pigReadAt = Time.unscaledTime;
                _hasPig = BarnBounds.TryOf(pig, out _pig);
            }
            if (_hasPig) Put(_pig, beside: true);
        }

        private void Drag(Vector2 to)
        {
            _ghostOn = true;
            _ghostFrom = thrower.Hand + ghostStarts;
            _ghostTo = to;
        }

        // Only while one is in the hand: the one that flies is the player's.
        private void DragPeg()
        {
            if (_socket < 0 || !shelf.HasPegInHand || thrower == null) return;
            Drag(session.Board.Position(_socket));
            _ghostPeg = true;
        }

        private void Ghost()
        {
            if (!_ghostOn) return;
            // While the player's own hand is down there is only his.
            var pointer = Pointer.current;
            if (pointer != null && (pointer.press.isPressed || pointer.press.wasReleasedThisFrame)) { _ghost.Restart(); _ghostOn = false; return; }
            _ghost.Step(Time.unscaledDeltaTime);
            if (_ghost.Down) GhostAim = _ghostPeg ? pegThrower.AimAt(GhostAt) : thrower.AimAt(GhostAt);
        }

        // The cord glows alone until it was pulled, and the floating arrow doesn't wait. Later it is the lesson's thing that glows, with the arrow over it.
        private void PointTheWay()
        {
            bool on = isActiveAndEnabled && session != null;
            if (interaction != null)
                interaction.OnlyGlows = on && !session.Knows(Lessons.PullCord) ? BarnSpot.Cord
                    : Showing == Lessons.PlaceFloor ? BarnSpot.Materials
                    : Showing == Lessons.HangPeg || Showing == Lessons.SwapPeg ? BarnSpot.PegShelf : BarnSpot.None;
            if (touch != null)
            {
                touch.ArrowAtOnce = Showing == Lessons.PullCord;
                // The cord and the moon have their arrow already, and in the night nothing is pointed at with one.
                bool points = HasPlace && Showing != Lessons.PullCord && (flow.State == FlowState.BarnRoom || flow.State == FlowState.NightMap);
                touch.LessonAt = points ? Place : (Bounds?)null;
            }
            if (oak != null) oak.Glow = Showing == Lessons.ToOak;
            if (wolfTree != null) wolfTree.Glow = Showing == Lessons.ToWolfTree;
        }
    }
}
