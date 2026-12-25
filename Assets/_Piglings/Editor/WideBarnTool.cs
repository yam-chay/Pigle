using System.Collections.Generic;
using System.Linq;
using Piglings.Definitions;
using Piglings.Presentation;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The wide barn (#129) in one click, after the wide art was copied in (it comes outside git, made by Tools/Art/wide_barn.py):
    ///   Piglings ▸ Wide barn ▸ Set up open scene
    /// Makes Definitions/WideBarn.asset (the switch, the art, the nights' starting values), puts it on the Campaign and wires what
    /// gets wider in the open scene. Run Test build ▸ Set up open scene first. Safe to run again: numbers changed by hand stay.
    /// It does not save the scene.
    ///   Piglings ▸ Wide barn ▸ Switch on or off: the narrow barn exactly as before, and back.
    /// </summary>
    internal static class WideBarnTool
    {
        private const string Defs = "Assets/_Piglings/Definitions/";
        private const string Slices = "Assets/_Piglings/Art/Barn/Slices/";
        private const string Path = Defs + "WideBarn.asset";
        private const int Widths = 3;

        private static readonly string[] Pictures =
        {
            "barn_slice", "barn_slice_b", "barn_slice_wood", "barn_slice_wood_b", "barn_slice_brick", "barn_slice_brick_b",
            "barn_slice_straw", "barn_slice_straw_b", "barn_top", "barn_bottom_open", "barn_bottom_closed",
        };

        // Starting values, simulated (#129), not played. One throw covers less of a wider wall, so more wolfbots got through; with a
        // slower climb about as many do as on the narrow barn. The spawns and the score targets stay the nights' own.
        private static readonly (string night, float climbSpeed)[] Nights = { ("Night_02", 0.8f), ("Night_03", 0.65f) };

        [MenuItem("Piglings/Wide barn/Set up open scene")]
        public static void SetUp()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("wide barn: leave Play mode first."); return; }
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(Defs + "Campaign.asset");
            if (campaign == null) { Debug.LogError("wide barn: missing " + Defs + "Campaign.asset"); return; }

            var def = AssetDatabase.LoadAssetAtPath<WideBarnDefinition>(Path);
            bool made = def == null;
            if (made)
            {
                def = ScriptableObject.CreateInstance<WideBarnDefinition>();
                AssetDatabase.CreateAsset(def, Path);
            }
            var so = new SerializedObject(def);
            int problems = Art(so.FindProperty("sprites"));
            if (made) problems += FillNights(so.FindProperty("nights"));
            so.ApplyModifiedPropertiesWithoutUndo();

            var c = new SerializedObject(campaign);
            c.FindProperty("wideBarn").objectReferenceValue = def;
            c.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();

            problems += Wire();
            if (problems == 0) Debug.Log($"wide barn: {EditorSceneManager.GetActiveScene().name} is set up. Save the scene, then play night 2 or 3 (night 1 stays narrow).");
            else Debug.LogError($"wide barn: {problems} thing(s) missing, see the errors above. Copy the files in and run this again.");
        }

        [MenuItem("Piglings/Wide barn/Switch on or off")]
        public static void Switch()
        {
            var def = AssetDatabase.LoadAssetAtPath<WideBarnDefinition>(Path);
            if (def == null) { Debug.LogError("wide barn: no " + Path + " yet. Run Set up open scene first."); return; }
            var so = new SerializedObject(def);
            var on = so.FindProperty("on");
            on.boolValue = !on.boolValue;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("wide barn: " + (on.boolValue ? "ON" : "OFF, the narrow barn as before") + (EditorApplication.isPlaying ? ". Reload the night to see it." : "."));
        }

        private static int Missing(string what) { Debug.LogError("wide barn: missing " + what); return 1; }

        private static int Art(SerializedProperty list)
        {
            int problems = 0;
            list.arraySize = Pictures.Length;
            for (int i = 0; i < Pictures.Length; i++)
            {
                var narrow = AssetDatabase.LoadAssetAtPath<Sprite>($"{Slices}{Pictures[i]}.png");
                if (narrow == null) problems += Missing($"{Slices}{Pictures[i]}.png");
                var entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("narrow").objectReferenceValue = narrow;
                var wider = entry.FindPropertyRelative("wider");
                wider.arraySize = Widths;
                for (int w = 1; w <= Widths; w++)
                {
                    string path = $"{Slices}{Pictures[i]}_w{w}.png";
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sprite == null) problems += Missing(path);
                    wider.GetArrayElementAtIndex(w - 1).objectReferenceValue = sprite;
                }
            }
            return problems;
        }

        private static int FillNights(SerializedProperty list)
        {
            // The linear nights (#135) wrote their own widths here: they stay.
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).FindPropertyRelative("ownWidth").boolValue) return 0;
            int problems = 0;
            list.arraySize = Nights.Length;
            for (int i = 0; i < Nights.Length; i++)
            {
                var night = AssetDatabase.LoadAssetAtPath<NightDefinition>($"{Defs}{Nights[i].night}.asset");
                if (night == null) problems += Missing($"{Defs}{Nights[i].night}.asset");
                var entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("night").objectReferenceValue = night;
                entry.FindPropertyRelative("climbSpeed").floatValue = Nights[i].climbSpeed;
                entry.FindPropertyRelative("spawnInterval").floatValue = 0f;   // the night's own
                entry.FindPropertyRelative("thresholds").arraySize = 0;   // the night's own
            }
            return problems;
        }

        // What the TowerBuilder moves out. Found by what they are, under the tower itself.
        private static int Wire()
        {
            var roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
            var tower = roots.SelectMany(r => r.GetComponentsInChildren<TowerBuilder>(true)).FirstOrDefault();
            if (tower == null) return Missing("a TowerBuilder in the open scene (open TestNight)");

            var changing = new HashSet<string> { "barn_top", "barn_bottom_open", "barn_bottom_closed" };
            var looks = tower.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(r => r.sprite != null && changing.Contains(System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(r.sprite)))).ToArray();
            var roof = tower.GetComponentsInChildren<PolygonCollider2D>(true).FirstOrDefault(p => looks.Any(l => l.gameObject == p.gameObject));
            var zones = tower.GetComponentsInChildren<BoxCollider2D>(true)
                .Where(b => b.GetComponent<DangerZone>() != null || b.GetComponent<BarnTopZone>() != null).ToArray();
            var line = tower.GetComponentsInChildren<DangerZoneView>(true).FirstOrDefault();

            int problems = 0;
            if (looks.Length < 3) problems += Missing("Barn_Top or the door floor's pictures under the tower");
            if (roof == null) problems += Missing("the PolygonCollider2D on Barn_Top");
            if (zones.Length < 2) problems += Missing("DangerZone or TopZone under the tower");
            if (line == null) problems += Missing("DangerLine under the tower");

            var so = new SerializedObject(tower);
            Refs(so.FindProperty("wideLooks"), looks);
            Refs(so.FindProperty("wideZones"), zones);
            so.FindProperty("roofCollider").objectReferenceValue = roof;
            so.FindProperty("dangerLine").objectReferenceValue = line != null ? line.transform : null;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(tower.gameObject.scene);
            return problems;
        }

        private static void Refs(SerializedProperty list, Object[] values)
        {
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
