using System.Linq;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The wall choice's hoist (#153), put into the project and the open scene. Runs inside Piglings ▸ Test build ▸ Set up open scene, or
    /// alone: Piglings ▸ Barn ▸ Set up the hoist. The pictures come outside git (Art/Barn/Hoist); this sets their import settings, makes one
    /// object, "Slice hoist", and gives it to the scene's SlicePicker. Everything that hangs is made at play.
    /// Safe to run again: the object is found, not made twice, and keeps its tuning. It doesn't save the scene.
    /// </summary>
    internal static class HoistTool
    {
        private const string Folder = "Assets/_Piglings/Art/Barn/Hoist/";
        private const string LockIcon = "Assets/_Piglings/Art/Barn/barn_open_doors/icon_lock.png";
        private const string RootName = "Slice hoist";
        private const float PixelsPerUnit = 200f;

        // The SliceHoist's field, its picture, and the edges that never stretch (left and right; a wide barn's slice gets a longer slab).
        private static readonly (string field, string file, float edge)[] Pictures =
        {
            ("beam", "hoist_beam", 0f), ("wheel", "hoist_wheel", 0f), ("rope", "hoist_rope", 0f), ("knot", "hoist_knot", 0f),
            ("slab", "hoist_slab", 90f), ("rim", "hoist_slab_rim", 110f),
            ("crateBack", "hoist_crate_back", 0f), ("crateFront", "hoist_crate_front", 0f),
            ("bird", "hoist_bird", 0f), ("birdFlying", "hoist_bird_fly", 0f),
        };

        [MenuItem("Piglings/Barn/Set up the hoist")]
        private static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("hoist: leave Play mode first."); return; }
            int problems = SetUp();
            if (problems == 0) Debug.Log("hoist: set up. Look, then save the scene.");
            else Debug.LogError($"hoist: {problems} thing(s) missing, see the errors above. Copy the files in and run this again.");
        }

        /// <summary>Everything. Returns how many things are missing (each one is logged).</summary>
        public static int SetUp()
        {
            int problems = Pictures.Sum(p => Import(Folder + p.file + ".png", p.edge));
            if (problems > 0) return problems;   // half the pictures would hang in the air

            var roots = SceneManager.GetActiveScene().GetRootGameObjects();
            var picker = roots.SelectMany(r => r.GetComponentsInChildren<SlicePicker>(true)).FirstOrDefault();
            if (picker == null) return Missing("the scene's SlicePicker");
            var hoist = roots.SelectMany(r => r.GetComponentsInChildren<SliceHoist>(true)).FirstOrDefault();
            if (hoist == null)
            {
                var made = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(made, "Slice hoist");
                hoist = made.AddComponent<SliceHoist>();
            }

            var so = new SerializedObject(hoist);
            foreach (var (field, file, _) in Pictures) so.FindProperty(field).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + file + ".png");
            // The barn's own lock. Another one chosen by hand stays.
            var padlock = so.FindProperty("lockSprite");
            if (padlock.objectReferenceValue == null) padlock.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(LockIcon);
            if (padlock.objectReferenceValue == null) problems += Missing(LockIcon);
            so.ApplyModifiedPropertiesWithoutUndo();

            var pick = new SerializedObject(picker);
            pick.FindProperty("hoist").objectReferenceValue = hoist;
            pick.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return problems;
        }

        private static int Missing(string what) { Debug.LogError("hoist: missing " + what); return 1; }

        // Every picture turns and hangs from the middle of its canvas. Full-rect mesh: the slab is sliced and the rope tiled. Mipmaps: they are
        // drawn much smaller than their files.
        private static int Import(string path, float edge)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return Missing(path);
            var border = new Vector4(edge, 0f, edge, 0f);
            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            bool right = importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single
                         && Mathf.Approximately(s.spritePixelsPerUnit, PixelsPerUnit) && s.spriteMeshType == SpriteMeshType.FullRect
                         && s.spriteAlignment == (int)SpriteAlignment.Center && s.spriteBorder == border && s.mipmapEnabled && s.alphaIsTransparency
                         && s.filterMode == FilterMode.Bilinear && s.wrapMode == TextureWrapMode.Clamp && s.npotScale == TextureImporterNPOTScale.None;
            if (right) return 0;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.ReadTextureSettings(s);   // again: changing the type fills in its own defaults
            s.spritePixelsPerUnit = PixelsPerUnit;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.spriteBorder = border;
            s.mipmapEnabled = true;
            s.alphaIsTransparency = true;
            s.filterMode = FilterMode.Bilinear;
            s.wrapMode = TextureWrapMode.Clamp;
            s.npotScale = TextureImporterNPOTScale.None;
            importer.SetTextureSettings(s);
            importer.SaveAndReimport();
            return 0;
        }
    }
}
