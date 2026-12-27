using System.Collections.Generic;
using System.IO;
using System.Linq;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The same wolfbot without skinning (#183), for the browser: about 15 skinned parts on each of 35 wolfbots, and every part follows exactly
    /// one bone, so the skinning gives nothing.
    ///   Piglings ▸ Wolfbots ▸ Plain parts (faster)
    /// Makes Prefabs/WolfBotPlain from WolfBot: each part becomes a plain sprite that is a child of its bone, laid where the skinning put it. The clips
    /// name the parts by their place under the robot, so it gets copies of the clips with the new places (Animations/Plain). Then it plays every clip
    /// on both and compares every part; only if nothing moved does the scene's spawner get the new one. WolfBot itself and its clips are never touched.
    ///   Piglings ▸ Wolfbots ▸ Back to skinned parts: the spawner gets WolfBot again.
    /// Test build ▸ Set up open scene runs the first. After a change to the rig, to WolfBot or to a clip, run it again (Bake WolfBot Clips does by itself).
    /// </summary>
    internal static class PlainWolfbotTool
    {
        private const string Skinned = "Assets/_Piglings/Prefabs/WolfBot.prefab", Plain = "Assets/_Piglings/Prefabs/WolfBotPlain.prefab";
        private const string Clips = "Assets/_Piglings/Art/WolfBot/Animations/Plain";
        // The most a corner of a part may be off, in world units: half a pixel of the art.
        private const float Tolerance = 0.0005f;
        private const string Step = "Plain wolfbot";

        [MenuItem("Piglings/Wolfbots/Plain parts (faster)")]
        private static void Menu() => SetUp();

        [MenuItem("Piglings/Wolfbots/Back to skinned parts")]
        private static void Back()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("plain wolfbot: leave Play mode first."); return; }
            if (Give(Plain, Skinned)) Debug.Log("plain wolfbot: off, the spawner has WolfBot again. Save the scene. Test build ▸ Set up open scene would switch it on again.");
        }

        /// <summary>Makes it, checks it, and gives it to the open scene's spawner. False = the scene keeps the skinned one.</summary>
        public static bool SetUp()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("plain wolfbot: leave Play mode first."); return false; }
            if (Make() && Same()) return Give(Skinned, Plain);
            // An older plain one may be in the scene: with this rig or these clips it would be wrong.
            Give(Plain, Skinned);
            Debug.LogError("plain wolfbot: not switched on, see above. The game plays as before, with the skinned one.");
            return false;
        }

        /// <summary>After the clips changed: only if the plain one is there already.</summary>
        public static void Rebuild()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Plain) != null) SetUp();
        }

        private static bool Give(string from, string to)
        {
            var next = AssetDatabase.LoadAssetAtPath<RobotController>(to);
            if (next == null) { Debug.LogError("plain wolfbot: no " + to); return false; }
            bool found = false;
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var spawner in root.GetComponentsInChildren<RobotSpawner>(true))
                {
                    found = true;
                    var so = new SerializedObject(spawner);
                    var slot = so.FindProperty("robotPrefab");
                    if (slot.objectReferenceValue == next) continue;
                    // An empty slot too: making the prefab again can leave the scene without it.
                    string now = slot.objectReferenceValue != null ? AssetDatabase.GetAssetPath(slot.objectReferenceValue) : from;
                    if (now != from && now != to) { Debug.LogWarning($"plain wolfbot: the spawner has {now}, chosen by hand. Left as it is.", spawner); continue; }
                    Undo.RecordObject(spawner, Step);
                    slot.objectReferenceValue = next;
                    so.ApplyModifiedProperties();
                    EditorSceneManager.MarkSceneDirty(spawner.gameObject.scene);
                    Debug.Log($"plain wolfbot: the spawner has {Path.GetFileNameWithoutExtension(to)}.", spawner);
                }
            if (!found) Debug.LogWarning("plain wolfbot: no RobotSpawner in the open scene (open TestNight).");
            return found;
        }

        // ---------- making it ----------

        private static bool Make()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Skinned) == null) { Debug.LogError("plain wolfbot: no " + Skinned); return false; }
            var root = PrefabUtility.LoadPrefabContents(Skinned);
            try
            {
                // The rig is an instance of the PSB inside the prefab; its parts can only move to another parent once it is unpacked. Only in this copy.
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.gameObject != root && PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))
                        PrefabUtility.UnpackPrefabInstance(t.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                var skins = root.GetComponentsInChildren<SpriteSkin>(true);
                if (skins.Length == 0) { Debug.LogError("plain wolfbot: WolfBot has no skinned parts."); return false; }
                var places = new Dictionary<string, string>();
                foreach (var skin in skins)
                {
                    if (!Carried(skin, out var bone, out var place, out string why)) { Debug.LogError($"plain wolfbot: {skin.name} {why}.", skin); return false; }
                    var part = skin.transform;
                    string before = AnimationUtility.CalculateTransformPath(part, root.transform);
                    Object.DestroyImmediate(skin);
                    part.SetParent(bone, false);
                    part.localPosition = place.GetColumn(3);
                    part.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(place.m10, place.m00) * Mathf.Rad2Deg);
                    part.localScale = Vector3.one;
                    places[before] = AnimationUtility.CalculateTransformPath(part, root.transform);
                }

                var animator = root.GetComponent<Animator>();
                if (animator == null || animator.runtimeAnimatorController == null) { Debug.LogError("plain wolfbot: WolfBot has no Animator."); return false; }
                animator.runtimeAnimatorController = Controller(animator.runtimeAnimatorController, places);
                return PrefabUtility.SaveAsPrefabAsset(root, Plain) != null;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // The one bone a part follows, and where the part lies in that bone's space.
        private static bool Carried(SpriteSkin skin, out Transform bone, out Matrix4x4 place, out string why)
        {
            bone = null; place = Matrix4x4.identity; why = null;
            var sprite = skin.TryGetComponent(out SpriteRenderer look) ? look.sprite : null;
            if (sprite == null) { why = "has no sprite"; return false; }
            var binds = sprite.GetBindPoses();
            var weights = sprite.HasVertexAttribute(VertexAttribute.BlendWeight) ? sprite.GetVertexAttribute<BoneWeight>(VertexAttribute.BlendWeight) : default;
            if (weights.Length == 0 || binds.Length == 0) { why = "has no bones"; return false; }
            int at = weights[0].boneIndex0;
            for (int i = 0; i < weights.Length; i++)
                if (weights[i].boneIndex0 != at || weights[i].weight0 < 0.999f) { why = "follows more than one bone, so it needs its skin"; return false; }
            var bones = skin.boneTransforms;
            if (at >= binds.Length || bones == null || at >= bones.Length || bones[at] == null) { why = "has lost its bone"; return false; }
            place = binds[at];
            // Only turned and moved, in the plane: that is what a child can do without any change.
            float along = new Vector2(place.m00, place.m10).magnitude, across = new Vector2(place.m01, place.m11).magnitude, lean = place.m00 * place.m01 + place.m10 * place.m11;
            bool turned = place.m00 * place.m11 - place.m01 * place.m10 > 0f;
            if (Mathf.Abs(along - 1f) > 1e-4f || Mathf.Abs(across - 1f) > 1e-4f || Mathf.Abs(lean) > 1e-4f || !turned || Mathf.Abs(place.m23) > 1e-4f)
            { why = "is stretched on its bone"; return false; }
            bone = bones[at];
            return true;
        }

        // The same controller with other clips: its states, its triggers and RobotView's words for them stay in one place.
        private static RuntimeAnimatorController Controller(RuntimeAnimatorController from, Dictionary<string, string> places)
        {
            if (!AssetDatabase.IsValidFolder(Clips)) AssetDatabase.CreateFolder(Path.GetDirectoryName(Clips).Replace('\\', '/'), Path.GetFileName(Clips));
            string path = Clips + "/WolfBotPlain.overrideController";
            var plain = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            if (plain == null)
            {
                plain = new AnimatorOverrideController(from);
                AssetDatabase.CreateAsset(plain, path);
            }
            else if (plain.runtimeAnimatorController != from) plain.runtimeAnimatorController = from;
            var clips = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            foreach (var clip in from.animationClips.Distinct()) clips.Add(new KeyValuePair<AnimationClip, AnimationClip>(clip, Clip(clip, places)));
            plain.ApplyOverrides(clips);
            EditorUtility.SetDirty(plain);
            AssetDatabase.SaveAssets();
            return plain;
        }

        private static AnimationClip Clip(AnimationClip from, Dictionary<string, string> places)
        {
            string path = $"{Clips}/{from.name}_Plain.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = Object.Instantiate(from);
                AssetDatabase.CreateAsset(clip, path);
            }
            else EditorUtility.CopySerialized(from, clip);      // the same asset, so whoever points at it still does
            clip.name = from.name + "_Plain";
            var old = AnimationUtility.GetCurveBindings(clip).Where(b => places.ContainsKey(b.path)).ToArray();
            var curves = old.Select(b => AnimationUtility.GetEditorCurve(clip, b)).ToArray();
            for (int i = 0; i < old.Length; i++) AnimationUtility.SetEditorCurve(clip, old[i], null);
            for (int i = 0; i < old.Length; i++)
            {
                var now = old[i];
                now.path = places[now.path];
                AnimationUtility.SetEditorCurve(clip, now, curves[i]);
            }
            EditorUtility.SetDirty(clip);
            return clip;
        }

        // ---------- the check ----------

        // Both play every clip side by side. A skinned part is where its bone and its bind pose say (the sum the skinning does), a plain one where it stands.
        private static bool Same()
        {
            var a = PrefabUtility.LoadPrefabContents(Skinned);
            var b = PrefabUtility.LoadPrefabContents(Plain);
            try
            {
                var parts = new List<(SpriteRenderer skinned, SpriteRenderer plain, Transform bone, Matrix4x4 place)>();
                var others = b.GetComponentsInChildren<SpriteRenderer>(true).ToDictionary(r => r.name);
                foreach (var skin in a.GetComponentsInChildren<SpriteSkin>(true))
                {
                    if (!Carried(skin, out var bone, out var place, out string why)) { Debug.LogError($"plain wolfbot: {skin.name} {why}."); return false; }
                    if (!others.TryGetValue(skin.name, out var other)) { Debug.LogError($"plain wolfbot: {skin.name} is missing on the plain one."); return false; }
                    parts.Add((skin.GetComponent<SpriteRenderer>(), other, bone, place));
                }
                if (b.GetComponentsInChildren<SpriteSkin>(true).Length > 0) { Debug.LogError("plain wolfbot: a part still has its skin."); return false; }

                float worst = 0f, moved = 0f;
                int poses = 0;
                string where = "";
                var first = new Dictionary<SpriteRenderer, Vector3>();
                bool Compare(string pose)
                {
                    poses++;
                    foreach (var (skinned, plain, bone, place) in parts)
                    {
                        if (skinned.sprite != plain.sprite || skinned.sortingOrder != plain.sortingOrder || skinned.sortingLayerID != plain.sortingLayerID
                            || skinned.sharedMaterial != plain.sharedMaterial || skinned.enabled != plain.enabled || skinned.flipX != plain.flipX || skinned.flipY != plain.flipY
                            || skinned.gameObject.activeInHierarchy != plain.gameObject.activeInHierarchy || Far(skinned.color, plain.color))
                        { Debug.LogError($"plain wolfbot: {skinned.name} looks different at {pose}."); return false; }
                        Matrix4x4 was = bone.localToWorldMatrix * place, now = plain.transform.localToWorldMatrix;
                        var box = skinned.sprite.bounds;
                        for (int i = 0; i < 4; i++)
                        {
                            var corner = new Vector3(i % 2 == 0 ? box.min.x : box.max.x, i < 2 ? box.min.y : box.max.y, 0f);
                            float off = (was.MultiplyPoint3x4(corner) - now.MultiplyPoint3x4(corner)).magnitude;
                            if (off > worst) { worst = off; where = $"{skinned.name} at {pose}"; }
                        }
                        var at = now.MultiplyPoint3x4(box.min);
                        if (!first.ContainsKey(plain)) first[plain] = at;
                        else moved = Mathf.Max(moved, (at - first[plain]).magnitude);
                    }
                    return true;
                }

                if (!Compare("rest")) return false;
                var overrides = b.GetComponent<Animator>().runtimeAnimatorController as AnimatorOverrideController;
                if (overrides == null) { Debug.LogError("plain wolfbot: it lost its clips."); return false; }
                foreach (var clip in overrides.runtimeAnimatorController.animationClips.Distinct())
                {
                    var own = overrides[clip];
                    if (own == null || own == clip) { Debug.LogError($"plain wolfbot: {clip.name} has no plain copy."); return false; }
                    int steps = Mathf.CeilToInt(clip.length * 60f);     // twice the clips' own rate, so between their keys too
                    for (int i = 0; i <= steps; i++)
                    {
                        float time = Mathf.Min(i / 60f, clip.length);
                        clip.SampleAnimation(a, time);
                        own.SampleAnimation(b, time);
                        if (!Compare($"{clip.name} {time:0.00} s")) return false;
                    }
                }
                // Nothing moved at all = the clips weren't played, and the comparison says nothing.
                if (moved < 0.01f) { Debug.LogError("plain wolfbot: the clips moved nothing, so it can't be checked."); return false; }
                if (worst > Tolerance) { Debug.LogError($"plain wolfbot: {where} is {worst:0.0000} away from where the skin puts it."); return false; }
                Debug.Log($"plain wolfbot: {parts.Count} parts, {poses} poses of the skinned one and the plain one side by side; the farthest corner is {worst:0.000000} units off ({where}).");
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(a);
                PrefabUtility.UnloadPrefabContents(b);
            }
        }

        private static bool Far(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) > 0.004f || Mathf.Abs(a.g - b.g) > 0.004f || Mathf.Abs(a.b - b.b) > 0.004f || Mathf.Abs(a.a - b.a) > 0.004f;
    }
}
