using Piglings.Events;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// The campaign scene's flow from load to reload (M10.C; the post-run moved to the Night frame in M10.E, PROTOTYPE_V2.md):
    ///
    ///   Boot (Doors → Barn room) → BarnRoom ⇄ Tower / PegPicker / WeaponPicker / NightMap; NightMap → Rising (→ Night frame) → Night → Settling → PostRun (Night frame)
    ///   After a dawn, by itself or a step at a touch (#148, #154): PostRun (the result) → WhatOpened → RoofNews → Home → Summary. After a loss: PostRun → Summary.
    ///   → the barn is touched: Descending (→ Doors, they open) → Leaving (save + reload), to the next night after a dawn
    ///   → a loss, the moon is touched: Leaving at once: it rolls back along its way (Rewind), then save + reload straight into the night
    ///
    /// No buttons in the day (#148): the cord takes the player out to the sky, the barn (or Esc) back in, and the moon, held until it is full,
    /// starts the night. The rules are FlowSteps', the hand is WorldTouch's, BarnInteraction's and NightMoon's.
    ///
    /// The night map (#108, #125): the camera pulls out under a night sky; the hand moves the moon (NightMoon) and the tower with it,
    /// and the night changes in place as the roof lands. No reload: the night hasn't begun. The open doors (or Back) lead into its
    /// barn room. PlayNight is the way in without a hand: ChangingNight, the tower changes by itself, then BarnRoom.
    ///
    /// After a night, restart = reload: every post-run button saves where the player goes (NightSession.GoToNight / RetryNight) and reloads the
    /// scene, so every night starts clean. A reload that boots in the barn starts at the Doors — where To the barn / Next
    /// night left the camera, so the cut is invisible; a fast Retry boots at the Night frame — where the post-run was.
    /// The night itself waits in Dusk (NightSession Start Immediately off) until the camera reaches the Night frame; then
    /// BeginNight().
    ///
    /// Out of stones (M10.E, order M11.T1): the Rules end the night as the last chain closes (the sweep is counted then);
    /// the wall holds still for Loss Beat Seconds, the wolf's chimney climb (WolfChimneyPlaceholder, or any WolfClimbStarts
    /// listener) gets Wolf Seconds, THEN the swept robots let go (Spawner) — the wolf switched the remote off — and once
    /// they've landed, the post-run. A dawn: the robots fall at once, the post-run as soon as they've landed.
    ///
    /// The camera moves only between phases (CameraDirector). Gameplay input is already off outside the night (Dusk and
    /// Ended can't throw); the flow's own actions are refused while the camera moves (Can… false), so a button pressed
    /// mid-move does nothing. Lives in Simulation: it changes what's running. Views read State / DoorsOpen.
    /// One state machine: transitions only through SetState → EnterState.
    /// </summary>
    public sealed class NightFlow : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private CameraDirector director;
        [Tooltip("The scene's RobotSpawner: on a loss, its swept robots hold on until the wolf's time is up. Empty = they fall " +
                 "as the night ends (during the beat and the wolf).")]
        [SerializeField] private RobotSpawner spawner;
        [Tooltip("The day phase's slice picker: the flow starts it once the camera reaches the Tower frame and ends it when the " +
                 "Tower state is left. Its own settings are on it. Empty = no slice placement.")]
        [SerializeField] private SlicePicker picker;

        [Header("The barn's other pickers (#107 / #108)")]
        [Tooltip("The peg shelf opens it. The flow starts it once the camera has reached the shelf, ends it when the state is left. " +
                 "Empty = the shelf can't be clicked.")]
        [SerializeField] private BarnPicker pegPicker;
        [Tooltip("The stone pile opens it (the main weapon). Empty = the pile can't be clicked.")]
        [SerializeField] private BarnPicker weaponPicker;
        [Tooltip("The cord opens it (#148): the night map. Empty = the cord can't be pulled.")]
        [SerializeField] private BarnPicker nightMap;
        [Tooltip("The oak on the night map (#164). Empty = it can't be touched.")]
        [SerializeField] private OakGarden oak;
        [Tooltip("The wolf's tree on the night map, right of the barn (#164). Empty = it can't be touched.")]
        [SerializeField] private WolfGarden wolfTree;

        [Header("Camera moves")]
        [Tooltip("Barn room ⇄ Tower (seconds).")]
        [SerializeField, Min(0f)] private float towerSeconds = 1f;
        [Tooltip("Barn room ⇄ a picker spot: the peg shelf, the stones, the pig (seconds).")]
        [SerializeField, Min(0f)] private float pickerSeconds = 0.8f;
        [Tooltip("Night map ⇄ the oak, or the wolf's tree (seconds).")]
        [SerializeField, Min(0f)] private float oakSeconds = 1.1f;
        [Tooltip("The pig took another kind of stone (#159): from the piles out to the doors (seconds). The scene reloads there, and comes back in.")]
        [SerializeField, Min(0f)] private float newStonesSeconds = 1f;
        [Tooltip("Start night: the doors close first, for this beat (seconds) — then the camera rises.")]
        [SerializeField, Min(0f)] private float doorsCloseSeconds = 0.3f;
        [Tooltip("Start night: the barn room up to the Night frame (seconds; the moon rises meanwhile).")]
        [SerializeField, Min(0f)] private float riseSeconds = 2.5f;
        [Tooltip("To the barn / Next night (M10.S): ONE move — down to the doors, speeding up, the reload, then on into the barn " +
                 "room, slowing down. Both halves meet at this speed (world units / s), so the reload sits inside the move. " +
                 "Higher = quicker.")]
        [SerializeField, Min(0.1f)] private float transitSpeed = 8f;

        [Header("Another night (picked on the night map)")]
        [Tooltip("Plays the tower changing. Empty = it changes at once.")]
        [SerializeField] private TowerChange towerChange;
        [Tooltip("The camera pulling back from the pig to the whole tower (seconds). Coming back in takes Tower Seconds.")]
        [SerializeField, Min(0f)] private float pullBackSeconds = 0.9f;
        [Tooltip("The tower starts changing this far into the pull-back (0.6 = 60%), so the camera never stands waiting.")]
        [SerializeField, Range(0f, 1f)] private float changeStartsAt = 0.6f;
        [Tooltip("The new tower stands still this long before the camera goes in (seconds).")]
        [SerializeField, Min(0f)] private float newTowerSeconds = 0.25f;

        [Header("After the night")]
        [Tooltip("Out of stones: a still beat after the last chain closes, before the wolf (seconds) — the wall holds still.")]
        [SerializeField, Min(0f)] private float lossBeatSeconds = 1f;
        [Tooltip("Out of stones: the wolf's chimney climb (seconds), after the beat. The robots let go when it's over. Match it " +
                 "to the wolf's sequence once there is one.")]
        [SerializeField, Min(0f)] private float wolfSeconds = 2f;
        [Tooltip("Once the sweep has landed (and the wolf's time is up), wait this long before the post-run — a beat to see how it ended.")]
        [SerializeField, Min(0f)] private float settledHoldSeconds = 0.75f;
        [Tooltip("Safety: show the post-run after this long (after the robots let go) even if something still hasn't landed " +
                 "(logged). Balls time out on their own, so this should never be needed.")]
        [SerializeField, Min(1f)] private float maxSettleSeconds = 10f;
        [Tooltip("Retry: the scene reloads this long after the press (real seconds), so the music can fade out instead of being cut " +
                 "(#123). Longer than the audio asset's Music Leave Seconds.")]
        [SerializeField, Min(0f)] private float retrySeconds = 0.15f;
        [Tooltip("Retry (#148): the moon rolls back to the night's first star for this long (real seconds), then the scene reloads.")]
        [SerializeField, Min(0f)] private float rewindSeconds = 0.7f;

        [Header("A won night's end (#148; a touch goes on to the next step)")]
        [Tooltip("The result on the ladder (seconds).")]
        [SerializeField, Min(0f)] private float resultSeconds = 3.2f;
        [Tooltip("Each thing the dawn opened (seconds).")]
        [SerializeField, Min(0.1f)] private float openedSeconds = 2.2f;
        [Tooltip("The camera's way to the roof, and how long it stays there with it.")]
        [SerializeField, Min(0f)] private float toRoofSeconds = 0.75f;
        [SerializeField, Min(0f)] private float roofSeconds = 3.1f;
        [Tooltip("The camera's way back to the whole barn, and the same when it was skipped.")]
        [SerializeField, Min(0f)] private float homeSeconds = 1.15f;
        [SerializeField, Min(0f)] private float skipSeconds = 0.5f;
        [Tooltip("The sky takes this long to turn to dawn.")]
        [SerializeField, Min(0.01f)] private float dawnSkySeconds = 1.4f;

        [Tooltip("The sun leaves the middle of the picture for its place in the sky this long into the result (seconds, #154).")]
        [SerializeField, Min(0f)] private float sunLeavesSeconds = 1.2f;
        [Tooltip("The whole barn at dawn, with the wolfbots' heap, once the camera is there (seconds).")]
        [SerializeField, Min(0f)] private float heapSeconds = 2.6f;

        [Header("The night's summary (#154)")]
        [Tooltip("A lost night's result on the ladder, before its summary (seconds).")]
        [SerializeField, Min(0f)] private float lostResultSeconds = 3.6f;
        [Tooltip("The camera's way back to the summary's picture.")]
        [SerializeField, Min(0f)] private float toSummarySeconds = 1.2f;

        [Tooltip("After a dawn the post-run waits for the sunrise on the board to play out, but never longer than this (seconds, #139).")]
        [SerializeField, Min(0f)] private float maxDawnSeconds = 8f;

        /// <summary>
        /// Set by the view that shows the dawn (the board, #139): true while the sunrise still has to play. The post-run of a won night waits
        /// for it. Simulation can't read Presentation, so the view answers. Nobody set it = no wait.
        /// </summary>
        public System.Func<bool> DawnPlaying { get; set; }

        private float _settlingSince;
        private float _settledSince = -1f;   // Time.time the wall was first seen settled; -1 = not yet
        private float _letGoAt;              // seconds into Settling: the robots let go (0 at dawn: they already fell)
        private bool _wolfStarted;           // Settling: WolfClimbStarts has fired (or there's no wolf: a dawn)
        private bool _letGo;                 // Settling: the swept robots have let go
        private bool _skipped;               // this step was begun by a touch: the camera hurries
        private bool _pageDone;              // the player touched while the summary was being written: it's all there at once
        private bool _fromSummary;           // Descending, Leaving: the camera came from the summary's picture
        private float _enteredAt;            // Time.time this state was entered
        private float _dawnSince = -1f;      // Time.time the won night ended; -1 = no dawn
        private float _rewoundFrom;
        private float _retryAt = -1f;        // Leaving by Retry: when it reloads (Time.unscaledTime); -1 = not a Retry
        private int _leaveTo;                // Descending: the night index the reload goes to
        private string _leaveWhy;
        private int _changeTo;               // ChangingNight: the night picked
        private bool _changeStarted;         // ChangingNight: the tower has begun to change
        private float _changedAt;            // ChangingNight: when the new tower stood (-1 = not yet)

        public FlowState State { get; private set; } = FlowState.Boot;
        /// <summary>Seconds in this state.</summary>
        public float StateSeconds => Time.time - _enteredAt;

        // ---------- after the night (#148) ----------

        /// <summary>Tonight was won / lost, once it's over.</summary>
        public bool Won => session.State != null && session.State.Ended && session.State.Result == NightResult.Won;
        public bool Lost => session.State != null && session.State.Ended && session.State.Result == NightResult.Lost;
        /// <summary>What tonight changed, built once as the post-run begins. Null before it.</summary>
        public Meta.PostRunReport Report { get; private set; }
        /// <summary>What tonight's dawn opened (empty after a loss, or a night won before).</summary>
        public System.Collections.Generic.IReadOnlyList<DawnGift> Opened { get; private set; } = System.Array.Empty<DawnGift>();
        /// <summary>What the night's summary says, built with the report. Null before it.</summary>
        public Meta.NightSummary NightSummary { get; private set; }
        /// <summary>0..1: how far the camera is into the summary's picture. Things that make room for it, or come with it, follow this.</summary>
        public float SummaryShown
        {
            get
            {
                float moved = director != null ? director.Progress : 1f;
                if (State == FlowState.Summary) return moved;
                bool leaving = State == FlowState.Descending || Retrying;
                return leaving && _fromSummary ? 1f - moved : 0f;
            }
        }
        /// <summary>Seconds since the summary began to be written (it starts while the camera is still arriving); below 0 = not yet.</summary>
        public float SummarySeconds => State != FlowState.Summary ? -1f : _pageDone ? 999f : StateSeconds - toSummarySeconds * 0.6f;
        private bool SummaryDone => NightSummary == null
            || SummarySeconds >= SummaryPage.EndsAt(NightSummary.Hours.Count, NightSummary.Sources.Count, NightSummary.Growing.Count);
        /// <summary>After a dawn: the sun has left the middle of the picture for the sky.</summary>
        public bool SunInTheSky => Won && FlowSteps.IsAfterNight(State) && (State != FlowState.PostRun || StateSeconds >= sunLeavesSeconds);
        /// <summary>Seconds until it leaves; it waits for as long as the last chains and the wall are still settling.</summary>
        public float SunLeavesIn => State == FlowState.PostRun ? sunLeavesSeconds - StateSeconds : State == FlowState.Settling || State == FlowState.Night ? sunLeavesSeconds : 0f;
        /// <summary>How long each of them has.</summary>
        public float OpenedSeconds => openedSeconds;
        /// <summary>Going straight back into the same night, and 0..1 how far the moon has rolled back.</summary>
        public bool Retrying => State == FlowState.Leaving && !_leavingToDay;
        public float Rewind => !Retrying ? 0f : rewindSeconds > 0f ? Mathf.Clamp01((Time.unscaledTime - _rewoundFrom) / rewindSeconds) : 1f;
        /// <summary>The night index the barn will be getting ready for (Descending, Leaving).</summary>
        public int LeavingTo => _leaveTo;
        /// <summary>0..1: the dawn's sky, from the won night's end until the camera is down at the doors.</summary>
        public float Dawn
        {
            get
            {
                if (_dawnSince < 0f) return 0f;
                float up = Mathf.Clamp01((Time.time - _dawnSince) / dawnSkySeconds);
                if (State == FlowState.Descending) return up * (1f - (director != null ? director.Progress : 1f));
                return State == FlowState.Leaving ? 0f : up;
            }
        }

        /// <summary>The barn's doors: open from the camera's arrival at them until the night begins (the bottom is out of view by then).</summary>
        public bool DoorsOpen { get; private set; } = true;

        /// <summary>Start night pressed: the camera starts rising, for this many seconds. The moon-rise hook (no moon art yet).</summary>
        public event System.Action<float> MoonRises;

        /// <summary>To the barn / Next night: the camera goes down to the doors, for this many seconds. The moon-set hook.</summary>
        public event System.Action<float> MoonSets;

        /// <summary>
        /// How much it's day, 0..1 (M10.S), for the background: day in the barn (boot, barn room, tower), night from the rise
        /// on; the rise crossfades day → night and the descent night → day, with the camera's move. The post-run is at night.
        /// </summary>
        public float Daylight
        {
            get
            {
                float moved = director != null ? director.Progress : 1f;
                switch (State)
                {
                    // The night map is under a night sky (#125): it gets dark as the camera pulls out, and light on the way back in.
                    case FlowState.NightMap: return FromTree ? 0f : 1f - moved;
                    case FlowState.ChangingNight: case FlowState.Oak: case FlowState.WolfTree: return 0f;
                    case FlowState.BarnRoom: return _fromSky ? moved : 1f;
                    case FlowState.Boot: case FlowState.Tower:
                    case FlowState.PegPicker: case FlowState.WeaponPicker: case FlowState.NewStones: return 1f;
                    case FlowState.Rising: return _fromSky ? 0f : _riseStarted ? 1f - moved : 1f;   // from the sky it is night already
                    case FlowState.Descending: return moved;
                    case FlowState.Leaving: return _leavingToDay ? 1f : 0f;
                    default: return 0f;
                }
            }
        }

        private bool _fromSky;         // BarnRoom, Rising: entered from under the night map's sky (it goes with the camera's move)
        private bool _fromOak;         // NightMap: the camera comes from the oak, the sky was there all along
        private bool _fromWolfTree;    // NightMap: the same, from the wolf's tree
        private bool FromTree => _fromOak || _fromWolfTree;
        private bool _riseStarted;     // Rising: the doors' beat is over, the camera is moving
        private bool _underSky;        // the state just left was under the night map's sky
        private float _risingSince;
        private bool _tookStones;      // NewStones: saved, the scene is reloading
        private bool _leavingToDay;    // Leaving after the descent (the barn) vs a fast Retry (still night)

        /// <summary>
        /// Out of stones, after the beat: the wolf starts his climb to the chimney, for this many seconds (Wolf Seconds); the
        /// robots let go when it's over. WolfChimneyPlaceholder plays it until there's a real sequence.
        /// </summary>
        public event System.Action<float> WolfClimbStarts;

        public bool CameraMoving => director != null && director.IsMoving;

        /// <summary>0..1: how much of the night map's own sky (its moon, its stars, the hills) is in the picture. It comes and goes with the camera.</summary>
        public float SkyShown
        {
            get
            {
                float moved = director != null ? director.Progress : 1f;
                switch (State)
                {
                    case FlowState.NightMap: return FromTree ? 1f : moved;
                    case FlowState.ChangingNight: case FlowState.Oak: case FlowState.WolfTree: return 1f;
                    case FlowState.BarnRoom: return _fromSky ? 1f - moved : 0f;
                    case FlowState.Rising: return !_fromSky ? 0f : _riseStarted ? 1f - moved : 1f;
                    default: return 0f;
                }
            }
        }

        /// <summary>0..1: how far the camera is at the oak (0 = the night map).</summary>
        public float OakShown
        {
            get
            {
                float moved = director != null ? director.Progress : 1f;
                return State == FlowState.Oak ? moved : State == FlowState.NightMap && _fromOak ? 1f - moved : 0f;
            }
        }

        /// <summary>0..1: how far the camera is at the wolf's tree (0 = the night map).</summary>
        public float WolfTreeShown
        {
            get
            {
                float moved = director != null ? director.Progress : 1f;
                return State == FlowState.WolfTree ? moved : State == FlowState.NightMap && _fromWolfTree ? 1f - moved : 0f;
            }
        }

        /// <summary>The night map's sky is in the picture, or on its way in or out.</summary>
        public bool UnderNightSky => State == FlowState.NightMap || SkyShown > 0f;
        /// <summary>The tower isn't standing (held under the moon, or its roof still falling): nothing leaves until it does.</summary>
        public bool TowerChanging => towerChange != null && towerChange.IsBusy;

        public bool CanStartNight => !CameraMoving && !TowerChanging && FlowSteps.CanStartNight(State);
        /// <summary>The cord can be pulled: in the barn room, camera still, and there's a sky to go to.</summary>
        public bool CanOpenSky => CanOpenSpot && nightMap != null;
        public bool CanOpenTower => !CameraMoving && State == FlowState.BarnRoom;
        public bool CanLeaveTower => !CameraMoving && State == FlowState.Tower;

        /// <summary>The day phase: from the boot into the barn room until Start night (the barn room, the Tower, the pickers, a night change).</summary>
        public bool InDayPhase => State == FlowState.Boot || State == FlowState.BarnRoom || State == FlowState.Tower || InPicker
                                  || State == FlowState.ChangingNight || State == FlowState.NewStones || State == FlowState.Oak || State == FlowState.WolfTree;
        /// <summary>One of the barn's other pickers (#107): the peg shelf, the stones, the night map.</summary>
        public bool InPicker => State == FlowState.PegPicker || State == FlowState.WeaponPicker || State == FlowState.NightMap;
        /// <summary>The F2 debug panel is open: the barn's clicks and Esc stand down, like every other gameplay input.</summary>
        public bool GameplayInputBlocked => session != null && session.GameplayInputBlocked;
        /// <summary>A barn room spot can be opened: in the barn room, camera still.</summary>
        public bool CanOpenSpot => !CameraMoving && State == FlowState.BarnRoom;
        /// <summary>Back to the barn room from the Tower or any picker (the barn itself, the arrow or Esc).</summary>
        public bool CanBackToBarn => !CameraMoving && !TowerChanging && FlowSteps.CanGoToBarn(State);
        /// <summary>The night map can send the player to a night: it's open and the camera is still.</summary>
        public bool CanPlayNight => !CameraMoving && State == FlowState.NightMap;
        /// <summary>The oak can be touched: the map is open, the camera still, the tower standing.</summary>
        public bool CanOpenOak => CanPlayNight && !TowerChanging && oak != null && oak.Stands;
        /// <summary>The wolf's tree can be touched: the same.</summary>
        public bool CanOpenWolfTree => CanPlayNight && !TowerChanging && wolfTree != null && wolfTree.Stands;
        /// <summary>The player can go on after the night: the summary is there, or a lost night's result is.</summary>
        public bool CanChoose => !CameraMoving && (State == FlowState.Summary || (State == FlowState.PostRun && Lost));
        /// <summary>The barn is the way in: the summary has been written.</summary>
        public bool CanGoIn => CanChoose && State == FlowState.Summary && SummaryDone;
        /// <summary>The moon tries a lost night again, from its first picture on.</summary>
        public bool CanTryAgain => CanChoose && Lost;
        /// <summary>A dawn on this night, and a night after it: Next night is a choice (CampaignPlan.CanGoNext).</summary>
        public bool NextEarned => session.Plan != null && session.Plan.CanGoNext(session.Profile, session.NightIndex);

        /// <summary>The post-run's primary button (PostRunChoices: a loss → Retry; a dawn → Next night, or To the barn after the last night).</summary>
        public PostRunAction Primary { get { Choices(out var primary, out _); return primary; } }
        /// <summary>The post-run's secondary button (a loss → To the barn; a dawn → Retry).</summary>
        public PostRunAction Secondary { get { Choices(out _, out var secondary); return secondary; } }

        private void Choices(out PostRunAction primary, out PostRunAction secondary) =>
            PostRunChoices.For(session.State.Result == NightResult.Won && session.State.Ended, NextEarned, out primary, out secondary);

        // ---------- what the hand and the keys call ----------

        /// <summary>The moon is full: the night falls.</summary>
        public void StartNight() { if (!CanStartNight) return; session.Learn(Meta.Ways.HoldMoon); SetState(FlowState.Rising); }
        /// <summary>The cord: out of the barn, to the night's sky.</summary>
        public void OpenSky() { if (!CanOpenSky) return; session.Learn(Meta.Lessons.PullCord); SetState(FlowState.NightMap); }
        /// <summary>The oak was touched on the night map: the camera goes to it.</summary>
        public void OpenOak() { if (!CanOpenOak) return; session.Learn(Meta.Lessons.ToOak); SetState(FlowState.Oak); }
        /// <summary>The wolf's tree, or the wolfbots before it, was touched on the night map.</summary>
        public void OpenWolfTree() { if (!CanOpenWolfTree) return; session.Learn(Meta.Lessons.ToWolfTree); SetState(FlowState.WolfTree); }
        public void OpenTower() { if (CanOpenTower) SetState(FlowState.Tower); }
        public void LeaveTower() { if (CanLeaveTower) SetState(FlowState.BarnRoom); }
        /// <summary>
        /// Back into the room. With another kind of stone in his hand it goes past it, out to the doors: the night is set up again there with a
        /// reload (NightSession.PickWeapon), and the boot starts at that same view, so the cut isn't seen. From the oak or the wolf's tree it is one step back, to the night map.
        /// </summary>
        public void BackToBarn()
        {
            if (!CanBackToBarn) return;
            if (State == FlowState.Oak || State == FlowState.WolfTree) { SetState(FlowState.NightMap); return; }
            bool newStones = State == FlowState.WeaponPicker && weaponPicker is WeaponPicker stones && stones.HasNewWeapon;
            SetState(newStones ? FlowState.NewStones : FlowState.BarnRoom);
        }

        /// <summary>
        /// A barn room spot was clicked (#107, BarnInteraction): the materials open the Tower (as before); the peg shelf, the
        /// stones open their pickers, the cord the sky — the same move and the same way back. A spot without its picker does nothing.
        /// </summary>
        public void OpenSpot(BarnSpot spot)
        {
            if (!CanOpenSpot) return;
            switch (spot)
            {
                case BarnSpot.Materials: OpenTower(); break;
                case BarnSpot.PegShelf: if (pegPicker != null) SetState(FlowState.PegPicker); break;
                case BarnSpot.Stones: if (weaponPicker != null) SetState(FlowState.WeaponPicker); break;
                case BarnSpot.Cord: OpenSky(); break;
                case BarnSpot.Tips: session.SetTips(!session.TipsOn); break;      // the TIPS sign turns over (#162)
                case BarnSpot.Pig: break;      // he only cheers (the view's) until his own menu exists: the night is behind the cord (#148)
            }
        }

        /// <summary>Has this spot something to open? (BarnInteraction only lights up spots that do.)</summary>
        public bool HasSpot(BarnSpot spot)
        {
            switch (spot)
            {
                case BarnSpot.Materials: return true;
                case BarnSpot.PegShelf: return pegPicker != null;
                case BarnSpot.Stones: return weaponPicker != null;
                case BarnSpot.Pig: case BarnSpot.Tips: return true;
                case BarnSpot.Cord: return nightMap != null;
                default: return false;
            }
        }

        /// <summary>
        /// The night map picked a night (#108). Tonight again: back to the barn room — it IS that night's day phase. Another
        /// night: the camera pulls back, the tower changes to that night's floors, and the camera goes into its barn room
        /// (ChangingNight). Locked nights are refused (CampaignPlan.CanPlay).
        /// </summary>
        public void PlayNight(int index)
        {
            var plan = session.Plan;
            if (!CanPlayNight || plan == null || !plan.CanPlay(session.Profile, index))
            {
                Debug.Log($"NightFlow: night {index + 1} picked on the night map but refused — state {State}, camera moving {CameraMoving}, " +
                          $"{(plan == null ? "not a campaign" : plan.StatusOf(session.Profile, index).ToString())}.", this);
                return;
            }
            if (index == session.NightIndex) { SetState(FlowState.BarnRoom); return; }
            Debug.Log($"NightFlow: night {index + 1} picked on the night map — the tower changes, then its barn room.", this);
            _changeTo = index;
            SetState(FlowState.ChangingNight);
        }

        /// <summary>A post-run button: does what it's showing (PostRunButtons passes Primary / Secondary). Refused unless offered.</summary>
        public void Choose(PostRunAction action)
        {
            if (!CanChoose || (action != Primary && action != Secondary) || action == PostRunAction.None)
            {
                Debug.Log($"NightFlow: {action} pressed but refused — state {State}, camera moving {CameraMoving}, " +
                          $"offered {Primary} / {Secondary}.", this);
                return;
            }
            switch (action)
            {
                case PostRunAction.Retry:
                    // Fast: straight back into the night. The reload boots at the Night frame — the view the post-run is on.
                    Debug.Log($"NightFlow: Retry pressed — night {session.NightIndex + 1} again, straight into the night.", this);
                    _rewoundFrom = Time.unscaledTime;
                    _retryAt = Time.unscaledTime + Mathf.Max(retrySeconds, rewindSeconds);
                    SetState(FlowState.Leaving);
                    break;
                case PostRunAction.ToBarn:
                    Leave(session.NightIndex, "To the barn");
                    break;
                case PostRunAction.NextNight:
                    Leave(session.NightIndex + 1, "Next night");
                    break;
            }
        }

        /// <summary>After a loss the moon was touched: the same night again.</summary>
        public void TryAgain() { if (!CanTryAgain) return; session.Learn(Meta.Ways.TryAgain); Choose(PostRunAction.Retry); }

        /// <summary>After the night the barn was touched: into the next night's barn after a dawn, tonight's after a loss.</summary>
        public void GoHome()
        {
            if (!CanGoIn) return;
            session.Learn(Meta.Ways.ToBarn);
            Choose(Won && NextEarned ? PostRunAction.NextNight : PostRunAction.ToBarn);
        }

        /// <summary>A touch while the night's end plays: on to its next step. While the summary is being written: all of it at once.</summary>
        public void Skip()
        {
            // Not while it's still settling: those touches were throws.
            if (!FlowSteps.IsAfterNight(State)) return;
            if (State == FlowState.Summary) { _pageDone = true; return; }
            _skipped = true;
            NextOfTheEnd();
            _skipped = false;
        }

        // To the barn / Next night: down to the doors first (the reload boots there), then save + reload.
        private void Leave(int index, string why)
        {
            Debug.Log($"NightFlow: {why} pressed — down to the doors, then night {index + 1}'s barn room.", this);
            _leaveTo = index;
            _leaveWhy = why;
            SetState(FlowState.Descending);
        }

        // ---------- the machine ----------

        // Awake, not Start: it must be set before any night can end (the spawner reads it inside the end).
        private void Awake()
        {
            if (spawner != null) spawner.HoldSweepOnLoss = true;
        }

        private void Start()
        {
            if (director == null) Debug.LogWarning("NightFlow: no CameraDirector — the flow runs, but the camera stays put.", this);
            if (!session.IsCampaign) Debug.LogWarning("NightFlow: the NightSession has no Campaign — Retry reloads, Next night never shows.", this);

            // A fast Retry: no day phase — start the night where the post-run left the camera.
            if (session.StartsInNight && session.State.Phase == NightPhase.Dusk)
            {
                if (director != null) director.SnapTo(CameraFrame.Night);
                SetState(FlowState.Night);
                return;
            }

            // The night already running means Start Immediately is on: there's no day phase to play. Go straight to it.
            if (session.State.Phase != NightPhase.Dusk)
            {
                Debug.LogWarning("NightFlow: the night is already running — turn NightSession ▸ Start Immediately off in this scene " +
                                 "(the flow begins the night). Skipping the barn room.", this);
                if (director != null) director.SnapTo(CameraFrame.Night);
                SetState(FlowState.Night);
                return;
            }
            // The first state is entered, not transitioned to (State starts at Boot, so SetState would skip it).
            EnterState(FlowState.Boot);
        }

        private void SetState(FlowState next)
        {
            if (State == next) return;
            _fromSummary = State == FlowState.Summary || (_fromSummary && next == FlowState.Leaving);
            _underSky = State == FlowState.NightMap || State == FlowState.ChangingNight;
            _fromOak = State == FlowState.Oak;
            _fromWolfTree = State == FlowState.WolfTree;
            State = next;
            _enteredAt = Time.time;
            EnterState(next);
        }

        private void EnterState(FlowState s)
        {
            switch (s)
            {
                case FlowState.Boot:
                    DoorsOpen = true;
                    // The second half of To the barn / Next night (the reload sits in the middle): from the doors, already at
                    // transit speed, slowing into the barn room — the same speed the descent arrived with.
                    if (director != null)
                    {
                        director.SnapTo(CameraFrame.Doors);
                        director.MoveTo(CameraFrame.BarnRoom, CameraFraming.SecondsAtPeakSpeed(director.DistanceTo(CameraFrame.BarnRoom), transitSpeed),
                                        CameraEase.Out);
                    }
                    break;
                case FlowState.BarnRoom:
                    _fromSky = _underSky;
                    // From Boot the camera is already there; from the Tower or a picker it comes back (at that one's speed).
                    if (director != null && director.Target != CameraFrame.BarnRoom)
                        director.MoveTo(CameraFrame.BarnRoom, director.Target == CameraFrame.Tower ? towerSeconds : pickerSeconds);
                    break;
                case FlowState.Tower:
                    if (director != null) director.MoveTo(CameraFrame.Tower, towerSeconds);
                    break;
                case FlowState.PegPicker:
                    if (director != null) director.MoveTo(CameraFrame.PegShelf, pickerSeconds);
                    break;
                case FlowState.WeaponPicker:
                    if (director != null) director.MoveTo(CameraFrame.Stones, pickerSeconds);
                    break;
                case FlowState.NewStones:
                    if (director != null) director.MoveTo(CameraFrame.Doors, newStonesSeconds);
                    break;
                case FlowState.NightMap:
                    // Out of the barn, back to the whole tower with sky over it, fitted to the tallest tower the moon can reach.
                    if (director != null)
                        director.MoveToSky(session.Tower != null ? session.Tower.TopFor(TallestOpenTower()) : 0f, FromTree ? oakSeconds : towerSeconds);
                    break;
                case FlowState.Oak:
                    if (director != null) director.MoveTo(CameraFrame.Oak, oakSeconds);
                    break;
                case FlowState.WolfTree:
                    if (director != null) director.MoveTo(CameraFrame.WolfTree, oakSeconds);
                    break;
                case FlowState.Rising:
                    _fromSky = _underSky;
                    // The doors close as the camera leaves the barn room; after their beat, the rise (Update).
                    DoorsOpen = false;
                    _riseStarted = false;
                    _risingSince = Time.time;
                    break;
                case FlowState.Night:
                    // Closed since Start night (Rising); a fast Retry boots straight here, so close them here too.
                    DoorsOpen = false;
                    if (session.State.Phase == NightPhase.Dusk) session.BeginNight();
                    break;
                case FlowState.Settling:
                    _settlingSince = Time.time;
                    _settledSince = -1f;
                    if (Won) _dawnSince = Time.time;
                    // Out of stones: the beat, the wolf, then the robots let go (UpdateSettling). A dawn: they already fell.
                    bool lost = session.State.Result == NightResult.Lost;
                    _wolfStarted = !lost;
                    _letGo = !lost;
                    _letGoAt = lost ? lossBeatSeconds + wolfSeconds : 0f;
                    break;
                case FlowState.PostRun:
                    // Over the Night frame: the result is on the ladder. Tonight is banked by now.
                    Report = session.BuildPostRunReport();
                    NightSummary = session.BuildNightSummary(Report);
                    if (Won) Opened = session.DawnGifts();
                    LogPostRun();
                    break;
                case FlowState.WhatOpened: break;      // the view plays it, Update counts
                case FlowState.RoofNews:
                    if (director != null) director.MoveTo(CameraFrame.Roof, toRoofSeconds);
                    break;
                case FlowState.Home:
                    if (director != null) director.MoveTo(CameraFrame.Home, _skipped ? skipSeconds : homeSeconds);
                    break;
                case FlowState.Summary:
                    if (director != null) director.MoveTo(CameraFrame.Summary, toSummarySeconds);
                    break;
                case FlowState.Leaving:
                    // Tried again from the summary: back to the night's picture, where the reloaded night begins.
                    if (Retrying && _fromSummary && director != null) director.MoveTo(CameraFrame.Night, Mathf.Max(retrySeconds, rewindSeconds));
                    break;
                case FlowState.Descending:
                    // The first half of one continuous move: speeding up into the doors (the boot after the reload carries
                    // on at the same speed). The background turns to day and the moon sets meanwhile (Daylight).
                    float seconds = director != null
                        ? CameraFraming.SecondsAtPeakSpeed(director.DistanceTo(CameraFrame.Doors), transitSpeed) : 0f;
                    if (director != null) director.MoveTo(CameraFrame.Doors, seconds, CameraEase.In);
                    MoonSets?.Invoke(seconds);
                    break;
                case FlowState.ChangingNight:
                    _changeStarted = false;
                    _changedAt = -1f;
                    // A frame that fits both towers, so nothing leaves the picture and the camera doesn't correct itself.
                    if (director != null && session.Tower != null)
                        director.MoveToTower(Mathf.Max(session.Tower.TopY, session.Tower.TopFor(session.FloorsOn(_changeTo))), pullBackSeconds);
                    break;
            }
        }

        private void Update()
        {
            // The slice picker runs while the Tower frame is reached and still: the flow decides WHEN, the picker HOW.
            bool placing = State == FlowState.Tower && !CameraMoving;
            if (picker != null && placing != picker.IsPlacing)
            {
                if (placing) picker.Begin();
                else picker.End();
            }
            // The other pickers the same way (#107): open once their spot is reached and still, closed when it's left.
            Run(pegPicker, FlowState.PegPicker);
            Run(weaponPicker, FlowState.WeaponPicker);
            Run(nightMap, FlowState.NightMap);

            switch (State)
            {
                case FlowState.Boot:
                    if (!CameraMoving) SetState(FlowState.BarnRoom);
                    break;
                case FlowState.NewStones:
                    // The scene reloads at the end of this frame. Refused (it shouldn't be): into the room with what he had.
                    if (CameraMoving || _tookStones) break;
                    _tookStones = weaponPicker is WeaponPicker picked && picked.Take();
                    if (!_tookStones) SetState(FlowState.BarnRoom);
                    break;
                case FlowState.Rising:
                    if (!_riseStarted)
                    {
                        if (Time.time - _risingSince < doorsCloseSeconds) break;
                        _riseStarted = true;
                        if (director != null) director.MoveTo(CameraFrame.Night, riseSeconds);
                        MoonRises?.Invoke(riseSeconds);
                        break;
                    }
                    if (!CameraMoving) SetState(FlowState.Night);
                    break;
                case FlowState.Leaving:
                    // Retry's reload, after its short beat (To the barn reloads as it enters this state).
                    if (_retryAt < 0f || Time.unscaledTime < _retryAt || CameraMoving) break;
                    _retryAt = -1f;
                    session.RetryNight("Retry");
                    break;
                case FlowState.Night:
                    if (session.State.Ended) SetState(FlowState.Settling);
                    break;
                case FlowState.Settling:
                    UpdateSettling();
                    break;
                case FlowState.ChangingNight:
                    UpdateChangingNight();
                    break;
                case FlowState.PostRun:
                    if (StateSeconds >= (Won ? resultSeconds : lostResultSeconds)) NextOfTheEnd();
                    break;
                case FlowState.WhatOpened:
                    if (StateSeconds >= openedSeconds * Opened.Count) NextOfTheEnd();
                    break;
                case FlowState.RoofNews:
                    if (StateSeconds >= toRoofSeconds + roofSeconds) NextOfTheEnd();
                    break;
                case FlowState.Home:
                case FlowState.Summary:
                    // The doors come into the picture as the camera pulls back: they open as they're seen.
                    if (!DoorsOpen && (director == null || director.Progress > 0.6f)) DoorsOpen = true;
                    if (State == FlowState.Home && !CameraMoving && StateSeconds >= homeSeconds + heapSeconds) NextOfTheEnd();
                    break;
                case FlowState.NightMap:
                    // Shut while the tower is in the hand, open on the night it stands for: the way in.
                    DoorsOpen = !TowerChanging;
                    break;
                case FlowState.Descending:
                    if (CameraMoving) break;
                    // At the doors: they open, and the reloaded scene boots here (Doors → barn room).
                    DoorsOpen = true;
                    _leavingToDay = true;
                    SetState(FlowState.Leaving);
                    session.GoToNight(_leaveTo, _leaveWhy);
                    break;
            }
        }

        private void NextOfTheEnd() =>
            SetState(FlowSteps.AfterNight(State, Lost, Opened.Count > 0, Report != null && Report.AnyProgress));

        // The pull-back is far enough: the tower changes (the night with it, at the moment the tower is rebuilt); once it
        // stands and the camera is still, into the barn room.
        private void UpdateChangingNight()
        {
            if (!_changeStarted)
            {
                if (director != null && director.Progress < changeStartsAt) return;
                _changeStarted = true;
                if (towerChange != null) towerChange.Play(session.FloorsOn(_changeTo), ChangeNight);
                else ChangeNight();
            }
            if (CameraMoving || (towerChange != null && towerChange.IsPlaying)) return;
            if (_changedAt < 0f) _changedAt = Time.time;
            if (Time.time - _changedAt >= newTowerSeconds) SetState(FlowState.BarnRoom);
        }

        // The night map's frame: the tallest tower among the nights up to the last open one (the moon passes over the locked ones between).
        private int TallestOpenTower()
        {
            int most = session.Tower != null ? session.Tower.SliceCount : 1, tallest = most;
            var plan = session.Plan;
            for (int i = 0; plan != null && i < plan.NightCount; i++)
            {
                most = Mathf.Max(most, session.FloorsOn(i));
                if (plan.CanPlay(session.Profile, i)) tallest = most;
            }
            return tallest;
        }

        private void ChangeNight()
        {
            if (!session.ChangeNight(_changeTo))
                Debug.LogError($"NightFlow: couldn't change to night {_changeTo + 1} (phase {session.State.Phase}) — still night {session.NightIndex + 1}.", this);
        }

        private void Run(BarnPicker barnPicker, FlowState state)
        {
            if (barnPicker == null) return;
            bool open = State == state && !CameraMoving;
            if (open == barnPicker.IsOpen) return;
            if (open) barnPicker.Begin();
            else barnPicker.End();
        }

        // One line on what the post-run offers and why, so "Next night didn't show" can be read straight off the console.
        private void LogPostRun()
        {
            var plan = session.Plan;
            if (plan == null) { Debug.Log("NightFlow: post-run — not a campaign: Retry only.", this); return; }
            int index = session.NightIndex;
            string id = plan.NightId(index);
            int dawns = session.Profile.DawnsOn(id);
            string next = NextEarned ? $"Next night offered (to night {index + 2})"
                : index + 1 >= plan.NightCount ? "no Next night: this is the last night"
                : "no Next night: no dawn saved on this night yet";
            Debug.Log($"NightFlow: post-run — night {index + 1}/{plan.NightCount} ({id}), {session.State.Result} " +
                      $"({session.State.EndReason}), dawns saved on it: {dawns}. On offer: {Primary} / {Secondary}; {next}.", this);
        }

        // A loss: the beat, the wolf, then the robots let go. Both outcomes: once the sweep has landed (no robot off the wall,
        // no chain open) and stayed so for a beat → the post-run, right here over the Night frame.
        private void UpdateSettling()
        {
            float since = Time.time - _settlingSince;
            if (!_wolfStarted && since >= lossBeatSeconds)
            {
                _wolfStarted = true;
                WolfClimbStarts?.Invoke(wolfSeconds);
            }
            if (!_letGo)
            {
                if (since < _letGoAt) return;
                _letGo = true;
                if (spawner != null) spawner.LetGoSwept();
            }
            // A dawn is the night's prize: it is seen to its end, however fast the wall settles.
            if (Won && since < maxDawnSeconds && DawnPlaying != null && DawnPlaying()) return;
            if (session.WallSettled)
            {
                if (_settledSince < 0f) _settledSince = Time.time;
                if (Time.time - _settledSince >= settledHoldSeconds) SetState(FlowState.PostRun);
                return;
            }
            _settledSince = -1f;
            if (since >= _letGoAt + maxSettleSeconds)
            {
                Debug.LogWarning($"NightFlow: the wall hasn't settled after {maxSettleSeconds:0.#}s (something still falling or a chain " +
                                 "still open) — showing the post-run anyway.", this);
                SetState(FlowState.PostRun);
            }
        }
    }
}
