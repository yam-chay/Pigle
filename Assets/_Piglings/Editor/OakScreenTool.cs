using System.Linq;
using Piglings.Presentation;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The oak on the night map (#164), in one click:
    ///   Piglings ▸ Oak ▸ Set up the oak's screen
    /// Sets the sheet's import settings (Art/Oak/oak_sheet.png, art round 13, it comes outside git), makes one object, "Oak", with OakGarden and OakView,
    /// and links it to the flow, the camera, the keys, the map's moon and the sound. Safe to run again: the object is found, not made twice, and keeps
    /// every number that was tuned; only empty references are filled in. Test build ▸ Set up open scene runs it.
    ///   Piglings ▸ Oak ▸ Back to before the oak's screen: the object off (not deleted) and out of the links; what hangs stays, and still plays.
    /// The next Test build sets it up again. One Undo step each. It doesn't save the scene.
    /// </summary>
    internal static class OakScreenTool
    {
        private const string Step = "The oak's screen", ObjectName = "Oak", PigName = "RoomPig";
        private const string Sheet = "Assets/_Piglings/Art/Oak/oak_sheet.png";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        [MenuItem("Piglings/Oak/Set up the oak's screen")]
        private static void Menu()
        {
            if (SetUp() > 0) return;
            GameFontTool.LinkWords();      // the letters' outline, if the font is there already
            Debug.Log("oak's screen: set up. Pull the cord, then touch the oak left of the barn. F2 ▸ THE OAK gives apples. Look, then save the scene.");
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
            var moon = One<NightMoon>();
            var touch = One<WorldTouch>();
            if (session == null || flow == null || director == null || moon == null || touch == null)
                return Missing("the scene's NightSession, NightFlow, CameraDirector, NightMoon or WorldTouch (open TestNight, and run Set up the loop without buttons first)");

            int problems = Import();
            var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(Sheet);
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            if (unlit == null) problems += Missing(UnlitMaterial);
            var pig = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == PigName);
            if (pig == null) problems += Missing($"the barn room's pig ({PigName}): the oak works without him");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(Step);
            int group = Undo.GetCurrentGroup();
            var garden = One<OakGarden>();
            if (garden == null)
            {
                var made = new GameObject(ObjectName, typeof(OakGarden));
                Undo.RegisterCreatedObjectUndo(made, Step);
                garden = made.GetComponent<OakGarden>();
            }
            else if (!garden.gameObject.activeSelf)
            {
                Undo.RecordObject(garden.gameObject, Step);
                garden.gameObject.SetActive(true);
            }
            if (!garden.TryGetComponent<OakView>(out var view)) view = Undo.AddComponent<OakView>(garden.gameObject);

            Fill(garden, ("session", session), ("flow", flow), ("director", director), ("cam", director.GetComponent<Camera>()), ("moon", moon));
            Fill(view, ("garden", garden), ("session", session), ("roomPig", pig), ("sheet", sheet), ("material", unlit));
            foreach (var user in new Component[] { flow, director, touch, One<NightMoonView>(), One<AudioDirector>() })
                if (user != null) Fill(user, ("oak", garden));
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            if (problems > 0) Debug.LogError($"oak's screen: {problems} thing(s) missing, see the errors above. Copy the files in and run this again.");
            return problems;
        }

        [MenuItem("Piglings/Oak/Back to before the oak's screen")]
        private static void Back()
        {
            if (EditorApplication.isPlaying) { Missing("Edit mode: leave Play mode first"); return; }
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Back to before the oak's screen");
            int group = Undo.GetCurrentGroup();
            foreach (var garden in roots.SelectMany(r => r.GetComponentsInChildren<OakGarden>(true)))
            {
                Undo.RecordObject(garden.gameObject, Step);
                garden.gameObject.SetActive(false);
            }
            foreach (var user in roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
                if (user is NightFlow || user is CameraDirector || user is WorldTouch || user is NightMoonView || user is AudioDirector) Write(user, false, ("oak", null));
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("oak's screen: off. What hangs stays and still plays (F2 ▸ THE OAK). Test build ▸ Set up open scene would set it up again.");
        }

        private static int Missing(string what) { Debug.LogError("oak's screen: missing " + what); return 1; }
        private static void Fill(Object target, params (string field, Object value)[] values) => Write(target, true, values);

        private static void Write(Object target, bool onlyEmpty, params (string field, Object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var p = so.FindProperty(field);
                if (p == null) { Debug.LogError($"oak's screen: {target.GetType().Name} has no field '{field}'"); continue; }
                if (!onlyEmpty || p.objectReferenceValue == null) p.objectReferenceValue = value;
            }
            so.ApplyModifiedProperties();
        }

        // A plain texture: OakView cuts it by OakSheet, so there is nothing to slice by hand.
        private static int Import()
        {
            if (!(AssetImporter.GetAtPath(Sheet) is TextureImporter importer)) return Missing(Sheet + " (art round 13)");
            importer.GetSourceTextureWidthAndHeight(out int wide, out int high);
            int problems = wide == OakSheet.Wide && high == OakSheet.High ? 0 : Missing($"the oak_sheet.png that belongs to this code ({OakSheet.Wide}×{OakSheet.High}, this one is {wide}×{high})");
            if (importer.textureType == TextureImporterType.Default && importer.mipmapEnabled && importer.alphaIsTransparency && importer.wrapMode == TextureWrapMode.Clamp
                && importer.filterMode == FilterMode.Bilinear && importer.npotScale == TextureImporterNPOTScale.None && importer.maxTextureSize == OakSheet.Wide) return problems;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = OakSheet.Wide;
            importer.SaveAndReimport();
            return problems;
        }
    }
}
