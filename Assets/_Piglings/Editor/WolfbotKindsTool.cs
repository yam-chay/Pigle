using System.Collections.Generic;
using Piglings.Definitions;
using UnityEditor;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The special wolfbots: the jumper, the one with the plungers, the one with the dish (#163), the pathfinder and the dodger (#173). Runs inside
    /// Piglings ▸ Test build ▸ Set up open scene, or alone: Piglings ▸ Wolfbots ▸ Set up the kinds.
    /// The pictures come outside git (Art/WolfBot/Gear). This sets their import settings, makes one Robot_*.asset for each kind as a copy of
    /// Robot_WolfBot, and says which kind leads which night. No prefab and no scene: all kinds are the usual WolfBot prefab, dressed at play.
    /// Safe to run again: a kind that is there keeps the numbers you tuned (a missing picture is filled in, and Again brings
    /// numbers this tool wrote itself up to date, once), and once any night has a lead, the nights are yours and stay as they are. One exception: while the dish rests, the two nights this tool gave it go to the new kinds.
    /// The dish rests (Yam, 2026-12-27): Campaign ▸ Kinds Aside ▸ Comes is the one switch that brings it back, as a guest.
    /// </summary>
    internal static class WolfbotKindsTool
    {
        private const string Defs = "Assets/_Piglings/Definitions/";
        private const string Gear = "Assets/_Piglings/Art/WolfBot/Gear/";
        private const float PixelsPerUnit = 300f;   // the wolfbot's own art (wolfbot_rig.psb)

        // Where each picture turns and hangs from: 0 to 1, from its bottom left.
        private static readonly (string file, float x, float y)[] Pictures =
        {
            ("gear_lamp", 0.5f, 0.0543f), ("gear_map", 0.5f, 0.5f), ("gear_band", 0.5f, 0.5f), ("gear_tails", 0.9722f, 0.6471f), ("gear_lean", 0.5f, 0.5f),
            ("gear_star", 0.5f, 0.5f), ("gear_way_dot", 0f, 0.5f), ("gear_way_cross", 0.5f, 0.5f), ("gear_way_ring", 0.5f, 0.5f),
            ("gear_spring", 0.5f, 0.8171f), ("gear_foot", 0.5f, 0.8235f), ("gear_plunger", 0.5f, 0.0549f),
            ("gear_pole", 0.5f, 0.0625f), ("gear_dish", 0.5f, 0.2254f),
        };

        // Who leads which night. Not in the list = the plain wolfbot leads, and the kinds met so far come as guests.
        private static readonly (string night, string kind)[] Leads =
        {
            ("Night_01", "Robot_Jumper"),           // 3: the first jumpers (#190; on a campaign from before, OnboardingTool says so)
            ("Night_Faster", "Robot_Jumper"),       // 6
            ("Night_Splitter", "Robot_Jumper"),     // 8
            ("Night_Wider", "Robot_Dodger"),        // 9: the first dodgers: easy to read, one lesson
            ("Night_Crowd", "Robot_Jumper"),        // 11
            ("Night_03", "Robot_Plungers"),         // 12: the first plungers
            ("Night_WiderStill", "Robot_Pathfinder"), // 14: the first pathfinders: by now there are pegs to steer them with
        };
        private const string Resting = "Robot_Dish";
        private const int RestingFromNight = 10;    // when it is switched on again: from the night after it first led

        [MenuItem("Piglings/Wolfbots/Set up the kinds")]
        private static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("wolfbots: leave Play mode first."); return; }
            int problems = SetUp();
            AssetDatabase.SaveAssets();
            if (problems == 0) Debug.Log("wolfbots: set up.");
            else Debug.LogError($"wolfbots: {problems} thing(s) missing, see the errors above. Copy the files in and run this again.");
        }

        [MenuItem("Piglings/Wolfbots/Plain wolfbots lead every night again")]
        private static void Back()
        {
            foreach (var night in Nights())
            {
                var so = new SerializedObject(night);
                so.FindProperty("lead").objectReferenceValue = null;
                so.ApplyModifiedProperties();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("wolfbots: every night is plain wolfbots only. The kinds' assets stay; Set up the kinds puts them back.");
        }

        /// <summary>Everything. Returns how many things are missing (each one is logged).</summary>
        public static int SetUp()
        {
            int problems = 0;
            foreach (var (file, x, y) in Pictures) problems += Import(Gear + file + ".png", new Vector2(x, y));
            // The springs and the dish have the same names as before, and another size (#183): the older ones would hang in the wrong place.
            foreach (var (file, wide) in new[] { ("gear_spring", 156), ("gear_foot", 156), ("gear_dish", 436) })
            {
                var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(Gear + file + ".png");
                if (picture != null && picture.width != wide) problems += Missing($"the newest {file}.png: this one is {picture.width} wide, not {wide} (art round 16)");
            }
            var plain = AssetDatabase.LoadAssetAtPath<RobotDefinition>(Defs + "Robot_WolfBot.asset");
            if (plain == null) return problems + Missing(Defs + "Robot_WolfBot.asset");

            var jumper = Kind(plain, "Robot_Jumper", "wolfbot_jumper", "jumpers", new JumperTrick());
            if (jumper.Trick is JumperTrick j) { Fill(ref j.spring, "gear_spring"); Fill(ref j.foot, "gear_foot"); }
            var plungers = Kind(plain, "Robot_Plungers", "wolfbot_plungers", "plungers", new PlungerTrick());
            if (plungers.Trick is PlungerTrick p) Fill(ref p.plunger, "gear_plunger");
            var dish = Kind(plain, "Robot_Dish", "wolfbot_dish", "listeners", new DishTrick());
            if (dish.Trick is DishTrick d) { Fill(ref d.pole, "gear_pole"); Fill(ref d.dish, "gear_dish"); }
            var path = Kind(plain, "Robot_Pathfinder", "wolfbot_pathfinder", "pathfinders", new PathfinderTrick());
            if (path.Trick is PathfinderTrick w)
            {
                Fill(ref w.lamp, "gear_lamp"); Fill(ref w.map, "gear_map");
                Fill(ref w.dot, "gear_way_dot"); Fill(ref w.cross, "gear_way_cross"); Fill(ref w.ring, "gear_way_ring");
                Again(w);
            }
            var dodger = Kind(plain, "Robot_Dodger", "wolfbot_dodger", "dodgers", new DodgerTrick());
            if (dodger.Trick is DodgerTrick o)
            {
                Fill(ref o.band, "gear_band"); Fill(ref o.tails, "gear_tails"); Fill(ref o.arrow, "gear_lean"); Fill(ref o.star, "gear_star");
                Again(o);
            }
            foreach (var kind in new[] { jumper, plungers, dish, path, dodger }) EditorUtility.SetDirty(kind);

            problems += PutAside(dish, out bool comes);
            return problems + GiveNights(comes);
        }

        // Round 2 (#173, after Yam played them: the pathfinder quicker after his mark, and both break chains). Once for each asset: a number that
        // is still what this tool wrote before gets the new one, anything else is yours. A number that is new in this round nobody has tuned yet.
        private const int NumbersRound = 2;

        private static void Again(PathfinderTrick now)
        {
            if (now.numbersRound >= NumbersRound) return;
            var to = new PathfinderTrick();
            const string who = "Robot_Pathfinder ▸ ";
            Ours(ref now.runSpeed, 2f, to.runSpeed, who + "Run Speed");
            Ours(ref now.restSeconds, 0.35f, to.restSeconds, who + "Rest Seconds");
            Ours(ref now.showSeconds, 0.75f, to.showSeconds, who + "Show Seconds");
            Ours(ref now.runPace, 2.5f, to.runPace, who + "Run Pace");
            now.seesSeconds = to.seesSeconds; now.near = to.near; now.startleSeconds = to.startleSeconds; now.runLean = to.runLean;
            now.numbersRound = NumbersRound;
        }

        private static void Again(DodgerTrick now)
        {
            if (now.numbersRound >= NumbersRound) return;
            var to = new DodgerTrick();
            const string who = "Robot_Dodger ▸ ";
            Ours(ref now.seesSeconds, 0.32f, to.seesSeconds, who + "Sees Seconds");
            Ours(ref now.near, 0.38f, to.near, who + "Near");
            Ours(ref now.hopLean, 32f, to.hopLean, who + "Hop Lean");
            now.leapNearest = to.leapNearest; now.leapFarthest = to.leapFarthest; now.crouchSeconds = to.crouchSeconds; now.leapSeconds = to.leapSeconds;
            now.crouchHeight = to.crouchHeight; now.leapHeight = to.leapHeight; now.landHeight = to.landHeight;
            now.numbersRound = NumbersRound;
        }

        private static void Ours(ref float now, float was, float to, string what)
        {
            if (Mathf.Approximately(now, to)) return;
            if (!Mathf.Approximately(now, was)) { Debug.LogWarning($"wolfbots: {what} was tuned by hand, so it stays {now}. This round's: {to}."); return; }
            Debug.Log($"wolfbots: {what}: {now} → {to}");
            now = to;
        }

        // The save counts by id: never change one that players have.
        private static RobotDefinition Kind(RobotDefinition plain, string file, string id, string displayName, RobotTrick trick)
        {
            string path = Defs + file + ".asset";
            var kind = AssetDatabase.LoadAssetAtPath<RobotDefinition>(path);
            bool made = kind == null;
            if (made)
            {
                kind = Object.Instantiate(plain);   // the plain one's ball, knock, face and speed, to tune from
                kind.name = file;
            }
            var so = new SerializedObject(kind);
            if (made)
            {
                so.FindProperty("id").stringValue = id;
                so.FindProperty("displayName").stringValue = displayName;
            }
            if (kind.Trick == null) so.FindProperty("trick").managedReferenceValue = trick;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (made)
            {
                AssetDatabase.CreateAsset(kind, path);
                Debug.Log("wolfbots: made " + path);
            }
            return kind;
        }

        // On the Campaign's list of kinds that lead no night, switched off. One that is there keeps its switch.
        private static int PutAside(RobotDefinition dish, out bool comes)
        {
            comes = false;
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(Defs + "Campaign.asset");
            if (campaign == null) return Missing(Defs + "Campaign.asset");
            var so = new SerializedObject(campaign);
            var list = so.FindProperty("kindsAside");
            for (int i = 0; i < list.arraySize; i++)
            {
                var one = list.GetArrayElementAtIndex(i);
                if (one.FindPropertyRelative("kind").objectReferenceValue != dish) continue;
                comes = one.FindPropertyRelative("comes").boolValue;
                return 0;
            }
            list.arraySize++;
            var added = list.GetArrayElementAtIndex(list.arraySize - 1);
            added.FindPropertyRelative("kind").objectReferenceValue = dish;
            added.FindPropertyRelative("comes").boolValue = false;
            added.FindPropertyRelative("fromNight").intValue = RestingFromNight;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("wolfbots: the dish rests. Campaign ▸ Kinds Aside ▸ Comes brings it back as a guest.", campaign);
            return 0;
        }

        private static int GiveNights(bool dishComes)
        {
            // Set up before, or chosen by hand: not ours any more.
            foreach (var night in Nights()) if (night.Lead != night.Robot) return dishComes ? 0 : TakeOver();
            // All of them or none: with only some given, the next run would take the rest for a choice.
            int problems = 0;
            foreach (var (file, _) in Leads)
                if (AssetDatabase.LoadAssetAtPath<NightDefinition>(Defs + file + ".asset") == null)
                    problems += Missing(file + ".asset (run Piglings ▸ Nights ▸ Set up the 15 linear nights)");
            if (problems > 0) return problems;
            foreach (var (file, kindFile) in Leads)
            {
                var night = AssetDatabase.LoadAssetAtPath<NightDefinition>(Defs + file + ".asset");
                var kind = AssetDatabase.LoadAssetAtPath<RobotDefinition>(Defs + kindFile + ".asset");
                var so = new SerializedObject(night);
                so.FindProperty("lead").objectReferenceValue = kind;
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log($"wolfbots: {kindFile} leads {file}.");
            }
            return 0;
        }

        // The nights this tool gave the dish before (#163) go to the kinds that take its place. Any other night it leads was chosen by hand.
        private static int TakeOver()
        {
            var dish = AssetDatabase.LoadAssetAtPath<RobotDefinition>(Defs + Resting + ".asset");
            foreach (var night in Nights())
            {
                if (dish == null || night.Lead != dish) continue;
                string next = null;
                foreach (var (file, kind) in Leads) if (file == night.name) next = kind;
                var lead = next != null ? AssetDatabase.LoadAssetAtPath<RobotDefinition>(Defs + next + ".asset") : null;
                if (lead == null || lead == dish)
                {
                    Debug.LogWarning($"wolfbots: {night.name} is led by the dish, chosen by hand. Left as it is.", night);
                    continue;
                }
                var so = new SerializedObject(night);
                so.FindProperty("lead").objectReferenceValue = lead;
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log($"wolfbots: {next} leads {night.name} instead of the dish.", night);
            }
            return 0;
        }

        private static List<NightDefinition> Nights()
        {
            var nights = new List<NightDefinition>();
            foreach (var guid in AssetDatabase.FindAssets("t:NightDefinition", new[] { "Assets/_Piglings" }))
            {
                var night = AssetDatabase.LoadAssetAtPath<NightDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (night != null) nights.Add(night);
            }
            return nights;
        }

        private static void Fill(ref Sprite slot, string file)
        {
            if (slot == null) slot = AssetDatabase.LoadAssetAtPath<Sprite>(Gear + file + ".png");
        }

        private static int Missing(string what) { Debug.LogError("wolfbots: missing " + what); return 1; }

        private static int Import(string path, Vector2 pivot)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return Missing(path);
            // The dot is tiled into a line, and that takes a full rectangle.
            var mesh = path.EndsWith("gear_way_dot.png") ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            bool right = importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single
                         && Mathf.Approximately(s.spritePixelsPerUnit, PixelsPerUnit) && s.spriteAlignment == (int)SpriteAlignment.Custom
                         && s.spritePivot == pivot && s.spriteMeshType == mesh && s.mipmapEnabled && s.alphaIsTransparency && s.npotScale == TextureImporterNPOTScale.None;
            if (right) return 0;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.ReadTextureSettings(s);   // again: changing the type fills in its own defaults
            s.spritePixelsPerUnit = PixelsPerUnit;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            s.spriteMeshType = mesh;
            s.mipmapEnabled = true;
            s.alphaIsTransparency = true;
            s.filterMode = FilterMode.Bilinear;
            s.wrapMode = TextureWrapMode.Clamp;
            s.npotScale = TextureImporterNPOTScale.None;
            importer.SetTextureSettings(s);
            importer.SaveAndReimport();
            return 0;
        }
    }
}
