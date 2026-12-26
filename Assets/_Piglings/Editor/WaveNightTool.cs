using System.Linq;
using Piglings.Definitions;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// Wolfbots in groups on one night, and a faster climb on tall barns (#167). Runs inside Piglings ▸ Test build ▸ Set up open scene, or alone.
    ///  - Night 9: Groups on, a group about every 6 seconds. Written once: after that the night's Groups are yours, off too.
    ///  - Night 9's goals follow its Groups switch (BaselineTable.GroupGoals), as long as they are a tool's numbers.
    ///  - Balance Knobs ▸ Climb By Floors. Written only while all of it is 0 (never set).
    /// Numbers tuned by hand stay. Safe to run again.
    /// </summary>
    internal static class WaveNightTool
    {
        private const string Defs = "Assets/_Piglings/Definitions/";
        private static readonly string[] Floors = { "twoFloors", "threeFloors", "fourFloors", "fiveFloors" };

        [MenuItem("Piglings/Wolfbots/Groups on night 9, faster climb on tall barns")]
        private static void Menu() => Run(back: false);

        [MenuItem("Piglings/Wolfbots/Back to one by one, and the old climb")]
        private static void Back() => Run(back: true);

        private static void Run(bool back)
        {
            if (EditorApplication.isPlaying) { Debug.LogError("waves: leave Play mode first."); return; }
            int problems = SetUp(asked: true, back);
            AssetDatabase.SaveAssets();
            if (problems == 0) Debug.Log(back ? "waves: one by one again, and every barn climbs as before. Test build leaves it so." : "waves: set up.");
        }

        /// <summary>How many things are missing (each one is logged).</summary>
        /// <param name="asked">From its own menu: the switch is set even if it was set before.</param>
        public static int SetUp(bool asked = false, bool back = false) => Night(asked, back) + Climb(asked, back);

        private static int Night(bool asked, bool back)
        {
            string path = Defs + BaselineTable.GroupNight + ".asset";
            var night = AssetDatabase.LoadAssetAtPath<NightDefinition>(path);
            if (night == null) { Debug.LogError("waves: missing " + path); return 1; }
            var so = new SerializedObject(night);
            var on = so.FindProperty("groups.on");
            var seconds = so.FindProperty("groups.seconds");
            bool never = seconds.floatValue <= 0f && !on.boolValue;
            if (never) seconds.floatValue = 6f;
            if (never || asked) on.boolValue = !back;

            var goals = so.FindProperty("thresholds");
            var now = Enumerable.Range(0, goals.arraySize).Select(i => goals.GetArrayElementAtIndex(i).intValue).ToArray();
            var row = BaselineTable.Nights.First(n => n.File == BaselineTable.GroupNight);
            int[] from = on.boolValue ? row.After : BaselineTable.GroupGoals, to = on.boolValue ? BaselineTable.GroupGoals : row.After;
            // The goals from before the baseline are a tool's too: the groups' goals can go straight over them.
            if (on.boolValue && BaselineTable.StepFor(now, row.Before, to) == BaselineStep.Write) from = row.Before;
            var step = BaselineTable.StepFor(now, from, to);
            if (step == BaselineStep.Write)
            {
                goals.arraySize = to.Length;
                for (int i = 0; i < to.Length; i++) goals.GetArrayElementAtIndex(i).intValue = to[i];
                Debug.Log($"waves: {night.name} ▸ goals: {string.Join(", ", now)} → {string.Join(", ", to)}", night);
            }
            else if (step == BaselineStep.HandTuned && on.boolValue)
                Debug.LogWarning($"waves: {night.name}'s goals were tuned by hand, so they stay {string.Join(", ", now)}. For groups: {string.Join(", ", to)}.", night);
            so.ApplyModifiedProperties();   // with undo
            return 0;
        }

        private static int Climb(bool asked, bool back)
        {
            var session = Object.FindAnyObjectByType<NightSession>();
            if (session == null) { Debug.LogError("waves: no NightSession in the open scene. Open TestNight and run this again."); return 1; }
            var scene = new SerializedObject(session);
            var slot = scene.FindProperty("balanceKnobs");
            var knobs = slot.objectReferenceValue as BalanceKnobsDefinition;
            if (knobs == null)
            {
                const string path = Defs + "BalanceKnobs.asset";
                knobs = AssetDatabase.LoadAssetAtPath<BalanceKnobsDefinition>(path);
                if (knobs == null)
                {
                    knobs = ScriptableObject.CreateInstance<BalanceKnobsDefinition>();
                    AssetDatabase.CreateAsset(knobs, path);
                }
                slot.objectReferenceValue = knobs;
                scene.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
            }

            var so = new SerializedObject(knobs);
            var table = Floors.Select(f => so.FindProperty("climbByFloors." + f)).ToArray();
            bool never = table.All(p => p.floatValue <= 0f);
            bool plain = table.All(p => Mathf.Approximately(p.floatValue, 1f));
            bool ours = table.Select((p, i) => Mathf.Approximately(p.floatValue, BaselineTable.ClimbByFloors[i])).All(x => x);
            // All 1 is somebody's choice (or Back's), so only this tool's own menu goes over it.
            if (!(never || (asked && (back ? ours : plain)))) return 0;
            for (int i = 0; i < table.Length; i++) table[i].floatValue = back ? 1f : BaselineTable.ClimbByFloors[i];
            so.ApplyModifiedProperties();
            Debug.Log($"waves: {knobs.name} ▸ Climb By Floors (2, 3, 4, 5): {string.Join(", ", table.Select(p => p.floatValue.ToString("0.00")))}", knobs);
            return 0;
        }
    }
}
