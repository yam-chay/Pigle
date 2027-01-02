using System.Linq;
using Piglings.Definitions;
using UnityEditor;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The balance baseline (#160) on the assets: the nights' goals and a stone pile that grows slower. A starting point, not the
    /// final balance; the numbers and where they come from are in BaselineTable.
    ///   Piglings ▸ Balance ▸ Set the baseline (Test build ▸ Set up open scene runs it too)
    ///   Piglings ▸ Balance ▸ Back to before the baseline
    /// Each asset is changed only while it has exactly the numbers the other side wrote: one that was tuned by hand keeps its own, and
    /// the Console says so. Safe to run again. It touches no scene.
    /// </summary>
    internal static class BaselineTool
    {
        private const string Defs = "Assets/_Piglings/Definitions/";

        [MenuItem("Piglings/Balance/Set the baseline")]
        private static void Menu() => Run(back: false);

        [MenuItem("Piglings/Balance/Back to before the baseline")]
        private static void Back() => Run(back: true);

        private static void Run(bool back)
        {
            if (EditorApplication.isPlaying) { Debug.LogError("baseline: leave Play mode first."); return; }
            SetUp(back);
            AssetDatabase.SaveAssets();
        }

        /// <summary>How many assets were missing.</summary>
        public static int SetUp(bool back = false)
        {
            int problems = 0, written = 0, kept = 0;
            foreach (var night in BaselineTable.Nights)
                problems += Set<NightDefinition>(night.File, "thresholds", night.Before, night.After, back, ref written, ref kept, night.IsEarlier);
            problems += Set<ThrowableDefinition>("Throwable_Stone", "levels", BaselineTable.StoneBefore, BaselineTable.StoneAfter, back, ref written, ref kept, BaselineTable.IsEarlierStone);
            problems += Set<ThrowableDefinition>("Throwable_Gravel", "levels", BaselineTable.GravelBefore, BaselineTable.GravelAfter, back, ref written, ref kept, BaselineTable.IsEarlierGravel);
            WideBarnGoals();
            Debug.Log($"baseline: {written} asset(s) changed, {kept} left as tuned by hand." + (back ? " Back to before." : " A starting point from a simulation, not the final balance."));
            return problems;
        }

        private static int Set<T>(string file, string field, int[] before, int[] after, bool back, ref int written, ref int kept,
                                  System.Func<int[], bool> isEarlier = null) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>($"{Defs}{file}.asset");
            if (asset == null) { Debug.LogError($"baseline: missing {Defs}{file}.asset"); return 1; }
            var so = new SerializedObject(asset);
            var list = so.FindProperty(field);
            var now = Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).intValue).ToArray();
            var to = back ? before : after;
            bool groups = BaselineTable.IsGroupGoals(file, now);   // WaveNightTool's, not somebody's own
            if (groups && !back) return 0;
            switch (BaselineTable.StepFor(now, groups || (isEarlier != null && isEarlier(now)) ? now : back ? after : before, to))
            {
                case BaselineStep.HandTuned:
                    kept++;
                    Debug.LogWarning($"baseline: {file} ▸ {field} was tuned by hand, so it stays {Text(now)}. The baseline's: {Text(to)}.", asset);
                    break;
                case BaselineStep.Write:
                    list.arraySize = to.Length;
                    for (int i = 0; i < to.Length; i++) list.GetArrayElementAtIndex(i).intValue = to[i];
                    so.ApplyModifiedProperties();   // with undo
                    written++;
                    Debug.Log($"baseline: {file} ▸ {field}: {Text(now)} → {Text(to)}", asset);
                    break;
            }
            return 0;
        }

        // A wide night can have goals of its own, and those win over the night's.
        private static void WideBarnGoals()
        {
            var wide = AssetDatabase.LoadAssetAtPath<WideBarnDefinition>(Defs + "WideBarn.asset");
            if (wide == null) return;
            foreach (var row in BaselineTable.Nights)
            {
                var night = AssetDatabase.LoadAssetAtPath<NightDefinition>($"{Defs}{row.File}.asset");
                if (night != null && !ReferenceEquals(wide.ThresholdsOf(night), night.Thresholds))
                    Debug.LogWarning($"baseline: WideBarn ▸ Nights has its own goals for {row.File}, and the game uses those.", wide);
            }
        }

        private static string Text(int[] values) => string.Join(", ", values);
    }
}
