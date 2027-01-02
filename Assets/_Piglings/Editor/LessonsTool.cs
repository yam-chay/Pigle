using System.Linq;
using Piglings.Presentation;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The onboarding's lessons in the open scene (#190):
    ///   Piglings ▸ UI ▸ Set up the lessons
    /// One root, "Lessons", with the guide and the view that draws its tag and its ghost hand; and the three that ask it (the aim line, the moon's tag).
    /// Runs inside Test build ▸ Set up open scene, after the tooltips, whose wood it uses. Safe to run again: what was tuned on it stays, the references are
    /// set again. One Undo step. It doesn't save the scene.
    /// </summary>
    internal static class LessonsTool
    {
        private const string Step = "Lessons", RootName = "Lessons";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private static int _missing;

        [MenuItem("Piglings/UI/Set up the lessons")]
        private static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("lessons: leave Play mode first."); return; }
            if (SetUp() == 0) Debug.Log("lessons: set up. Save the scene. In Play mode F2 ▸ SAVE ▸ Lessons again starts them over.");
        }

        /// <summary>How many things are missing (each one is logged).</summary>
        public static int SetUp()
        {
            _missing = 0;
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            T One<T>() where T : Component
            {
                var found = roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();
                if (found == null) Missing("the scene's " + typeof(T).Name);
                return found;
            }

            var session = One<NightSession>();
            var flow = One<NightFlow>();
            var director = One<CameraDirector>();
            var tips = One<TipsView>();
            if (session == null || flow == null || director == null || tips == null)
            {
                Debug.LogError("lessons: open TestNight, and run Piglings ▸ Test build ▸ Set up open scene.");
                return _missing;
            }
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(Step);
            int group = Undo.GetCurrentGroup();
            var root = roots.FirstOrDefault(r => r.name == RootName);
            if (root == null)
            {
                root = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(root, Step);
            }
            var cam = director.GetComponent<Camera>();
            var pig = One<PigView>();
            var guide = Part<LessonGuide>(root);
            Set(guide, ("session", session), ("flow", flow), ("spawner", One<RobotSpawner>()), ("thrower", One<ThrowController>()), ("pegThrower", One<PegThrower>()), ("shelf", One<PegShelf>()), ("director", director),
                ("interaction", One<BarnInteraction>()),
                ("moon", One<NightMoon>()), ("oak", One<OakGarden>()), ("wolfTree", One<WolfGarden>()), ("hoist", One<SliceHoist>()), ("touch", One<WorldTouch>()), ("pig", pig != null ? pig.transform : null));
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            if (unlit == null) Missing(UnlitMaterial);
            Set(Part<LessonTags>(root), ("session", session), ("lessons", guide), ("tips", tips), ("board", One<NightScoreboard>()), ("touch", One<WorldTouch>()), ("flow", flow), ("cam", cam), ("material", unlit));
            var line = One<TrajectoryView>();
            if (line != null) Set(line, ("lessons", guide));
            var ways = One<WayTags>();
            if (ways != null) Set(ways, ("lessons", guide));
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            return _missing;
        }

        private static void Missing(string what) { Debug.LogError("lessons: missing " + what); _missing++; }

        private static T Part<T>(GameObject on) where T : Component
        {
            var part = on.GetComponent<T>();
            return part != null ? part : Undo.AddComponent<T>(on);
        }

        private static void Set(Object target, params (string field, Object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var p = so.FindProperty(field);
                if (p == null) { Missing($"{target.GetType().Name}'s field '{field}'"); continue; }
                p.objectReferenceValue = value;
            }
            so.ApplyModifiedProperties();
        }
    }
}
