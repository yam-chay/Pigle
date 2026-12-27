using Piglings.Definitions;
using UnityEditor;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The oak's assets (#164): Oak.asset (the tree, from OakTable), one Oak_*.asset for each ability's numbers (OakEffect), and Campaign ▸ Oak.
    /// Runs inside Piglings ▸ Test build ▸ Set up open scene, or alone: Piglings ▸ Oak ▸ Set up the oak. No scene parts.
    /// Safe to run again: only what is missing is made; prices, words and numbers that are there stay. To take one ability off the oak, empty its
    /// Ability field (a deleted entry comes back). Back to starting values is the one that overwrites.
    /// </summary>
    internal static class OakTool
    {
        private const string Defs = "Assets/_Piglings/Definitions/";
        private const string Tree = Defs + "Oak.asset";

        [MenuItem("Piglings/Oak/Set up the oak")]
        private static void Menu() => Run(false);

        [MenuItem("Piglings/Oak/Back to starting values")]
        private static void Back()
        {
            if (EditorUtility.DisplayDialog("The oak", "Prices, words and every ability's numbers go back to their starting values.", "Back to starting values", "Cancel")) Run(true);
        }

        private static void Run(bool overwrite)
        {
            if (EditorApplication.isPlaying) { Debug.LogError("oak: leave Play mode first."); return; }
            int problems = SetUp(overwrite);
            AssetDatabase.SaveAssets();
            if (problems == 0) Debug.Log("oak: set up. Try it with F2 ▸ THE OAK.");
        }

        /// <summary>How many things were missing.</summary>
        public static int SetUp(bool overwrite = false)
        {
            var oak = AssetDatabase.LoadAssetAtPath<OakDefinition>(Tree);
            if (oak == null)
            {
                oak = ScriptableObject.CreateInstance<OakDefinition>();
                AssetDatabase.CreateAsset(oak, Tree);
                Debug.Log("oak: made " + Tree);
            }
            var so = new SerializedObject(oak);
            var groups = so.FindProperty("groups");
            foreach (var (id, title, opensAtHung) in OakTable.Groups)
            {
                var entry = Entry(groups, id, out bool made);
                if (!made && !overwrite) continue;
                entry.FindPropertyRelative("title").stringValue = title;
                entry.FindPropertyRelative("opensAtHung").intValue = opensAtHung;
            }
            var nodes = so.FindProperty("nodes");
            foreach (var node in OakTable.Nodes)
            {
                var entry = Entry(nodes, node.Id, out bool made);
                var ability = Ability(node, overwrite);
                if (!made && !overwrite) continue;
                entry.FindPropertyRelative("ability").objectReferenceValue = ability;
                entry.FindPropertyRelative("group").stringValue = node.Group;
                entry.FindPropertyRelative("step").intValue = node.Step;
                entry.FindPropertyRelative("price").intValue = node.Price;
                entry.FindPropertyRelative("orElse").stringValue = node.OrElse;
                entry.FindPropertyRelative("title").stringValue = node.Title;
                entry.FindPropertyRelative("line").stringValue = node.Line;
                var needs = entry.FindPropertyRelative("needsAnyOf");
                needs.arraySize = node.NeedsAnyOf.Length;
                for (int i = 0; i < node.NeedsAnyOf.Length; i++) needs.GetArrayElementAtIndex(i).stringValue = node.NeedsAnyOf[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(Defs + "Campaign.asset");
            if (campaign == null) { Debug.LogError("oak: missing " + Defs + "Campaign.asset"); return 1; }
            if (campaign.Oak == null)
            {
                var c = new SerializedObject(campaign);
                c.FindProperty("oak").objectReferenceValue = oak;
                c.ApplyModifiedPropertiesWithoutUndo();
            }
            return 0;
        }

        // The entry with this id; a new one at the end if there is none (it starts as a copy of the last, so the caller fills every field).
        private static SerializedProperty Entry(SerializedProperty list, string id, out bool made)
        {
            made = false;
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id) return list.GetArrayElementAtIndex(i);
            made = true;
            list.arraySize++;
            var entry = list.GetArrayElementAtIndex(list.arraySize - 1);
            entry.FindPropertyRelative("id").stringValue = id;
            return entry;
        }

        private static OakAbilityDefinition Ability(OakTable.Node node, bool overwrite)
        {
            string path = $"{Defs}Oak_{node.File}.asset";
            var ability = AssetDatabase.LoadAssetAtPath<OakAbilityDefinition>(path);
            bool made = ability == null;
            if (made) ability = ScriptableObject.CreateInstance<OakAbilityDefinition>();
            if (made || overwrite || ability.Effect == null)
            {
                var so = new SerializedObject(ability);
                so.FindProperty("effect").managedReferenceValue = EffectOf(node.Id);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ability);
            }
            if (made) AssetDatabase.CreateAsset(ability, path);
            return ability;
        }

        // With the numbers written in OakEffect.
        private static OakEffect EffectOf(string id)
        {
            switch (id)
            {
                case "goggles": return new GogglesEffect();
                case "windup": return new WindUpEffect();
                case "onemore": return new OneMoreEffect();
                case "bag": return new BagEffect();
                case "wind": return new SecondWindEffect();
                case "peg2":
                case "peg3": return new MorePegsEffect();
                case "grease": return new GreaseEffect();
                case "thief": return new StopThiefEffect();
                case "slide": return new LandslideEffect();
                default: return null;
            }
        }
    }
}
