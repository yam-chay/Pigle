using System.Linq;
using Piglings.Definitions;
using Piglings.Presentation;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The little wooden tags (#162), in one click:
    ///   Piglings ▸ UI ▸ Set up the tooltips
    /// The pictures come outside git (art round 14). It sets their import settings, makes Definitions/Tips.asset from TipTable, one root,
    /// "Tooltips", with the tag's own canvas, the hand and the places that have tags, and the TIPS sign in the barn; and wires them.
    /// Runs inside Test build ▸ Set up open scene, after the tools that make what the tags point at. Safe to run again: words, seconds and places that
    /// are there stay, only what is missing is added and the references are set again. One Undo step. It doesn't save the scene.
    /// </summary>
    internal static class TipsTool
    {
        private const string Step = "Tooltips", RootName = "Tooltips", SignName = "Tips sign";
        private const string Art = "Assets/_Piglings/Art/UI/Tips/", Asset = "Assets/_Piglings/Definitions/Tips.asset";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const int OverTheBoards = 90;      // the other canvases are at 0, 20 and 50

        // The nail, from the peg drum: right of its shelf, over the materials. The approved sketch's place.
        private static readonly Vector3 FromDrum = new Vector3(0.785f, -0.367f, 0f);

        // The picture, its border (pixels, the same on every side) and the middle of the sprite (the sign's cord: its nail).
        private static readonly (string file, float border, Vector2 pivot)[] Pictures =
        {
            ("tip_tag", 48f, new Vector2(0.5f, 0.5f)), ("tip_cord", 0f, new Vector2(0.5f, 0.5f)), ("tip_post", 0f, new Vector2(0.5f, 0.5f)), ("tip_pin", 0f, new Vector2(0.5f, 0.5f)),
            ("tips_on", 0f, new Vector2(0.5f, 0.5f)), ("tips_off", 0f, new Vector2(0.5f, 0.5f)), ("tips_glow", 0f, new Vector2(0.5f, 0.5f)), ("tips_cord", 0f, new Vector2(0.5f, 0.8f)),
        };

        [MenuItem("Piglings/UI/Set up the tooltips")]
        private static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("tooltips: leave Play mode first."); return; }
            int problems = SetUp();
            GameFontTool.LinkWords();
            AssetDatabase.SaveAssets();
            if (problems == 0) Debug.Log("tooltips: set up. Look, then save the scene. In Play mode rest the mouse on anything for a second and a half.");
            else Debug.LogError($"tooltips: {problems} thing(s) missing, see the errors above. Copy the files in and run this again.");
        }

        /// <summary>Everything. Returns how many things are missing (each one is logged).</summary>
        public static int SetUp()
        {
            _missing = 0;
            foreach (var (file, border, pivot) in Pictures) Import(Art + file + ".png", border, pivot);
            var words = Words();
            Scene(words);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            return _missing;
        }

        private static int _missing;

        // ---------- the words ----------

        private static TipsDefinition Words()
        {
            var words = AssetDatabase.LoadAssetAtPath<TipsDefinition>(Asset);
            if (words == null)
            {
                words = ScriptableObject.CreateInstance<TipsDefinition>();
                AssetDatabase.CreateAsset(words, Asset);
                Debug.Log("tooltips: made " + Asset);
            }
            var so = new SerializedObject(words);
            var list = so.FindProperty("tips");
            foreach (var (id, title, line) in TipTable.All)
            {
                bool there = false;
                for (int i = 0; i < list.arraySize && !there; i++) there = list.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id;
                if (there) continue;
                list.arraySize++;
                var entry = list.GetArrayElementAtIndex(list.arraySize - 1);
                entry.FindPropertyRelative("id").stringValue = id;
                entry.FindPropertyRelative("title").stringValue = title;
                entry.FindPropertyRelative("line").stringValue = line;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return words;
        }

        // ---------- the scene ----------

        private static void Scene(TipsDefinition words)
        {
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            T One<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();

            var session = One<NightSession>();
            var flow = One<NightFlow>();
            var director = One<CameraDirector>();
            var interaction = One<BarnInteraction>();
            var drum = One<PegDrum>();
            if (session == null || flow == null || director == null || interaction == null || drum == null)
            {
                Missing("the scene's NightSession, NightFlow, CameraDirector, BarnInteraction or PegDrum (open TestNight, and run Piglings ▸ Test build ▸ Set up open scene)");
                return;
            }
            var cam = director.GetComponent<Camera>();
            var unlit = Need(AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial), UnlitMaterial);

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(Step);
            int group = Undo.GetCurrentGroup();

            var root = roots.FirstOrDefault(r => r.name == RootName);
            if (root == null)
            {
                // One unit is one pixel of the screen (no scaler), and no touch ever stops at it (no raycaster).
                root = new GameObject(RootName, typeof(Canvas));
                Undo.RegisterCreatedObjectUndo(root, Step);
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = OverTheBoards;
            }

            var hand = Part<TipHand>(root);
            Set(hand, ("session", session), ("flow", flow), ("cam", cam), ("definition", words));
            var view = Part<TipsView>(root);
            Set(view, ("session", session), ("hand", hand), ("cam", cam), ("definition", words), ("board", Picture("tip_tag")), ("cord", Picture("tip_cord")), ("post", Picture("tip_post")),
                ("pin", Picture("tip_pin")));

            var sign = Need(One<NightSignBoard>(), "the scene's NightSignBoard");
            Set(Part<BarnTips>(root), ("tips", view), ("session", session), ("flow", flow), ("interaction", interaction), ("drum", drum), ("sign", sign),
                ("rug", Need(One<RugStonesView>(), "the scene's RugStonesView")), ("hoist", Need(One<SliceHoist>(), "the scene's SliceHoist")));
            Set(Part<StoneTips>(root), ("tips", view), ("choice", Need(One<StoneChoice>(), "the scene's StoneChoice")));
            Set(Part<SkyTips>(root), ("tips", view), ("session", session), ("flow", flow), ("moon", Need(One<NightMoon>(), "the scene's NightMoon")), ("sign", sign));
            var pig = One<PigView>();
            Set(Part<NightTips>(root), ("tips", view), ("session", session), ("flow", flow), ("board", Need(One<NightScoreboard>(), "the scene's NightScoreboard")),
                ("stars", Need(One<HourStarsView>(), "the scene's HourStarsView")), ("hill", Need(One<WolfHillView>(), "the scene's WolfHillView")),
                ("spawner", Need(One<RobotSpawner>(), "the scene's RobotSpawner")), ("pile", Need(One<StonePile>(), "the scene's StonePile")),
                ("shelf", Need(One<PegShelf>(), "the scene's PegShelf")), ("pig", pig != null ? pig.transform : Need<Transform>(null, "the scene's PigView")),
                ("line", Need(One<DangerZone>(), "the scene's DangerZone")), ("heap", Need(One<WolfHeapView>(), "the scene's WolfHeapView")));

            // The way on, in words, until the player has done it once (#181).
            Set(Part<WayTags>(root), ("session", session), ("flow", flow), ("moon", One<NightMoon>()), ("touch", Need(One<WorldTouch>(), "the scene's WorldTouch")), ("tips", view), ("cam", cam));

            // The TIPS sign: a new one hangs by the drum; one that is there stays where it was put.
            var switches = One<TipsSignView>();
            if (switches == null)
            {
                var made = new GameObject(SignName);
                Undo.RegisterCreatedObjectUndo(made, Step);
                made.transform.position = drum.transform.position + FromDrum;
                switches = Undo.AddComponent<TipsSignView>(made);
            }
            var swings = switches.transform.Find("Swings");
            if (swings == null)
            {
                var made = new GameObject("Swings");
                Undo.RegisterCreatedObjectUndo(made, Step);
                made.transform.SetParent(switches.transform, false);
                swings = made.transform;
            }
            Set(switches, ("session", session), ("interaction", interaction), ("definition", words), ("swings", swings), ("cord", Picture("tips_cord")), ("onSprite", Picture("tips_on")),
                ("offSprite", Picture("tips_off")), ("glow", Picture("tips_glow")), ("material", unlit));
            Set(interaction, ("tips", swings));
            Undo.CollapseUndoOperations(group);
        }

        // ---------- pieces ----------

        private static T Part<T>(GameObject on) where T : Component
        {
            var part = on.GetComponent<T>();
            return part != null ? part : Undo.AddComponent<T>(on);
        }

        private static Sprite Picture(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + file + ".png");      // Import has already said it is missing

        private static T Need<T>(T thing, string what) where T : Object
        {
            if (thing != null) return thing;
            Missing(what);
            return null;
        }

        private static void Missing(string what) { Debug.LogError("tooltips: missing " + what); _missing++; }

        private static void Set(Object target, params (string field, Object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var p = so.FindProperty(field);
                if (p == null) { Missing($"{target.GetType().Name}'s field '{field}'"); continue; }
                p.objectReferenceValue = value;
            }
            so.ApplyModifiedProperties();
        }

        private static void Import(string path, float edge, Vector2 pivot)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) { Missing(path); return; }
            var border = new Vector4(edge, edge, edge, edge);
            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            bool right = importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single
                         && Mathf.Approximately(s.spritePixelsPerUnit, 100f) && s.spriteMeshType == SpriteMeshType.FullRect && s.spriteAlignment == (int)SpriteAlignment.Custom
                         && s.spritePivot == pivot && s.spriteBorder == border && s.mipmapEnabled && s.alphaIsTransparency && s.wrapMode == TextureWrapMode.Clamp
                         && s.npotScale == TextureImporterNPOTScale.None;
            if (right) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.ReadTextureSettings(s);   // again: changing the type fills in its own defaults
            s.spritePixelsPerUnit = 100f;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            s.spriteBorder = border;
            s.mipmapEnabled = true;
            s.alphaIsTransparency = true;
            s.filterMode = FilterMode.Bilinear;
            s.wrapMode = TextureWrapMode.Clamp;
            s.npotScale = TextureImporterNPOTScale.None;
            importer.SetTextureSettings(s);
            importer.SaveAndReimport();
        }
    }
}
