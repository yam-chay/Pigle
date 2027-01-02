using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Events;
using Piglings.Meta;
using Piglings.Rules;
using Piglings.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

namespace Piglings.Simulation
{
    /// <summary>
    /// Owner of one night. Lives in the Night scene and dies with it — no DontDestroyOnLoad, no static access.
    /// Creates the engine-free layers (EventBus, NightState, Rules, Meta's Progression) and exposes them to scene
    /// objects that reference it. Scene objects get it through a serialized field, never through a lookup.
    ///
    /// Persistence: the disk is the home of everything that outlives a night. This owner loads the player's profile in
    /// Awake and saves it at NightEnded (after the referee has banked the night into it, and tonight's bests went into the
    /// records) — and again when the campaign's buttons write where to go (GoToNight, RetryNight), and when a fast Retry's
    /// one-shot "start in the night" is used up at load. Retry / To the barn / Next reload the scene, so the next night
    /// loads it again from disk. Quitting mid-night saves nothing: that night's hits are lost.
    ///
    /// The campaign (required since R3; TestNight is the game): the profile decides tonight's night (its saved index), the
    /// tower (the night's Tower Height, filled from the player's one carried-over tower and the owned slices — built by
    /// TowerBuilder before anything reads the sockets) and the peg shelf (the types the player picked × owned copies). The weapon and the
    /// peg throws per round are the Campaign's; the stones and refill come from the weapon's progression (StoneProgression,
    /// from its saved hits).
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class NightSession : MonoBehaviour
    {
        // Read once in Awake — edit the asset outside play mode (or restart play) to try a new curve.
        [Tooltip("The global formula only: the MULT step per new depth.")]
        [SerializeField] private ScoringDefinition scoring;
        [Tooltip("Peg_Plain: the peg every empty hold acts as — its level-1 Score Value is what a plain hold adds per contact, " +
                 "its Contact Cooldown how often the same stone / ball can score on it.")]
        [SerializeField] private PegDefinition plainPeg;

        [Tooltip("The wall's peg sockets (PegBoard on Barn). Empty = no sockets: every threshold is just a refill pause.")]
        [SerializeField] private PegBoard board;

        [Header("Campaign (required)")]
        [Tooltip("The campaign (R3: required — TestNight is the game): tonight's night comes from the save's index into its " +
                 "nights; the slices, pegs, weapon and peg throws from its starting loadout and unlocks.")]
        [SerializeField] private CampaignDefinition campaign;
        [Tooltip("Builds the night's tower from its slices (and moves the tower top and walls). Required: the holds come from it.")]
        [SerializeField] private TowerBuilder tower;

        [Header("Look")]
        [Tooltip("Every colour and effect the views share: score colours (depth, quality), the hour colours and the gold, the " +
                 "big-chain size, the peg mult popup. Empty = the built-in defaults (hours white).")]
        [FormerlySerializedAs("scoreColours")]
        [SerializeField] private VisualsDefinition visuals;
        [Tooltip("Every text the code writes into the UI (scoreboard, popups, post-run, night sign), as templates. Shared by " +
                 "every view. Empty = the built-in texts.")]
        [SerializeField] private UiTextsDefinition uiTexts;

        [Header("Feel")]
        [Tooltip("How moments land in the hands: the impact hit-stop on hard hits, the optional chain-close stop (later " +
                 "shake and timing). Empty = no hit-stops (ThrowController warns once at play start).")]
        [SerializeField] private FeelDefinition feel;

        [Header("Balancing (M11.T3)")]
        [Tooltip("Global knobs over every night: wolf climb speed and spawn rate multipliers. Empty = 1 / 1.")]
        [SerializeField] private BalanceKnobsDefinition balanceKnobs;
        [Tooltip("Append every night's chains, hours and summary to persistentDataPath/BalanceLogs/balance_<profile>.csv.")]
        [SerializeField] private bool writeBalanceLog = true;

        [Header("Start")]
        [Tooltip("Off (TestNight): the night waits in Dusk — the day phase, the camera rising — until BeginNight(). On: it is " +
                 "Running as soon as the scene loads (a scene without NightFlow).")]
        [SerializeField] private bool startImmediately = true;

        /// <summary>Tonight's night: the campaign's night at the saved index.</summary>
        public NightDefinition Night => _night;
        /// <summary>The weapon thrown tonight: the one picked at the stone pile (#149), or the Campaign's own. Read once, as the scene loads.</summary>
        public ThrowableDefinition Weapon => _weapon != null ? _weapon : campaign != null ? campaign.Weapon : null;
        private ThrowableDefinition _weapon;
        public bool IsCampaign => campaign != null;
        public CampaignDefinition Campaign => campaign;
        /// <summary>The campaign as plain values (unlocks, next night). Null outside campaign mode.</summary>
        public CampaignPlan Plan { get; private set; }
        /// <summary>Tonight's index in the campaign (0 = night 1); 0 outside campaign mode.</summary>
        public int NightIndex { get; private set; }
        /// <summary>The player's progress, for views (post-run, barn). Read only: Progression writes it.</summary>
        public PlayerProfile Profile => _progression.Profile;

        /// <summary>The profile as it was when this scene loaded — before tonight (a copy). The post-run's "before".</summary>
        public PlayerProfile ProfileBeforeTonight { get; private set; }

        /// <summary>
        /// A fast Retry brought us here (M10.E): the campaign flow skips the barn room and starts the night at once. Read from
        /// the save at load (a one-shot flag, cleared and saved right away).
        /// </summary>
        public bool StartsInNight { get; private set; }

        /// <summary>
        /// Hour n's colour: the Visuals' hour colours + gold sampled over tonight's hours, first → last (white without hour
        /// colours). The gold is dawn's (DawnColour), on every night.
        /// </summary>
        public Color HourColour(int hour) => Visuals.ColourAt(hour, _referee != null ? ThresholdCount : hour);

        /// <summary>Dawn's colour: the gold.</summary>
        public Color DawnColour => Visuals.DawnColour;

        /// <summary>Every colour and effect the views share (R2: one visual SO); the defaults when none is assigned.</summary>
        public VisualsDefinition Visuals
        {
            get
            {
                if (visuals != null) return visuals;
                // The defaults live in a private instance, never in the serialized field (that would dirty the scene in edit mode).
                if (_defaultVisuals == null) _defaultVisuals = ScriptableObject.CreateInstance<VisualsDefinition>();
                return _defaultVisuals;
            }
        }
        private VisualsDefinition _defaultVisuals;

        /// <summary>The UI's text templates every view shares; the built-in texts when none is assigned.</summary>
        public UiTextsDefinition Texts
        {
            get
            {
                if (uiTexts != null) return uiTexts;
                // Like the colours: a private default instance, never the serialized field.
                if (_defaultTexts == null) _defaultTexts = ScriptableObject.CreateInstance<UiTextsDefinition>();
                return _defaultTexts;
            }
        }
        private UiTextsDefinition _defaultTexts;

        /// <summary>
        /// The game-feel values (hit-stop). Null when none is assigned: unlike Visuals there are no silent defaults — a stop
        /// nobody tuned should be off and say so, not play with numbers the Inspector doesn't show.
        /// </summary>
        public FeelDefinition Feel => feel;

        /// <summary>Every wolf's climb speed × this: the general one × the one for tonight's floors (Balance Knobs; 1 without).</summary>
        public float ClimbSpeedMultiplier => GeneralClimb * ClimbForFloors;
        /// <summary>× every climb on every night.</summary>
        public float GeneralClimb => DebugGeneralClimb ?? (balanceKnobs != null ? balanceKnobs.ClimbSpeedMultiplier : 1f);
        /// <summary>× the climb for as many floors as tonight's barn has (#167).</summary>
        public float ClimbForFloors => DebugClimbForFloors ?? (balanceKnobs != null ? balanceKnobs.ClimbByFloors.For(Night.TowerHeight) : 1f);
        /// <summary>How tonight's wolfbots come: in groups, or one by one when it's off (#167).</summary>
        public WolfbotGroups GroupsTonight => DebugGroups ?? Night.Groups;
        /// <summary>Wolves spawn this many times as often (Balance Knobs; 1 without).</summary>
        public float SpawnRateMultiplier => balanceKnobs != null ? balanceKnobs.SpawnRateMultiplier : 1f;

        public EventBus Bus { get; private set; }
        public NightState State { get; private set; }
        public IdAllocator Ids { get; private set; }

        private ChainTracker _chains;
        private ChainSizes _sizes;
        private Landslide _landslide;
        private NightReferee _referee;
        private MasteryTally _tally;
        private PointsTally _points;
        private PegEffects _pegEffects;
        private SettleTracker _settle;
        private NightLog _log;
        private BalanceLog _balance;
        private Progression _progression;
        private ProfileStore _store;               // the save (Campaign ▸ Save Name): the file + the browser copy (T8)
        private NightDefinition _night;            // tonight's (see Night)
        private readonly List<WallSliceDefinition> _tower = new List<WallSliceDefinition>();   // tonight's slices as built
        private readonly List<PegDefinition> _pegDefs = new List<PegDefinition>();   // tonight's shelf types, for FindPeg
        private StoneProgression _stones;          // the stone's progression rule (the Campaign's Weapon), read once
        private int _savedHitsAtStart;             // the stone's saved hits when this night started (tonight's are in State)

        // When the current placement round started (Time.time), for the refill pause.
        private float _roundStartedAt;

        /// <summary>Robots climb and spawn only while the night is Running: frozen for a placement round, stopped once over.</summary>
        public bool WallMoving => State.WallMoving;

        // ---------- the oak (#164) ----------

        /// <summary>The pig's skill tree: what hangs, what is open, Hang and TakeBack. For the oak's screen and the debug panel. Never null.</summary>
        public OakTree Oak { get; private set; }

        /// <summary>What the hung abilities change tonight. Fixed once the night begins. Without any, nothing. Never null.</summary>
        public NightAbilities Abilities { get; private set; } = new NightAbilities();

        /// <summary>ONE MORE: the chain a stone thrown now goes into. False = it starts its own.</summary>
        public bool ChainToJoin(out ChainId chain, out int depth) => _chains.CanJoin(out chain, out depth);

        private bool OakCanChange => State.Phase == NightPhase.Dusk || State.Phase == NightPhase.Ended;

        private void ReadOak()
        {
            Oak = new OakTree(OakAbilities.PlanOf(campaign.Oak), () => _progression.Profile, () => Plan, () => OakCanChange);
            foreach (var problem in Oak.Plan.Problems()) Debug.LogWarning($"{campaign.Oak.name}: {problem}.", campaign.Oak);
            Oak.Changed += OnOakChanged;
            ReadAbilities();
            if (Oak.Hung.Count < Profile.Oak.Count)
                Debug.LogWarning($"Piglings oak: the save hangs {string.Join(" ", Profile.Oak)}, but only {Abilities.Build} can hang here " +
                                 $"({Oak.ApplesEarned} apples). The rest is left out.", this);
        }

        /// <summary>The new apples have come down to the basket (OakGarden): not again.</summary>
        public void SeeApples() { if (Oak.SeeApples()) Save("new apples in the basket"); }

        private void ReadAbilities() => Abilities = OakAbilities.For(campaign.Oak, Oak.Hung);

        // Before the night: tonight already plays with it. After it, only the save changes; the next scene reads it.
        private void OnOakChanged()
        {
            if (State.Phase == NightPhase.Dusk)
            {
                ReadAbilities();
                PrepareRules();
            }
            Save($"oak ({(Oak.Hung.Count == 0 ? "nothing hangs" : string.Join(" ", Oak.Hung))}, {Oak.ApplesFree} apples left)");
        }

        // ---------- the wolf's tree (#164) ----------

        /// <summary>
        /// The kinds of wolfbots with their levels, and the tyre: who leads tonight, who is invited, Invite and SendHome. For the tree's screen and
        /// the debug panel. Never null.
        /// </summary>
        public WolfTree WolfTree { get; private set; }

        /// <summary>What a kind's level changes tonight. Fixed as the scene loads: a level reached tonight plays from the next night. Never null.</summary>
        public KindPowers PowersOf(string kind) => _powers.TryGetValue(kind ?? "", out var powers) ? powers : _noPowers;
        private readonly Dictionary<string, KindPowers> _powers = new Dictionary<string, KindPowers>();
        private readonly KindPowers _noPowers = new KindPowers();
        /// <summary>The levels tonight is played with, for the balance log: "wolfbot_basic:2 wolfbot_jumper:3". "all 1" = nothing above 1.</summary>
        public string LevelsTonight { get; private set; } = "all 1";

        /// <summary>The kinds the player invited to tonight (ids). The same list until it changes, and fixed once the night begins.</summary>
        public IReadOnlyList<string> InvitedTonight { get; private set; } = System.Array.Empty<string>();
        /// <summary>Each invited kind's part of the swarm.</summary>
        public float GuestShare => campaign.WolfTree != null ? campaign.WolfTree.GuestShare : 0f;

        // Right after the save and before anything copies it: a save from before the tree gets its start here. It is written with the next save.
        private void ReadWolfTree()
        {
            var plan = WolfKindPowers.PlanOf(campaign);
            foreach (var problem in plan.Problems()) Debug.LogWarning($"{campaign.WolfTree.name}: {problem}.", campaign.WolfTree);
            if (WolfTree.Begin(_progression.Profile, plan) && _progression.Profile.Robots.Count > 0)
                Debug.Log("Piglings wolf's tree: a save from before it. Its falls give each kind a start on level 1, not levels.", this);
            WolfTree = new WolfTree(plan, () => _progression.Profile, Tonight, () => OakCanChange);
            WolfTree.Changed += OnWolfTreeChanged;
            ReadPowers();

            WolfTonight Tonight()
            {
                var lead = DebugLead != null ? DebugLead : _night != null ? _night.Lead : null;
                return new WolfTonight(_night != null ? _night.Id : null, NightIndex, lead != null ? lead.Id : null);
            }
        }

        private void ReadPowers()
        {
            _powers.Clear();
            var above = new List<string>();
            foreach (var kind in WolfTree.Plan.Kinds)
            {
                int level = WolfTree.LevelOf(kind.Id);
                _powers[kind.Id] = WolfKindPowers.For(campaign.WolfTree, kind.Id, level);
                if (level > 1) above.Add($"{kind.Id}:{level}");
            }
            LevelsTonight = above.Count == 0 ? "all 1" : string.Join(" ", above);
        }

        private void ReadInvited() => InvitedTonight = WolfTree.Invited;

        // Before the night: tonight already plays with it (the spawner asks for InvitedTonight). After it, only the save changes.
        private void OnWolfTreeChanged()
        {
            if (State.Phase == NightPhase.Dusk) ReadInvited();
            var invited = WolfTree.Invited;
            Save($"wolf's tree (invited to night {NightIndex + 1}: {(invited.Count == 0 ? "nobody" : string.Join(" ", invited))})");
        }

        /// <summary>A wolfbot that was knocked off here leaves a peg (the PLUNGERS' gift). Only on a hold that is in the picture and near him.</summary>
        public void LendPeg(Vector2 from, KindPowers powers)
        {
            if (board == null) return;
            float lowest = _picture != null ? _picture.NightBottomY : float.NegativeInfinity;
            int socket = board.NearestEmpty(from, LendReach, State.Sockets, lowest);
            if (socket >= 0) _referee.LendPeg(socket, powers.PegLevel, powers.PegsAtMost);
        }
        private const float LendReach = 1.3f;   // about one row of holds away

        private CameraDirector _picture;
        /// <summary>The peg thrower says which camera frames the night (its own Awake): no peg under the picture, thrown or lent.</summary>
        internal void SetPicture(CameraDirector director) => _picture = director;

        // For views (Presentation can't reference Rules): the hours as plain numbers.
        public int NextThreshold => _referee.NextThreshold;
        public int ThresholdCount => _referee.Goal.ThresholdCount;
        public float HourMultiplier => _referee.HourMultiplier;

        /// <summary>The score of threshold n (1-based); 0 for n ≤ 0 — where hour 1 starts. Past the last → the last.</summary>
        public int ThresholdAt(int n) => _referee.Goal.ScoreAtThreshold(n);
        /// <summary>The points hour n takes to get through (T(n) − T(n−1)).</summary>
        public int HourGap(int hour) => _referee.Goal.HourGap(hour);
        /// <summary>A throw's points as a part of the hour it was thrown in (1 = a whole hour's worth).</summary>
        public float HourShare(int points, int hour) => _referee.Goal.ThrowQuality(points, hour);
        /// <summary>How good a throw was: points ÷ a big chain of the hour it was thrown in (#185). The throws' colours and the shake go by this.</summary>
        public float ThrowQuality(int points, int hour) => points <= 0 ? 0f : points / (float)_sizes.BigAt(hour);
        /// <summary>How big this chain is for tonight (#185). Good while it falls and inside ChainClosed.</summary>
        public ChainSize ChainSizeOf(ChainId chain) => _sizes != null ? _sizes.Of(chain) : default;
        /// <summary>The points of a good and of a big chain thrown in this hour, tonight.</summary>
        public int GoodChainAt(int hour) => _sizes.GoodAt(hour);
        public int BigChainAt(int hour) => _sizes.BigAt(hour);
        /// <summary>A stone or Splitter piece started flying (its chain is set). For views that follow it, like RobotSpawner.Spawned.</summary>
        public event System.Action<Throwable> StoneLaunched;
        internal void AnnounceStone(Throwable stone) => StoneLaunched?.Invoke(stone);

        /// <summary>How many robots an open chain has knocked loose so far (0 if closed). Reads only.</summary>
        public int ChainDropped(ChainId chain) => _chains != null ? _chains.DroppedIn(chain) : 0;
        /// <summary>A robot's multiplier at this depth (×1, ×1.5, ×2…): the tutorial card shows the real numbers.</summary>
        public float DepthMultiplier(int depth) => _chains.Curve.Multiplier(depth);
        /// <summary>A wolfbot past the warning line is worth a bonus tonight (#143): views mark it only then.</summary>
        public bool PaysLineBonus => _chains.Curve.PaysLineBonus;
        /// <summary>What chains thrown in hour n are multiplied by (×1, ×1.5…).</summary>
        public float HourMultiplierAt(int hour) => _chains.Curve.HourMultiplier(hour - 1);
        /// <summary>What each new hour gives (the hour ladder, #139): stones on the pile, pegs to place.</summary>
        public int StonesPerHour => _referee.Goal.StonesPerThreshold;
        public int PegsPerHour => _referee.Pegs.ThrowsPerThreshold;

        /// <summary>
        /// Where the stone stood when the night started (StoneProgression from the saved hits): its stones, level and refill.
        /// Fixed for the whole night — a stone earned (or an evolution) tonight applies from the next night.
        /// </summary>
        public StoneStatus StoneAtStart { get; private set; }

        /// <summary>Where the stone stands with tonight's hits so far (after the night is banked, = the saved total).</summary>
        public StoneStatus StoneNow => _stones.For(WeaponHitsSoFar);

        /// <summary>The level tonight's stones play at (the evolution its stone count reached), fixed when the night started.</summary>
        public int WeaponLevel => StoneAtStart.Level;

        /// <summary>
        /// The level the saved hits give right now. Before the night ends it's WeaponLevel; after NightEnded (banked) it's
        /// the level the next night starts at — the pile shows it then.
        /// </summary>
        public int BankedWeaponLevel => _stones.For(_progression.Profile.DirectHits(Weapon.Id)).Level;

        // For views (M9.3): progress is shown during the night, never applied (the stone stays as it started).

        /// <summary>Saved hits when the night started + tonight's hits so far. After the night is banked, = the saved total.</summary>
        public int WeaponHitsSoFar
        {
            get
            {
                State.WeaponHits.TryGetValue(Weapon.Id, out int tonight);
                return _savedHitsAtStart + tonight;
            }
        }

        /// <summary>0..1 from where the stone started tonight toward its next +1 stone (1 at the cap, and once earned).</summary>
        public float WeaponProgress => StoneAtStart.Progress(WeaponHitsSoFar);

        /// <summary>Tonight's hits have earned a stone (or more): it's added when the night ends ("upgrade ready").</summary>
        public bool WeaponUpgradeReady => StoneNow.Stones > StoneAtStart.Stones;

        // Peg placement. Called by PegThrower; the referee ignores them outside a round.
        public bool PlacePeg(int socket, string pegId) => _referee.PlacePeg(socket, pegId);
        public bool IsValidPegTarget(int socket, string pegId) => _referee.IsValidTarget(socket, pegId);
        public bool CanPlaceAnyPeg => _referee.CanPlaceAnyPeg;

        /// <summary>The night begins (Dusk → Running): called by the campaign flow once the camera reaches the Night frame.</summary>
        public void BeginNight() => _referee.Begin();

        /// <summary>
        /// Nothing left to land: no robot off the wall (breaking, falling, breaching) and no chain open. After NightEnded
        /// this is the sweep finishing — the campaign flow waits for it before the camera goes down to the doors.
        /// </summary>
        public bool WallSettled => _settle.Settled;

        /// <summary>
        /// Leave this night for another one (the campaign's To the barn / Next night): saves where the player is and reloads
        /// the scene, which then starts that night clean, in the barn room. Outside campaign mode it just reloads.
        /// Tonight's hits are only in the save if the night already ended (banked) — a jump mid-night loses them.
        /// </summary>
        public void GoToNight(int index, string why) => GoToNight(index, why, false);

        /// <summary>
        /// The campaign's fast Retry (M10.E): this same night again, straight into the night — the reloaded scene skips the
        /// barn room (the one-shot flag in the save). Outside campaign mode it just reloads.
        /// </summary>
        public void RetryNight(string why) => GoToNight(NightIndex, why, true);

        private void GoToNight(int index, string why, bool startInNight)
        {
            if (IsCampaign && Plan != null && Plan.NightCount > 0)
            {
                index = Mathf.Clamp(index, 0, Plan.NightCount - 1);
                _progression.SetCurrentNight(index, Plan.NightId(index));
                _progression.SetStartInNight(startInNight);
                Save($"{why} (to night {index + 1}{(startInNight ? ", straight into the night" : "")})");
            }
            ReloadScene();
        }

        /// <summary>
        /// What the post-run's PROGRESS and ALL-TIME RECORDS show (M10.E): the profile before tonight against the profile now.
        /// Call it after NightEnded (tonight banked); before that, "now" is still "before". Built on each call — call once.
        /// </summary>
        public PostRunReport BuildPostRunReport()
        {
            var types = new List<string>();
            foreach (var peg in CampaignPegTypes()) types.Add(peg.Id);
            var tonight = new NightRecords
            {
                BestThrow = State.BestThrowPoints, LongestChain = State.LongestChain, DeepestChain = State.DeepestChain,
                BestNightScore = State.Score,
            };
            return PostRunProgress.Build(ProfileBeforeTonight, Profile, Weapon.Id, _stones, Plan, types, id =>
            {
                var peg = campaign != null ? campaign.FindPeg(id) : null;
                return peg != null ? ProgressionFor(peg) : null;
            }, tonight);
        }

        /// <summary>The night's summary (#154), against the last time this night was played. After NightEnded, like the report.</summary>
        public NightSummary BuildNightSummary(PostRunReport report)
        {
            ProfileBeforeTonight.LastNights.TryGetValue(_night.Id ?? "", out var last);
            return NightSummary.Build(State, ThresholdCount, NextThreshold, Weapon.Id, last, report);
        }

        /// <summary>
        /// What tonight's dawn gives, if it hasn't given it before (#148): the peg type, then the walls. The ladder's dawn rung shows it all
        /// night, and after the dawn it flies out. Empty on a night won before.
        /// </summary>
        public List<DawnGift> DawnGifts()
        {
            var gifts = new List<DawnGift>();
            if (campaign == null || Plan == null || NightIndex < 0 || NightIndex >= campaign.Nights.Count) return gifts;
            var night = campaign.Nights[NightIndex];
            if (night == null) return gifts;
            var peg = night.unlocksOnDawn;
            if (peg != null && peg.Sprite != null && !Plan.IsUnlocked(ProfileBeforeTonight, peg.Id)) gifts.Add(new DawnGift(peg.Sprite, peg.DisplayName));
            foreach (var slice in night.slicesOnDawn)
                if (slice != null && slice.Sprite != null && !Plan.IsSliceUnlocked(ProfileBeforeTonight, slice.Id)) gifts.Add(new DawnGift(slice.Sprite, null));
            return gifts;
        }

        /// <summary>
        /// A flying stone or a falling ball hit the peg in this socket (called by Hold). The Rules decide the effect and
        /// publish the facts; the result says what to do physically. <paramref name="y"/>: how high the hitter is (a gravity
        /// peg only lifts what is below the golden line).
        /// </summary>
        public PegHitResult HitPeg(int socket, PegHitter hitter, GameId hitterId, ChainId chain, float y, WallSliceDefinition wall = null) =>
            _pegEffects.Hit(socket, hitter, hitterId, chain, Time.time, y < GoldenLineY, RuleOf(wall));

        // Read at every hit, so a value changed on the wall's asset during play counts at once.
        private static WallRule RuleOf(WallSliceDefinition wall) => wall == null || !wall.Combo.on ? default
            : new WallRule(wall.Combo.reaction, wall.Combo.partner, wall.Combo.anyTouch, wall.Combo.pieces, wall.Combo.maxPerChain);

        private DangerZone _goldenLine;

        /// <summary>
        /// How high the golden line is: the danger line's own place, read live because it moves with the tower's height. A scene
        /// without one has no line, so only the gravity peg's time limit brings a body back.
        /// </summary>
        public float GoldenLineY => _goldenLine != null ? _goldenLine.LineY : float.PositiveInfinity;

        /// <summary>The danger line says where it is (its own Awake): it already has this session, so nothing new to wire.</summary>
        public void SetGoldenLine(DangerZone line) => _goldenLine = line;

        /// <summary>Tonight's PegDefinition for a peg id (sprites for the shelf and the board). Null if unknown.</summary>
        public PegDefinition FindPeg(string id)
        {
            foreach (var peg in _pegDefs) if (peg.Id == id) return peg;
            var lent = campaign.WolfTree != null ? campaign.WolfTree.LeavesPeg : null;   // not on the shelf, but a wolfbot may leave one (#164)
            return lent != null && lent.Id == id ? lent : null;
        }

        private void Awake()
        {
            // R3: the campaign is required — every night, slice, peg and the weapon come from it. Say so once, clearly,
            // rather than letting every view fail on its own.
            if (campaign == null || campaign.Nights.Count == 0 || campaign.NightAt(0) == null || campaign.Weapon == null)
            {
                Debug.LogError("NightSession: assign a Campaign with at least one night and a Weapon — the night can't start without it.", this);
                enabled = false;
                return;
            }
            Bus = new EventBus();
            State = new NightState();
            Ids = new IdAllocator();
            // The profile first: in campaign mode it decides tonight's night, its tower, the stones and the pegs.
            _progression = new Progression(Bus, LoadProfile());
            ReadWolfTree();   // the save's start on the tree, and tonight's levels
            ProfileBeforeTonight = ProfileJson.Copy(_progression.Profile);
            ChooseNight();
            ReadInvited();    // after the night: who may come depends on who leads it
            _weapon = campaign.FindWeapon(_progression.Profile.EquippedWeapon);
            ReadOak();   // after the plan (the apples), before the Rules (the abilities)
            FixStone();
            UseStartInNight();
            // The tower before anything counts the sockets (BuildPegs, the board's Bind).
            BuildTower();
            _chains = new ChainTracker(Bus, State, BuildCurve());
            _chains.Prepare(_chains.Curve, Abilities.JoinsPerChain);
            // After ChainTracker: the referee reads its open-chain count.
            _referee = new NightReferee(Bus, State, _chains, BuildGoal(), BuildPegs(board != null ? board.SocketCount : 0), startImmediately);
            _pegEffects = new PegEffects(Bus, State, _chains, _referee.Pegs, Ids, Abilities.PegsReadyAt);
            _landslide = new Landslide(Bus, State, _chains, Abilities.SlideRobots, Abilities.SlideReach);
            _sizes = new ChainSizes(Bus, _chains, _referee.Goal, BuildSizes());
            if (board != null) board.Bind(this);
            _tally = new MasteryTally(Bus, State);
            _points = new PointsTally(Bus, State);
            _settle = new SettleTracker(Bus, _chains);
            _log = new NightLog(this);
            if (writeBalanceLog) _balance = new BalanceLog(this, campaign.SaveName);
            CheckPalette();
            Bus.Subscribe<NightPhaseChanged>(OnPhaseChanged);
            Bus.Subscribe<NightEnded>(OnNightEnded);
        }

        // ---------- the day phase changes what tonight is (#107 / #108) ----------

        /// <summary>
        /// Another night was picked on the night map and this scene is that night now: the hours, the tower and the shelf are
        /// its own. Views that wrote or built something from the night at Start do it again here.
        /// </summary>
        public event System.Action NightChanged;

        /// <summary>A peg type was put on the shelf or taken off it. The shelf views follow it.</summary>
        public event System.Action<ShelfPickResult> ShelfChanged;

        /// <summary>How many floors a night's tower has, from the player's own tower (before going there).</summary>
        public int FloorsOn(int nightIndex)
        {
            var night = campaign != null ? campaign.NightAt(nightIndex) : null;
            return night != null && Plan != null ? Plan.TowerFor(Profile, night.TowerHeight).Count : 0;
        }

        /// <summary>How wide the barn is on a night (before going there).</summary>
        public BarnWidth WidthOn(int nightIndex) => campaign != null ? campaign.WidthOf(campaign.NightAt(nightIndex)) : default;

        /// <summary>
        /// The night map: be another night, right here, without a reload. Only in Dusk and only a night the player may play.
        /// This doesn't bend "every night starts clean": before BeginNight nothing has happened — no chain, no score, no
        /// peg on the wall — so replacing the setup leaves exactly what a reload would. (After a night the wall, the stones and the
        /// tallies are used, so the post-run's buttons still reload.) Saved like GoToNight. False = nothing changed.
        /// </summary>
        public bool ChangeNight(int index)
        {
            if (Plan == null || State.Phase != NightPhase.Dusk || index == NightIndex || !Plan.CanPlay(Profile, index)) return false;
            _progression.SetCurrentNight(index, Plan.NightId(index));
            DebugGroups = null;            // both were tried for the night before, and its floors
            DebugClimbForFloors = null;
            ChooseNight();
            ReadInvited();
            // The Rules first: they size the sockets, and the board's views read them as soon as the tower is rebuilt.
            PrepareRules();
            BuildTower();
            if (board != null && board.SocketCount != State.Sockets.Length)
                Debug.LogError($"NightSession: night {NightIndex + 1}'s tower has {board.SocketCount} holds but the Rules expected " +
                               $"{State.Sockets.Length} — is there a Hold under the board that isn't on a slice?", this);
            CheckPalette();
            Save($"night map (to night {NightIndex + 1})");
            NightChanged?.Invoke();
            return true;
        }

        /// <summary>The peg types on tonight's shelf, by id, in campaign order.</summary>
        public IReadOnlyList<string> ShelfTypes =>
            Plan != null ? (IReadOnlyList<string>)Plan.ShelfFor(Profile, ShelfOpen) : System.Array.Empty<string>();

        // Peg Types On Shelf, less the last place until its dawn (#190).
        private int ShelfOpen => Plan.ShelfPlacesOpen(Profile, campaign.PegTypesOnShelf);

        /// <summary>How many places the shelf has for this player: Peg Types On Shelf, or fewer while they own fewer types.</summary>
        public int ShelfPlaces => Plan != null ? ShelfPick.Places(Plan.UnlockedPegs(Profile), ShelfOpen) : 0;

        /// <summary>
        /// The peg picker: a click on a type (ShelfPick's rule: in → off, off → in if there's room). Only in Dusk. A changed pick is
        /// saved, and the night's placement rounds use it.
        /// </summary>
        public ShelfPickResult PickPeg(PegDefinition peg)
        {
            var shelf = ShelfTypes;
            if (peg == null || Plan == null || State.Phase != NightPhase.Dusk) return new ShelfPickResult(ShelfPickKind.Refused, shelf);
            return ApplyShelf(ShelfPick.Pick(shelf, Plan.UnlockedPegs(Profile), peg.Id, ShelfOpen));
        }

        /// <summary>
        /// The drum (#125): a type put on a place of the shelf, <paramref name="instead"/> of the one that stood there (null = the place was
        /// empty), in one move (ShelfPick.Put). Only in Dusk.
        /// </summary>
        public ShelfPickResult PutPeg(PegDefinition peg, string instead)
        {
            var shelf = ShelfTypes;
            if (peg == null || Plan == null || State.Phase != NightPhase.Dusk) return new ShelfPickResult(ShelfPickKind.Refused, shelf);
            return ApplyShelf(ShelfPick.Put(shelf, Plan.UnlockedPegs(Profile), peg.Id, instead, ShelfOpen));
        }

        /// <summary>The drum (#125): the same types in another order (two of the shelf traded places). Only in Dusk.</summary>
        public ShelfPickResult ArrangeShelf(IReadOnlyList<string> order)
        {
            var shelf = ShelfTypes;
            if (Plan == null || State.Phase != NightPhase.Dusk) return new ShelfPickResult(ShelfPickKind.Refused, shelf);
            return ApplyShelf(ShelfPick.Arrange(shelf, order));
        }

        /// <summary>
        /// The stone pile: another weapon for tonight (#149). Only in Dusk. Saves and reloads, so the pile, the hand, the rug and
        /// the Rules are all built from it, like every other new start. False = nothing changed.
        /// </summary>
        public bool PickWeapon(ThrowableDefinition weapon)
        {
            if (weapon == null || weapon == Weapon || State.Phase != NightPhase.Dusk || !campaign.Weapons().Contains(weapon)) return false;
            _progression.SetWeapon(weapon.Id);
            Save($"weapon pick ({weapon.Id})");
            ReloadScene();
            return true;
        }

        /// <summary>Where any weapon stands, from its own saved hits (the picker's rows).</summary>
        public StoneStatus StatusOf(ThrowableDefinition weapon) => RuleOf(weapon).For(HitsOf(weapon));
        /// <summary>Any weapon's own progression rule, and its saved hits (the stone choice, #159).</summary>
        public StoneProgression RuleOf(ThrowableDefinition weapon) => new StoneProgression(weapon.Levels, weapon.StartStones, EvolutionsOf(weapon));
        public int HitsOf(ThrowableDefinition weapon) => _progression.Profile.DirectHits(weapon.Id);

        /// <summary>The little wooden tags (#162) are on. Turned by the TIPS sign in the barn, and saved.</summary>
        public bool TipsOn => _progression != null && !_progression.Profile.TipsOff;
        public void SetTips(bool on)
        {
            if (on == TipsOn) return;
            _progression.SetTips(on);
            Save(on ? "tips on" : "tips off");
        }

        /// <summary>
        /// How loud the whole game and its music are (#182), 0..100; 100 = the mix as it was made. AudioDirector reads both every frame, so a change
        /// is heard at once; SaveSound writes it, once the hand is off the slider.
        /// </summary>
        public int SoundLevel => _progression != null ? _progression.Profile.SoundLevel : 100;
        public int MusicLevel => _progression != null ? _progression.Profile.MusicLevel : 100;
        public void SetSound(int all, int music) => _progression?.SetSound(all, music);
        public void SaveSound() { if (_progression != null) Save($"sound {SoundLevel}, music {MusicLevel}"); }

        /// <summary>After a fast Retry: which time through its tunes the night's music was at, and the second in it (#182). 0 seconds = from the start.</summary>
        public int MusicPassAtStart { get; private set; }
        public float MusicSecondsAtStart { get; private set; }
        /// <summary>The sound says where the music is as a fast Retry begins. Saved with the Retry itself, a moment later.</summary>
        public void KeepMusicAt(int pass, float seconds) => _progression?.SetMusicAt(pass, Mathf.RoundToInt(seconds * 1000f));

        /// <summary>The player has found this way on by himself before (Ways, #181).</summary>
        public bool Knows(string way) => _progression == null || Ways.Knows(_progression.Profile, way);
        /// <summary>He just did it: its tag is gone for good. Saves the first time only.</summary>
        public void Learn(string way) { if (_progression != null && _progression.Learn(way)) Save($"learned: {way}"); }

        /// <summary>The wolf's tree is open (#190): its first night with a tyre can be played.</summary>
        public bool WolfTreeOpen
        {
            get
            {
                if (WolfTree == null || Plan == null) return false;
                for (int i = 0; i < Plan.NightCount; i++) if (WolfTree.Plan.IsInviteNight(Plan.NightId(i))) return Plan.CanPlay(Profile, i);
                return true;      // no night has a tyre: nothing to wait for
            }
        }

        /// <summary>The onboarding once more, from its first lesson (#190). Nothing that was won is touched. For the door to it, later, and the F2 panel.</summary>
        public void LearnAgain()
        {
            if (_progression == null) return;
            _progression.LearnAgain();
            Save("the lessons once more");
        }

        private ShelfPickResult ApplyShelf(ShelfPickResult result)
        {
            if (!result.Changed) return result;
            _progression.SetShelf(result.Shelf);
            PrepareRules();
            Save($"shelf pick (shelf: {string.Join(", ", result.Shelf)})");
            ShelfChanged?.Invoke(result);
            return result;
        }

        /// <summary>The player has been in the peg picker: the new types lose their mark. Raised once they did.</summary>
        public event System.Action PegsSeen;

        /// <summary>Called by the peg picker as it closes. Saves only when something was new.</summary>
        public void MarkPegsSeen()
        {
            if (Plan == null) return;
            var fresh = Plan.NewPegs(Profile);
            if (fresh.Count == 0) return;
            _progression.MarkPegsSeen(fresh);
            Save($"seen in the peg picker ({string.Join(", ", fresh)})");
            PegsSeen?.Invoke();
        }

        // The Rules set up again from tonight's night and shelf. The same Rules objects, never new ones: they subscribed to
        // the bus before every view, and that order is what lets a view read the state inside an event.
        private void PrepareRules()
        {
            int sockets = 0;
            if (board != null) 
            {
                var slices = SlicesForTonight();
                var width = campaign.WidthOf(_night);
                foreach (var slice in slices) sockets += slice.HoldsFor(width).Length;
            }
            _chains.Prepare(BuildCurve(), Abilities.JoinsPerChain);
            _referee.Prepare(BuildGoal(), BuildPegs(sockets));
            _sizes.Prepare(_referee.Goal, BuildSizes());
            _pegEffects.Prepare(_referee.Pegs, Abilities.PegsReadyAt);
            _landslide.Prepare(Abilities.SlideRobots, Abilities.SlideReach);
        }

        // ---------- tonight: which night, its tower, its stones ----------

        private void ChooseNight()
        {
            var ids = new List<string>();
            var unlocks = new List<string>();
            var sliceUnlocks = new List<IReadOnlyList<string>>();
            foreach (var entry in campaign.Nights)
            {
                ids.Add(entry != null && entry.night != null ? entry.night.Id : null);
                unlocks.Add(entry != null && entry.unlocksOnDawn != null ? entry.unlocksOnDawn.Id : null);
                var slices = new List<string>();
                if (entry != null) foreach (var slice in entry.slicesOnDawn) if (slice != null) slices.Add(slice.Id);
                sliceUnlocks.Add(slices);
            }
            var starting = new List<string>();
            foreach (var peg in campaign.StartingPegs) if (peg != null) starting.Add(peg.Id);
            var startingSlices = new List<string>();
            foreach (var slice in campaign.StartingSlices) if (slice != null) startingSlices.Add(slice.Id);
            var before = new List<string>();
            foreach (var night in campaign.NightsBefore) before.Add(night != null ? night.Id : null);
            var slicesBefore = new List<(string, string)>();
            foreach (var one in campaign.SlicesBefore) if (one.slice != null) slicesBefore.Add((one.slice.Id, one.onDawn != null ? one.onDawn.Id : null));
            Plan = new CampaignPlan(ids, unlocks, starting, startingSlices, sliceUnlocks, before,
                                    campaign.LastShelfPlaceOnDawn != null ? campaign.LastShelfPlaceOnDawn.Id : null, slicesBefore);

            // A save's start on the onboarding (#190), once and before anything is built from it. "Before tonight" has it too, or what an old save
            // kept would be given again at a dawn.
            if (Lessons.Begin(_progression.Profile, Plan, campaign.PegTypesOnShelf))
            {
                ProfileBeforeTonight = ProfileJson.Copy(_progression.Profile);
                if (_progression.Profile.KeptSlices.Count > 0)
                    Debug.Log($"Piglings lessons: a save from before them. It keeps {string.Join(", ", _progression.Profile.KeptSlices)}.", this);
            }

            NightIndex = Plan.CurrentNight(_progression.Profile);
            _night = campaign.NightAt(NightIndex);
            if (_night == null)
            {
                Debug.LogError($"NightSession: {campaign.name} has no night at {NightIndex + 1}; playing its first night.", campaign);
                NightIndex = 0;
                _night = campaign.NightAt(0);
            }
            // Copies per type too, so the shelf can be checked without counting it.
            var pegs = new List<string>();
            foreach (var id in ShelfTypes)
            {
                var peg = campaign.FindPeg(id);
                pegs.Add(peg != null ? $"{id}×{CopiesOwned(peg)}" : $"{id} (not in the campaign)");
            }
            Debug.Log($"Piglings campaign: night {NightIndex + 1}/{Plan.NightCount} ({_night.Id}), shelf {string.Join(", ", pegs)}", this);
        }

        private static List<StoneEvolution> EvolutionsOf(ThrowableDefinition weapon)
        {
            var evolutions = new List<StoneEvolution>();
            foreach (var evolution in weapon.Evolutions)
                if (evolution != null) evolutions.Add(new StoneEvolution(evolution.atLevel, evolution.refill, evolution.baseScore));
            return evolutions;
        }

        // The stone's progression, from the saved hits: tonight's stones, level and refill (fixed for the night).
        private void FixStone()
        {
            var weapon = Weapon;
            // The evolutions: one per entry of the weapon's Evolutions list (its look stays in the definition).
            var evolutions = EvolutionsOf(weapon);
            _stones = new StoneProgression(weapon.Levels, weapon.StartStones, evolutions);
            var problem = MasteryLevels.Problem(weapon.Levels);
            if (problem != null) Debug.LogWarning($"{weapon.name}: Levels — {problem}.", weapon);
            var evolutionProblem = StoneProgression.Problem(evolutions);
            if (evolutionProblem != null)
                Debug.LogWarning($"{weapon.name}: Evolutions — {evolutionProblem}. Fill each evolution's At Level (rising) and Refill.", weapon);
            int hits = _progression.Profile.DirectHits(weapon.Id);
            _savedHitsAtStart = hits;
            StoneAtStart = _stones.For(hits);
            var s = StoneAtStart;
            Debug.Log($"Piglings save: {weapon.Id} tonight — stone level {s.StoneLevel}/{_stones.MaxStoneLevel}, evolution {s.Level}, " +
                      $"{s.Stones} stones, refill {s.Refill} ({hits} hits" +
                      (s.AtCap ? ", at the cap" : $", +1 stone at {s.NextThreshold}") +
                      (s.NextEvolutionStones < 0 ? ")" : $"; evolution {s.NextEvolutionLevel} at {s.NextEvolutionStones} stones)"), this);
        }

        // A fast Retry left a one-shot flag in the save: this load starts straight in the night. Cleared and saved now, so a
        // later launch (after quitting mid-night) boots in the barn as usual.
        private void UseStartInNight()
        {
            if (!_progression.Profile.StartInNight) return;
            _progression.SetStartInNight(false);
            MusicPassAtStart = _progression.Profile.MusicPass;
            MusicSecondsAtStart = _progression.Profile.MusicMilliseconds / 1000f;
            _progression.SetMusicAt(0, 0);
            StartsInNight = IsCampaign;
            Save("fast Retry: straight into the night (flag used)");
        }

        // The hours from the night; the stones and refill from the stone's progression (one owner: the Throwable).
        private NightGoal BuildGoal() =>
            new NightGoal(ToArray(campaign.ThresholdsOf(_night)), StoneAtStart.Stones, StoneAtStart.Refill);

        private void BuildTower()
        {
            _tower.Clear();
            // The built tower is the only source of holds (no hand-placed holds since Night.unity was retired): without it the
            // night has no sockets and nothing to bounce on, so say so loudly.
            if (tower == null) { Debug.LogError("NightSession: no Tower Builder assigned — the night has no tower.", this); return; }
            var slices = SlicesForTonight();
            if (slices.Count == 0) { Debug.LogError($"NightSession: {campaign.name} has no Starting Slices — the night has no tower.", campaign); return; }
            _tower.AddRange(slices);
            tower.Wide = campaign.WideBarn;   // its pictures
            tower.Build(_tower, campaign.WidthOf(_night));
        }

        // ---------- the day phase: slice placement (M10.F) ----------

        /// <summary>Tonight's tower as built, bottom → top (empty without a TowerBuilder or slices).</summary>
        public IReadOnlyList<WallSliceDefinition> TowerSlices => _tower;
        /// <summary>The tower builder (the slice picker asks it where the slices are). Null in a scene without one.</summary>
        public TowerBuilder Tower => tower;
        /// <summary>The wall's holds: socket i is its i-th. Null = no sockets.</summary>
        public PegBoard Board => board;

        /// <summary>Slices can be swapped: a built tower, and the night not begun.</summary>
        public bool CanEditTower => tower != null && _tower.Count > 0 && State.Phase == NightPhase.Dusk;

        /// <summary>
        /// The slices the player can build with tonight: the campaign's OWNED ones (starting + unlocked by dawns), with the
        /// same hold count as tonight's tower (a night's sockets were counted at load and can't change). The tray shows these.
        /// </summary>
        public List<WallSliceDefinition> SlicesToChoose() => CampaignSlices(owned: true);

        /// <summary>The campaign's slices not owned yet (the tray shows them locked, like the barn's locked pegs).</summary>
        public List<WallSliceDefinition> LockedSlices() => CampaignSlices(owned: false);

        /// <summary>The night (1-based) whose dawn unlocks this slice; 0 = owned from the start.</summary>
        public int SliceUnlockNight(WallSliceDefinition slice) => slice != null && Plan != null ? Plan.SliceUnlockNightOf(slice.Id) : 0;

        private List<WallSliceDefinition> CampaignSlices(bool owned)
        {
            var list = new List<WallSliceDefinition>();
            if (Plan == null || _tower.Count == 0) return list;
            int holds = _tower[0].Holds.Length;
            foreach (var id in Plan.AllSlices())
            {
                var slice = campaign.FindSlice(id);
                if (slice == null || slice.Holds.Length != holds || list.Contains(slice)) continue;
                if (Plan.IsSliceUnlocked(Profile, id) == owned) list.Add(slice);
            }
            return list;
        }

        /// <summary>The day phase: slice <paramref name="index"/> becomes <paramref name="slice"/> (dragged in from the tray). False = nothing changed.</summary>
        public bool SetSlice(int index, WallSliceDefinition slice)
        {
            if (!CanEditTower || index < 0 || index >= _tower.Count || slice == null || slice == _tower[index]) return false;
            if (!SlicesToChoose().Contains(slice)) return false;
            _tower[index] = slice;
            ApplyTower($"slice {index + 1} → {slice.Id}");
            return true;
        }

        /// <summary>The day phase: two slices of the tower trade places (one dragged onto the other). False = nothing changed.</summary>
        public bool SwapSlices(int a, int b)
        {
            if (!CanEditTower || a == b || a < 0 || b < 0 || a >= _tower.Count || b >= _tower.Count) return false;
            if (_tower[a] == _tower[b]) return false;
            var held = _tower[a];
            _tower[a] = _tower[b];
            _tower[b] = held;
            ApplyTower($"slices {a + 1} ⇄ {b + 1}");
            return true;
        }

        // The tower changed: rebuild it now (TowerBuilder → PegBoard re-binds its holds) and save it as the player's tower
        // (one for the campaign: tonight's slots overwrite its bottom, anything built higher on a taller night is kept).
        private void ApplyTower(string why)
        {
            tower.Build(_tower, campaign.WidthOf(_night));
            var ids = new List<string>();
            foreach (var slice in _tower) ids.Add(slice.Id);
            _progression.SetTower(ids);
            Save($"{why} (tower: {string.Join(", ", ids)})");
        }

        /// <summary>
        /// Every peg type of the campaign in the order it's met: the starting ones, then each night's unlock. The barn's
        /// pegboard has a group of holes per type, in this order. Empty outside campaign mode.
        /// </summary>
        public List<PegDefinition> CampaignPegTypes()
        {
            var types = new List<PegDefinition>();
            if (campaign == null) return types;
            foreach (var peg in campaign.StartingPegs) if (peg != null && !types.Contains(peg)) types.Add(peg);
            foreach (var entry in campaign.Nights)
                if (entry != null && entry.unlocksOnDawn != null && !types.Contains(entry.unlocksOnDawn)) types.Add(entry.unlocksOnDawn);
            return types;
        }

        /// <summary>Is this peg type the player's (a starting type, or unlocked by a dawn)?</summary>
        public bool IsPegUnlocked(PegDefinition peg) => peg != null && Plan != null && Plan.IsUnlocked(Profile, peg.Id);

        /// <summary>
        /// Tonight's slices, bottom → top (R3): the night's Tower Height, filled from the player's tower — one for the
        /// campaign, carried over between nights. A slot above what was built, or a slice not owned (any more), gets the
        /// first owned slice (CampaignPlan.TowerFor). The player re-picks freely in the day phase before every night.
        /// </summary>
        public List<WallSliceDefinition> SlicesForTonight() => SlicesFor(_night.TowerHeight);

        /// <summary>The player's tower at another height, bottom → top: what a night with that many floors would build.</summary>
        public List<WallSliceDefinition> SlicesFor(int height)
        {
            var result = new List<WallSliceDefinition>();
            foreach (var id in Plan.TowerFor(_progression.Profile, height))
            {
                var slice = campaign.FindSlice(id);
                if (slice != null) result.Add(slice);
            }
            return result;
        }

        // One Hour Colour per hour, then the gold for dawn, is the intent (7 colours + gold = 7 hours + dawn). A night with more hours than
        // that still plays — the hours blend between colours — but it says so. Checked at load, and in the editor (OnValidate).
        private void CheckPalette() => PaletteProblems(true);

        private void OnValidate() => PaletteProblems(false);

        private void PaletteProblems(bool atLoad)
        {
            if (visuals == null) return;
            if (visuals.HourColourCount == 0)
            {
                Debug.LogWarning($"{visuals.name} has no Hour Colours: every hour is white.", visuals);
                return;
            }
            if (atLoad) { WarnIfShort(_night); return; }
            if (campaign != null)
                foreach (var entry in campaign.Nights) if (entry != null) WarnIfShort(entry.night);
        }

        private void WarnIfShort(NightDefinition n)
        {
            if (n == null || visuals == null) return;
            int needed = n.Thresholds.Count;   // one hour colour per hour; dawn is the gold
            if (needed > visuals.HourColourCount)
                Debug.LogWarning($"{n.name}: {needed} hours need {needed} Hour Colours, but {visuals.name} has " +
                                 $"{visuals.HourColourCount} — some hours will blend between colours. Add colours (dawn is the Gold).",
                                 visuals);
        }

        // ---------- the save ----------

        private PlayerProfile LoadProfile()
        {
            _store = new ProfileStore(campaign.SaveName);
            var load = _store.Load();
            string line = $"Piglings save: loaded ({load.Source}) — {load.Profile.Describe()}  ({_store.Where})";
            if (load.Problems.Count == 0 && load.SaveError == null) Debug.Log(line, this);
            else
            {
                // A bad save is never silent: say what was wrong and where the copy went.
                if (load.Problems.Count > 0) line += "\n  problems: " + string.Join("; ", load.Problems);
                if (load.BackedUp.Count > 0) line += "\n  backed up to: " + string.Join(", ", load.BackedUp);
                if (load.SaveError != null) line += "\n  couldn't write the save: " + load.SaveError;
                Debug.LogWarning(line, this);
            }
            return load.Profile;
        }

        // NightBanked (applied by Progression) comes just before NightEnded, so the profile is complete here.
        // A dawn in the campaign is recorded too (the cause behind unlocks and "Next night"), and tonight's bests go into the
        // all-time records (best night = the live score the night ended with — Yam's call).
        private void OnNightEnded(NightEnded e)
        {
            if (IsCampaign) _progression.RecordNightResult(_night.Id, e.Result == NightResult.Won);
            if (IsCampaign) _progression.RecordLastNight(_night.Id, State);
            int wolves = 0;
            foreach (var dropped in State.Dropped.Values) wolves += dropped;   // the sweep too: the same "+N" the post-run shows
            var broken = _progression.RecordNight(State.BestThrowPoints, State.LongestChain, State.DeepestChain, e.Score, wolves);
            Save($"night banked ({e.Reason}, {Tonight()}{(broken.Any ? ", a record broken" : "")})");
        }

        private void Save(string why)
        {
            var error = _store.Save(_progression.Profile);
            if (error == null) Debug.Log($"Piglings save: saved after {why} — {_progression.Profile.Describe()}; " +
                                         $"next night {Weapon.Id}: {_stones.For(_progression.Profile.DirectHits(Weapon.Id)).Stones} stones, " +
                                         $"level {BankedWeaponLevel}", this);
            else Debug.LogError($"Piglings save: a problem saving after {why} — {error}. Where it failed, the previous save is untouched.", this);
        }

        // "+12 stone hits tonight", for the save log.
        private string Tonight()
        {
            var parts = new List<string>();
            foreach (var hits in State.WeaponHits) parts.Add($"+{hits.Value} {hits.Key} hits");
            return parts.Count == 0 ? "no weapon hits" : string.Join(", ", parts) + " tonight";
        }

        // A debug edit or jump mid-night keeps only what was saved before it (tonight's hits aren't banked).
        // Reloads by build index: the scene must be in Build Settings.
        private void ReloadScene()
        {
            int index = SceneManager.GetActiveScene().buildIndex;
            if (index < 0)
            {
                Debug.LogError($"Can't reload {SceneManager.GetActiveScene().name}: it isn't in File ▸ Build Profiles (Scene List). " +
                               "Add it there — the campaign's Retry / Next reload it too. (The save was written.)", this);
                return;
            }
            SceneManager.LoadScene(index);
        }

        // ---------- the F2 debug panel (M11.T2; DebugPanel — developer builds only) ----------

        /// <summary>The panel is open: the night's own pointer input (throwing, placing pegs, the tower) stands down.</summary>
        public bool PanelOpen { get; set; }

        /// <summary>A finger rests on a thing and its tag is out (#162, TipHand): until it lifts, this touch does nothing else.</summary>
        public bool TouchIsTips { get; set; }

        /// <summary>The game's own hands ask this one: the panel is open, or the touch belongs to a tag.</summary>
        public bool GameplayInputBlocked => PanelOpen || TouchIsTips;

        /// <summary>Debug: the kind of wolfbot that leads from now on, instead of the night's own (#163). Null = the night's. Gone with the scene.</summary>
        public RobotDefinition DebugLead { get; set; }

        /// <summary>Debug: groups for tonight, instead of the night's own (#167). Null = the night's. Gone with the night or the scene.</summary>
        public WolfbotGroups DebugGroups { get; set; }
        /// <summary>Debug: × every climb, and × the climb on tonight's floors, instead of the Balance Knobs' (#167). Null = theirs. Never saved.</summary>
        public float? DebugGeneralClimb { get; set; }
        public float? DebugClimbForFloors { get; set; }

        /// <summary>The stone's progression rule (tonight's throwable): what the panel edits stones and levels against.</summary>
        public StoneProgression StoneRule => _stones;

        /// <summary>Tonight's peg types the Rules know (the shelf's): what board edit cycles through.</summary>
        public IReadOnlyList<PegDefinition> PegTypesTonight => _pegDefs;

        /// <summary>Debug: end the night now — a loss (out of stones) or a dawn. Only while it's on. The flow plays the end as usual.</summary>
        public bool DebugEndNight(bool dawn) => _referee.DebugEnd(dawn);

        /// <summary>
        /// Debug: play the chain-end moment for a chain worth this many times a big one of this hour, without playing one (#110). It publishes what a
        /// real chain publishes at its end (its last body leaving, then ChainClosed), so every view and sound takes its
        /// normal path. Under a chain id of its own that the Rules never opened: no score, no records, no log row, and the
        /// night's phase isn't touched. <paramref name="x"/>: where its last body falls out (world units).
        /// </summary>
        public void DebugPlayChainEnd(float bigs, float x)
        {
            if (Bus == null) return;
            var chain = new ChainId(Ids.Next());
            _sizes.Pretend(chain, bigs, State.Hour);
            // Straight down, so its exit is exactly x whatever the camera frames; far below the screen, like the ground.
            Bus.Publish(new ChainBodyLeft(Ids.Next(), chain, true, x, -1000f, 0f, -1f));
            Bus.Publish(new ChainClosed(chain, 1, 0));
            _sizes.Forget(chain);
        }

        /// <summary>Debug: no wolf on the hill (#170), to see how much he takes the eye from the wall. Gone with the scene.</summary>
        public bool DebugHideWolf { get; set; }
        /// <summary>Debug: no wolfbots walking down the hill's path (#170). Only the picture: they come up the wall as always. Gone with the scene.</summary>
        public bool DebugHideWalkers { get; set; }
        /// <summary>Debug: the wolf on the hill plays this mood now. A picture only.</summary>
        public event System.Action<WolfMood> DebugWolfPlays;
        public void DebugPlayWolf(WolfMood mood) => DebugWolfPlays?.Invoke(mood);

        /// <summary>Board edit: this type at this level in a socket, or empty it (null). In any phase but Ended.</summary>
        public bool DebugSetSocket(int socket, string pegId, int level) => _referee.SetSocket(socket, pegId, level);

        /// <summary>
        /// Change the save (the panel's edits — ProfileEdits), save, and reload, so everything derived (stones, level,
        /// copies, unlocks, the night) is built from it like a real save. Tonight's unbanked hits are lost.
        /// </summary>
        public void DebugEditSave(System.Action<PlayerProfile> edit, bool startInNight, string why)
        {
            if (!Application.isPlaying || _progression == null) return;
            edit?.Invoke(_progression.Profile);
            _progression.SetStartInNight(startInNight && IsCampaign);
            Save($"debug: {why}");
            ReloadScene();
        }

        /// <summary>
        /// Debug: change the oak from the F2 panel. Between nights at once. In the middle of one the save changes and the night starts over with
        /// it: abilities never change while it runs. <paramref name="hung"/> null = only the apples.
        /// </summary>
        public void DebugOak(IReadOnlyList<string> hung, int giftApples, string why)
        {
            if (_progression == null) return;
            if (OakCanChange)
            {
                Edit(Profile);
                Oak.Refresh();
            }
            else DebugEditSave(Edit, true, why);

            void Edit(PlayerProfile profile)
            {
                profile.GiftApples = giftApples;
                profile.Origin = ProfileEdits.EditedOrigin(profile.Origin);
                if (hung != null) OakTree.Set(profile, hung);
            }
        }

        /// <summary>
        /// Debug: change the wolf's tree from the F2 panel. Levels are read as the scene loads, so it saves and loads it again: before the night
        /// back into the barn, in the middle of one the night starts over.
        /// </summary>
        public void DebugWolfTree(System.Action<PlayerProfile> edit, string why)
        {
            if (_progression == null) return;
            DebugEditSave(profile =>
            {
                profile.Origin = ProfileEdits.EditedOrigin(profile.Origin);
                edit(profile);
            }, State.Phase == NightPhase.Running || State.Phase == NightPhase.PegPlacement, why);
        }

        /// <summary>A debug scenario: the save replaced by its state (records too), then saved and reloaded.</summary>
        public void DebugLoadScenario(DebugScenarioDefinition scenario)
        {
            if (scenario == null || !Application.isPlaying || _progression == null) return;
            _progression.Reset();
            DebugEditSave(profile =>
            {
                profile.Origin = $"scenario {scenario.name}";
                profile.LessonsBegun = true;      // not a save from before #190: the new order as it is
                ProfileEdits.SetNightsWon(profile, Plan, scenario.NightsWon);
                ProfileEdits.SetCurrentNight(profile, Plan, scenario.Night - 1);
                ProfileEdits.SetStones(profile, Weapon.Id, _stones, scenario.Stones);
                foreach (var entry in scenario.Pegs)
                    if (entry != null && entry.peg != null) ProfileEdits.SetPegCopies(profile, entry.peg.Id, ProgressionFor(entry.peg), entry.copies);
                Lessons.FromDeeds(profile, Plan);
            }, scenario.StartInNight, $"scenario {scenario.name}");
        }

        /// <summary>Debug: forget everything (a new save), and reload.</summary>
        public void DebugResetSave() { if (_progression != null) { _progression.Reset(); DebugEditSave(null, false, "reset save"); } }

        private void OnPhaseChanged(NightPhaseChanged e)
        {
            if (e.To == NightPhase.PegPlacement) _roundStartedAt = Time.time;
        }

        // A placement round with nothing to place (empty shelf, no valid socket, or the throws ran out of targets)
        // still pauses for the refill — long enough to watch the stones land — then ends by itself. Rules can't
        // keep time, so the clock lives here. Unused throws are lost (the referee decides that).
        private void Update()
        {
            if (State.Phase == NightPhase.PegPlacement && !_referee.CanPlaceAnyPeg
                && Time.time - _roundStartedAt >= _night.RefillPauseSeconds)
                _referee.EndPlacement();

            // Spent bombs recharge on wall time: the Rules ignore this unless the night is Running.
            _pegEffects.Advance(Time.deltaTime);
        }

        // One socket per Hold (PegBoard). No board = no sockets: every round is then just a refill pause.
        // The shelf: the types the player picked (#107, ShelfTypes) × the copies each one's mastery owns — in the
        // shelf's own order, so the perch over the pig stands like the shelf in the barn (#125).
        private PegSetup BuildPegs(int sockets)
        {
            var loadout = new List<(PegType, int)>();
            _pegDefs.Clear();
            // A type earns one same-type follow-up per N copies; the referee gives the chain once per round.
            var followUps = new List<string>();
            foreach (var id in ShelfTypes)
            {
                var peg = campaign.FindPeg(id);
                if (peg == null || _night.NoPegs) continue;   // a night without pegs: nothing stands over the pig (#190)
                var status = PegStatusFor(peg);
                _pegDefs.Add(peg);
                if (status.FollowUps > 0) followUps.Add($"{peg.Id} +{status.FollowUps}");
                int copies = CopiesOwned(peg);
                if (copies > 0) loadout.Add((ToPegType(peg, status.FollowUps), copies));
            }
            int pegsAnHour = _night.NoPegs ? 0 : campaign.PegThrowsPerRound + Abilities.MorePegs;
            Debug.Log($"Piglings campaign: {pegsAnHour} peg throw(s) per round; same-type follow-ups: " +
                      (followUps.Count == 0 ? "none yet" : string.Join(", ", followUps)), this);
            var lent = campaign.WolfTree != null ? campaign.WolfTree.LeavesPeg : null;
            var pegs = new PegSetup(loadout, pegsAnHour, sockets, _night.NoPegs ? 0 : Abilities.OpeningPegs, lent != null ? ToPegType(lent) : null);
            if (pegs.DroppedTypes > 0)
                Debug.LogWarning($"NightSession: the shelf got more than {PegSetup.ShelfCapacity} peg types; " +
                                 $"{pegs.DroppedTypes} ignored (the shelf holds {PegSetup.ShelfCapacity}).", campaign);
            return pegs;
        }

        /// <summary>The peg's progression rule (copy thresholds, weight per level), from its definition.</summary>
        public static PegProgression ProgressionFor(PegDefinition peg)
        {
            var weights = new float[Mathf.Max(peg.MaxLevel, peg.LevelCount)];
            for (int i = 0; i < weights.Length; i++) weights[i] = peg.MasteryWeightAt(i + 1);
            return new PegProgression(peg.CopyThresholds, weights, 1, peg.MaxCopies, peg.FollowUpEveryCopies);
        }

        /// <summary>Where an (unlocked) peg type stands, from its saved triggers: copies, the follow-up, progress to the next.</summary>
        public PegStatus PegStatusFor(PegDefinition peg)
        {
            _progression.Profile.Pegs.TryGetValue(peg.Id, out var record);
            return ProgressionFor(peg).For(record != null ? record.Triggers : null);
        }

        /// <summary>
        /// How many copies of this (unlocked) peg type the player has tonight: what its saved triggers give, and of the first type at least as many
        /// as the night asks for (#190: on nights 2 to 4 there are two, so the second can be thrown on the first).
        /// </summary>
        public int CopiesOwned(PegDefinition peg)
        {
            int earned = PegStatusFor(peg).Copies;
            bool first = _night != null && campaign.StartingPegs.Count > 0 && campaign.StartingPegs[0] == peg;
            return first ? Mathf.Max(earned, _night.FewestFirstPegs) : earned;
        }

        // The Rules' view of a peg: id, levels, effect, the per-level numbers the Rules use (physics stays here), and whether
        // how many same-type follow-up throws it has earned (campaign).
        private PegType ToPegType(PegDefinition peg, int followUps = 0)
        {
            var bonuses = new float[peg.LevelCount];
            var values = new int[peg.LevelCount];
            var pieces = new int[peg.LevelCount];
            var cooldowns = new float[peg.LevelCount];
            for (int i = 0; i < bonuses.Length; i++)
            {
                bonuses[i] = peg.MultBonusAt(i + 1);
                values[i] = peg.ScoreValueAt(i + 1);
                pieces[i] = peg.PiecesAt(i + 1);
                cooldowns[i] = peg.CooldownAt(i + 1);
            }
            if (peg.Effect == PegEffect.Bouncy && peg.MultBonusAt(1) <= 0f)
                Debug.LogWarning($"{peg.name}: Bouncy with a Mult Bonus of {peg.MultBonusAt(1)} at level 1 adds nothing — set its " +
                                 "Levels' Mult Bonus (+1, +2…).", peg);
            if (peg.Effect == PegEffect.Bomb && peg.BombRadiusAt(1) <= 0f)
                Debug.LogWarning($"{peg.name}: Bomb with a radius of {peg.BombRadiusAt(1)} at level 1 knocks nothing loose — fill its " +
                                 "Levels list (a new entry starts at 0).", peg);
            if (peg.Effect == PegEffect.Splitter && peg.PiecesAt(1) < 2)
                Debug.LogWarning($"{peg.name}: Splitter with {peg.PiecesAt(1)} piece(s) at level 1 never splits — fill its Levels " +
                                 "list (a new entry starts at 0).", peg);
            if (peg.Families == PegFamily.None)
                Debug.LogWarning($"{peg.name}: no family set, so a search by family won't find it. Tick Score, Manipulation or Environmental.", peg);
            return new PegType(peg.Id, peg.MaxLevel, peg.Mergeable, peg.Effect, bonuses, pieces,
                               peg.MaxStonesPerThrow, peg.CountSplitHitsForMastery, cooldowns, followUps, values, peg.MaxLiftsPerChain);
        }

        private static int[] ToArray(IReadOnlyList<int> list)
        {
            var a = new int[list?.Count ?? 0];
            for (int i = 0; i < a.Length; i++) a[i] = list[i];
            return a;
        }

        // How big a big chain is (#185): the Visuals asset's numbers; what they come to is the night's own (its goals).
        private ChainSizeRule BuildSizes() => new ChainSizeRule(Visuals.BigChainShare, Visuals.BigChainHourWeight, Visuals.BigChainLongHour,
                                                                Visuals.BigChainLongHourEase, Visuals.GoodChainPart, Visuals.BigChainLeast);

        // Each number from its owner (R2): the stone's base from tonight's level (fixed when the night starts), the wolf
        // value from the night's robot, the plain hold's score and cooldown from Peg_Plain, the depth step from the Scoring
        // asset, the hour multipliers from the night. A missing owner falls back to ScoreCurve's default for that number
        // (holds 1 / 0.2 s, +1 per depth), but says so — silently scoring on values nobody chose would make tuning confusing.
        private ScoreCurve BuildCurve()
        {
            var defaults = new ScoreCurve();
            int stoneBase = _stones.BaseScoreFor(StoneAtStart.Level);
            int wolfValue = _night.Robot != null ? _night.Robot.ScoreValue : defaults.WolfValue;

            float multPerNewDepth = defaults.MultPerNewDepth;
            if (scoring != null) multPerNewDepth = scoring.MultPerNewDepth;
            else Debug.LogWarning("NightSession: no Scoring asset assigned — +1 mult per new depth (the default).", this);

            int plainScore = defaults.PlainPegScore;
            float plainCooldown = defaults.PlainHoldCooldown;
            if (plainPeg == null)
                Debug.LogWarning("NightSession: no Plain Peg assigned — plain holds score the default (+1, 0.2 s cooldown).", this);
            else
            {
                plainCooldown = plainPeg.ContactCooldown;
                if (plainPeg.ScoreValueAt(1) >= 0) plainScore = plainPeg.ScoreValueAt(1);
                else Debug.LogWarning($"{plainPeg.name}: no level-1 Score Value — plain holds score the default (+1). " +
                                      "Add a Levels entry with its Score Value.", plainPeg);
            }

            return new ScoreCurve(stoneBase, wolfValue, plainScore, multPerNewDepth, _night.HourMultiplierStep, plainCooldown,
                                  _night.FirstHourMultiplier,
                                  scoring != null ? scoring.LineBonusAtLine : 0, scoring != null ? scoring.LineBonusAtRoof : 0);
        }

        private void OnDestroy()
        {
            Bus?.Unsubscribe<NightPhaseChanged>(OnPhaseChanged);
            Bus?.Unsubscribe<NightEnded>(OnNightEnded);
            _log?.Dispose();
            _balance?.Dispose();
            _settle?.Dispose();
            _progression?.Dispose();
            _pegEffects?.Dispose();
            _landslide?.Dispose();
            _sizes?.Dispose();
            _tally?.Dispose();
            _points?.Dispose();
            _referee?.Dispose();
            _chains?.Dispose();
        }
    }
}
