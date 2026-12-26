using Piglings.Definitions;
using UnityEditor;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// Gravel, a trial (#149): makes Throwable_Gravel from the stone's asset and adds it to the campaign's More Weapons, so it can be
    /// picked at the stone pile. The stone stays the default. A gravel that is already there keeps its tuning, so it is safe to run
    /// again. Called by WallComboTool.SetUp. To take it out: empty Campaign ▸ More Weapons.
    /// </summary>
    internal static class GravelTool
    {
        private const string Defs = "Assets/_Piglings/Definitions/";
        private const string Gravel = Defs + "Throwable_Gravel.asset";

        /// <summary>How many things were missing.</summary>
        public static int SetUp()
        {
            var gravel = AssetDatabase.LoadAssetAtPath<ThrowableDefinition>(Gravel);
            if (gravel == null)
            {
                // A copy of the stone, so it has its pictures and trails until gravel is drawn.
                if (!AssetDatabase.CopyAsset(Defs + "Throwable_Stone.asset", Gravel)) return Missing(Defs + "Throwable_Stone.asset");
                gravel = AssetDatabase.LoadAssetAtPath<ThrowableDefinition>(Gravel);
                var so = new SerializedObject(gravel);
                so.FindProperty("id").stringValue = "gravel";
                so.FindProperty("displayName").stringValue = "Gravel";
                so.FindProperty("radius").floatValue = 0.055f;
                so.FindProperty("mass").floatValue = 0.25f;
                so.FindProperty("handfulDegrees").floatValue = 3.7f;
                so.FindProperty("handfulSpeedSpread").floatValue = 0.04f;
                // With the stone's grown pile it won 98 of 100 nights in the simulation. This start was not simulated.
                so.FindProperty("startStones").intValue = 10;
                var steps = so.FindProperty("evolutions");
                for (int i = 0; i < steps.arraySize; i++)
                {
                    var step = steps.GetArrayElementAtIndex(i);
                    step.FindPropertyRelative("stonesPerThrow").intValue = 3 + i;
                    step.FindPropertyRelative("refill").intValue = 2;
                    step.FindPropertyRelative("radiusScale").floatValue = 1f;   // it grows in number, not in size
                }
                // It gets about twice the hits a night, so its levels stand twice as far apart.
                var levels = so.FindProperty("levels");
                for (int i = 0; i < levels.arraySize; i++) levels.GetArrayElementAtIndex(i).intValue *= 2;
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("gravel: made " + Gravel);
            }

            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(Defs + "Campaign.asset");
            if (campaign == null) return Missing("Campaign.asset");
            if (campaign.Weapons().Contains(gravel)) return 0;
            var c = new SerializedObject(campaign);
            var more = c.FindProperty("moreWeapons");
            more.arraySize++;
            more.GetArrayElementAtIndex(more.arraySize - 1).objectReferenceValue = gravel;
            c.ApplyModifiedPropertiesWithoutUndo();
            return 0;
        }

        private static int Missing(string what) { Debug.LogError("gravel: missing " + what); return 1; }
    }
}
