using System.Collections.Generic;
using System.Linq;
using Piglings.Definitions;
using Piglings.Presentation;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The materials heap and the stone's four new looks (#147), put into the project and the open scene. Runs inside
    /// Piglings ▸ Test build ▸ Set up open scene, or alone: Piglings ▸ Barn ▸ Set up materials and stones.
    /// The picture files come outside git; this sets their import settings, gives the stones, the walls and the scene the new art.
    /// Safe to run again: what it made is found, not made twice, and stays where it was moved to. The old pile, its glow and the old rag
    /// are switched off, never deleted.
    /// </summary>
    internal static class MaterialsTool
    {
        private const string Defs = "Assets/_Piglings/Definitions/";
        private const string Materials = "Assets/_Piglings/Art/Barn/Materials/";
        private const string Stones = "Assets/_Piglings/Art/Props/Weapons/Stone/";
        private const string HeapName = "MaterialsHeap", ClothName = "StoneCloth";

        // Measured on the approved picture (the room at 1280×720, the rug's stones as the ruler).
        private static readonly Vector3 HeapWas = new Vector3(0.42f, 0.707f, 0f), HeapAt = new Vector3(0.33f, 0.707f, 0f);   // a bit to the left (Yam, build 7)
        private const float HeapScale = 0.36f, ClothScale = 0.396f;
        private static readonly Vector3 ClothAt = new Vector3(0.1215f, 0.3456f, 0f);

        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f), Wide = new Vector2(0.49819f, 0.08235f);

        // Every file: pixels per unit and pivot. The heap's pictures share one pivot, the ground under its middle, so they line up.
        private static readonly (string path, float ppu, Vector2 pivot)[] Files =
        {
            (Materials + "heap_straw.png", 200f, new Vector2(0.60677f, 0.075f)), (Materials + "heap_straw_rim.png", 200f, Wide),
            (Materials + "heap_straw_wood.png", 200f, new Vector2(0.51042f, 0.075f)), (Materials + "heap_straw_wood_rim.png", 200f, Wide),
            (Materials + "heap_all.png", 200f, new Vector2(0.51042f, 0.075f)), (Materials + "heap_all_rim.png", 200f, Wide),
            (Materials + "heap_new_rays.png", 200f, Wide), (Materials + "stone_cloth.png", 200f, Middle),
            (Materials + "choice_straw.png", 200f, Middle), (Materials + "choice_straw_hover.png", 200f, Middle), (Materials + "choice_straw_locked.png", 200f, Middle),
            (Materials + "choice_wood.png", 200f, Middle), (Materials + "choice_wood_hover.png", 200f, Middle), (Materials + "choice_wood_locked.png", 200f, Middle),
            (Materials + "choice_brick.png", 200f, Middle), (Materials + "choice_brick_hover.png", 200f, Middle), (Materials + "choice_brick_locked.png", 200f, Middle),
            (Stones + "stone_new_lv1.png", 400f, Middle), (Stones + "stone_new_lv2.png", 400f, Middle),
            (Stones + "stone_new_lv3.png", 400f, Middle), (Stones + "stone_new_lv4.png", 400f, Middle),
        };

        [MenuItem("Piglings/Barn/Set up materials and stones")]
        private static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("materials: leave Play mode first."); return; }
            int problems = SetUp();
            AssetDatabase.SaveAssets();
            if (problems == 0) Debug.Log("materials: the heap and the stones are set up. Look, then save the scene.");
            else Debug.LogError($"materials: {problems} thing(s) missing, see the errors above. Copy the files in and run this again.");
        }

        /// <summary>Everything. Returns how many things are missing (each one is logged).</summary>
        public static int SetUp()
        {
            int problems = 0;
            foreach (var (path, ppu, pivot) in Files) problems += Import(path, ppu, pivot);
            if (problems > 0) return problems;   // half the art would leave holes in the scene
            if (!NightLightingTools.AddSources(Enumerable.Range(1, 4).Select(StonePath).ToArray(), 1f, 24f, 0.4f)) problems++;
            problems += StoneLooks();
            problems += Choice("straw") + Choice("wood") + Choice("brick");
            problems += Heap();
            problems += Pile();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return problems;
        }

        private static string StonePath(int level) => $"{Stones}stone_new_lv{level}.png";
        private static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
        private static int Missing(string what) { Debug.LogError("materials: missing " + what); return 1; }

        // Full-rect mesh: a sprite's size is then exactly its canvas, and Throwable sizes a stone by that. Mipmaps: these are drawn much
        // smaller than their files, and shimmer without them.
        private static int Import(string path, float ppu, Vector2 pivot)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return Missing(path);
            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            bool right = importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single
                         && Mathf.Approximately(s.spritePixelsPerUnit, ppu) && s.spriteMeshType == SpriteMeshType.FullRect
                         && s.spriteAlignment == (int)SpriteAlignment.Custom && s.spritePivot == pivot && s.mipmapEnabled && s.alphaIsTransparency
                         && s.filterMode == FilterMode.Bilinear && s.wrapMode == TextureWrapMode.Clamp && s.npotScale == TextureImporterNPOTScale.None;
            if (right) return 0;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.ReadTextureSettings(s);   // again: changing the type fills in its own defaults
            s.spritePixelsPerUnit = ppu;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            s.mipmapEnabled = true;
            s.alphaIsTransparency = true;
            s.filterMode = FilterMode.Bilinear;
            s.wrapMode = TextureWrapMode.Clamp;
            s.npotScale = TextureImporterNPOTScale.None;
            importer.SetTextureSettings(s);
            importer.SaveAndReimport();
            return 0;
        }

        // The evolutions' looks (the pile, the hand, the flight, the rug, the pickers and the post-run all read these), and the pictures
        // laid out by hand in the scene that still show an old stone.
        private static int StoneLooks()
        {
            var stone = AssetDatabase.LoadAssetAtPath<ThrowableDefinition>(Defs + "Throwable_Stone.asset");
            if (stone == null) return Missing("Throwable_Stone.asset");
            var so = new SerializedObject(stone);
            var steps = so.FindProperty("evolutions");
            if (steps.arraySize < 4) return Missing("the stone's four evolutions");
            var swap = new Dictionary<Sprite, Sprite>();
            for (int i = 0; i < 4; i++)
            {
                var fresh = Load(StonePath(i + 1));
                steps.GetArrayElementAtIndex(i).FindPropertyRelative("sprite").objectReferenceValue = fresh;
                var old = Load($"{Stones}stone_lv{i + 1}.png");
                if (old != null) swap[old] = fresh;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var image in root.GetComponentsInChildren<Image>(true))
                    if (image.sprite != null && swap.TryGetValue(image.sprite, out var fresh)) Set(image, ("m_Sprite", fresh));
                foreach (var look in root.GetComponentsInChildren<SpriteRenderer>(true))
                    if (look.sprite != null && swap.TryGetValue(look.sprite, out var fresh)) Set(look, ("m_Sprite", fresh));
            }
            return 0;
        }

        private static int Choice(string kind)
        {
            var slice = Slice(kind);
            if (slice == null) return Missing($"Slice_barn_{kind}.asset");
            Set(slice, ("choiceSprite", Load($"{Materials}choice_{kind}.png")), ("choiceHoverSprite", Load($"{Materials}choice_{kind}_hover.png")),
                ("choiceLockedSprite", Load($"{Materials}choice_{kind}_locked.png")));
            return 0;
        }

        private static WallSliceDefinition Slice(string kind) => AssetDatabase.LoadAssetAtPath<WallSliceDefinition>($"{Defs}Slice_barn_{kind}.asset");

        // MaterialsHeap (hops when there's something new) ▸ Heap (lifts under the pointer) ▸ its rims and rays.
        private static int Heap()
        {
            var interaction = Object.FindAnyObjectByType<BarnInteraction>();
            var session = Object.FindAnyObjectByType<NightSession>();
            var flow = Object.FindAnyObjectByType<NightFlow>();
            if (interaction == null || session == null || flow == null) return Missing("the scene's BarnInteraction, NightSession or NightFlow");
            var roots = SceneManager.GetActiveScene().GetRootGameObjects();
            var root = roots.FirstOrDefault(r => r.name == HeapName);
            var old = roots.SelectMany(r => r.GetComponentsInChildren<MaterialsPileView>(true)).FirstOrDefault(v =>
                (root == null || v.gameObject != root) && new SerializedObject(v).FindProperty("spot").intValue == (int)BarnSpot.Materials);
            if (root == null)
            {
                if (old == null) return Missing("the scene's materials pile (MaterialsPileView, spot Materials)");
                root = new GameObject(HeapName);
                root.transform.position = HeapAt;
            }

            if ((root.transform.position - HeapWas).sqrMagnitude < 0.0001f) root.transform.position = HeapAt;   // still where the tool put it

            SpriteRenderer oldLook = null, oldGlow = null;
            if (old != null)
            {
                var was = new SerializedObject(old);
                oldGlow = was.FindProperty("glow").objectReferenceValue as SpriteRenderer;
                oldLook = old.GetComponent<SpriteRenderer>();
            }

            var heap = Look(root.transform, "Heap", oldLook, 0, HeapScale);
            var rim = Look(heap.transform, "Rim", oldGlow, -1, 1f);
            var newRim = Look(heap.transform, "New rim", oldGlow, -1, 1f);
            var newRays = Look(heap.transform, "New rays", oldGlow, 1, 1f);
            heap.sprite = Load(Materials + "heap_all.png");    // what the editor shows; at play the view picks
            rim.sprite = newRim.sprite = Load(Materials + "heap_all_rim.png");
            newRays.sprite = Load(Materials + "heap_new_rays.png");
            newRim.color = new Color(1f, 0.85f, 0.45f, 0f);
            rim.color = new Color(1f, 0.85f, 0.45f, 0.25f);
            newRays.color = new Color(1f, 1f, 1f, 0f);

            // The hover look: the old pile's own view, with its tuning, on the new heap.
            if (!root.TryGetComponent<MaterialsPileView>(out var hover))
            {
                hover = root.AddComponent<MaterialsPileView>();
                if (old != null) EditorUtility.CopySerialized(old, hover);
            }
            Set(hover, ("pile", heap.transform), ("glow", rim));

            if (!root.TryGetComponent<MaterialsHeapView>(out var view)) view = root.AddComponent<MaterialsHeapView>();
            Set(view, ("session", session), ("flow", flow), ("heap", heap), ("glow", rim), ("newRim", newRim), ("newRays", newRays));
            var so = new SerializedObject(view);
            var looks = so.FindProperty("looks");
            looks.arraySize = 3;
            Fill(looks.GetArrayElementAtIndex(0), "heap_straw", "straw");
            Fill(looks.GetArrayElementAtIndex(1), "heap_straw_wood", "straw", "wood");
            Fill(looks.GetArrayElementAtIndex(2), "heap_all", "straw", "wood", "brick");
            so.ApplyModifiedPropertiesWithoutUndo();

            Set(interaction, ("materials", heap));
            if (oldGlow != null) SwitchOff(oldGlow.gameObject);
            if (old != null) SwitchOff(old.gameObject);
            return 0;
        }

        private static void Fill(SerializedProperty look, string picture, params string[] kinds)
        {
            look.FindPropertyRelative("heap").objectReferenceValue = Load($"{Materials}{picture}.png");
            look.FindPropertyRelative("rim").objectReferenceValue = Load($"{Materials}{picture}_rim.png");
            var needs = look.FindPropertyRelative("materials");
            needs.arraySize = kinds.Length;
            for (int i = 0; i < kinds.Length; i++) needs.GetArrayElementAtIndex(i).objectReferenceValue = Slice(kinds[i]);
        }

        // The rug's cloth, and the roof pile's spacing.
        private static int Pile()
        {
            var rug = Object.FindAnyObjectByType<RugStonesView>();
            var pile = Object.FindAnyObjectByType<StonePile>();
            if (rug == null || pile == null) return Missing("the scene's RugStonesView or StonePile");

            var rag = rug.transform.parent;   // pile_rag: the stones' anchor hangs on it, so only its picture goes
            if (rag != null && rag.Find(ClothName) == null && rag.TryGetComponent<SpriteRenderer>(out var oldRag))
            {
                var cloth = Look(rag, ClothName, oldRag, 0, 1f);
                cloth.sprite = Load(Materials + "stone_cloth.png");
                cloth.transform.position = ClothAt;
                cloth.transform.localScale = Vector3.one * (ClothScale / Mathf.Max(0.0001f, rag.lossyScale.x));
                oldRag.enabled = false;
                EditorUtility.SetDirty(oldRag);
            }

            // Half a stone apart, as in the approved picture (a level-1 stone is 0.16 wide). Only from the value it had: a new tuning stays.
            var so = new SerializedObject(pile);
            foreach (var field in new[] { "spacing", "rowHeight" })
                if (Mathf.Approximately(so.FindProperty(field).floatValue, 0.1f)) so.FindProperty(field).floatValue = 0.08f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return 0;
        }

        // A child renderer, found or made. A new one is lit and sorted like the old one it stands for.
        private static SpriteRenderer Look(Transform parent, string name, SpriteRenderer like, int order, float scale)
        {
            var child = parent.Find(name);
            if (child != null && child.TryGetComponent<SpriteRenderer>(out var there)) return there;
            var made = new GameObject(name).AddComponent<SpriteRenderer>();
            made.transform.SetParent(parent, worldPositionStays: false);
            made.transform.localScale = Vector3.one * scale;
            made.sortingOrder = order;
            if (like != null) { made.sharedMaterial = like.sharedMaterial; made.sortingLayerID = like.sortingLayerID; }
            return made;
        }

        private static void SwitchOff(GameObject go)
        {
            if (!go.activeSelf) return;
            go.SetActive(false);
            EditorUtility.SetDirty(go);
        }

        private static void Set(Object target, params (string field, Object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values) so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
