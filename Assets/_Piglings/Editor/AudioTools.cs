using System;
using System.Collections.Generic;
using System.Linq;
using Piglings.Definitions;
using Piglings.Presentation;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The audio's editor half (#109). Six menu items, every one safe to run again:
    ///   1. Create audio asset — the AudioDefinition; if a mixer is in Assets/_Piglings/Audio, its Music / SFX / UI groups
    ///      are assigned by name.
    ///   2. Add audio to open scene — one "Audio" object with the AudioDirector, wired to what the scene has (session,
    ///      flow, lighting asset, camera, barn, peg thrower, slice picker). Replaces an earlier one (with Undo). Every UI button
    ///      in the scene gets a ButtonSound (hover and press), the pickers' row templates included.
    ///   3. Fill cue clips from the Audio folder — every clip named &lt;cue&gt;_NN (e.g. knock_01, ballOnHold_03) goes into
    ///      that cue's variations, in name order; &lt;cue&gt;Detail_NN goes into its second layer; nightMusic_NN become the
    ///      night tunes, nightTension_NN their low layers and dayMusic_NN the morning's. Cues with no matching file keep theirs.
    ///   4. Reset tuning to the code's values — an existing asset keeps the numbers it was made with, so new defaults never
    ///      reach it. This puts every value back to AudioDefinition.cs, then assigns the mixer and the clips again. The asset
    ///      stays the same file, so the scene keeps its link to it. Your own tuning in it is lost (Undo brings it back).
    ///   5. Try the new balance / 6. Back to today's balance — a quieter boom for a chain of 10 and a thinner bed of balls on holds (AudioTaste, #182), to
    ///      compare in the game; both work in Play mode too. Each changes only a value that is exactly the other's, never one tuned by hand.
    /// The mixer itself is made by hand (Unity has no API to add mixer groups): see Docs/Audio/sources.md ▸ Local steps.
    /// </summary>
    internal static class AudioTools
    {
        private const string AssetPath = "Assets/_Piglings/Definitions/Audio.asset";
        private const string AudioFolder = "Assets/_Piglings/Audio";
        private const string RootName = "Audio";

        [MenuItem("Piglings/Audio/1. Create audio asset")]
        public static void CreateAsset()
        {
            var def = AssetDatabase.LoadAssetAtPath<AudioDefinition>(AssetPath);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<AudioDefinition>();
                AssetDatabase.CreateAsset(def, AssetPath);
                Debug.Log("audio: created " + AssetPath);
            }
            else Debug.Log("audio: the asset already exists — checking its mixer");
            AssignMixer(def);
            AssetDatabase.SaveAssets();
            Selection.activeObject = def;
        }

        private static void AssignMixer(AudioDefinition def)
        {
            var so = new SerializedObject(def);
            var mixer = so.FindProperty("mixer").objectReferenceValue as AudioMixer;
            if (mixer == null)
            {
                var guid = AssetDatabase.FindAssets("t:AudioMixer", new[] { AudioFolder }).FirstOrDefault();
                mixer = guid == null ? null : AssetDatabase.LoadAssetAtPath<AudioMixer>(AssetDatabase.GUIDToAssetPath(guid));
            }
            if (mixer == null) { Debug.LogWarning("audio: no AudioMixer in " + AudioFolder + " yet — volumes apply per sound until there is one"); return; }
            so.FindProperty("mixer").objectReferenceValue = mixer;
            Group(so, mixer, "musicGroup", "Music");
            Group(so, mixer, "sfxGroup", "SFX");
            Group(so, mixer, "uiGroup", "UI");
            so.ApplyModifiedProperties();
            Debug.Log("audio: mixer " + mixer.name + " assigned");
        }

        private static void Group(SerializedObject so, AudioMixer mixer, string field, string name)
        {
            var group = mixer.FindMatchingGroups(name).FirstOrDefault(g => string.Equals(g.name, name, StringComparison.OrdinalIgnoreCase));
            if (group == null) { Debug.LogWarning($"audio: the mixer has no group named {name}"); return; }
            so.FindProperty(field).objectReferenceValue = group;
        }

        private static AudioDefinition FindDefinition()
        {
            var def = Selection.activeObject as AudioDefinition;
            if (def != null) return def;
            def = AssetDatabase.LoadAssetAtPath<AudioDefinition>(AssetPath);
            if (def != null) return def;
            var guid = AssetDatabase.FindAssets("t:AudioDefinition").FirstOrDefault();
            return guid == null ? null : AssetDatabase.LoadAssetAtPath<AudioDefinition>(AssetDatabase.GUIDToAssetPath(guid));
        }

        [MenuItem("Piglings/Audio/2. Add audio to open scene")]
        public static void BuildScene()
        {
            var def = FindDefinition();
            if (def == null) { Debug.LogError("audio: no AudioDefinition — run step 1 first"); return; }
            var scene = EditorSceneManager.GetActiveScene();
            foreach (var old in scene.GetRootGameObjects().Where(r => r.name == RootName)) Undo.DestroyObjectImmediate(old);
            var roots = scene.GetRootGameObjects();
            T One<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();

            var session = One<NightSession>();
            if (session == null) { Debug.LogError("audio: the open scene has no NightSession"); return; }
            var cam = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).FirstOrDefault(c => c.CompareTag("MainCamera"));
            if (cam != null && cam.GetComponent<AudioListener>() == null) Undo.AddComponent<AudioListener>(cam.gameObject);
            if (cam == null) Debug.LogWarning("audio: no MainCamera — add an AudioListener somewhere, and set Listener Camera for the pan");

            // The combo milestones live on the night lighting asset (the flash and the freeze read the same list).
            var lighting = One<NightLighting>();
            NightLightingDefinition combo = null;
            if (lighting != null) combo = new SerializedObject(lighting).FindProperty("definition").objectReferenceValue as NightLightingDefinition;
            if (combo == null)
            {
                var guid = AssetDatabase.FindAssets("t:NightLightingDefinition").FirstOrDefault();
                if (guid != null) combo = AssetDatabase.LoadAssetAtPath<NightLightingDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            }

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Audio");
            var director = root.AddComponent<AudioDirector>();
            var so = new SerializedObject(director);
            so.FindProperty("session").objectReferenceValue = session;
            so.FindProperty("definition").objectReferenceValue = def;
            so.FindProperty("flow").objectReferenceValue = One<NightFlow>();
            so.FindProperty("comboDefinition").objectReferenceValue = combo;
            so.FindProperty("listenerCamera").objectReferenceValue = cam;
            so.FindProperty("barn").objectReferenceValue = One<BarnInteraction>();
            so.FindProperty("pegThrower").objectReferenceValue = One<PegThrower>();
            so.FindProperty("slicePicker").objectReferenceValue = One<SlicePicker>();
            so.FindProperty("spawner").objectReferenceValue = One<RobotSpawner>();
            so.FindProperty("roof").objectReferenceValue = One<BarnTopZone>();
            so.ApplyModifiedPropertiesWithoutUndo();
            LinkLate();

            int buttons = AddButtonSounds(roots, director);

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeObject = root;
            Debug.Log($"audio: added to {scene.name} (flow {(One<NightFlow>() != null ? "yes" : "no")}, combo milestones {(combo != null ? "yes" : "no")}, {buttons} buttons with sound)");
        }

        /// <summary>
        /// What other tools make, some of it after the audio: the hill, the pegs' shelf, the oak. Only empty references are filled in. Test build ▸ Set up
        /// open scene runs it again at its end.
        /// </summary>
        public static void LinkLate()
        {
            var roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
            T One<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();
            var director = One<AudioDirector>();
            if (director == null) return;
            var so = new SerializedObject(director);
            var links = new (string field, Component to)[] { ("hill", One<WolfHillView>()), ("pegPicker", One<PegPicker>()), ("oak", OakInUse(One<OakGarden>())) };
            foreach (var (field, to) in links)
            {
                var link = so.FindProperty(field);
                if (link.objectReferenceValue == null && to != null) link.objectReferenceValue = to;
            }
            if (so.ApplyModifiedProperties()) EditorSceneManager.MarkSceneDirty(director.gameObject.scene);
        }

        // Switched off by its own tool = out of the links.
        private static OakGarden OakInUse(OakGarden oak) => oak != null && oak.gameObject.activeSelf ? oak : null;

        private static int AddButtonSounds(GameObject[] roots, AudioDirector director)
        {
            int count = 0;
            foreach (var button in roots.SelectMany(r => r.GetComponentsInChildren<Button>(true)))
            {
                if (!button.TryGetComponent(out ButtonSound sound)) sound = Undo.AddComponent<ButtonSound>(button.gameObject);
                var so = new SerializedObject(sound);
                so.FindProperty("director").objectReferenceValue = director;
                so.FindProperty("button").objectReferenceValue = button;
                so.ApplyModifiedProperties();
                count++;
            }
            return count;
        }

        [MenuItem("Piglings/Audio/4. Reset tuning to the code's values")]
        public static void ResetTuning()
        {
            var def = FindDefinition();
            if (def == null) { Debug.LogError("audio: no AudioDefinition — run step 1 first"); return; }
            string name = def.name;
            var fresh = ScriptableObject.CreateInstance<AudioDefinition>();
            Undo.RecordObject(def, "Reset audio tuning");
            EditorUtility.CopySerialized(fresh, def);
            def.name = name;   // CopySerialized copies the (empty) name too, and an asset's name must match its file
            UnityEngine.Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(def);
            AssignMixer(def);
            Selection.activeObject = def;
            FillClips();
            Debug.Log("audio: every value is the code's again");
        }

        [MenuItem("Piglings/Audio/5. Try the new balance")]
        public static void TryNewBalance() => Balance(toNew: true);

        [MenuItem("Piglings/Audio/6. Back to today's balance")]
        public static void BackToTodaysBalance() => Balance(toNew: false);

        /// <summary>The new balance is on: every one of its values is in the asset.</summary>
        public static bool HasNewBalance()
        {
            var def = FindDefinition();
            if (def == null) return false;
            var so = new SerializedObject(def);
            return AudioTaste.Values.All(v => IsAt(so.FindProperty(v.Field), v.New));
        }

        private static void Balance(bool toNew)
        {
            var def = FindDefinition();
            if (def == null) { Debug.LogError("audio: no AudioDefinition — run step 1 first"); return; }
            var so = new SerializedObject(def);
            var done = new List<string>();
            foreach (var v in AudioTaste.Values)
            {
                float from = toNew ? v.Today : v.New, to = toNew ? v.New : v.Today;
                var p = so.FindProperty(v.Field);
                if (p == null) { Debug.LogError("audio: no field " + v.Field); continue; }
                if (IsAt(p, to)) continue;
                if (!IsAt(p, from)) { Debug.LogWarning($"audio: {v.Field} is {Read(p)}, tuned by hand: left as it is"); continue; }
                if (p.propertyType == SerializedPropertyType.Integer) p.intValue = Mathf.RoundToInt(to); else p.floatValue = to;
                done.Add($"{v.Field} {from} → {to}");
            }
            so.ApplyModifiedProperties();   // with Undo
            AssetDatabase.SaveAssets();
            Debug.Log($"audio: {(toNew ? "the new balance" : "today's balance")}: " + (done.Count > 0 ? string.Join(", ", done) : "nothing to change"));
        }

        private static float Read(SerializedProperty p) => p.propertyType == SerializedPropertyType.Integer ? p.intValue : p.floatValue;
        private static bool IsAt(SerializedProperty p, float value) => p != null && Mathf.Abs(Read(p) - value) < 0.0005f;

        /// <summary>
        /// Does Unity raise a file that is mono already to full level on import, because Force To Mono and Normalize are on (#182)? Then a cue's variations lose the
        /// levels they were matched at. Its manual only speaks of files it mixes down, so ask the clips: a few quiet files against what came in.
        /// </summary>
        public static bool ImportRaisesMono(IEnumerable<string> paths)
        {
            int asked = 0, raised = 0;
            bool any = false;
            foreach (var path in paths)
            {
                if (asked == 8) break;
                if (path.Contains("/Music/") || !(AssetImporter.GetAtPath(path) is AudioImporter importer) || !importer.forceToMono) continue;
                if (!TryReadWav(path, out int channels, out float peak) || channels != 1) continue;
                any = true;
                if (peak < 0.05f || peak > 0.6f) continue;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null || clip.loadType != AudioClipLoadType.DecompressOnLoad || !clip.LoadAudioData()) continue;   // GetData reads only these
                var data = new float[clip.samples * clip.channels];
                if (data.Length == 0 || !clip.GetData(data, 0)) continue;
                float came = data.Max(Mathf.Abs);
                if (came <= 0f) continue;
                asked++;
                if (came > peak * 1.35f) raised++;   // compression and the lower rate move a peak by a few percent
            }
            if (!any) return false;
            if (asked == 0) { Debug.Log("audio: couldn't measure what the import does to mono files. Force To Mono goes off for them: they don't need it."); return true; }
            Debug.Log(raised > 0 ? $"audio: the import raised {raised} of {asked} quiet mono files to full level. Force To Mono goes off for mono files, so they keep their own."
                                 : $"audio: the import leaves mono files at their level ({asked} checked)");
            return raised > 0;
        }

        /// <summary>A 16-bit WAV's channels and its loudest sample, 0..1. False = something else.</summary>
        public static bool TryReadWav(string path, out int channels, out float peak)
        {
            channels = 0; peak = 0f;
            if (!path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)) return false;
            var b = System.IO.File.ReadAllBytes(path);
            if (b.Length < 44 || b[0] != 'R' || b[1] != 'I' || b[2] != 'F' || b[3] != 'F') return false;
            int bits = 0;
            for (int at = 12; at + 8 <= b.Length;)
            {
                int size = BitConverter.ToInt32(b, at + 4), from = at + 8;
                if (size < 0) return false;
                if (b[at] == 'f' && b[at + 1] == 'm' && b[at + 2] == 't') { channels = BitConverter.ToInt16(b, from + 2); bits = BitConverter.ToInt16(b, from + 14); }
                else if (b[at] == 'd' && b[at + 1] == 'a' && b[at + 2] == 't' && b[at + 3] == 'a')
                {
                    if (bits != 16) return false;
                    int end = Math.Min(b.Length, from + size) - 1, most = 0;
                    for (int i = from; i < end; i += 2) most = Math.Max(most, Math.Abs((int)BitConverter.ToInt16(b, i)));
                    peak = most / 32768f;
                    return channels > 0;
                }
                at = from + size + (size & 1);
            }
            return false;
        }

        [MenuItem("Piglings/Audio/3. Fill cue clips from the Audio folder")]
        public static void FillClips()
        {
            var def = FindDefinition();
            if (def == null) { Debug.LogError("audio: no AudioDefinition — run step 1 first"); return; }
            var clips = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(c => c != null).OrderBy(c => c.name, StringComparer.OrdinalIgnoreCase).ToList();

            var so = new SerializedObject(def);
            Undo.RecordObject(def, "Fill audio clips");
            var report = new List<string>();
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                string field = AudioDefinition.FieldName(id);
                int main = Fill(so.FindProperty(field).FindPropertyRelative("clips"), Named(clips, field));
                int detail = Fill(so.FindProperty(field).FindPropertyRelative("detailClips"), Named(clips, field + "Detail"));
                if (main + detail > 0) report.Add($"{field} ×{main}" + (detail > 0 ? $" + detail ×{detail}" : ""));
            }
            foreach (var field in new[] { "nightMusic", "dayMusic", "nightTension" })
            {
                int tunes = Fill(so.FindProperty(field), Named(clips, field));
                report.Add($"{field} ×{tunes}");
                if (tunes == 0) Debug.LogWarning($"audio: no {field}_NN clip in {AudioFolder} — that part of the game has no music");
            }
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();

            var empty = Enum.GetValues(typeof(SoundId)).Cast<SoundId>().Where(id => !def.Cue(id).HasClips).Select(AudioDefinition.FieldName);
            Debug.Log("audio: filled " + (report.Count > 0 ? string.Join(", ", report) : "nothing") +
                      "\naudio: still silent: " + string.Join(", ", empty));
        }

        private static List<AudioClip> Named(List<AudioClip> clips, string name) =>
            clips.Where(c => c.name.StartsWith(name + "_", StringComparison.OrdinalIgnoreCase)
                             || string.Equals(c.name, name, StringComparison.OrdinalIgnoreCase)).ToList();

        // No match = leave the list as it is.
        private static int Fill(SerializedProperty list, List<AudioClip> matches)
        {
            if (matches.Count == 0) return 0;
            list.arraySize = matches.Count;
            for (int i = 0; i < matches.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = matches[i];
            return matches.Count;
        }
    }
}
