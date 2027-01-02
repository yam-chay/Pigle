using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Events;
using Piglings.Meta;
using Piglings.Rules;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Piglings.Simulation
{
    /// <summary>
    /// The developer's debug panel (M11.T2): F2 opens it (Toggle Key; F1 until 2026-10-09 — browsers take F1 for help), in the editor and in Development builds — and in release builds
    /// while In Release Builds is on (on for the first playtest, Yam 2026-10-09: testers may need it to get past a stuck
    /// state; turn it off when players shouldn't see it). IMGUI, so it needs no Canvas and works in WebGL.
    ///  - SAVE: stones (and so the stone's level, reverting too), copies per peg type, nights won (unlocks follow), the night
    ///    to play. "Apply & reload" writes them as causes (ProfileEdits), saves and reloads — the night is rebuilt from the
    ///    save like any other load. Reset save starts over; Lessons again only forgets what was learned (#190).
    ///  - THE OAK: hang and take back each ability, 15 apples, everything back (#164). Saved. In the middle of a night it starts the night over.
    ///  - THE WOLF'S TREE: each kind's level, who is invited tonight, reset (#164). Saved. A level loads the scene again.
    ///  - WOLFBOTS: which kind leads tonight (#163). From the next one that comes in, until the scene loads again. Not saved.
    ///  - WAVES / SPEED: groups or one by one tonight, and how fast they climb (#167). Live, also for those already on the wall (the speed).
    ///    Not saved: "Print to the log" writes the values with where they belong.
    ///  - CAMERA: how much the night's picture is filled (#168), live, tonight's numbers under it. Not saved: tell Claude the value, or put it
    ///    on CameraDirector ▸ Night Fill.
    ///  - SOUND: how loud the whole game and its music are (#182), at once. Saved when the panel closes: it is the player's own setting, and until
    ///    it has a place in the game this is the only one.
    ///  - THE WOLF: hides him, or plays one of his moods on the hill (#170). Not saved.
    ///  - BOARD EDIT: while on, a click on a socket cycles it: empty → each of tonight's peg types, level 1 → its max → empty.
    ///  - CHAIN END: plays the chain-end moment (flash, fountain, boom) for a chosen chain size, and shows how many
    ///    points a good and a big chain take in each hour of tonight (#185). Editor and Development builds only.
    ///  - SCENARIOS: one button per Debug Scenario asset: replaces the save with its state and loads its night.
    /// While open the game is paused (Pause While Open) and the night's pointer input stands down, so clicks on the panel
    /// never throw a stone. Changes state through NightSession only.
    /// </summary>
    public sealed class DebugPanel : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [Tooltip("For board edit: the sockets' positions. Empty = no board edit.")]
        [SerializeField] private PegBoard board;
        [Tooltip("The camera the board is seen through (to find the clicked socket).")]
        [SerializeField] private Camera cam;
        [Tooltip("For the CAMERA sliders. Wired by Piglings ▸ Night ▸ The barn fills the picture.")]
        [SerializeField] private CameraDirector director;
        [Tooltip("One-click states: Create ▸ Piglings ▸ Debug Scenario.")]
        [SerializeField] private List<DebugScenarioDefinition> scenarios = new List<DebugScenarioDefinition>();
        [Tooltip("Opens / closes the panel.")]
        [SerializeField] private Key toggleKey = Key.F2;
        [Tooltip("On: the panel works in release builds too (the playtest build). Off: the editor and Development builds only.")]
        [SerializeField] private bool inReleaseBuilds = true;
        [Tooltip("Freeze the game (Time.timeScale 0) while the panel is open.")]
        [SerializeField] private bool pauseWhileOpen = true;
        [Tooltip("Board edit: how far from a socket a click still picks it (world units).")]
        [SerializeField, Min(0.05f)] private float socketPickRadius = 0.4f;
        [Tooltip("The panel's size on screen (1 = IMGUI's default).")]
        [SerializeField, Range(0.75f, 3f)] private float scale = 1.5f;

        // IMGUI needs an id per window; there's one panel. (GetInstanceID is obsolete in Unity 6.5 — an error there.)
        private const int WindowId = 0x5017;

        private bool _open;
        private float _timeScaleBefore = 1f;
        private bool _boardEdit;
        private Rect _window = new Rect(12f, 12f, 360f, 520f);
        private Vector2 _scroll;

        // The edits waiting for Apply, read from the save when the panel opens.
        private int _stones, _nightsWon, _night;
        private bool _startInNight;
        private float _chainBigs = 1.5f;     // CHAIN END: the pretend chain's points, in big ones…
        private float _chainEndX = 0.5f;     // …and where its last body falls out, 0 = the screen's left edge, 1 = right
        private readonly Dictionary<PegDefinition, int> _copies = new Dictionary<PegDefinition, int>();

        private void Awake()
        {
            // The editor and Development builds always; a release build only while In Release Builds is on.
            if (!Debug.isDebugBuild && !inReleaseBuilds) enabled = false;
        }

        private void OnDisable() => SetOpen(false);

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && toggleKey != Key.None && keyboard[toggleKey].wasPressedThisFrame) SetOpen(!_open);
            if (_open && _boardEdit) EditBoard();
        }

        private void SetOpen(bool open)
        {
            if (open == _open) return;
            _open = open;
            if (session != null) session.PanelOpen = open;
            if (open)
            {
                ReadSave();
                if (pauseWhileOpen) { _timeScaleBefore = Time.timeScale; Time.timeScale = 0f; }
            }
            else
            {
                if (pauseWhileOpen) Time.timeScale = _timeScaleBefore;
                if (_soundChanged && session != null) session.SaveSound();
                _soundChanged = false;
            }
        }

        private void ReadSave()
        {
            var profile = session.Profile;
            _stones = session.StoneRule != null ? session.StoneRule.For(profile.DirectHits(session.Weapon.Id)).Stones : 0;
            _nightsWon = ProfileEdits.NightsWon(profile, session.Plan);
            _night = session.NightIndex + 1;
            _startInNight = false;
            _copies.Clear();
            foreach (var peg in session.CampaignPegTypes()) _copies[peg] = session.PegStatusFor(peg).Copies;
        }

        // ---------- board edit ----------

        private void EditBoard()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame || board == null || cam == null) return;
            Vector2 screen = mouse.position.ReadValue();
            // Over the panel: that click is the panel's.
            var gui = new Vector2(screen.x, Screen.height - screen.y) / scale;
            if (_window.Contains(gui)) return;
            Vector2 world = cam.ScreenToWorldPoint(screen);
            int socket = NearestSocket(world);
            if (socket >= 0) CycleSocket(socket);
        }

        private int NearestSocket(Vector2 world)
        {
            int best = -1;
            float bestDistance = socketPickRadius;
            for (int i = 0; i < board.SocketCount; i++)
            {
                float d = Vector2.Distance(world, board.Position(i));
                if (d <= bestDistance) { best = i; bestDistance = d; }
            }
            return best;
        }

        // empty → type A lv1 … lv max → type B lv1 … → empty. A type the Rules refuse (no copies tonight) is skipped.
        private void CycleSocket(int socket)
        {
            var s = session.State.Sockets[socket];
            var types = session.PegTypesTonight;
            int typeIndex = -1;
            for (int i = 0; i < types.Count; i++) if (!s.IsEmpty && types[i].Id == s.PegId) typeIndex = i;

            if (typeIndex >= 0 && s.Level < types[typeIndex].MaxLevel && session.DebugSetSocket(socket, s.PegId, s.Level + 1)) return;
            for (int i = typeIndex + 1; i < types.Count; i++)
                if (session.DebugSetSocket(socket, types[i].Id, 1)) return;
            session.DebugSetSocket(socket, null, 0);
        }

        // ---------- the window ----------

        private void OnGUI()
        {
            if (!_open || session == null) return;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            _window = GUILayout.Window(WindowId, _window, DrawWindow, $"Debug ({toggleKey})");
            if (_oakClick == null) return;
            var click = _oakClick;
            _oakClick = null;
            // In a night it loads the scene again: closed first, so the time scale is back.
            if (!session.Oak.CanChange || _clickReloads) SetOpen(false);
            _clickReloads = false;
            click();
        }

        private void DrawWindow(int id)
        {
            _scroll = GUILayout.BeginScrollView(_scroll);
            DrawSave();
            GUILayout.Space(8f);
            DrawOak();
            GUILayout.Space(8f);
            DrawWolfTree();
            GUILayout.Space(8f);
            DrawWolfbots();
            GUILayout.Space(8f);
            DrawWaves();
            GUILayout.Space(8f);
            DrawSpeed();
            GUILayout.Space(8f);
            DrawCamera();
            GUILayout.Space(8f);
            DrawSound();
            GUILayout.Space(8f);
            DrawWolf();
            GUILayout.Space(8f);
            DrawBoard();
            GUILayout.Space(8f);
            if (Debug.isDebugBuild) { DrawChainEnd(); GUILayout.Space(8f); }
            DrawScenarios();
            GUILayout.Space(8f);
            DrawLog();
            GUILayout.EndScrollView();
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 20f));
        }

        private void DrawSave()
        {
            GUILayout.Label("<b>SAVE</b>  (applied on reload)", Rich());
            if (!session.IsCampaign)
            {
                GUILayout.Label("Not the campaign scene: this night uses its own pile and loadout.");
                return;
            }
            var rule = session.StoneRule;
            if (rule != null)
            {
                var status = rule.For(ProfileEdits.HitsForStones(rule, _stones));
                _stones = Stepper("Stones", _stones, rule.StartStones, rule.MaxStones);
                GUILayout.Label($"   → stone level {status.StoneLevel}, evolution {status.Level}, refill +{status.Refill}");
                GUILayout.BeginHorizontal();
                GUILayout.Label("   Evolution:", GUILayout.Width(90f));
                for (int level = 1; level <= rule.Evolutions.Count; level++)
                    if (GUILayout.Button($"Lv{level}")) _stones = ProfileEdits.StonesForLevel(rule, level);
                GUILayout.EndHorizontal();
            }
            var plan = session.Plan;
            int nights = plan != null ? plan.NightCount : 1;
            _nightsWon = Stepper("Nights won", _nightsWon, 0, nights);
            _night = Stepper("Night to play", _night, 1, nights);
            foreach (var peg in session.CampaignPegTypes())
            {
                var rulePeg = NightSession.ProgressionFor(peg);
                // Unlocked after Apply? A starting type, or its unlock night inside Nights Won.
                int unlockNight = plan != null ? plan.UnlockNightOf(peg.Id) : 0;
                bool unlocked = unlockNight == 0 || unlockNight <= _nightsWon;
                _copies.TryGetValue(peg, out int copies);
                _copies[peg] = Stepper($"{peg.DisplayName}{(unlocked ? "" : " (locked)")}", copies, rulePeg.StartCopies, rulePeg.MaxCopies);
            }
            _startInNight = GUILayout.Toggle(_startInNight, " Load straight into the night");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Apply & reload")) Apply();
            if (GUILayout.Button("Reset save")) { SetOpen(false); session.DebugResetSave(); }
            if (GUILayout.Button("Lessons again")) { SetOpen(false); session.LearnAgain(); }      // #190: from the first one; nothing that was won is touched
            GUILayout.EndHorizontal();
        }

        private void Apply()
        {
            int stones = _stones, nightsWon = _nightsWon, night = _night;
            var copies = new Dictionary<PegDefinition, int>(_copies);
            var weapon = session.Weapon.Id;
            var rule = session.StoneRule;
            var plan = session.Plan;
            bool startInNight = _startInNight;
            SetOpen(false);
            session.DebugEditSave(profile =>
            {
                profile.Origin = ProfileEdits.EditedOrigin(profile.Origin);
                if (rule != null) ProfileEdits.SetStones(profile, weapon, rule, stones);
                ProfileEdits.SetNightsWon(profile, plan, nightsWon);
                ProfileEdits.SetCurrentNight(profile, plan, night - 1);
                foreach (var entry in copies) ProfileEdits.SetPegCopies(profile, entry.Key.Id, NightSession.ProgressionFor(entry.Key), entry.Value);
            }, startInNight, $"panel — {stones} stones, {nightsWon} nights won, night {night}");
        }

        // What a click asked for: done after the whole panel is drawn, because it changes what the panel shows (IMGUI breaks when that happens halfway).
        private System.Action _oakClick;

        private void DrawOak()
        {
            var oak = session.Oak;
            GUILayout.Label("<b>THE OAK</b>  (saved)", Rich());
            if (oak == null || oak.Plan.Nodes.Count == 0) { GUILayout.Label("No oak. Run Piglings ▸ Oak ▸ Set up the oak."); return; }
            int earned = oak.ApplesEarned, gift = session.Profile.GiftApples;
            var hung = oak.Hung;
            GUILayout.Label($"Apples: {oak.ApplesFree} free of {earned}{(gift > 0 ? $" ({gift} a gift)" : "")}");
            GUILayout.Label(oak.CanChange ? "   → plays from the next night that begins" : "   → a click starts this night over with it");
            GUILayout.BeginHorizontal();
            // Fifteen in all: a gift of what is missing.
            if (GUILayout.Button("15 apples")) Later(() => session.DebugOak(null, Mathf.Max(gift, gift + 15 - earned), "15 apples"));
            if (GUILayout.Button("No gift")) Later(() => session.DebugOak(null, 0, "no gift apples"));
            if (GUILayout.Button("Take all back")) Later(() => session.DebugOak(new List<string>(), gift, "the oak is empty"));
            GUILayout.EndHorizontal();
            foreach (var node in oak.Plan.Nodes)
            {
                var state = oak.Plan.StateOf(node.Id, hung);
                var refusal = oak.Plan.CanHang(node.Id, hung, earned);
                var back = oak.Plan.ComingBack(node.Id, hung);
                GUILayout.BeginHorizontal();
                GUILayout.Label(new GUIContent($"{(state == OakState.Hung ? "● " : "")}{node.Name} {node.Price}", node.Line), GUILayout.Width(150f));
                string says = state == OakState.Hung ? (back.Count > 1 ? $"Take back ({back.Count})" : "Take back")
                            : refusal == OakRefusal.None ? "Hang"
                            : refusal == OakRefusal.NotEnoughApples ? "no apples" : refusal == OakRefusal.OtherHangs ? "the other one hangs" : "not yet";
                GUI.enabled = state == OakState.Hung || refusal == OakRefusal.None;
                if (GUILayout.Button(says))
                {
                    var next = new List<string>(hung);
                    if (state == OakState.Hung) next.RemoveAll(back.Contains); else next.Add(node.Id);
                    Later(() => session.DebugOak(next, gift, $"oak, {node.Id}"));
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }

        private void Later(System.Action click, bool reloads = false) { _oakClick = click; _clickReloads = reloads; }
        private bool _clickReloads;   // the click loads the scene again, whenever it comes

        private void DrawWolfTree()
        {
            var tree = session.WolfTree;
            GUILayout.Label("<b>THE WOLF'S TREE</b>  (saved)", Rich());
            if (tree == null || tree.Plan.Kinds.Count == 0) { GUILayout.Label("No tree. Run Piglings ▸ Wolfbots ▸ Set up the wolf's tree."); return; }
            GUILayout.Label($"Tonight is played with: {session.LevelsTonight}");
            var invited = tree.Invited;
            bool any = GUILayout.Toggle(tree.InviteAnyNight, " A tyre on every night (until the scene loads again)");
            if (any != tree.InviteAnyNight) Later(() => { tree.InviteAnyNight = any; tree.Refresh(); });
            GUILayout.Label(tree.IsInviteNight ? $"The tyre: {invited.Count} of {tree.Places}" : "No tyre tonight");
            foreach (var kind in tree.Plan.Kinds)
            {
                string id = kind.Id;
                int level = tree.LevelOf(id), next = tree.NextLevelAt(id);
                GUILayout.BeginHorizontal();
                GUILayout.Label(new GUIContent($"{(tree.Leader == id ? "► " : "")}{kind.Name} L{level}  {tree.FallsOf(id)}{(next > 0 ? "/" + next : "")}",
                                               $"{tree.KnockHimOff(id)} / {tree.LetHimClimb(id)}"), GUILayout.Width(170f));
                for (int l = 1; l <= kind.Levels.Count; l++)
                {
                    int falls = kind.Levels[l - 1].Falls;
                    if (GUILayout.Button("L" + l)) Later(() => session.DebugWolfTree(p => WolfTree.SetFalls(p, id, falls), $"wolf's tree, {id} at {falls} falls"), true);
                }
                var may = tree.CanInvite(id);
                GUI.enabled = may == InviteRefusal.None || may == InviteRefusal.Full || may == InviteRefusal.AlreadyInvited && tree.CanChange;
                if (GUILayout.Button(may == InviteRefusal.AlreadyInvited ? "Home" : "Invite", GUILayout.Width(55f)))
                {
                    if (may == InviteRefusal.AlreadyInvited) Later(() => tree.SendHome(id));
                    else Later(() => tree.Invite(id, may == InviteRefusal.Full ? invited[0] : null));
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset: all level 1, nobody invited"))
                Later(() => session.DebugWolfTree(p =>
                {
                    foreach (var kind in tree.Plan.Kinds) WolfTree.SetFalls(p, kind.Id, 0);
                    p.Wolf.Guests.Clear();
                }, "wolf's tree reset"), true);
            if (GUILayout.Button("As a save from before it"))
                Later(() => session.DebugWolfTree(p => { p.Wolf.Begun = false; p.Wolf.Before.Clear(); p.Wolf.Guests.Clear(); }, "wolf's tree, an older save"), true);
            GUILayout.EndHorizontal();
        }

        private void DrawWolfbots()
        {
            GUILayout.Label("<b>WOLFBOTS</b>  (who leads tonight, not saved)", Rich());
            if (session.Campaign == null) return;
            var kinds = session.Campaign.AllKinds();
            if (kinds.Count < 2) { GUILayout.Label("Only one kind. Run Piglings ▸ Wolfbots ▸ Set up the kinds."); return; }
            if (GUILayout.Toggle(session.DebugLead == null, $" The night's own ({(session.Night.Lead != null ? session.Night.Lead.Id : "none")})")) session.DebugLead = null;
            foreach (var kind in kinds)
            {
                bool on = session.DebugLead == kind;
                if (GUILayout.Toggle(on, " " + kind.Id) && !on) session.DebugLead = kind;
            }
        }

        // Everything is drawn whether it's on or not: IMGUI breaks when a click changes how many controls there are.
        private void DrawWaves()
        {
            GUILayout.Label("<b>WAVES</b>  (tonight, from the next one that comes, not saved)", Rich());
            if (session.Campaign == null) return;
            var now = session.GroupsTonight;
            bool on = GUILayout.Toggle(now.on, " In groups");
            float seconds = Slider($"Every {now.Seconds:0.0} s", now.Seconds, 2f, 20f, 0.5f);
            int size = Stepper("In a group (0 = by the night)", now.size, 0, GroupSchedule.Most);
            if (on != now.on || size != now.size || seconds != now.Seconds)
            {
                var changed = now.Copy();
                changed.on = on; changed.size = size; changed.seconds = seconds;
                session.DebugGroups = changed;
            }
            float interval = session.Campaign.SpawnIntervalOf(session.Night) / session.SpawnRateMultiplier;
            int each = GroupSchedule.Size(now.Seconds, interval, now.size);
            float every = GroupSchedule.Seconds(now.Seconds, interval, now.size);
            GUILayout.Label(now.on ? $"   → {each} every {every:0.0} s = {60f * each / every:0} a minute (one by one: {60f / interval:0})"
                                   : $"   → one by one, {60f / interval:0} a minute");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Print to the log"))
                Debug.Log($"Piglings waves: night {session.NightIndex + 1} ({session.Night.name} ▸ Groups): On {now.on}, Seconds {now.Seconds:0.0}, Size {now.size} " +
                          $"→ {(now.on ? $"{each} every {every:0.0} s" : "one by one")}", session.Night);
            if (GUILayout.Button("The night's own")) session.DebugGroups = null;
            GUILayout.EndHorizontal();
        }

        private void DrawSpeed()
        {
            GUILayout.Label("<b>SPEED</b>  (× the climb, at once, not saved)", Rich());
            if (session.Campaign == null) return;
            int floors = session.Night.TowerHeight;
            float general = session.GeneralClimb, tall = session.ClimbForFloors;
            float newGeneral = Slider($"Every barn × {general:0.00}", general, 0.5f, 2.5f, 0.05f);
            float newTall = Slider($"{floors} floors × {tall:0.00}", tall, 0.5f, 2.5f, 0.05f);
            if (newGeneral != general) session.DebugGeneralClimb = newGeneral;
            if (newTall != tall) session.DebugClimbForFloors = newTall;
            string way = ClimbSeconds();
            GUILayout.Label("   → " + way);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Print to the log"))
                Debug.Log($"Piglings speed: Balance Knobs ▸ Climb Speed Multiplier {general:0.00}, Climb By Floors ▸ {floors} floors {tall:0.00} (night {session.NightIndex + 1}: {way})", session);
            if (GUILayout.Button("As saved")) { session.DebugGeneralClimb = null; session.DebugClimbForFloors = null; }
            GUILayout.EndHorizontal();
        }

        // A wolfbot breaches when its middle is about this far over the top floor (BarnTopZone).
        private const float RoofReach = 0.77f;

        private string ClimbSeconds()
        {
            var night = session.Night;
            if (director == null || session.Tower == null || night.Robot == null) return "no camera to measure the way by";
            float speed = night.Robot.ClimbSpeed * (night.Wall != null ? night.Wall.ClimbSpeedMultiplier : 1f)
                          * session.Campaign.ClimbSpeedOf(night) * session.ClimbSpeedMultiplier;
            float way = session.Tower.TopY + RoofReach - director.NightBottomY;
            return $"about {way / Mathf.Max(0.001f, speed):0.0} s from the picture's edge to the roof";
        }

        // Moved = the nearest whole step. Not touched = the value as it is, even between two steps.
        private static float Slider(string label, float value, float min, float max, float step)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(150f));
            float shown = Mathf.Clamp(value, min, max);
            float moved = GUILayout.HorizontalSlider(shown, min, max);
            GUILayout.EndHorizontal();
            return Mathf.Approximately(moved, shown) ? value : Mathf.Round(moved / step) * step;
        }

        private void DrawCamera()
        {
            GUILayout.Label("<b>CAMERA</b>  (the night's picture, at once, not saved)", Rich());
            if (director == null) { GUILayout.Label("Run Piglings ▸ Night ▸ The barn fills the picture."); return; }
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Fill {director.NightFill:0.00}", GUILayout.Width(150f));
            // Whole hundredths, so the value read out is the value used.
            director.NightFill = Mathf.Round(GUILayout.HorizontalSlider(director.NightFill, 0f, 1f) * 100f) / 100f;
            GUILayout.EndHorizontal();
            director.NightFloorsCut = Stepper("Floors it may cut", director.NightFloorsCut, 0, 4);
            var night = director.PoseOf(CameraFrame.Night);
            if (session.Tower == null || cam == null) return;
            float wall = session.Tower.SliceCount * session.Tower.SliceHeight;
            GUILayout.Label($"   → wall in the picture {wall - director.NightCut:0.0} of {wall:0.0}, roof {session.Tower.Width.Eaves / (2f * night.Size * cam.aspect):0%} of the width");
            if (GUILayout.Button("Print to the log"))
                Debug.Log($"Piglings camera: Night Fill {director.NightFill:0.00}, floors it may cut {director.NightFloorsCut} (night {session.NightIndex + 1}, {night})", director);
        }

        private bool _soundChanged;

        private void DrawSound()
        {
            GUILayout.Label("<b>SOUND</b>  (at once, saved when this closes)", Rich());
            int all = Mathf.RoundToInt(Slider($"All {session.SoundLevel}", session.SoundLevel, 0f, 100f, 5f));
            int music = Mathf.RoundToInt(Slider($"Music {session.MusicLevel}", session.MusicLevel, 0f, 100f, 5f));
            if (all == session.SoundLevel && music == session.MusicLevel) return;
            session.SetSound(all, music);
            _soundChanged = true;
        }

        private static readonly WolfMood[] Moods = (WolfMood[])System.Enum.GetValues(typeof(WolfMood));

        private void DrawWolf()
        {
            GUILayout.Label("<b>THE WOLF</b>  (on the hill, a picture only, not saved)", Rich());
            session.DebugHideWolf = GUILayout.Toggle(session.DebugHideWolf, " Hide him: does the wall keep the eye?");
            session.DebugHideWalkers = GUILayout.Toggle(session.DebugHideWalkers, " Hide the wolfbots on the path");
            for (int i = 0; i < Moods.Length; i += 3)
            {
                GUILayout.BeginHorizontal();
                for (int k = i; k < i + 3 && k < Moods.Length; k++)
                    if (GUILayout.Button(Moods[k].ToString())) session.DebugPlayWolf(Moods[k]);
                GUILayout.EndHorizontal();
            }
        }

        private void DrawBoard()
        {
            GUILayout.Label("<b>THE NIGHT</b>", Rich());
            var phase = session.State.Phase;
            if (phase == NightPhase.Running || phase == NightPhase.PegPlacement)
            {
                // Closing the panel first: the end sequence and the post-run play with the game running.
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Lose night")) { SetOpen(false); session.DebugEndNight(false); }
                if (GUILayout.Button("Win night (dawn)")) { SetOpen(false); session.DebugEndNight(true); }
                GUILayout.EndHorizontal();
            }
            else GUILayout.Label(phase == NightPhase.Dusk ? "Start the night to end it." : "The night is over.");
            GUILayout.Space(8f);
            GUILayout.Label("<b>BOARD</b>  (tonight, not saved)", Rich());
            if (board == null || cam == null) { GUILayout.Label("Wire Board and Cam for board edit."); return; }
            if (session.State.Ended) { GUILayout.Label("The night is over."); return; }
            _boardEdit = GUILayout.Toggle(_boardEdit, " Board edit: click a socket to cycle its peg");
            if (GUILayout.Button("Empty every socket"))
                for (int i = 0; i < board.SocketCount; i++) session.DebugSetSocket(i, null, 0);
        }

        private static readonly (string name, float bigs)[] ChainEnds = { ("Good", 0.5f), ("Big", 1f), ("Record", 2f) };

        private void DrawChainEnd()
        {
            GUILayout.Label("<b>CHAIN END</b>  (plays the effect only: no score)", Rich());
            GUILayout.Label("Points a chain takes tonight, by the hour it is thrown in:");
            for (int h = 1; h <= session.ThresholdCount; h++)
                GUILayout.Label($"{(h == session.State.Hour ? "> " : "   ")}hour {h}:  good {session.GoodChainAt(h)},  big {session.BigChainAt(h)}  (the hour takes {session.HourGap(h)})");
            var s = session.State;
            GUILayout.Label(s.BestThrowHour > 0
                ? $"Best throw: {s.BestThrowPoints} points in hour {s.BestThrowHour}, {session.ThrowQuality(s.BestThrowPoints, s.BestThrowHour):0.00} of a big one. Most wolfbots: {s.LongestChain}"
                : "No throw yet.");
            if (session.State.Phase == NightPhase.Dusk) { GUILayout.Label("Start the night first: the effect is off by day."); return; }
            GUILayout.BeginHorizontal();
            foreach (var (name, bigs) in ChainEnds)
                if (GUILayout.Button(name)) { PlayChainEnd(bigs); GUILayout.EndHorizontal(); return; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Other: {_chainBigs:0.00} of a big one", GUILayout.Width(150f));
            _chainBigs = GUILayout.HorizontalSlider(_chainBigs, 0f, 2f);
            if (GUILayout.Button("Play", GUILayout.Width(50f))) { PlayChainEnd(_chainBigs); GUILayout.EndHorizontal(); return; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Falls out at", GUILayout.Width(150f));
            _chainEndX = GUILayout.HorizontalSlider(_chainEndX, 0f, 1f);
            GUILayout.EndHorizontal();
        }

        // Closes the panel first, so the moment plays with the game running and nothing in front of it.
        private void PlayChainEnd(float bigs)
        {
            SetOpen(false);
            float x = cam != null ? cam.ViewportToWorldPoint(new Vector3(_chainEndX, 0f, 0f)).x : 0f;
            session.DebugPlayChainEnd(bigs, x);
        }

        private void DrawScenarios()
        {
            GUILayout.Label("<b>SCENARIOS</b>  (replace the save)", Rich());
            if (scenarios.Count == 0) { GUILayout.Label("None: Create ▸ Piglings ▸ Debug Scenario, then add it here."); return; }
            foreach (var scenario in scenarios)
            {
                if (scenario == null) continue;
                if (GUILayout.Button(new GUIContent(scenario.name, scenario.Notes)))
                {
                    SetOpen(false);
                    session.DebugLoadScenario(scenario);
                    return;
                }
            }
        }

        private void DrawLog()
        {
            GUILayout.Label("<b>BALANCE LOG</b>", Rich());
            GUILayout.Label($"Origin: {(string.IsNullOrEmpty(session.Profile.Origin) ? "normal flow" : session.Profile.Origin)}");
            if (GUILayout.Button("Open the log folder"))
            {
                System.IO.Directory.CreateDirectory(BalanceLog.Folder);
                // A file:// URL opens the folder in Explorer / Finder (editor and desktop builds).
                Application.OpenURL(new System.Uri(BalanceLog.Folder).AbsoluteUri);
            }
        }

        private static int Stepper(string label, int value, int min, int max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(150f));
            if (GUILayout.Button("−", GUILayout.Width(28f))) value--;
            GUILayout.Label(value.ToString(), GUILayout.Width(36f));
            if (GUILayout.Button("+", GUILayout.Width(28f))) value++;
            GUILayout.EndHorizontal();
            return Mathf.Clamp(value, min, max);
        }

        private GUIStyle _rich;   // built on first use: GUI.skin exists only inside OnGUI
        private GUIStyle Rich()
        {
            if (_rich == null) _rich = new GUIStyle(GUI.skin.label) { richText = true };
            return _rich;
        }
    }
}
