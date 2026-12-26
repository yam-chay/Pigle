using System.Linq;
using Piglings.Definitions;
using Piglings.Events;
using Piglings.Presentation;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The trial of #149, in one click: Piglings ▸ Walls ▸ Set up walls and gravel (trial).
    /// Gives straw, wood and brick what they add to their peg, makes Throwable_Gravel from the stone and adds it to the campaign's weapons,
    /// and puts the straw's fire in the open scene. The numbers are the simulation's starting ones. Run once: a wall that already has an
    /// effect and a gravel that is already there keep their tuning. It doesn't save the scene.
    /// Take the trial out: Piglings ▸ Walls ▸ Switch the walls off (every wall is red again; gravel stays in the pile's picker).
    /// </summary>
    internal static class WallsTool
    {
        private const string Defs = "Assets/_Piglings/Definitions/";
        private const string Gravel = Defs + "Throwable_Gravel.asset", RootName = "Wall effects";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        [MenuItem("Piglings/Walls/Set up walls and gravel (trial)")]
        private static void SetUp()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("walls: leave Play mode first."); return; }
            int problems = 0;
            problems += Wall("straw", WallEffect.Burns, 0, 0, 0.06f, 0.3f, Vector2.zero, new Color(1f, 0.55f, 0.15f), Vector2.one);
            problems += Wall("wood", WallEffect.Splinters, 2, 4, 0.06f, 0.3f, new Vector2(2.2f, 2.5f), new Color(0.78f, 0.55f, 0.32f), new Vector2(2.4f, 0.5f));
            // One brick, not two: with two, an all-brick tower won night 8 57 times out of 100 in the simulation, against 3 on red.
            problems += Wall("brick", WallEffect.BricksUp, 1, 0, 0.12f, 3f, new Vector2(1.2f, 1.5f), new Color(0.78f, 0.30f, 0.20f), new Vector2(1.2f, 0.7f));
            problems += MakeGravel();
            problems += Fire();
            AssetDatabase.SaveAssets();
            if (problems == 0) Debug.Log("walls: the three walls, the gravel and the fire are set. Save the scene and play.");
            else Debug.LogError($"walls: {problems} thing(s) missing, see the errors above.");
        }

        [MenuItem("Piglings/Walls/Switch the walls off")]
        private static void Off()
        {
            foreach (var kind in new[] { "straw", "wood", "brick" })
            {
                var slice = AssetDatabase.LoadAssetAtPath<WallSliceDefinition>($"{Defs}Slice_barn_{kind}.asset");
                if (slice == null) continue;
                var so = new SerializedObject(slice);
                so.FindProperty("effect").intValue = (int)WallEffect.None;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("walls: all of them are red walls again.");
        }

        private static int Missing(string what) { Debug.LogError("walls: missing " + what); return 1; }

        private static int Wall(string kind, WallEffect effect, int pieces, int touches, float radius, float mass, Vector2 speed, Color colour, Vector2 shape)
        {
            string path = $"{Defs}Slice_barn_{kind}.asset";
            var slice = AssetDatabase.LoadAssetAtPath<WallSliceDefinition>(path);
            if (slice == null) return Missing(path);
            if (slice.Effect == effect) return 0;
            var so = new SerializedObject(slice);
            so.FindProperty("effect").intValue = (int)effect;
            so.FindProperty("pieces").intValue = pieces;
            so.FindProperty("touchesPerChain").intValue = touches;
            so.FindProperty("pieceRadius").floatValue = radius;
            so.FindProperty("pieceMass").floatValue = mass;
            so.FindProperty("pieceSpeed").vector2Value = speed;
            so.FindProperty("pieceSeconds").floatValue = 6f;
            so.FindProperty("pieceColour").colorValue = colour;
            so.FindProperty("pieceShape").vector2Value = shape;
            so.ApplyModifiedPropertiesWithoutUndo();
            return 0;
        }

        // The stone's own asset copied, so it has its pictures and trails until the gravel is drawn.
        private static int MakeGravel()
        {
            var gravel = AssetDatabase.LoadAssetAtPath<ThrowableDefinition>(Gravel);
            if (gravel == null)
            {
                if (!AssetDatabase.CopyAsset(Defs + "Throwable_Stone.asset", Gravel)) return Missing(Defs + "Throwable_Stone.asset");
                gravel = AssetDatabase.LoadAssetAtPath<ThrowableDefinition>(Gravel);
                var so = new SerializedObject(gravel);
                so.FindProperty("id").stringValue = "gravel";
                so.FindProperty("displayName").stringValue = "Gravel";
                so.FindProperty("radius").floatValue = 0.055f;
                so.FindProperty("mass").floatValue = 0.25f;
                so.FindProperty("handfulDegrees").floatValue = 3.7f;
                so.FindProperty("handfulSpeedSpread").floatValue = 0.04f;
                // A smaller pile than the stone's grown one: with that one it won 98 nights out of 100 in the simulation.
                so.FindProperty("startStones").intValue = 10;
                var steps = so.FindProperty("evolutions");
                for (int i = 0; i < steps.arraySize; i++)
                {
                    var step = steps.GetArrayElementAtIndex(i);
                    step.FindPropertyRelative("stonesPerThrow").intValue = 3 + i;
                    step.FindPropertyRelative("refill").intValue = 2;
                    step.FindPropertyRelative("radiusScale").floatValue = 1f;
                }
                // It gets about twice the hits a night, so its levels stand twice as far apart.
                var levels = so.FindProperty("levels");
                for (int i = 0; i < levels.arraySize; i++) levels.GetArrayElementAtIndex(i).intValue *= 2;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            int added = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:CampaignDefinition"))
            {
                var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<CampaignDefinition>(AssetDatabase.GUIDToAssetPath(guid)));
                var more = so.FindProperty("moreWeapons");
                added++;
                if (Enumerable.Range(0, more.arraySize).Any(i => more.GetArrayElementAtIndex(i).objectReferenceValue == gravel)) continue;
                more.InsertArrayElementAtIndex(more.arraySize);
                more.GetArrayElementAtIndex(more.arraySize - 1).objectReferenceValue = gravel;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return added > 0 ? 0 : Missing("a campaign asset");
        }

        private static int Fire()
        {
            var session = Object.FindAnyObjectByType<NightSession>();
            var board = Object.FindAnyObjectByType<PegBoard>();
            if (session == null || board == null) return Missing("the scene's NightSession or PegBoard (open TestNight)");
            var view = Object.FindAnyObjectByType<WallFireView>();
            if (view == null)
            {
                var root = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(root, "Walls");
                view = Undo.AddComponent<WallFireView>(root);
            }
            var so = new SerializedObject(view);
            so.FindProperty("session").objectReferenceValue = session;
            so.FindProperty("board").objectReferenceValue = board;
            so.FindProperty("material").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            return 0;
        }
    }
}
