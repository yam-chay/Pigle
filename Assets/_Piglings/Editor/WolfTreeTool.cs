using Piglings.Definitions;
using UnityEditor;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The wolf's tree's asset (#164): WolfTree.asset (each kind's levels from WolfTreeTable, the nights with a tyre) and Campaign ▸ Wolf Tree. Runs
    /// inside Piglings ▸ Test build ▸ Set up open scene, or alone: Piglings ▸ Wolfbots ▸ Set up the wolf's tree. No scene parts. After the kinds.
    /// Safe to run again: only what is missing is made; falls, words and numbers that are there stay. To take a kind off the tree, empty its Robot
    /// field (a deleted entry comes back). Back to starting values is the one that overwrites.
    /// </summary>
    internal static class WolfTreeTool
    {
        private const string Defs = "Assets/_Piglings/Definitions/";
        private const string Tree = Defs + "WolfTree.asset";

        // What a level changes. Level 1 changes nothing, on purpose.
        private static WolfLevelEffect EffectOf(string kind, int level)
        {
            switch (kind + level)
            {
                case "wolfbot_basic2": return new PlainWolfLevel { climb = 1.03f, goesThrough = 0.8f, mass = 2f };
                case "wolfbot_basic3": return new PlainWolfLevel { climb = 1.06f, goesThrough = 1f, mass = 3f, size = 1.25f };
                case "wolfbot_jumper2": return new JumperWolfLevel { leap = 1.4f, bounce = 0.75f };
                case "wolfbot_jumper3": return new JumperWolfLevel { leap = 1.6f, bounce = 0.9f, hopUp = 2.5f };
                case "wolfbot_dodger2": return new DodgerWolfLevel { offBalance = 0.6f, swing = 3f };
                case "wolfbot_dodger3": return new DodgerWolfLevel { offBalance = 0.6f, leaps = 2, swing = 5f };
                case "wolfbot_plungers2": return new PlungerWolfLevel { slip = 0.45f, pegLevel = 1, pegsAtMost = 1 };
                case "wolfbot_plungers3": return new PlungerWolfLevel { slip = 0f, pegLevel = 1, pegsAtMost = 2 };
                case "wolfbot_pathfinder2": return new PathfinderWolfLevel { climb = 1.1f, rest = 0.7f, pegsHeHits = 1 };
                case "wolfbot_pathfinder3": return new PathfinderWolfLevel { climb = 1.2f, rest = 0.5f, pegsHeHits = 3 };
                default: return null;
            }
        }

        [MenuItem("Piglings/Wolfbots/Set up the wolf's tree")]
        private static void Menu() => Run(false);

        [MenuItem("Piglings/Wolfbots/The wolf's tree back to starting values")]
        private static void Back()
        {
            if (EditorUtility.DisplayDialog("The wolf's tree", "Every level's falls, words and numbers, and the nights with a tyre, go back to their starting values.", "Back to starting values", "Cancel")) Run(true);
        }

        [MenuItem("Piglings/Wolfbots/No wolf's tree")]
        private static void Off()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("wolf's tree: leave Play mode first."); return; }
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(Defs + "Campaign.asset");
            if (campaign == null) { Missing(Defs + "Campaign.asset"); return; }
            Link(campaign, null);
            AssetDatabase.SaveAssets();
            Debug.Log("wolf's tree: off. Every wolfbot is as before, and there is no tyre. The asset and the saves stay; Set up the wolf's tree puts it back.");
        }

        private static void Run(bool overwrite)
        {
            if (EditorApplication.isPlaying) { Debug.LogError("wolf's tree: leave Play mode first."); return; }
            int problems = SetUp(overwrite);
            AssetDatabase.SaveAssets();
            if (problems == 0) Debug.Log("wolf's tree: set up. Try it with F2 ▸ THE WOLF'S TREE.");
        }

        /// <summary>How many things were missing (each one is logged).</summary>
        public static int SetUp(bool overwrite = false)
        {
            int problems = 0;
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(Defs + "Campaign.asset");
            if (campaign == null) return Missing(Defs + "Campaign.asset");
            var tree = AssetDatabase.LoadAssetAtPath<WolfTreeDefinition>(Tree);
            bool made = tree == null;
            if (made)
            {
                tree = ScriptableObject.CreateInstance<WolfTreeDefinition>();
                AssetDatabase.CreateAsset(tree, Tree);
                Debug.Log("wolf's tree: made " + Tree);
            }
            var so = new SerializedObject(tree);

            var kinds = so.FindProperty("kinds");
            foreach (var kind in WolfTreeTable.Kinds)
            {
                int at = IndexOf(kinds, kind.Title);
                if (at >= 0 && !overwrite) continue;
                var robot = AssetDatabase.LoadAssetAtPath<RobotDefinition>(Defs + kind.File + ".asset");
                if (robot == null) { problems += Missing(kind.File + ".asset (run Piglings ▸ Wolfbots ▸ Set up the kinds)"); continue; }
                if (robot.Id != kind.Id) { Debug.LogError($"wolf's tree: {kind.File} has the id {robot.Id}, not {kind.Id}. Left out.", robot); problems++; continue; }
                if (at < 0) at = kinds.arraySize++;
                var entry = kinds.GetArrayElementAtIndex(at);
                entry.FindPropertyRelative("robot").objectReferenceValue = robot;
                entry.FindPropertyRelative("title").stringValue = kind.Title;
                entry.FindPropertyRelative("climbs").stringValue = kind.Climbs;
                entry.FindPropertyRelative("place").stringValue = kind.Place;
                var levels = entry.FindPropertyRelative("levels");
                levels.arraySize = kind.Levels.Length;
                for (int i = 0; i < kind.Levels.Length; i++)
                {
                    var level = levels.GetArrayElementAtIndex(i);
                    level.FindPropertyRelative("falls").intValue = kind.Levels[i].Falls;
                    level.FindPropertyRelative("knockHimOff").stringValue = kind.Levels[i].KnockHimOff;
                    level.FindPropertyRelative("letHimClimb").stringValue = kind.Levels[i].LetHimClimb;
                    level.FindPropertyRelative("effect").managedReferenceValue = EffectOf(kind.Id, i + 1);
                }
            }

            // The nights once: a list that was emptied or changed by hand is yours.
            if (made || overwrite)
            {
                var nights = so.FindProperty("inviteNights");
                nights.arraySize = 0;
                foreach (var file in WolfTreeTable.InviteNights)
                {
                    var night = AssetDatabase.LoadAssetAtPath<NightDefinition>(Defs + file + ".asset");
                    if (night == null) { problems += Missing(file + ".asset (run Piglings ▸ Nights ▸ Set up the 15 linear nights)"); continue; }
                    nights.arraySize++;
                    nights.GetArrayElementAtIndex(nights.arraySize - 1).objectReferenceValue = night;
                }
            }
            var peg = so.FindProperty("leavesPeg");
            if (peg.objectReferenceValue == null || overwrite)
            {
                var bouncy = AssetDatabase.LoadAssetAtPath<PegDefinition>(Defs + WolfTreeTable.LeavesPeg + ".asset");
                if (bouncy == null) problems += Missing(WolfTreeTable.LeavesPeg + ".asset");
                peg.objectReferenceValue = bouncy;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(tree);
            if (campaign.WolfTree == null) Link(campaign, tree);
            return problems;
        }

        private static void Link(CampaignDefinition campaign, WolfTreeDefinition tree)
        {
            var so = new SerializedObject(campaign);
            so.FindProperty("wolfTree").objectReferenceValue = tree;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static int IndexOf(SerializedProperty kinds, string title)
        {
            for (int i = 0; i < kinds.arraySize; i++)
                if (kinds.GetArrayElementAtIndex(i).FindPropertyRelative("title").stringValue == title) return i;
            return -1;
        }

        private static int Missing(string what) { Debug.LogError("wolf's tree: missing " + what); return 1; }
    }
}
