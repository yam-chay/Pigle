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
    /// The wolf's hill beside the barn (#170), in one click:
    ///   Piglings ▸ Night ▸ Set up the wolf's hill
    /// Sets the pictures' import settings (Art/WolfHill, they come outside git; the wolfbots on the path are hill_walkers), makes Definitions/WolfHill.asset, adds "Wolf hill" to the scene and
    /// wires it, sends the hours' moon behind the hill, and moves the score board a little to the right, with the barn's part of the picture.
    /// The asset and the numbers are only written when they are new or exactly the ones from before, so what was tuned by hand stays; safe to run again.
    /// Test build ▸ Set up open scene runs it, after the barn fills the picture.
    ///   Piglings ▸ Night ▸ Back to before the wolf's hill: the hill off (not deleted), the moon, the board and the barn where they were. The next Test
    /// build sets it up again. One Undo step each for the scene. It doesn't save the scene.
    /// </summary>
    internal static class WolfHillTool
    {
        private const string Step = "The wolf's hill", ObjectName = "Wolf hill";
        private const string Art = "Assets/_Piglings/Art/WolfHill/", AssetPath = "Assets/_Piglings/Definitions/WolfHill.asset";
        private const string Glow = "Assets/_Piglings/Art/UI/sky_moon_glow.png";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        // Each picture's pixels to a point of the 1920×1080 picture, and the point it stands on (0 to 1, from its bottom left). Tools/Art/wolf_hill.py
        // draws them to these. A new drawing with the same name, size and foot takes the old one's place.
        private static readonly (string file, float pixels, float x, float y)[] Pictures =
        {
            ("hill_land", 1.5f, 524f / 584f, 40f / 376f), ("hill_far", 0.8f, 0.5f, 196f / 280f), ("hill_cloud", 1f, 0.5f, 0.5f),
            ("hill_tree", 1.5f, 0.5f, 20f / 336f), ("hill_tree_arm", 1.5f, 14f / 112f, 18f / 56f), ("hill_tree_gear", 1.5f, 0.5f, 0.5f), ("hill_tree_lamp", 1.5f, 0.5f, 0.5f),
            ("hill_bot_basic", 2.16f, 0.5f, 0.95f), ("hill_bot_jumper", 2.16f, 0.5f, 0.95f), ("hill_bot_plungers", 2.16f, 0.5f, 0.95f), ("hill_bot_dish", 2.16f, 0.5f, 0.95f),
            ("hill_bot_pathfinder", 2.16f, 0.5f, 0.95f), ("hill_bot_dodger", 2.16f, 0.5f, 0.95f),
        };

        // Which picture hangs for which kind (the Robot Definitions' ids).
        private static readonly (string kind, string file)[] Kinds =
        {
            ("wolfbot_basic", "hill_bot_basic"), ("wolfbot_jumper", "hill_bot_jumper"), ("wolfbot_plungers", "hill_bot_plungers"), ("wolfbot_dish", "hill_bot_dish"),
            ("wolfbot_pathfinder", "hill_bot_pathfinder"), ("wolfbot_dodger", "hill_bot_dodger"),
        };

        [MenuItem("Piglings/Night/Set up the wolf's hill")]
        private static void Menu() => SetUp();

        /// <summary>How many things are missing (said in the console).</summary>
        public static int SetUp()
        {
            if (EditorApplication.isPlaying) return Missing("Edit mode: leave Play mode first");
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            T One<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();
            var session = One<NightSession>();
            var flow = One<NightFlow>();
            var director = One<CameraDirector>();
            var spawner = One<RobotSpawner>();
            var stars = One<HourStarsView>();
            if (session == null || flow == null || director == null || spawner == null || stars == null)
                return Missing("the scene's NightSession, NightFlow, CameraDirector, RobotSpawner or HourStarsView (open TestNight, and run Set up the board and the stars first)");

            int problems = 0;
            foreach (var (file, pixels, x, y) in Pictures) problems += Import(Art + file + ".png", pixels, new Vector2(x, y), true);
            problems += Import(Art + "wolf_sheet.png", 100f, new Vector2(0.5f, 0.5f), false);
            problems += Import(Art + "hill_walkers.png", 100f, new Vector2(0.5f, 0.5f), false);
            problems += RightWalkers() + RightTree();
            var definition = Definition(ref problems);
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            if (unlit == null) problems += Missing(UnlitMaterial);

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(Step);
            int group = Undo.GetCurrentGroup();
            var hill = One<WolfHillView>();
            if (hill == null)
            {
                var go = new GameObject(ObjectName, typeof(WolfHillView));
                Undo.RegisterCreatedObjectUndo(go, Step);
                hill = go.GetComponent<WolfHillView>();
            }
            else if (!hill.gameObject.activeSelf)
            {
                Undo.RecordObject(hill.gameObject, Step);
                hill.gameObject.SetActive(true);
            }
            Set(hill, ("session", session), ("flow", flow), ("director", director), ("cam", director.GetComponent<Camera>()), ("spawner", spawner));
            // Another definition or material may have been chosen by hand.
            Fill(hill, ("definition", definition), ("material", unlit));
            Set(stars, ("hill", hill));
            problems += Wrap(roots, director, true);
            OneWolf(roots, true);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (problems == 0) Debug.Log("wolf's hill: set up. F2 ▸ THE WOLF hides him or his wolfbots on the path, or plays his moods. Look, then save the scene.");
            else Debug.LogError($"wolf's hill: {problems} thing(s) missing, see the errors above. Copy the files in and run this again.");
            return problems;
        }

        [MenuItem("Piglings/Night/Back to before the wolf's hill")]
        private static void Back()
        {
            if (EditorApplication.isPlaying) { Missing("Edit mode: leave Play mode first"); return; }
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Back to before the wolf's hill");
            int group = Undo.GetCurrentGroup();
            foreach (var hill in roots.SelectMany(r => r.GetComponentsInChildren<WolfHillView>(true)))
            {
                Undo.RecordObject(hill.gameObject, Step);
                hill.gameObject.SetActive(false);
            }
            foreach (var stars in roots.SelectMany(r => r.GetComponentsInChildren<HourStarsView>(true))) Set(stars, ("hill", null));
            var director = roots.SelectMany(r => r.GetComponentsInChildren<CameraDirector>(true)).FirstOrDefault();
            if (director != null) Wrap(roots, director, false);
            OneWolf(roots, false);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("wolf's hill: off, and the board, the barn and the moon are back where they were. Test build ▸ Set up open scene would set it up again.");
        }

        // On a loss the stand-in wolf climbed to the chimney (WolfChimneyPlaceholder). With the wolf himself on the hill there would be two at once, so
        // the stand-in rests while the hill is on. The flow keeps its own time, so the loss lasts as long either way.
        private static void OneWolf(GameObject[] roots, bool hill)
        {
            foreach (var standIn in roots.SelectMany(r => r.GetComponentsInChildren<WolfChimneyPlaceholder>(true)))
            {
                if (standIn.enabled != hill) continue;
                Undo.RecordObject(standIn, Step);
                standIn.enabled = !hill;
            }
        }

        // The board a little to the right and the barn's part of the picture with it. Only from exactly where they were; back only from exactly here.
        private static int Wrap(GameObject[] roots, CameraDirector director, bool on)
        {
            float boardFrom = on ? HillPlaces.BoardXBefore : HillPlaces.BoardX, boardTo = on ? HillPlaces.BoardX : HillPlaces.BoardXBefore;
            var ladder = roots.SelectMany(r => r.GetComponentsInChildren<NightHudFade>(true)).FirstOrDefault(f => f.name == "Hour ladder");
            var board = ladder != null ? ladder.transform.Find("Board") as RectTransform : null;
            if (board == null) return Missing("\"Hour ladder/Board\" (run Set up the board and the stars first)");
            if (Mathf.Abs(board.anchoredPosition.x - boardFrom) < 0.5f)
            {
                Undo.RecordObject(board, Step);
                board.anchoredPosition = new Vector2(boardTo, board.anchoredPosition.y);
            }
            else if (Mathf.Abs(board.anchoredPosition.x - boardTo) > 0.5f) Debug.LogWarning($"wolf's hill: the board is at {board.anchoredPosition.x}, put there by hand. Left as it is (here: {boardTo}).", board);

            var camera = new SerializedObject(director);
            // The two go together: with one of them chosen by hand, both are.
            var from = camera.FindProperty("nightFreeFrom");
            var to = camera.FindProperty("nightFreeTo");
            var before = new Vector2(HillPlaces.FreeFromBefore, HillPlaces.FreeToBefore);
            var here = new Vector2(HillPlaces.FreeFrom, HillPlaces.FreeTo);
            Vector2 now = new Vector2(from.floatValue, to.floatValue), goal = on ? here : before;
            if ((now - (on ? before : here)).sqrMagnitude < 1e-6f)
            {
                from.floatValue = goal.x; to.floatValue = goal.y;
                camera.ApplyModifiedProperties();
            }
            else if ((now - goal).sqrMagnitude > 1e-6f) Debug.LogWarning($"wolf's hill: CameraDirector ▸ Night Free From, To are {now.x}, {now.y}, set by hand. Left as they are (here: {goal.x}, {goal.y}).", director);
            return 0;
        }

        private static WolfHillDefinition Definition(ref int problems)
        {
            var asset = AssetDatabase.LoadAssetAtPath<WolfHillDefinition>(AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WolfHillDefinition>();
                AssetDatabase.CreateAsset(asset, AssetPath);
                Debug.Log("wolf's hill: made " + AssetPath);
            }
            Fill(asset, ("wolfSheet", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "wolf_sheet.png")),
                 ("walkerSheet", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "hill_walkers.png")), ("hill", Picture("hill_land")), ("farLand", Picture("hill_far")),
                 ("cloud", Picture("hill_cloud")), ("tree", Picture("hill_tree")), ("treeArm", Picture("hill_tree_arm")), ("treeGear", Picture("hill_tree_gear")), ("lamp", Picture("hill_tree_lamp")), ("glow", AssetDatabase.LoadAssetAtPath<Sprite>(Glow)));
            if (AssetDatabase.LoadAssetAtPath<Sprite>(Glow) == null) problems += Missing(Glow);

            // A kind that is missing is added; one that is there keeps its picture.
            var so = new SerializedObject(asset);
            // The stand-in tree's places move on to the robotic one's; a place that was moved by hand stays, and so does all the rest of that list.
            Places(so.FindProperty("hooks"), 3, HillPlaces.HooksBefore, HillPlaces.Hooks);
            Places(so.FindProperty("lamps"), 2, HillPlaces.LampsBefore, HillPlaces.EarLamps);
            var list = so.FindProperty("wolfbots");
            foreach (var (kind, file) in Kinds)
            {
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
                var sprite = at.FindPropertyRelative("sprite");
                if (sprite.objectReferenceValue == null) sprite.objectReferenceValue = Picture(file);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // Points of so many numbers each: only if they are exactly the ones from before.
        private static void Places(SerializedProperty list, int each, float[] before, float[] now)
        {
            if (Same(list, each, now)) return;
            if (!Same(list, each, before))
            {
                Debug.LogWarning($"wolf's hill: WolfHill.asset ▸ {list.displayName} were moved by hand. Left as they are; the robotic tree's own are in HillPlaces.");
                return;
            }
            list.arraySize = now.Length / each;
            for (int i = 0; i < list.arraySize; i++)
            {
                var at = list.GetArrayElementAtIndex(i);
                if (each == 2) at.vector2Value = new Vector2(now[i * 2], now[i * 2 + 1]);
                else at.vector3Value = new Vector3(now[i * 3], now[i * 3 + 1], now[i * 3 + 2]);
            }
        }

        private static bool Same(SerializedProperty list, int each, float[] numbers)
        {
            if (list.arraySize * each != numbers.Length) return false;
            for (int i = 0; i < numbers.Length; i++)
            {
                var at = list.GetArrayElementAtIndex(i / each);
                float value = each == 2 ? at.vector2Value[i % 2] : at.vector3Value[i % 3];
                if (Mathf.Abs(value - numbers[i]) > 0.001f) return false;
            }
            return true;
        }

        // The stand-in tree has the same name, and another shape.
        private static int RightTree()
        {
            var tree = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "hill_tree.png");
            if (tree == null) return 0;   // said already
            return Mathf.Abs(tree.height / (float)tree.width - 336f / 136f) < 0.02f ? 0 : Missing("the newest hill_tree.png: this one is the stand-in (art round 12)");
        }

        // A sheet from before a kind was added has fewer rows, and would be cut in the wrong places.
        private static int RightWalkers()
        {
            var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "hill_walkers.png");
            if (sheet == null) return 0;   // said already
            float shape = WolfbotWalk.Rows * WolfbotWalk.CellTall / (WolfbotWalk.Steps * WolfbotWalk.CellWide);
            return Mathf.Abs(sheet.height / (float)sheet.width - shape) < 0.02f ? 0
                : Missing($"the newest hill_walkers.png: this one doesn't have {WolfbotWalk.Rows} rows (art round 10)");
        }

        private static Sprite Picture(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + file + ".png");

        private static int Missing(string what) { Debug.LogError("wolf's hill: missing " + what); return 1; }

        private static void Set(Object target, params (string field, Object value)[] values) => Write(target, values, false);
        private static void Fill(Object target, params (string field, Object value)[] values) => Write(target, values, true);

        private static void Write(Object target, (string field, Object value)[] values, bool onlyEmpty)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var p = so.FindProperty(field);
                if (p == null) { Debug.LogError($"wolf's hill: {target.GetType().Name} has no field '{field}'"); continue; }
                if (!onlyEmpty || p.objectReferenceValue == null) p.objectReferenceValue = value;
            }
            so.ApplyModifiedProperties();
        }

        private static int Import(string path, float pixels, Vector2 pivot, bool sprite)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return Missing(path);
            var type = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            bool right = importer.textureType == type && s.mipmapEnabled && s.alphaIsTransparency && s.wrapMode == TextureWrapMode.Clamp && s.npotScale == TextureImporterNPOTScale.None
                         && (!sprite || (importer.spriteImportMode == SpriteImportMode.Single && Mathf.Approximately(s.spritePixelsPerUnit, pixels) && s.spriteMeshType == SpriteMeshType.FullRect
                                         && s.spriteAlignment == (int)SpriteAlignment.Custom && (s.spritePivot - pivot).sqrMagnitude < 1e-6f));
            if (right) return 0;
            importer.textureType = type;
            if (sprite) importer.spriteImportMode = SpriteImportMode.Single;
            importer.ReadTextureSettings(s);   // again: changing the type fills in its own defaults
            if (sprite)
            {
                s.spritePixelsPerUnit = pixels;
                s.spriteMeshType = SpriteMeshType.FullRect;
                s.spriteAlignment = (int)SpriteAlignment.Custom;
                s.spritePivot = pivot;
            }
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
