using System.Linq;
using Piglings.Definitions;
using Piglings.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The text and board fixes of #181 that live in assets and in the scene, in one click:
    ///   Piglings ▸ UI ▸ Correct the texts (#181)
    /// The words (UiFixTable) in the UI Texts and in Tips.asset, DAWN's place on the board and the grey of the NIGHT sign's stars. It changes only
    /// what still is exactly as our tools left it, and says each change in the Console. Runs inside Test build ▸ Set up open scene. Safe to run
    /// again. It doesn't save the scene.
    /// </summary>
    internal static class UiFixTool
    {
        private const string Step = "Texts (#181)", Tips = "Assets/_Piglings/Definitions/Tips.asset";
        private const float DawnWas = 114f, DawnNow = 106f;      // D has less air before it than the digits under it
        private static readonly Color StarWas = new Color(0.56f, 0.52f, 0.59f), StarNow = new Color(0.42f, 0.37f, 0.49f);

        [MenuItem("Piglings/UI/Correct the texts (#181)")]
        private static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("texts: leave Play mode first."); return; }
            int problems = SetUp();
            AssetDatabase.SaveAssets();
            if (problems == 0) Debug.Log("texts: done. The tags that show the way on come with Piglings ▸ UI ▸ Set up the tooltips. Look, then save the scene.");
        }

        /// <summary>Returns how many things are missing (each one is logged).</summary>
        public static int SetUp()
        {
            int missing = 0;
            var assets = AssetDatabase.FindAssets("t:UiTextsDefinition").Select(AssetDatabase.GUIDToAssetPath).ToList();
            if (assets.Count == 0) { Debug.LogError("texts: no UI Texts asset."); missing++; }
            foreach (var path in assets) Words(path);
            TipWords();

            var roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
            var dawn = roots.SelectMany(r => r.GetComponentsInChildren<RectTransform>(true)).FirstOrDefault(t => t.name == "Dawn" && t.parent != null && t.parent.name == "Board");
            if (dawn == null) { Debug.LogError("texts: the scene has no Hour ladder ▸ Board ▸ Dawn (open TestNight, and run Piglings ▸ Test build ▸ Set up open scene)."); missing++; }
            else if (Mathf.Abs(dawn.anchoredPosition.x - DawnWas) < 0.01f)
            {
                Undo.RecordObject(dawn, Step);
                dawn.anchoredPosition = new Vector2(DawnNow, dawn.anchoredPosition.y);
                Changed(dawn, $"DAWN on the board: x {DawnWas} is now {DawnNow}, in line with the goals");
            }

            var sign = roots.SelectMany(r => r.GetComponentsInChildren<NightSignBoard>(true)).FirstOrDefault();
            if (sign == null) { Debug.LogError("texts: the scene has no NightSignBoard."); missing++; }
            else
            {
                var so = new SerializedObject(sign);
                var star = so.FindProperty("star");
                if (Near(star.colorValue, StarWas))
                {
                    star.colorValue = StarNow;
                    so.ApplyModifiedProperties();
                    Changed(sign, "the NIGHT sign's grey stars are darker, to read on the cream");
                }
            }
            return missing;
        }

        private static void Words(string path)
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<UiTextsDefinition>(path));
            foreach (var (field, now, was) in UiFixTable.Texts)
            {
                var p = so.FindProperty(field);
                if (p == null) { Debug.LogError($"texts: the UI Texts have no \"{field}\"."); continue; }
                if (p.stringValue == now) continue;
                if (!was.Contains(p.stringValue)) { Debug.Log($"texts: {path} ▸ {field} was changed by hand (\"{p.stringValue}\"), so it stays."); continue; }
                Debug.Log($"texts: {path} ▸ {field}: \"{p.stringValue}\" is now \"{now}\"");
                p.stringValue = now;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void TipWords()
        {
            var tips = AssetDatabase.LoadAssetAtPath<TipsDefinition>(Tips);
            if (tips == null) return;      // TipsTool makes it, with the new words
            var so = new SerializedObject(tips);
            var list = so.FindProperty("tips");
            for (int i = 0; i < list.arraySize; i++)
            {
                var entry = list.GetArrayElementAtIndex(i);
                string id = entry.FindPropertyRelative("id").stringValue;
                SerializedProperty title = entry.FindPropertyRelative("title"), line = entry.FindPropertyRelative("line");
                if (!UiFixTable.TipsWere.Any(w => w.id == id && w.title == title.stringValue && w.line == line.stringValue)) continue;
                var now = TipTable.All.First(t => t.id == id);
                Debug.Log($"texts: {Tips} ▸ {id}: \"{title.stringValue}: {line.stringValue}\" is now \"{now.title}: {now.line}\"");
                title.stringValue = now.title;
                line.stringValue = now.line;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Changed(Component on, string what)
        {
            EditorUtility.SetDirty(on);
            PrefabUtility.RecordPrefabInstancePropertyModifications(on);
            EditorSceneManager.MarkSceneDirty(on.gameObject.scene);
            Debug.Log("texts: " + what + ".", on);
        }

        private static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.01f;
    }
}
