using System.Collections.Generic;
using System.Linq;
using Piglings.Definitions;
using UnityEditor;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The first nights in the order that teaches the game (#190), on the assets: night 1 without pegs, the jumper on night 3, three floors on night 4, each
    /// floor at the dawn that gives its own peg, two of the first peg on nights 2 to 4, the shelf's last place later, and a tyre every night from night 3.
    ///   Piglings ▸ Nights ▸ Set up the onboarding order (Test build ▸ Set up open scene runs it too)
    /// It writes once (Campaign ▸ onboardingRound), and then only over what still is as it was before: anything set by hand stays, and the Console says so.
    /// The goals of these nights are the baseline's (BaselineTable). It touches no scene.
    /// </summary>
    internal static class OnboardingTool
    {
        private const string Defs = "Assets/_Piglings/Definitions/";
        private const int Round = 1;

        [MenuItem("Piglings/Nights/Set up the onboarding order")]
        private static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("onboarding: leave Play mode first."); return; }
            int problems = SetUp() + BaselineTool.SetUp();
            AssetDatabase.SaveAssets();
            if (problems == 0) Debug.Log("onboarding: the order is set.");
        }

        /// <summary>How many things were missing (each one is logged). With anything missing nothing is written.</summary>
        public static int SetUp()
        {
            _missing = 0;
            var campaign = Load<CampaignDefinition>("Campaign");
            if (campaign == null) return _missing;
            var so = new SerializedObject(campaign);
            var round = so.FindProperty("onboardingRound");
            if (round.intValue >= Round) return 0;      // done: from here on the numbers are yours

            var first = Load<NightDefinition>(OnboardingTable.NightWithoutPegs);
            var taller = Load<NightDefinition>(OnboardingTable.TallerNight);
            var jumpers = Load<NightDefinition>(OnboardingTable.JumperNight);
            var jumper = Load<RobotDefinition>(OnboardingTable.Jumper);
            var opens = Load<NightDefinition>(OnboardingTable.LastShelfPlaceOnDawn);
            var startWas = OnboardingTable.StartingSlicesWere.Select(f => (Object)Load<WallSliceDefinition>(f)).ToList();
            var startNow = OnboardingTable.StartingSlices.Select(f => (Object)Load<WallSliceDefinition>(f)).ToList();
            var gifts = OnboardingTable.SliceOnDawn.Select(g => (night: Load<NightDefinition>(g.night), was: g.was != null ? Load<WallSliceDefinition>(g.was) : null,
                                                                 now: Load<WallSliceDefinition>(g.now))).ToList();
            var twoPegs = OnboardingTable.TwoPegNights.Select(Load<NightDefinition>).ToList();
            if (_missing > 0) return _missing;

            // What a save from before keeps: read from the campaign as it is now, before anything changes.
            Before(so);

            var start = so.FindProperty("startingSlices");
            if (Same(start, startWas)) Write(start, startNow); else Kept("Campaign ▸ Starting Slices", campaign);
            var nights = so.FindProperty("nights");
            foreach (var (night, was, now) in gifts)
            {
                var entry = EntryOf(nights, night);
                if (entry == null) { Kept($"{night.name} isn't on the Campaign, so its dawn's slice", campaign); continue; }
                var slices = entry.FindPropertyRelative("slicesOnDawn");
                if (Same(slices, was != null ? new List<Object> { was } : new List<Object>())) Write(slices, new List<Object> { now });
                else Kept($"Campaign ▸ {night.name} ▸ Slices On Dawn", campaign);
            }
            var last = so.FindProperty("lastShelfPlaceOnDawn");
            if (last.objectReferenceValue == null) last.objectReferenceValue = opens;
            round.intValue = Round;
            so.ApplyModifiedPropertiesWithoutUndo();

            Night(first, "noPegs", p => { p.boolValue = true; return true; });
            foreach (var night in twoPegs) Night(night, "fewestFirstPegs", p => { if (p.intValue == 0) p.intValue = OnboardingTable.FirstPegs; return p.intValue == OnboardingTable.FirstPegs; });
            Night(taller, "towerHeight", p => { if (p.intValue != OnboardingTable.FloorsWere) return p.intValue == OnboardingTable.FloorsNow; p.intValue = OnboardingTable.FloorsNow; return true; });
            Night(jumpers, "lead", p => { if (p.objectReferenceValue == null) p.objectReferenceValue = jumper; return p.objectReferenceValue == jumper; });
            Tyres(campaign);
            Debug.Log("onboarding: night 1 has no pegs, the jumper leads night 3, night 4 has three floors. Straw comes with Bomb, wood with Splitter, brick with Gravity. " +
                      "The shelf's third place opens at night 8's dawn, and there is a tyre from night 3 on.", campaign);
            return 0;
        }

        private static int _missing;

        private static T Load<T>(string file) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>($"{Defs}{file}.asset");
            if (asset == null) { Debug.LogError($"onboarding: missing {Defs}{file}.asset. Nothing was changed."); _missing++; }
            return asset;
        }

        private static void Before(SerializedObject campaign)
        {
            var list = campaign.FindProperty("slicesBefore");
            if (list.arraySize > 0) return;
            void Add(Object slice, Object night)
            {
                if (slice == null) return;
                list.arraySize++;
                var one = list.GetArrayElementAtIndex(list.arraySize - 1);
                one.FindPropertyRelative("slice").objectReferenceValue = slice;
                one.FindPropertyRelative("onDawn").objectReferenceValue = night;
            }
            var start = campaign.FindProperty("startingSlices");
            for (int i = 0; i < start.arraySize; i++) Add(start.GetArrayElementAtIndex(i).objectReferenceValue, null);
            var nights = campaign.FindProperty("nights");
            for (int i = 0; i < nights.arraySize; i++)
            {
                var entry = nights.GetArrayElementAtIndex(i);
                var slices = entry.FindPropertyRelative("slicesOnDawn");
                for (int k = 0; k < slices.arraySize; k++) Add(slices.GetArrayElementAtIndex(k).objectReferenceValue, entry.FindPropertyRelative("night").objectReferenceValue);
            }
        }

        private static void Tyres(CampaignDefinition campaign)
        {
            if (campaign.WolfTree == null) return;      // switched off: the tree's own tool puts it back with the new nights
            var so = new SerializedObject(campaign.WolfTree);
            var list = so.FindProperty("inviteNights");
            List<Object> Nights(string[] files) => files.Select(f => (Object)AssetDatabase.LoadAssetAtPath<NightDefinition>($"{Defs}{f}.asset")).Where(n => n != null).ToList();
            var now = Nights(WolfTreeTable.InviteNights);
            if (Same(list, now)) return;
            if (!Same(list, Nights(WolfTreeTable.InviteNightsWere))) { Kept("WolfTree ▸ Invite Nights", campaign.WolfTree); return; }
            Write(list, now);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // change: true = it is what the onboarding wants now; false = somebody's own number, which stays.
        private static void Night(NightDefinition night, string field, System.Func<SerializedProperty, bool> change)
        {
            var so = new SerializedObject(night);
            if (!change(so.FindProperty(field))) Kept($"{night.name} ▸ {field}", night);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Kept(string what, Object on) => Debug.LogWarning($"onboarding: {what} was set by hand, so it stays as it is.", on);

        private static SerializedProperty EntryOf(SerializedProperty nights, NightDefinition night)
        {
            for (int i = 0; i < nights.arraySize; i++)
                if (nights.GetArrayElementAtIndex(i).FindPropertyRelative("night").objectReferenceValue == night) return nights.GetArrayElementAtIndex(i);
            return null;
        }

        private static bool Same(SerializedProperty list, List<Object> want)
        {
            if (list.arraySize != want.Count) return false;
            for (int i = 0; i < want.Count; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue != want[i]) return false;
            return true;
        }

        private static void Write(SerializedProperty list, List<Object> values)
        {
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
