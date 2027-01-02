using System.Collections.Generic;
using System.Linq;
using Piglings.Definitions;
using UnityEditor;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The linear run of nights (#135) in one click: 15 nights, each with one new thing (a floor, a wider wall, a new peg, one more hour,
    /// faster wolfbots).
    ///   Piglings ▸ Nights ▸ Set up the 15 linear nights
    /// Makes the missing Night_*.asset files, puts all 15 on the Campaign in order, and gives each its width in WideBarn.asset. Night_01, 02
    /// and 03 are nights 3, 7 and 12: their files aren't changed, and they keep what their dawns unlock, so a save keeps its pegs and
    /// walls. Run Piglings ▸ Wide barn ▸ Set up open scene first (once). Safe to run again: night files already there keep their numbers.
    ///   Piglings ▸ Nights ▸ Back to the three nights: the Campaign as it was. The new night files stay.
    /// The numbers were simulated (#135), not played: a player who waits for a column of wolfbots passes most nights in 1 to 3 tries.
    /// </summary>
    internal static class LinearNightsTool
    {
        private const string Defs = "Assets/_Piglings/Definitions/";

        private readonly struct Row
        {
            public readonly string File, Id; public readonly int Floors, Wider; public readonly float Climb, Every; public readonly int[] Targets;
            public Row(string file, string id, int floors, int wider, float climb, float every, params int[] targets)
            {
                File = file; Id = id; Floors = floors; Wider = wider; Climb = climb; Every = every; Targets = targets;
            }
            /// <summary>One of the three nights from before: only its place and width are ours.</summary>
            public bool Old => Id == null;   // its floors, spawns and targets below are only a copy, to read the steps
        }

        // The run as #135 made it. Since then OnboardingTool changed the first nights (#190: night 4's third floor, each slice with its peg) and the
        // goals are BaselineTable's.
        // Climb: × the usual speed, only where the wall is wider (it gives back the time a wide wall costs, #129).
        private static readonly Row[] Nights =
        {
            // One step per line. Order: file, id, floors, hold columns more, climb, seconds between wolfbots, the hours' targets.
            new Row("Night_First",       "night_first",        2, 0, 0f,    1f,   400, 900, 1500),                                   // the start: 3 short hours
            new Row("Night_FourthHour",  "night_fourth_hour",  2, 0, 0f,    1f,   500, 1000, 1800, 3000),                            // + an hour (4)
            new Row("Night_01",          null,                 2, 0, 0f,    1f,   500, 1000, 2000, 5000, 10000),                     // + an hour (5). Gives Bomb
            new Row("Night_Bomb",        "night_bomb",         2, 0, 0f,    1f,   500, 1250, 3000, 6500, 12500),                     // play with Bomb
            new Row("Night_ThirdFloor",  "night_third_floor",  3, 0, 0f,    1f,   750, 2000, 4500, 9500, 18000),                     // + a floor (3)
            new Row("Night_Faster",      "night_faster",       3, 0, 0f,    0.8f, 1000, 2500, 5500, 12000, 25000),                   // more wolfbots
            new Row("Night_02",          null,                 3, 0, 0f,    0.8f, 1000, 2500, 5000, 10000, 20000, 50000),            // + an hour (6). Gives Splitter
            new Row("Night_Splitter",    "night_splitter",     3, 0, 0f,    0.8f, 1000, 2500, 6000, 13000, 28000, 55000),            // play with Splitter
            new Row("Night_Wider",       "night_wider",        3, 1, 0.8f,  0.8f, 1000, 2750, 6500, 14000, 30000, 57000),            // a wider wall
            new Row("Night_FourthFloor", "night_fourth_floor", 4, 1, 0.8f,  0.8f, 1500, 3500, 8000, 17000, 36000, 68000),            // + a floor (4)
            new Row("Night_Crowd",       "night_crowd",        4, 1, 0.8f,  0.6f, 1500, 4000, 9000, 19000, 40000, 75000),            // more wolfbots
            new Row("Night_03",          null,                 4, 1, 0.8f,  0.6f, 2500, 5000, 10000, 20000, 40000, 60000, 100000),   // + an hour (7). Gives Gravity
            new Row("Night_Gravity",     "night_gravity",      4, 1, 0.8f,  0.6f, 3000, 6000, 12000, 23000, 44000, 70000, 105000),   // play with Gravity
            new Row("Night_WiderStill",  "night_wider_still",  4, 2, 0.65f, 0.6f, 3000, 6500, 13000, 25000, 47000, 74000, 110000),   // wider still
            new Row("Night_FifthFloor",  "night_fifth_floor",  5, 2, 0.65f, 0.6f, 3500, 7000, 14000, 27000, 51000, 80000, 120000),   // + a floor (5): the last
        };

        private static readonly (string file, float climb)[] Before = { ("Night_01", 0f), ("Night_02", 0.8f), ("Night_03", 0.65f) };   // climbs: WideBarnTool's

        [MenuItem("Piglings/Nights/Set up the 15 linear nights")]
        public static void SetUp()
        {
            if (!Ready(out var campaign, out var wide)) return;
            var model = Night("Night_01");
            var gravity = AssetDatabase.LoadAssetAtPath<PegDefinition>(Defs + "Peg_Gravity.asset");
            foreach (var row in Nights)
                if (row.Old && Night(row.File) == null) { Debug.LogError($"nights: missing {Defs}{row.File}.asset. Nothing was changed."); return; }

            int made = 0;
            foreach (var row in Nights) if (!row.Old && Night(row.File) == null) { Make(row, model); made++; }

            var so = new SerializedObject(campaign);
            var list = so.FindProperty("nights");
            var gifts = Gifts(list);
            // The order a save from before knows its night by. Written once, from the campaign as it was.
            var before = so.FindProperty("nightsBefore");
            if (before.arraySize == 0)
            {
                before.arraySize = list.arraySize;
                for (int i = 0; i < list.arraySize; i++)
                    before.GetArrayElementAtIndex(i).objectReferenceValue = list.GetArrayElementAtIndex(i).FindPropertyRelative("night").objectReferenceValue;
            }
            if (gravity == null) Debug.LogWarning("nights: no Peg_Gravity.asset yet, so night 12 gives nothing. Run Piglings ▸ Test build ▸ Set up open scene, then this again.");
            Write(list, Nights.Select(n => Night(n.File)).ToList(), gifts);
            // The gravity peg comes with Night_03's dawn (it's already there after Test build ▸ Set up open scene).
            var last = list.GetArrayElementAtIndex(System.Array.FindIndex(Nights, n => n.File == "Night_03")).FindPropertyRelative("unlocksOnDawn");
            if (last.objectReferenceValue == null) last.objectReferenceValue = gravity;
            so.ApplyModifiedPropertiesWithoutUndo();

            var w = new SerializedObject(wide);
            foreach (var row in Nights) SetWidth(w.FindProperty("nights"), Night(row.File), true, row.Wider, row.Climb);
            w.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log($"nights: {Nights.Length} nights on the Campaign, {made} new file(s) made. A save keeps its dawns, pegs and walls; Night_01, 02 and 03 are nights 3, 7 and 12 now.");
        }

        [MenuItem("Piglings/Nights/Back to the three nights")]
        public static void Restore()
        {
            if (!Ready(out var campaign, out var wide)) return;
            var nights = Before.Select(b => Night(b.file)).ToList();
            if (nights.Contains(null)) { Debug.LogError("nights: Night_01, 02 or 03 is missing. Nothing was changed."); return; }
            var so = new SerializedObject(campaign);
            var list = so.FindProperty("nights");
            Write(list, nights, Gifts(list));
            so.ApplyModifiedPropertiesWithoutUndo();
            var w = new SerializedObject(wide);
            for (int i = 0; i < Before.Length; i++) SetWidth(w.FindProperty("nights"), nights[i], false, 0, Before[i].climb);
            w.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("nights: the three nights are back. The new night files are still there.");
        }

        private static bool Ready(out CampaignDefinition campaign, out WideBarnDefinition wide)
        {
            campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(Defs + "Campaign.asset");
            wide = AssetDatabase.LoadAssetAtPath<WideBarnDefinition>(Defs + "WideBarn.asset");
            if (EditorApplication.isPlaying) { Debug.LogError("nights: leave Play mode first."); return false; }
            if (campaign == null) { Debug.LogError("nights: missing " + Defs + "Campaign.asset"); return false; }
            if (wide == null) { Debug.LogError("nights: missing WideBarn.asset. Run Piglings ▸ Wide barn ▸ Set up open scene first, then this again."); return false; }
            return true;
        }

        private static NightDefinition Night(string file) => AssetDatabase.LoadAssetAtPath<NightDefinition>($"{Defs}{file}.asset");

        // Everything not in the table (the wolfbot, the wall, the hour multipliers) is night 1's.
        private static void Make(Row row, NightDefinition model)
        {
            var night = Object.Instantiate(model);
            night.name = row.File;
            var so = new SerializedObject(night);
            so.FindProperty("id").stringValue = row.Id;
            so.FindProperty("towerHeight").intValue = row.Floors;
            so.FindProperty("spawnInterval").floatValue = row.Every;
            var targets = so.FindProperty("thresholds");
            targets.arraySize = row.Targets.Length;
            for (int i = 0; i < row.Targets.Length; i++) targets.GetArrayElementAtIndex(i).intValue = row.Targets[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(night, $"{Defs}{row.File}.asset");
        }

        // What each night's dawn gives now, by night: it moves with its night.
        private static Dictionary<Object, (Object peg, Object[] slices)> Gifts(SerializedProperty list)
        {
            var gifts = new Dictionary<Object, (Object, Object[])>();
            for (int i = 0; i < list.arraySize; i++)
            {
                var entry = list.GetArrayElementAtIndex(i);
                var night = entry.FindPropertyRelative("night").objectReferenceValue;
                if (night == null || gifts.ContainsKey(night)) continue;
                var slices = entry.FindPropertyRelative("slicesOnDawn");
                gifts[night] = (entry.FindPropertyRelative("unlocksOnDawn").objectReferenceValue,
                                Enumerable.Range(0, slices.arraySize).Select(k => slices.GetArrayElementAtIndex(k).objectReferenceValue).ToArray());
            }
            return gifts;
        }

        private static void Write(SerializedProperty list, List<NightDefinition> nights, Dictionary<Object, (Object peg, Object[] slices)> gifts)
        {
            list.arraySize = nights.Count;
            for (int i = 0; i < nights.Count; i++)
            {
                var entry = list.GetArrayElementAtIndex(i);
                bool has = gifts.TryGetValue(nights[i], out var gift);
                entry.FindPropertyRelative("night").objectReferenceValue = nights[i];
                entry.FindPropertyRelative("unlocksOnDawn").objectReferenceValue = has ? gift.peg : null;
                var slices = entry.FindPropertyRelative("slicesOnDawn");
                slices.arraySize = has ? gift.slices.Length : 0;
                for (int k = 0; k < slices.arraySize; k++) slices.GetArrayElementAtIndex(k).objectReferenceValue = gift.slices[k];
            }
        }

        // Finds the night's entry or adds one. Its other numbers (spawns, targets) stay.
        private static void SetWidth(SerializedProperty list, NightDefinition night, bool own, int wider, float climb)
        {
            SerializedProperty entry = null;
            for (int i = 0; i < list.arraySize && entry == null; i++)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("night").objectReferenceValue == night) entry = list.GetArrayElementAtIndex(i);
            if (entry == null)
            {
                list.arraySize++;
                entry = list.GetArrayElementAtIndex(list.arraySize - 1);   // Unity copies the entry before it: start clean
                entry.FindPropertyRelative("night").objectReferenceValue = night;
                entry.FindPropertyRelative("spawnInterval").floatValue = 0f;
                entry.FindPropertyRelative("thresholds").arraySize = 0;
            }
            entry.FindPropertyRelative("ownWidth").boolValue = own;
            entry.FindPropertyRelative("extraColumns").intValue = wider;
            entry.FindPropertyRelative("climbSpeed").floatValue = climb;
        }
    }
}
