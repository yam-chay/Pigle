using System.Collections.Generic;
using System.Linq;
using Piglings.Definitions;
using Piglings.Presentation;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The stone choice (#159) and gravel's own drawings, put into the project and the open scene. Runs inside
    /// Piglings ▸ Test build ▸ Set up open scene, or alone: Piglings ▸ Barn ▸ Set up the stone choice. The pictures come outside git (art round 6);
    /// this sets their import settings, dresses the gravel, makes one object, "Stone choice", and links it to the picker, the camera and the keys.
    /// Safe to run again: the object is found, not made twice, and keeps its tuning; a gravel sprite or trail set by hand stays.
    /// It doesn't save the scene.
    /// </summary>
    internal static class StoneChoiceTool
    {
        private const string Folder = "Assets/_Piglings/Art/Barn/StoneChoice/";
        private const string Gravel = "Assets/_Piglings/Art/Props/Weapons/Gravel/", Stones = "Assets/_Piglings/Art/Props/Weapons/Stone/";
        private const string Defs = "Assets/_Piglings/Definitions/";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string RootName = "Stone choice", ClothName = "StoneCloth", PigName = "RoomPig";
        private const float StonePixels = 400f;      // the stone's own density: gravel is drawn on the same canvas

        // The view's field, its picture, how many of its pixels are one stage pixel, and the edges that never stretch (left and right, in its pixels).
        private static readonly (string field, string file, float density, float edge)[] Pictures =
        {
            ("ground", "choice_ground", 1f, 0f), ("corners", "choice_corners", 0.25f, 0f), ("lightCone", "choice_light", 1f, 0f), ("glow", "choice_glow", 0.5f, 0f),
            ("disc", "choice_disc", 1f, 0f), ("cloth", "choice_cloth", 2.4f, 0f), ("clothShape", "choice_cloth_shape", 2.4f, 0f),
            ("sign", "choice_sign", 2f, 0f), ("sack", "choice_sack", 2.5f, 0f), ("padlock", "choice_lock", 2.5f, 0f), ("back", "choice_back", 2f, 0f),
            ("rope", "choice_rope", 4f, 0f), ("trough", "choice_trough", 2f, 52f), ("troughInside", "choice_trough_inside", 2f, 28f), ("troughFill", "choice_trough_fill", 2f, 24f),
            ("notch", "choice_notch", 4f, 0f), ("wolf", "choice_wolf", 4f, 0f), ("board", "choice_board", 2f, 0f), ("bar", "choice_bar", 4f, 32f),
            ("ring", "choice_ring", 4f, 0f), ("ringLarge", "choice_ring_large", 2f, 0f), ("dashes", "choice_dashes", 4f, 0f), ("dashesLarge", "choice_dashes_large", 2f, 0f),
            ("hitStar", "choice_hit", 2f, 0f), ("points", "choice_points", 2f, 0f), ("size", "choice_size", 2f, 0f), ("weight", "choice_weight", 2f, 0f), ("clock", "choice_clock", 2f, 0f),
        };

        // Gravel's trails: the colour of its lit side at each evolution. What the copy of the stone had = nobody has chosen yet.
        private static readonly Color32[] Trails = { new Color32(0xB9, 0xC6, 0xD2, 255), new Color32(0x6F, 0xD3, 0xC4, 255), new Color32(0xFF, 0xA8, 0x4F, 255), new Color32(0xC6, 0xCC, 0xFF, 255) };

        [MenuItem("Piglings/Barn/Set up the stone choice")]
        private static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("stone choice: leave Play mode first."); return; }
            int problems = SetUp();
            GameFontTool.LinkWords();      // the outline, if the font is there already
            AssetDatabase.SaveAssets();
            if (problems == 0) Debug.Log("stone choice: set up. Look, then save the scene.");
            else Debug.LogError($"stone choice: {problems} thing(s) missing, see the errors above. Copy the files in and run this again.");
        }

        /// <summary>Everything. Returns how many things are missing (each one is logged).</summary>
        public static int SetUp()
        {
            int problems = 0;
            foreach (var (_, file, density, edge) in Pictures) problems += Import(Folder + file + ".png", density, edge, file == "choice_rope");
            foreach (var path in Extra()) problems += Import(path, path.StartsWith(Gravel) ? StonePixels : 1f, 0f, false);
            if (problems > 0) return problems;      // half the pictures would leave holes
            if (!NightLightingTools.AddSources(Levels().SelectMany(GravelFiles).ToArray(), 1f, 24f, 0.4f)) problems++;
            problems += GravelLooks();
            problems += Scene();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return problems;
        }

        private static IEnumerable<int> Levels() => Enumerable.Range(1, 4);
        private static IEnumerable<string> GravelFiles(int level) => new[] { "a", "b", "c" }.Select(k => $"{Gravel}gravel_lv{level}_{k}.png");
        private static string Large(string kind) => $"{Folder}large_{kind}.png";
        private static string Shape(string kind) => $"{Folder}shape_{kind}.png";

        private static IEnumerable<string> Extra()
        {
            foreach (int level in Levels())
            {
                yield return Large($"stone{level}");
                foreach (var file in GravelFiles(level)) yield return file;
                foreach (var k in new[] { "a", "b", "c" }) yield return Large($"gravel{level}{k}");
            }
            foreach (var shape in new[] { "stone", "crystal", "gravela", "gravelb", "gravelc" }) yield return Shape(shape);
        }

        // The evolutions' sprites and trails. Only what still is the stone's: a gravel tuned by hand stays.
        private static int GravelLooks()
        {
            var gravel = AssetDatabase.LoadAssetAtPath<ThrowableDefinition>(Defs + "Throwable_Gravel.asset");
            var stone = AssetDatabase.LoadAssetAtPath<ThrowableDefinition>(Defs + "Throwable_Stone.asset");
            if (gravel == null || stone == null) return Missing("Throwable_Gravel.asset or Throwable_Stone.asset");
            var so = new SerializedObject(gravel);
            var steps = so.FindProperty("evolutions");
            for (int i = 0; i < Mathf.Min(4, steps.arraySize); i++)
            {
                var step = steps.GetArrayElementAtIndex(i);
                var files = GravelFiles(i + 1).Select(Load).ToArray();
                var sprite = step.FindPropertyRelative("sprite");
                if (sprite.objectReferenceValue == null || AssetDatabase.GetAssetPath(sprite.objectReferenceValue).StartsWith(Stones)) sprite.objectReferenceValue = files[0];
                var others = step.FindPropertyRelative("otherSprites");
                if (others.arraySize == 0 && sprite.objectReferenceValue == files[0])
                {
                    others.arraySize = 2;
                    others.GetArrayElementAtIndex(0).objectReferenceValue = files[1];
                    others.GetArrayElementAtIndex(1).objectReferenceValue = files[2];
                }
                var trail = step.FindPropertyRelative("trailColour");
                if (Untouched(trail.colorValue, stone, i + 1)) trail.colorValue = Trails[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return 0;
        }

        // White (the default), or what the stone has at this evolution: gravel was made as a copy of it.
        private static bool Untouched(Color colour, ThrowableDefinition stone, int level) => Same(colour, Color.white) || Same(colour, stone.TrailColourFor(level));
        private static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.02f;

        private static int Scene()
        {
            var roots = SceneManager.GetActiveScene().GetRootGameObjects();
            T One<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();
            Transform Named(string n) => roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(x => x.name == n);

            var session = One<NightSession>();
            var flow = One<NightFlow>();
            var director = One<CameraDirector>();
            var picker = One<WeaponPicker>();
            var rug = One<RugStonesView>();
            var pig = Named(PigName);
            if (session == null || flow == null || director == null || rug == null) return Missing("the scene's NightSession, NightFlow, CameraDirector or RugStonesView");
            if (picker == null) return Missing("the scene's WeaponPicker (run Piglings > Barn > Add barn hub pickers to open scene first)");

            var choice = One<StoneChoice>();
            if (choice == null)
            {
                var made = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(made, "Stone choice");
                choice = made.AddComponent<StoneChoice>();
            }
            if (!choice.TryGetComponent<StoneChoiceView>(out var view)) view = choice.gameObject.AddComponent<StoneChoiceView>();

            int problems = 0;
            Set(choice, ("flow", flow), ("picker", picker), ("director", director), ("cam", director.GetComponent<Camera>()));
            Set(director, ("stoneChoice", choice));
            var touch = One<WorldTouch>();
            if (touch != null) Set(touch, ("stones", choice)); else problems += Missing("the scene's WorldTouch: Esc won't close an open pile first");

            var cloth = Named(ClothName);
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            if (unlit == null) problems += Missing(UnlitMaterial);
            if (pig == null) problems += Missing($"the barn room's pig ({PigName})");
            Set(view, ("choice", choice), ("session", session), ("rug", rug), ("rugCloth", cloth != null ? cloth.GetComponent<SpriteRenderer>() : null), ("roomPig", pig), ("material", unlit));
            Set(view, Pictures.Select(p => (p.field, (Object)Load(Folder + p.file + ".png"))).ToArray());

            var so = new SerializedObject(view);
            var list = so.FindProperty("stones");
            var art = new List<(string look, string large, string shape)>();
            foreach (int level in Levels())
            {
                art.Add(($"{Stones}stone_new_lv{level}.png", Large($"stone{level}"), Shape(level == 3 ? "crystal" : "stone")));
                foreach (var k in new[] { "a", "b", "c" }) art.Add(($"{Gravel}gravel_lv{level}_{k}.png", Large($"gravel{level}{k}"), Shape("gravel" + k)));
            }
            list.arraySize = art.Count;
            for (int i = 0; i < art.Count; i++)
            {
                var look = Load(art[i].look);
                if (look == null) problems += Missing(art[i].look);
                var item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("look").objectReferenceValue = look;
                item.FindPropertyRelative("large").objectReferenceValue = Load(art[i].large);
                item.FindPropertyRelative("shape").objectReferenceValue = Load(art[i].shape);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return problems;
        }

        private static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
        private static int Missing(string what) { Debug.LogError("stone choice: missing " + what); return 1; }

        private static void Set(Object target, params (string field, Object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var p = so.FindProperty(field);
                if (p == null) { Debug.LogError($"stone choice: {target.GetType().Name} has no field '{field}'"); continue; }
                p.objectReferenceValue = value;
            }
            so.ApplyModifiedProperties();
        }

        // Every picture is placed and turned by its middle. Full-rect mesh: some are stretched, the rope is tiled, and a stone is sized by its canvas.
        private static int Import(string path, float pixelsPerUnit, float edge, bool repeats)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return Missing(path);
            var border = new Vector4(edge, 0f, edge, 0f);
            var wrap = repeats ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            bool right = importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single
                         && Mathf.Approximately(s.spritePixelsPerUnit, pixelsPerUnit) && s.spriteMeshType == SpriteMeshType.FullRect
                         && s.spriteAlignment == (int)SpriteAlignment.Center && s.spriteBorder == border && s.mipmapEnabled && s.alphaIsTransparency
                         && s.filterMode == FilterMode.Bilinear && s.wrapMode == wrap && s.npotScale == TextureImporterNPOTScale.None && importer.maxTextureSize >= 4096;
            if (right) return 0;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.ReadTextureSettings(s);   // again: changing the type fills in its own defaults
            s.spritePixelsPerUnit = pixelsPerUnit;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.spriteBorder = border;
            s.mipmapEnabled = true;
            s.alphaIsTransparency = true;
            s.filterMode = FilterMode.Bilinear;
            s.wrapMode = wrap;
            s.npotScale = TextureImporterNPOTScale.None;
            importer.SetTextureSettings(s);
            importer.maxTextureSize = 4096;      // the ground is 2100 across; smaller, its size in the world would change
            importer.SaveAndReimport();
            return 0;
        }
    }
}
