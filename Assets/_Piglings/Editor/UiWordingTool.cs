using System.Linq;
using Piglings.Definitions;
using Piglings.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// One rule for capitals (UiWording) on every word that lives outside the code, in one click:
    ///   Piglings ▸ UI ▸ 4. One rule for capitals
    /// It goes over the UI Texts assets, then the texts typed into the open scene. A label that takes its words from the asset (UiTextLabel)
    /// gets the asset's words in the scene too, so the editor shows what the game does. Safe to run again; the scene part is one Undo step.
    /// It doesn't save the scene.
    /// </summary>
    internal static class UiWordingTool
    {
        /// <summary>
        /// The hour ladder's title stays up the whole hour (#139), so the hour doesn't "strike" there any more. Only the old words are changed: a title
        /// written by hand since then stays.
        /// </summary>
        public static int HourTitle()
        {
            int changed = 0;
            foreach (var path in AssetDatabase.FindAssets("t:UiTextsDefinition").Select(AssetDatabase.GUIDToAssetPath))
            {
                var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<UiTextsDefinition>(path));
                var title = so.FindProperty("hourTitle");
                if (title.stringValue != "HOUR {hour} STRIKES · ×{mult}") continue;
                title.stringValue = "HOUR {hour} · ×{mult}";
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log($"capitals: {path} ▸ hourTitle is now \"{title.stringValue}\"");
                changed++;
            }
            if (changed > 0) AssetDatabase.SaveAssets();
            return changed;
        }

        [MenuItem("Piglings/UI/4. One rule for capitals")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("capitals: leave Play mode first."); return; }
            int assets = 0, scene = 0;
            assets += HourTitle();
            foreach (var path in AssetDatabase.FindAssets("t:UiTextsDefinition").Select(AssetDatabase.GUIDToAssetPath))
            {
                var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<UiTextsDefinition>(path));
                var p = so.GetIterator();
                while (p.NextVisible(true))
                {
                    if (p.propertyType != SerializedPropertyType.String) continue;
                    string now = UiWording.Fix(p.stringValue);
                    if (now == p.stringValue) continue;
                    Debug.Log($"capitals: {path} ▸ {p.name}: \"{p.stringValue}\" is now \"{now}\"");
                    p.stringValue = now;
                    assets++;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();

            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    string now = UiWording.Fix(text.text);
                    if (text.TryGetComponent(out UiTextLabel label))
                    {
                        var so = new SerializedObject(label);
                        var words = so.FindProperty("texts").objectReferenceValue as UiTextsDefinition;
                        string said = words != null ? words.Label((UiLabel)so.FindProperty("key").intValue) : null;
                        if (!string.IsNullOrEmpty(said)) now = said;
                    }
                    if (now == text.text) continue;
                    Undo.RecordObject(text, "One rule for capitals");
                    Debug.Log($"capitals: {text.name}: \"{text.text}\" is now \"{now}\"", text);
                    text.text = now;
                    EditorUtility.SetDirty(text);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(text);
                    EditorSceneManager.MarkSceneDirty(text.gameObject.scene);
                    scene++;
                }
            Debug.Log($"capitals: {assets} text(s) changed in the UI Texts, {scene} in the open scene. Save the scene to keep them.");
        }
    }
}
