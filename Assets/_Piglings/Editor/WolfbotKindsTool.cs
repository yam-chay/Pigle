using System.Collections.Generic;
using Piglings.Definitions;
using UnityEditor;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The first three special wolfbots (#163): the jumper, the one with the plungers, the one with the dish. Runs inside
    /// Piglings ▸ Test build ▸ Set up open scene, or alone: Piglings ▸ Wolfbots ▸ Set up the first three.
    /// The pictures come outside git (Art/WolfBot/Gear). This sets their import settings, makes one Robot_*.asset for each kind as a copy of
    /// Robot_WolfBot, and says which kind leads which night. No prefab and no scene: all kinds are the usual WolfBot prefab, dressed at play.
    /// Safe to run again: a kind that is there keeps its numbers (only a missing picture is filled in), and once any night has a lead, the
    /// nights are yours and stay as they are.
    /// </summary>
    internal static class WolfbotKindsTool
    {
        private const string Defs = "Assets/_Piglings/Definitions/";
        private const string Gear = "Assets/_Piglings/Art/WolfBot/Gear/";
        private const float PixelsPerUnit = 300f;   // the wolfbot's own art (wolfbot_rig.psb)

        // Where each picture turns and hangs from: 0 to 1, from its bottom left.
        private static readonly (string file, float x, float y)[] Pictures =
        {
            ("gear_spring", 0.5f, 0.8145f), ("gear_foot", 0.5f, 0.8077f), ("gear_plunger", 0.5f, 0.0549f),
            ("gear_pole", 0.5f, 0.0625f), ("gear_dish", 0.5f, 0.2414f),
        };

        // Who leads which night. Not in the list = the plain wolfbot leads, and the kinds met so far come as guests.
        private static readonly (string night, string kind)[] Leads =
        {
            ("Night_Faster", "Robot_Jumper"),       // 6: the first jumpers
            ("Night_Splitter", "Robot_Jumper"),     // 8
            ("Night_Wider", "Robot_Dish"),          // 9: the first dishes, on the first wide wall: there is room to get away
            ("Night_Crowd", "Robot_Jumper"),        // 11
            ("Night_03", "Robot_Plungers"),         // 12: the first plungers
            ("Night_WiderStill", "Robot_Dish"),     // 14
        };

        [MenuItem("Piglings/Wolfbots/Set up the first three")]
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
            Debug.Log("wolfbots: every night is plain wolfbots only. The kinds' assets stay; Set up the first three puts them back.");
        }

        /// <summary>Everything. Returns how many things are missing (each one is logged).</summary>
        public static int SetUp()
        {
            int problems = 0;
            foreach (var (file, x, y) in Pictures) problems += Import(Gear + file + ".png", new Vector2(x, y));
            var plain = AssetDatabase.LoadAssetAtPath<RobotDefinition>(Defs + "Robot_WolfBot.asset");
            if (plain == null) return problems + Missing(Defs + "Robot_WolfBot.asset");

            var jumper = Kind(plain, "Robot_Jumper", "wolfbot_jumper", "jumpers", new JumperTrick());
            if (jumper.Trick is JumperTrick j) { Fill(ref j.spring, "gear_spring"); Fill(ref j.foot, "gear_foot"); }
            var plungers = Kind(plain, "Robot_Plungers", "wolfbot_plungers", "plungers", new PlungerTrick());
            if (plungers.Trick is PlungerTrick p) Fill(ref p.plunger, "gear_plunger");
            var dish = Kind(plain, "Robot_Dish", "wolfbot_dish", "listeners", new DishTrick());
            if (dish.Trick is DishTrick d) { Fill(ref d.pole, "gear_pole"); Fill(ref d.dish, "gear_dish"); }
            foreach (var kind in new[] { jumper, plungers, dish }) EditorUtility.SetDirty(kind);

            return problems + GiveNights();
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

        private static int GiveNights()
        {
            foreach (var night in Nights())
                if (night.Lead != night.Robot) return 0;   // set up before, or chosen by hand: not ours any more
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
            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            bool right = importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single
                         && Mathf.Approximately(s.spritePixelsPerUnit, PixelsPerUnit) && s.spriteAlignment == (int)SpriteAlignment.Custom
                         && s.spritePivot == pivot && s.mipmapEnabled && s.alphaIsTransparency && s.npotScale == TextureImporterNPOTScale.None;
            if (right) return 0;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.ReadTextureSettings(s);   // again: changing the type fills in its own defaults
            s.spritePixelsPerUnit = PixelsPerUnit;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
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
