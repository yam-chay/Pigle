using System.Linq;
using Piglings.Presentation;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The wolf's tree on the night map (#164), in one click:
    ///   Piglings ▸ Wolfbots ▸ Set up the wolf's tree's screen
    /// Sets the sheet's import settings (Art/WolfTree/wolftree_sheet.png, art round 17, it comes outside git), makes one object, "WolfTree", with WolfGarden
    /// and WolfTreeView, and links it to the flow, the camera, the keys, the map's wolfbots and the sound. Safe to run again: the object is found, not made
    /// twice, and keeps every number that was tuned; only empty references are filled in. Test build ▸ Set up open scene runs it.
    ///   Piglings ▸ Wolfbots ▸ Back to before the wolf's tree's screen: the object off (not deleted) and out of the links. The rules stay.
    /// A picture that is missing is only a warning: everything else is set up, and the tower isn't drawn until it is there. It doesn't save the scene.
    /// </summary>
    internal static class WolfTreeScreenTool
    {
        private const string Step = "The wolf's tree's screen", ObjectName = "WolfTree";
        private const string Sheet = "Assets/_Piglings/Art/WolfTree/wolftree_sheet.png", OakSheetFile = "Assets/_Piglings/Art/Oak/oak_sheet.png";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        [MenuItem("Piglings/Wolfbots/Set up the wolf's tree's screen")]
        private static void Menu()
        {
            if (SetUp() == 0) GameFontTool.LinkWords();      // the letters' outline, if the font is there already
        }

        /// <summary>How many things are missing (said in the console).</summary>
        public static int SetUp()
        {
            if (EditorApplication.isPlaying) return Missing("Edit mode: leave Play mode first");
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            T One<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();
            var session = One<NightSession>();
            var flow = One<NightFlow>();
            var director = One<CameraDirector>();
            var touch = One<WorldTouch>();
            if (session == null || flow == null || director == null || touch == null)
                return Missing("the scene's NightSession, NightFlow, CameraDirector or WorldTouch (open TestNight, and run Set up the loop without buttons first)");

            int problems = Import();
            var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(Sheet);
            var oakSheet = AssetDatabase.LoadAssetAtPath<Texture2D>(OakSheetFile);
            if (oakSheet == null) problems += Missing(OakSheetFile + " (art round 13), the demo's wall");
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            if (unlit == null) problems += Missing(UnlitMaterial);

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(Step);
            int group = Undo.GetCurrentGroup();
            var garden = One<WolfGarden>();
            if (garden == null)
            {
                var made = new GameObject(ObjectName, typeof(WolfGarden));
                Undo.RegisterCreatedObjectUndo(made, Step);
                garden = made.GetComponent<WolfGarden>();
            }
            else if (!garden.gameObject.activeSelf)
            {
                Undo.RecordObject(garden.gameObject, Step);
                garden.gameObject.SetActive(true);
            }
            if (!garden.TryGetComponent<WolfTreeView>(out var view)) view = Undo.AddComponent<WolfTreeView>(garden.gameObject);

            Fill(garden, ("session", session), ("flow", flow), ("director", director), ("cam", director.GetComponent<Camera>()));
            Fill(view, ("garden", garden), ("session", session), ("sheet", sheet), ("oakSheet", oakSheet), ("material", unlit));
            foreach (var user in new Component[] { flow, director, touch, One<NightMoonView>(), One<AudioDirector>() })
                if (user != null) Fill(user, ("wolfTree", garden));
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            if (problems > 0) Debug.LogWarning($"wolf's tree's screen: set up, but {problems} thing(s) missing, see the warnings above. Copy the files in and run this again.");
            else Debug.Log("wolf's tree's screen: set up. Pull the cord, then touch the wolfbots right of the barn. F2 ▸ THE WOLF'S TREE gives a tyre on any night. Look, then save the scene.");
            return problems;
        }

        [MenuItem("Piglings/Wolfbots/Back to before the wolf's tree's screen")]
        private static void Back()
        {
            if (EditorApplication.isPlaying) { Missing("Edit mode: leave Play mode first"); return; }
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Back to before the wolf's tree's screen");
            int group = Undo.GetCurrentGroup();
            foreach (var garden in roots.SelectMany(r => r.GetComponentsInChildren<WolfGarden>(true)))
            {
                Undo.RecordObject(garden.gameObject, Step);
                garden.gameObject.SetActive(false);
            }
            foreach (var user in roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
                if (user is NightFlow || user is CameraDirector || user is WorldTouch || user is NightMoonView || user is AudioDirector) Write(user, false, ("wolfTree", null));
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("wolf's tree's screen: off. The levels and the guests stay (F2 ▸ THE WOLF'S TREE). Test build ▸ Set up open scene would set it up again.");
        }

        private static int Missing(string what) { Debug.LogWarning("wolf's tree's screen: missing " + what); return 1; }
        private static void Fill(Object target, params (string field, Object value)[] values) => Write(target, true, values);

        private static void Write(Object target, bool onlyEmpty, params (string field, Object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var p = so.FindProperty(field);
                if (p == null) { Debug.LogError($"wolf's tree's screen: {target.GetType().Name} has no field '{field}'"); continue; }
                if (!onlyEmpty || p.objectReferenceValue == null) p.objectReferenceValue = value;
            }
            so.ApplyModifiedProperties();
        }

        // A plain texture: WolfTreeView cuts it by WolfTreeSheet, so there is nothing to slice by hand.
        private static int Import()
        {
            if (!(AssetImporter.GetAtPath(Sheet) is TextureImporter importer)) return Missing(Sheet + " (art round 17)");
            importer.GetSourceTextureWidthAndHeight(out int wide, out int high);
            int problems = wide == WolfTreeSheet.Wide && high == WolfTreeSheet.High ? 0 : Missing($"the wolftree_sheet.png that belongs to this code ({WolfTreeSheet.Wide}×{WolfTreeSheet.High}, this one is {wide}×{high})");
            if (importer.textureType == TextureImporterType.Default && importer.mipmapEnabled && importer.alphaIsTransparency && importer.wrapMode == TextureWrapMode.Clamp
                && importer.filterMode == FilterMode.Bilinear && importer.npotScale == TextureImporterNPOTScale.None && importer.maxTextureSize == WolfTreeSheet.Wide) return problems;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = WolfTreeSheet.Wide;
            importer.SaveAndReimport();
            return problems;
        }
    }
}
