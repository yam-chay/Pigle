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
    /// The barn fills the night's picture (#168), in one click:
    ///   Piglings ▸ Night ▸ The barn fills the picture
    /// No sky over the roof; the barn in the middle of the part between the board and the moon; the camera closer (Night Fill); the hours' stars and
    /// the moon in a column at the right edge; a chain's result up beside the roof; and what follows the picture's bottom gets the camera.
    /// Only numbers that are exactly the ones from before are changed: what was tuned by hand stays, so it is safe to run again.
    /// Test build ▸ Set up open scene runs it too, after the board and the stars.
    ///   Piglings ▸ Night ▸ Back to before the barn filled the picture: the numbers from before, all of them. The next Test build sets it up again.
    /// One Undo step each for the scene. It doesn't save the scene.
    /// </summary>
    internal static class BarnFillsTool
    {
        private const string Step = "The barn fills the picture";
        private const string Stars = "Assets/_Piglings/Definitions/NightStars.asset";

        /// <summary>One number: where it is, before and after.</summary>
        private readonly struct Number
        {
            public readonly string Field; public readonly float Before, After;
            public Number(string field, float before, float after) { Field = field; Before = before; After = after; }
        }

        // The free part: the board ends at 0.227 of the picture, the moon's halo starts at about 0.88.
        private static readonly Number[] Place = { new Number("nightFreeFrom", 0f, 0.25f), new Number("nightFreeTo", 1f, 0.84f), new Number("nightFill", 0f, 0f) };
        private const float TriedFill = 0.5f;   // tried on 2026-12-26: it cut the ground floor, and the whole barn has to be in the picture (Yam)
        private static readonly Number[] Sky = { new Number("nightSkyShare", 0.15f, 0.015f) };
        private static readonly Number[] Popups = { new Number("chainUnderStars", 0.234f, 0.06f), new Number("chainRightOpen", 0.96f, 0.885f), new Number("chainMinFontSize", 0.8f, 0.6f) };
        private static readonly Number[] Sizes = { new Number("haloSize", 210f, 170f), new Number("haloGrows", 90f, 60f), new Number("haloStrength", 0.6f, 0.45f) };
        private static readonly Vector2 SetsBefore = new Vector2(1802f, 880f), BendBefore = new Vector2(1866f, 500f);
        private static readonly Vector2 SetsAfter = new Vector2(StarPlaces.SetsX, StarPlaces.SetsY), BendAfter = new Vector2(StarPlaces.BendX, StarPlaces.BendY);

        [MenuItem("Piglings/Night/The barn fills the picture")]
        private static void Menu() => SetUp();

        [MenuItem("Piglings/Night/Back to before the barn filled the picture")]
        private static void Back() => Run(false);

        /// <summary>How many things are missing (said in the console).</summary>
        public static int SetUp() => Run(true);

        private static int Run(bool fills)
        {
            if (EditorApplication.isPlaying) return Missing("Edit mode: leave Play mode first");
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            T One<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();
            var director = One<CameraDirector>();
            var popups = One<ScorePopupSpawner>();
            var thrower = One<PegThrower>();
            var panel = One<DebugPanel>();
            if (director == null || popups == null) return Missing("the scene's CameraDirector or ScorePopupSpawner (open TestNight)");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(Step);
            int group = Undo.GetCurrentGroup(), problems = 0;

            var camera = new SerializedObject(director);
            // The barn's place and the fill go together: 0 may be a Fill somebody chose, but not with the barn's place from before.
            if (!fills || Place.Take(2).All(n => Same(camera, n.Field, n.Before))) foreach (var n in Place) Set(camera, n, fills, force: true);
            else if (Same(camera, "nightFill", TriedFill)) camera.FindProperty("nightFill").floatValue = 0f;
            foreach (var n in Sky) Set(camera, n, fills, force: !fills);
            if (!fills) camera.FindProperty("nightFloorsCut").intValue = 1;
            camera.ApplyModifiedProperties();

            var chain = new SerializedObject(popups);
            foreach (var n in Popups) Set(chain, n, fills, force: !fills);
            chain.ApplyModifiedProperties();

            if (thrower != null) Wire(thrower, director); else problems += Missing("the scene's PegThrower");
            if (panel != null) Wire(panel, director); else problems += Missing("the scene's DebugPanel (no Fill slider without it)");
            problems += Column(fills);

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (problems == 0) Debug.Log(fills
                ? $"night picture: the barn fills it (Night Fill {camera.FindProperty("nightFill").floatValue:0.00}). F2 in a running night has a slider for it. Look, then save the scene."
                : "night picture: back to before. Test build ▸ Set up open scene would set it up again.");
            return problems;
        }

        // The stars' places, a set per night length, and where the moon sets.
        private static int Column(bool fills)
        {
            var asset = AssetDatabase.LoadAssetAtPath<NightStarsDefinition>(Stars);
            if (asset == null) return Missing(Stars + ": run Piglings ▸ Night ▸ Set up the board and the stars first");
            var so = new SerializedObject(asset);
            Undo.RecordObject(asset, Step);
            var sets = so.FindProperty("sets");
            for (int i = 0; i < sets.arraySize; i++)
            {
                var stars = sets.GetArrayElementAtIndex(i).FindPropertyRelative("stars");
                if (stars.arraySize == 0) continue;
                float[] before = StarPlaces.For(stars.arraySize), after = StarPlaces.Column(stars.arraySize);
                if (fills && !Same(stars, before)) continue;      // moved by hand, or already the column
                var to = fills ? after : before;
                for (int k = 0; k < stars.arraySize; k++) stars.GetArrayElementAtIndex(k).vector2Value = new Vector2(to[k * 2], to[k * 2 + 1]);
            }
            Point(so.FindProperty("moonSetsAt"), SetsBefore, SetsAfter, fills);
            Point(so.FindProperty("moonSetsBy"), BendBefore, BendAfter, fills);
            foreach (var n in Sizes) Set(so, n, fills, force: !fills);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(asset);
            return 0;
        }

        private static bool Same(SerializedProperty stars, float[] places)
        {
            for (int k = 0; k < stars.arraySize; k++)
                if ((stars.GetArrayElementAtIndex(k).vector2Value - new Vector2(places[k * 2], places[k * 2 + 1])).sqrMagnitude > 0.01f) return false;
            return true;
        }

        private static void Point(SerializedProperty p, Vector2 before, Vector2 after, bool fills)
        {
            if (!fills) p.vector2Value = before;
            else if ((p.vector2Value - before).sqrMagnitude < 0.01f) p.vector2Value = after;
        }

        private static bool Same(SerializedObject so, string field, float value) => Mathf.Abs(so.FindProperty(field).floatValue - value) < 0.0005f;

        private static void Set(SerializedObject so, Number n, bool fills, bool force)
        {
            if (force || Same(so, n.Field, n.Before)) so.FindProperty(n.Field).floatValue = fills ? n.After : n.Before;
        }

        private static void Wire(Object target, CameraDirector director)
        {
            var so = new SerializedObject(target);
            so.FindProperty("director").objectReferenceValue = director;
            so.ApplyModifiedProperties();
        }

        private static int Missing(string what) { Debug.LogError("night picture: missing " + what); return 1; }
    }
}
