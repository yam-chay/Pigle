using System.Linq;
using Piglings.Definitions;
using Piglings.Events;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// Everything the second test build needs in the editor, in one click, so nothing is set by hand:
    ///   Piglings ▸ Test build ▸ Set up open scene
    /// First copy in the new art and sound files (they come outside git). Then this sets their import settings, makes the gravity
    /// peg's asset (#120), gives each wall its other side and the stones their new trails (#128), refills the sounds (#123), sets the balance baseline (#160), makes the oak's and the wolf's tree's assets (#164), puts the first nights in the onboarding's order (#190), runs the
    /// lighting, barn, night board (#139), night picture (#168), wolf's hill (#170), night loop (#148), materials (#147), oak's and wolf's tree's screens (#164), tooltip (#162), lesson (#190) and audio scene tools, corrects the texts of #181, sets up the picture fixes and the plain wolfbot (#183), and puts the game's font on every text (#127). Values already right are left alone; safe to run again.
    /// It does not save the scene: look first, then Ctrl+S.
    /// </summary>
    internal static class TestBuildTool
    {
        private const string Defs = "Assets/_Piglings/Definitions/";
        private const string Art = "Assets/_Piglings/Art/";
        private const string Sound = "Assets/_Piglings/Audio";

        [MenuItem("Piglings/Test build/Set up open scene")]
        public static void SetUp()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("test build: leave Play mode first."); return; }
            int problems = 0;
            problems += Sounds();
            problems += GravityPeg();
            problems += OtherSides();
            problems += Trails();
            problems += WallComboTool.SetUp();   // straw, wood and brick answer their pegs (#149)
            problems += BaselineTool.SetUp();    // the nights' goals and a slower pile (#160); numbers tuned by hand stay
            problems += WolfbotKindsTool.SetUp();   // the special kinds, and who leads which night (#163, #173)
            problems += WaveNightTool.SetUp();      // night 9 one by one again, and a faster climb on tall barns (#167); after the goals and the kinds
            problems += OakTool.SetUp();            // the oak: its tree and its abilities' numbers (#164); what is there stays
            problems += WolfTreeTool.SetUp();       // the wolf's tree: each kind's levels and the nights with a tyre (#164); after the kinds
            problems += OnboardingTool.SetUp();     // the order of nights 1 to 4, each floor with its own peg, the shelf's places (#190); after the wolf's tree
            AssetDatabase.SaveAssets();

            // The scene tools build their own roots again. The audio last: it looks for the buttons the barn tool made.
            NightLightingTools.BuildScene();
            BarnHubTools.BuildScene();
            if (!NightBoardTool.SetUp()) problems++;   // the hour ladder, the stars and the night's camera (#139)
            if (!NightLoopTool.SetUp()) problems++;    // no buttons: the cord, the arrow, the sign (#148)
            if (!NightEndTool.SetUp()) problems++;     // the dawn's sun and the night's summary (#154)
            AudioTools.CreateAsset();    // Reset Tuning needs the asset; one that's already there stays
            bool newBalance = AudioTools.HasNewBalance();   // chosen in Piglings ▸ Audio ▸ 5 (#182): the reset would undo it
            AudioTools.ResetTuning();
            if (newBalance) AudioTools.TryNewBalance();
            AudioTools.BuildScene();
            problems += Lines();
            problems += BarnFillsTool.SetUp();   // the night's picture, filled (#168); after the board, the stars and the landing line
            problems += WolfHillTool.SetUp();    // the hill, the wolf and his tree, and the board a little to the right (#170); after the picture is filled
            problems += MaterialsTool.SetUp();   // the materials heap, the stones' new art and their pile (#147); after the board's pictures
            problems += HoistTool.SetUp();       // the wall choice's hoist and its slices (#153)
            problems += StoneChoiceTool.SetUp(); // choosing the stones, and gravel's own drawings (#159); after the picker, the rug and the stones' art
            problems += OakScreenTool.SetUp();   // the oak on the night map (#164); after its assets, the loop's parts and the audio
            problems += WolfTreeScreenTool.SetUp();   // the wolf's tree, on the other side (#164); after the oak, whose sheet it needs
            problems += TipsTool.SetUp();        // the little wooden tags and the TIPS sign (#162); after everything they point at
            problems += LessonsTool.SetUp();     // the onboarding's lessons (#190); after the tags, whose wood they use
            AudioTools.LinkLate();       // the hill, the shelf and the oak are there by now (#182)
            problems += UiFixTool.SetUp();       // round 1 of the text and board fixes (#181); after the board, the sign and the tags are there
            problems += VisualFixesTool.SetUp();     // the big sun, the real wolfbots' heads, mipmaps, atlases (#183); after the tools that give the old pictures
            PlainWolfbotTool.SetUp();    // the wolfbot without skinning (#183): it checks itself, and stays off if a part would move
            UiWordingTool.Apply();       // before the font: the words decide which letters it needs
            // Last: it dresses every text there is by now, the ones the tools above made too.
            if (!GameFontTool.SetEverywhere()) problems++;
            AssetDatabase.SaveAssets();
            if (problems == 0) Debug.Log($"test build: {EditorSceneManager.GetActiveScene().name} is set up. Read any warnings above, then save the scene and Play.");
            else Debug.LogError($"test build: {problems} thing(s) missing, see the errors above. Copy the files in and run this again.");
        }

        // The landing line follows the camera's night frame (#144), and the warning line knows the roof its bonus grows toward (#143).
        private static int Lines()
        {
            int problems = 0;
            var ground = Object.FindAnyObjectByType<GroundZone>();
            var director = Object.FindAnyObjectByType<CameraDirector>();
            if (ground == null || director == null) problems += Missing("the scene's GroundZone or CameraDirector");
            else SetRef(ground, "director", director);
            var line = Object.FindAnyObjectByType<DangerZone>();
            var roof = Object.FindAnyObjectByType<BarnTopZone>();
            if (line == null || roof == null) problems += Missing("the scene's DangerZone or BarnTopZone");
            else SetRef(line, "roof", roof);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            return problems;
        }

        private static int Missing(string what) { Debug.LogError("test build: missing " + what); return 1; }

        // Long, and a few hundredths of a second late is fine: compressed in memory, or they would take a third of the sound's budget.
        private static readonly string[] LongCues = { "nightAmbience", "nightWon", "nightLost", "dawnReached", "postRunAppear", "bigComboBoom", "hourReached", "breach", "comboMilestone",
                                                      "wolfHowls", "treeDrop", "wallBurns", "thiefCaught", "wolfThrowsRemote" };

        // Short sounds: mono, decompressed (the Long Cues stay compressed). Music: stereo, compressed in memory (the browser's budget, Docs/Audio).
        private static int Sounds()
        {
            if (!AssetDatabase.IsValidFolder(Sound)) return Missing(Sound);
            var names = AssetDatabase.FindAssets("t:AudioClip", new[] { Sound }).Select(AssetDatabase.GUIDToAssetPath).ToList();
            int problems = 0;
            foreach (var needed in new[] { "nightMusic_01", "nightMusic_02", "dayMusic_01", "pegBonus_01", "pegGravity_01", "uiOpen_01", "uiBack_01", "nightTension_01", "nightTension_02", "highDrop_01",
                                             // Yam's choices for the slots (#182)
                                             "wolfPress_05", "treeDrop_05", "wolfThrowsRemote_03", "plungerOff_03", "jumperCrouch_03", "jumperLeap_03", "wallBurns_03", "wallSplinters_03", "wallBricks_03",
                                             "landslide_03", "thiefCaught_03", "oakHung_05" })
                if (!names.Any(p => System.IO.Path.GetFileNameWithoutExtension(p) == needed)) problems += Missing($"the sound {needed} in {Sound}");
            bool raises = AudioTools.ImportRaisesMono(names);
            foreach (var path in names)
            {
                bool music = path.Contains("/Music/");
                if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) continue;
                var s = importer.defaultSampleSettings;
                bool stays = music || LongCues.Any(c => System.IO.Path.GetFileName(path).StartsWith(c + "_"));
                var load = stays ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                float quality = music ? 0.4f : 0.5f;
                string file = System.IO.Path.GetFileName(path);
                bool keepRate = music || file.StartsWith("pegBonus_") || file.StartsWith("pegRecharged_");   // coins and the hiss need their highs
                var rate = keepRate ? AudioSampleRateSetting.PreserveSampleRate : AudioSampleRateSetting.OverrideSampleRate;
                // A mono file needs no mixing down, and must keep its level (#182). One that is on already and does no harm stays, to save the import.
                bool isMono = !music && AudioTools.TryReadWav(path, out int channels, out _) && channels == 1;
                bool toMono = !music && (!isMono || (importer.forceToMono && !raises));
                bool right = importer.forceToMono == toMono && s.loadType == load && s.compressionFormat == AudioCompressionFormat.Vorbis
                             && Mathf.Approximately(s.quality, quality) && s.sampleRateSetting == rate && (keepRate || s.sampleRateOverride == 22050) && s.preloadAudioData;
                if (right) continue;
                importer.forceToMono = toMono;
                s.loadType = load; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = quality;
                s.sampleRateSetting = rate; s.sampleRateOverride = 22050; s.preloadAudioData = true;
                importer.defaultSampleSettings = s;
                importer.SaveAndReimport();
            }
            return problems;
        }

        // The numbers are PR #122's starting guesses. An asset that is already there keeps its own.
        private static int GravityPeg()
        {
            const string path = Defs + "Peg_Gravity.asset";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "Pegs/peg_gravity.png");
            var peg = AssetDatabase.LoadAssetAtPath<PegDefinition>(path);
            if (peg == null)
            {
                peg = ScriptableObject.CreateInstance<PegDefinition>();
                var so = new SerializedObject(peg);
                so.FindProperty("id").stringValue = "peg_gravity";
                so.FindProperty("displayName").stringValue = "Gravity";
                so.FindProperty("families").intValue = (int)PegFamily.Manipulation;
                so.FindProperty("effect").intValue = (int)PegEffect.Gravity;
                so.FindProperty("settings").managedReferenceValue = new GravityEffect
                {
                    levels = new System.Collections.Generic.List<GravityLevel>
                    {
                        new GravityLevel { strength = 1f, scoreValue = 1 },
                        new GravityLevel { strength = 1.25f, scoreValue = 3 },
                        new GravityLevel { strength = 1.5f, scoreValue = 9 },
                    }
                };
                Ints(so.FindProperty("copyThresholds"), 10, 30, 50, 100, 150, 200, 300, 400);
                so.FindProperty("maxCopies").intValue = 9;
                so.FindProperty("followUpEveryCopies").intValue = 3;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(peg, path);
                Debug.Log("test build: made " + path);
            }
            if (sprite != null && peg.Sprite == null) SetRef(peg, "sprite", sprite);

            // Won on the last night's dawn, and three types a night (Yam, 2026-12-24).
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(Defs + "Campaign.asset");
            if (campaign == null) return Missing("Campaign.asset");
            var c = new SerializedObject(campaign);
            var nights = c.FindProperty("nights");
            bool given = false;   // the linear nights (#135) give it before their last night
            for (int i = 0; i < nights.arraySize; i++) given |= nights.GetArrayElementAtIndex(i).FindPropertyRelative("unlocksOnDawn").objectReferenceValue == peg;
            if (!given && nights.arraySize > 0)
            {
                var gift = nights.GetArrayElementAtIndex(nights.arraySize - 1).FindPropertyRelative("unlocksOnDawn");
                if (gift.objectReferenceValue == null) gift.objectReferenceValue = peg;
            }
            c.FindProperty("pegTypesOnShelf").intValue = 3;
            c.ApplyModifiedPropertiesWithoutUndo();
            return sprite != null ? 0 : Missing(Art + "Pegs/peg_gravity.png");
        }

        private static int OtherSides()
        {
            int problems = 0;
            foreach (var kind in new[] { "", "_wood", "_brick", "_straw" })
            {
                var slice = AssetDatabase.LoadAssetAtPath<WallSliceDefinition>($"{Defs}Slice_barn{kind}.asset");
                var side = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}Barn/Slices/barn_slice{kind}_b.png");
                if (slice == null || side == null) problems += Missing($"Slice_barn{kind}.asset or barn_slice{kind}_b.png");
                else SetRef(slice, "otherSideSprite", side);
            }
            return problems;
        }

        // The second and third stones are no longer in the wolf's colours, so their trails aren't either.
        private static int Trails()
        {
            var stone = AssetDatabase.LoadAssetAtPath<ThrowableDefinition>(Defs + "Throwable_Stone.asset");
            if (stone == null) return Missing("Throwable_Stone.asset");
            var so = new SerializedObject(stone);
            var steps = so.FindProperty("evolutions");
            if (steps.arraySize < 3) return Missing("the stone's second and third evolutions");
            steps.GetArrayElementAtIndex(1).FindPropertyRelative("trailColour").colorValue = new Color32(0x8F, 0xB8, 0x6B, 0xFF);
            steps.GetArrayElementAtIndex(2).FindPropertyRelative("trailColour").colorValue = new Color32(0xCC, 0x5C, 0x94, 0xFF);
            so.ApplyModifiedPropertiesWithoutUndo();
            return 0;
        }

        private static void SetRef(Object asset, string field, Object value)
        {
            var so = new SerializedObject(asset);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Ints(SerializedProperty list, params int[] values)
        {
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).intValue = values[i];
        }
    }
}
