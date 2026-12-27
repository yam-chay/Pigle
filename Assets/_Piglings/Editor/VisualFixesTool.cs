using System.Collections.Generic;
using System.Linq;
using Piglings.Definitions;
using Piglings.Presentation;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.UI;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The picture's small fixes (#183), in one click:
    ///   Piglings ▸ Visuals ▸ Set up the picture fixes
    /// The sun at 512 px where it is drawn big (the board, the dawn); the real wolfbots' heads instead of the old grey one (the night map, the summary, the
    /// dawn's heap); mipmaps for the barn's slices and the pegs, which are drawn far smaller than they are; and one atlas each for what the special
    /// wolfbots wear and for the hill. The pictures come outside git (art round 16). Only a slot that still has the old picture (or none) gets the new
    /// one. Safe to run again; Test build ▸ Set up open scene runs it, after the tools that give the old pictures.
    ///   Piglings ▸ Visuals ▸ Back to before the picture fixes: the old pictures, no mipmaps, no atlases.
    ///   Piglings ▸ Visuals ▸ Darker plain pegs (to try), and Plain pegs as they were: one colour in the Visuals asset. Never by itself.
    /// </summary>
    internal static class VisualFixesTool
    {
        private const string Art = "Assets/_Piglings/Art/", Step = "Picture fixes";
        private const string OldSun = Art + "UI/icon_sun.png", Sun = Art + "UI/icon_sun_512.png", OldWolf = Art + "UI/icon_wolf.png", Heads = Art + "WolfBot/Heads/";
        private const string Down = Heads + "head_down.png", Basic = Heads + "head_basic.png";
        private static readonly string[] Shrunk = { Art + "Barn/Slices", Art + "Pegs" };
        private static readonly Color StepDarker = new Color(0.78f, 0.76f, 0.80f);

        // The Robot Definitions' ids, and the ball's middle in each picture (Tools/Art/wolf_hill.py --heads prints them).
        private static readonly (string kind, string file, float x, float y)[] Kinds =
        {
            ("wolfbot_basic", "head_basic", 0.4944f, 0.3893f), ("wolfbot_jumper", "head_jumper", 0.4944f, 0.5565f), ("wolfbot_plungers", "head_plungers", 0.4948f, 0.3596f),
            ("wolfbot_dish", "head_dish", 0.5f, 0.3176f), ("wolfbot_pathfinder", "head_pathfinder", 0.4944f, 0.3542f), ("wolfbot_dodger", "head_dodger", 0.6458f, 0.3893f),
        };

        // Many small pictures that are drawn together. Not the wolfbot's own parts: the PSB already has all of them on one sheet, with its own normal map,
        // and the shadows (RobotShadowMesh) know the rig by that sheet. Not wolf_sheet and hill_walkers either: they are sheets already.
        private static readonly (string file, string folder, string[] starts)[] Atlases =
        {
            (Art + "WolfBot/Gear.spriteatlasv2", Art + "WolfBot/Gear", new[] { "gear_" }),
            (Art + "WolfHill/Hill.spriteatlasv2", Art + "WolfHill", new[] { "hill_land", "hill_far", "hill_cloud", "hill_tree", "hill_bot_" }),
        };

        [MenuItem("Piglings/Visuals/Set up the picture fixes")]
        private static void Menu() => SetUp();

        /// <summary>How many things are missing (said in the console).</summary>
        public static int SetUp()
        {
            if (EditorApplication.isPlaying) return Missing("Edit mode: leave Play mode first");
            int problems = Import(Sun, 640f, new Vector2(0.5f, 0.5f)) + Import(Down, 150f, new Vector2(0.4944f, 0.5f));
            foreach (var (_, file, x, y) in Kinds) problems += Import(Heads + file + ".png", 150f, new Vector2(x, y));
            Mipmaps(true);
            Pictures(true);
            foreach (var (file, folder, starts) in Atlases) problems += Atlas(file, folder, starts);
            if (problems == 0) Debug.Log("picture fixes: set up. Look, then save the scene.");
            else Debug.LogError($"picture fixes: {problems} thing(s) missing, see the errors above. Copy art round 16 in and run this again.");
            return problems;
        }

        [MenuItem("Piglings/Visuals/Back to before the picture fixes")]
        private static void Back()
        {
            if (EditorApplication.isPlaying) { Missing("Edit mode: leave Play mode first"); return; }
            Pictures(false);
            Mipmaps(false);
            foreach (var (file, _, _) in Atlases) if (AssetDatabase.LoadMainAssetAtPath(file) != null) AssetDatabase.DeleteAsset(file);
            Debug.Log("picture fixes: the old sun and wolf heads, no mipmaps, no atlases. Test build ▸ Set up open scene would set them up again.");
        }

        [MenuItem("Piglings/Visuals/Darker plain pegs (to try)")]
        private static void Darker() => PlainPegs(StepDarker);

        [MenuItem("Piglings/Visuals/Plain pegs as they were")]
        private static void AsTheyWere() => PlainPegs(Color.white);

        private static void PlainPegs(Color tint)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:VisualsDefinition", new[] { "Assets/_Piglings" }))
            {
                var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<VisualsDefinition>(AssetDatabase.GUIDToAssetPath(guid)));
                so.FindProperty("plainPegTint").colorValue = tint;
                so.ApplyModifiedProperties();
                Debug.Log($"plain pegs: {so.targetObject.name} ▸ Plain Peg Tint is {tint}. The special pegs stay as they are.", so.targetObject);
            }
            AssetDatabase.SaveAssets();
        }

        // ---------- the scene ----------

        private static void Pictures(bool now)
        {
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(Step);
            int group = Undo.GetCurrentGroup();
            string sunFrom = now ? OldSun : Sun, sunTo = now ? Sun : OldSun;

            foreach (var view in All<DawnSunView>(roots)) Swap(view, "sunSprite", sunFrom, sunTo);
            foreach (var sun in All<LadderSun>(roots))
                foreach (var image in sun.GetComponentsInChildren<Image>(true))
                    if (image.name == "Disc") Swap(image, "m_Sprite", sunFrom, sunTo);
            foreach (var view in All<NightSummaryView>(roots)) Swap(view, "wolfSprite", now ? OldWolf : Basic, now ? Basic : OldWolf);
            // What lies in the heap was knocked down: the X eyes the Break clip gives it.
            foreach (var view in All<WolfHeapView>(roots)) Swap(view, "wolfSprite", now ? OldWolf : Down, now ? Down : OldWolf);
            var spawner = All<RobotSpawner>(roots).FirstOrDefault();
            foreach (var view in All<NightMoonView>(roots))
            {
                Swap(view, "wolfSprite", now ? OldWolf : Basic, now ? Basic : OldWolf);
                var so = new SerializedObject(view);
                var who = so.FindProperty("spawner");
                if (now && who.objectReferenceValue == null) who.objectReferenceValue = spawner;
                var list = so.FindProperty("heads");
                if (!now) list.arraySize = 0;
                else
                    foreach (var (kind, file, _, _) in Kinds)
                    {
                        // One that is there keeps its picture.
                        SerializedProperty at = null;
                        for (int i = 0; i < list.arraySize && at == null; i++)
                            if (list.GetArrayElementAtIndex(i).FindPropertyRelative("kind").stringValue == kind) at = list.GetArrayElementAtIndex(i);
                        if (at == null)
                        {
                            list.arraySize++;
                            at = list.GetArrayElementAtIndex(list.arraySize - 1);
                            at.FindPropertyRelative("kind").stringValue = kind;
                            at.FindPropertyRelative("sprite").objectReferenceValue = null;    // a new element is a copy of the one before
                        }
                        var picture = at.FindPropertyRelative("sprite");
                        if (picture.objectReferenceValue == null) picture.objectReferenceValue = First(Heads + file + ".png");
                    }
                so.ApplyModifiedProperties();
            }
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static IEnumerable<T> All<T>(GameObject[] roots) where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true));

        // The old icons are sheets with one picture on them, so by the file and not by the sprite.
        private static Sprite First(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();

        private static void Swap(Object target, string field, string from, string to)
        {
            var next = First(to);
            if (next == null) return;       // said already
            var so = new SerializedObject(target);
            var slot = so.FindProperty(field);
            if (slot == null) { Debug.LogError($"picture fixes: {target.GetType().Name} has no field '{field}'"); return; }
            var has = slot.objectReferenceValue;
            if (has == next) return;
            if (has != null && AssetDatabase.GetAssetPath(has) != from) { Debug.LogWarning($"picture fixes: {target.name} has {has.name}, chosen by hand. Left as it is.", target); return; }
            slot.objectReferenceValue = next;
            so.ApplyModifiedProperties();
        }

        // ---------- the files ----------

        private static void Mipmaps(bool on)
        {
            var changed = AssetDatabase.FindAssets("t:Texture2D", Shrunk).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .Select(p => AssetImporter.GetAtPath(p) as TextureImporter).Where(i => i != null && i.mipmapEnabled != on).ToList();
            if (changed.Count == 0) return;
            AssetDatabase.StartAssetEditing();      // all of them in one import
            try { foreach (var importer in changed) { importer.mipmapEnabled = on; importer.SaveAndReimport(); } }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log($"picture fixes: mipmaps {(on ? "on" : "off")} for {changed.Count} pictures of the barn and the pegs.");
        }

        private static int Import(string path, float pixels, Vector2 pivot)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return Missing(path);
            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            bool right = importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single && Mathf.Approximately(s.spritePixelsPerUnit, pixels)
                         && s.spriteAlignment == (int)SpriteAlignment.Custom && (s.spritePivot - pivot).sqrMagnitude < 1e-6f && s.spriteMeshType == SpriteMeshType.FullRect
                         && s.mipmapEnabled && s.alphaIsTransparency && s.wrapMode == TextureWrapMode.Clamp && s.npotScale == TextureImporterNPOTScale.None;
            if (right) return 0;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.ReadTextureSettings(s);   // again: changing the type fills in its own defaults
            s.spritePixelsPerUnit = pixels;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.mipmapEnabled = true;
            s.alphaIsTransparency = true;
            s.filterMode = FilterMode.Bilinear;
            s.wrapMode = TextureWrapMode.Clamp;
            s.npotScale = TextureImporterNPOTScale.None;
            importer.SetTextureSettings(s);
            importer.SaveAndReimport();
            return 0;
        }

        // Nothing in the code or the scene knows about an atlas: Unity gives a sprite its place on it by itself (Project Settings ▸ Editor ▸ Sprite Atlas V2).
        // One that is there stays as it is, so its settings can be changed by hand.
        private static int Atlas(string file, string folder, string[] starts)
        {
            if (AssetDatabase.LoadMainAssetAtPath(file) != null) return 0;
            if (EditorSettings.spritePackerMode != SpritePackerMode.SpriteAtlasV2)
            {
                Debug.LogWarning("picture fixes: no atlases. They need Project Settings ▸ Editor ▸ Sprite Atlas ▸ V2 - Enabled.");
                return 0;
            }
            if (!AssetDatabase.IsValidFolder(folder)) return Missing(folder);
            var pictures = AssetDatabase.FindAssets("t:Sprite", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .Where(p => starts.Any(s => System.IO.Path.GetFileName(p).StartsWith(s))).Where(p => AssetImporter.GetAtPath(p) is TextureImporter t && t.textureType == TextureImporterType.Sprite)
                .Select(AssetDatabase.LoadMainAssetAtPath).Where(a => a != null).ToArray();
            if (pictures.Length == 0) return Missing("the pictures in " + folder);
            var atlas = new SpriteAtlasAsset();
            atlas.Add(pictures);
            SpriteAtlasAsset.Save(atlas, file);
            AssetDatabase.ImportAsset(file);
            if (!(AssetImporter.GetAtPath(file) is SpriteAtlasImporter importer)) return Missing(file);
            // Never turned and never fitted into each other, so every picture stays a plain upright rectangle, and far enough apart for the mipmaps.
            importer.packingSettings = new SpriteAtlasPackingSettings { blockOffset = 1, enableRotation = false, enableTightPacking = false, enableAlphaDilation = true, padding = 8 };
            importer.textureSettings = new SpriteAtlasTextureSettings { readable = false, generateMipMaps = true, sRGB = true, filterMode = FilterMode.Bilinear, anisoLevel = 1 };
            importer.includeInBuild = true;
            importer.SaveAndReimport();
            Debug.Log($"picture fixes: {file} with {pictures.Length} pictures.", AssetDatabase.LoadMainAssetAtPath(file));
            return 0;
        }

        private static int Missing(string what) { Debug.LogError("picture fixes: missing " + what); return 1; }
    }
}
