using System.Linq;
using Piglings.Presentation;
using Piglings.Simulation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The end of the night (#154), in one click:
    ///   Piglings ▸ Night ▸ Set up the night's summary
    /// It makes the sun that goes from the middle of the picture to the sky ("Dawn sun", under "Night loop") and the summary's page ("Night summary",
    /// next to the hour ladder on its canvas), and wires them. Run it after the loop tool (Test build ▸ Set up open scene does), and the font tool after it.
    /// Safe to run again: what's there keeps its tuning and only its references are set again. One Undo step. It doesn't save the scene.
    /// </summary>
    internal static class NightEndTool
    {
        private const string Step = "Night summary", LoopName = "Night loop", SunName = "Dawn sun", PageName = "Night summary";
        private const string Art = "Assets/_Piglings/Art/";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private static readonly Color Cream = new Color(0.953f, 0.925f, 0.875f), Ink = new Color(0.106f, 0.086f, 0.161f);

        private static int _missing;

        [MenuItem("Piglings/Night/Set up the night's summary")]
        private static void Menu() => SetUp();

        /// <summary>False if something is missing (said in the console).</summary>
        public static bool SetUp()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("night summary: leave Play mode first."); return false; }
            _missing = 0;
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            T One<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();

            var session = One<NightSession>();
            var flow = One<NightFlow>();
            var director = One<CameraDirector>();
            var ladderSun = One<LadderSun>();
            var loop = roots.FirstOrDefault(r => r.name == LoopName);
            var ladder = roots.SelectMany(r => r.GetComponentsInChildren<NightHudFade>(true)).FirstOrDefault(x => x.name == "Hour ladder");
            if (session == null || flow == null || director == null || ladderSun == null || loop == null || ladder == null)
            {
                Debug.LogError("night summary: this scene needs the NightSession, NightFlow, CameraDirector, the hour ladder with its sun and \"Night loop\" (open TestNight, and run Piglings ▸ Night ▸ " +
                               "Set up the board and the stars, then Set up the loop without buttons first).");
                return false;
            }
            var cam = director.GetComponent<Camera>();
            var unlit = Need(AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial), UnlitMaterial);

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(Step);
            int group = Undo.GetCurrentGroup();

            // ---------- the sun in the sky ----------
            var sunAt = loop.transform.Find(SunName);
            if (sunAt == null)
            {
                var go = new GameObject(SunName);
                Undo.RegisterCreatedObjectUndo(go, Step);
                go.transform.SetParent(loop.transform, false);
                sunAt = go.transform;
            }
            var sun = sunAt.GetComponent<DawnSunView>();
            if (sun == null) sun = Undo.AddComponent<DawnSunView>(sunAt.gameObject);
            Set(sun, ("session", session), ("flow", flow), ("cam", cam), ("ladderSun", ladderSun), ("sunSprite", Picture("UI/icon_sun")), ("haloSprite", Picture("UI/sky_moon_glow")), ("material", unlit));

            // ---------- the page: exactly the game's 16:9 picture, like the ladder ----------
            var canvas = ladder.transform.parent;
            var page = canvas.Find(PageName) as RectTransform;
            if (page == null)
            {
                page = NightBoardTool.New(canvas, PageName, typeof(CanvasGroup), typeof(GameFrameRect), typeof(NightSummaryView));
                page.sizeDelta = new Vector2(SummaryPage.Width, SummaryPage.Height);
                var fade = page.GetComponent<CanvasGroup>();
                fade.alpha = 0f;
                fade.interactable = fade.blocksRaycasts = false;      // the barn and the moon are touched through it
            }
            Set(page.GetComponent<GameFrameRect>(), ("cam", cam));

            var sample = page.Find("Sample") != null ? page.Find("Sample").GetComponent<TMP_Text>() : null;
            if (sample == null)
            {
                sample = NightBoardTool.Text(page, "Sample", "Hour 1", 36f, TextAlignmentOptions.Midline, Cream);
                sample.gameObject.SetActive(false);
            }

            var plank = page.Find("Plank") as RectTransform;
            if (plank == null)
            {
                var round = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                plank = NightBoardTool.New(page, "Plank");
                plank.anchorMin = plank.anchorMax = new Vector2(0f, 1f);
                plank.pivot = new Vector2(0.5f, 0.5f);
                plank.anchoredPosition = new Vector2(960f, -1026f);
                plank.sizeDelta = new Vector2(1400f, 74f);
                Board(plank, "Edge", round, new Color(0.84f, 0.78f, 0.69f), 0f, 0f);
                Board(plank, "Face", round, Cream, 6f, 0f);
            }
            var words = plank.Find("Try next") != null ? plank.Find("Try next").GetComponent<TMP_Text>() : null;
            if (words == null)
            {
                words = NightBoardTool.Text(plank, "Try next", "Hit the high ones first.", 42f, TextAlignmentOptions.Midline, Ink);
                words.fontSizeMin = 32f;
                NightBoardTool.Stretch(words.rectTransform, 24f, 8f, 24f, 2f);
            }
            Set(page.GetComponent<NightSummaryView>(), ("session", session), ("flow", flow), ("group", page.GetComponent<CanvasGroup>()), ("sample", sample), ("plank", plank),
                ("plankText", words), ("wolfSprite", Picture("UI/icon_wolf")));

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            if (_missing == 0) Debug.Log("night summary: the dawn's sun and the summary's page are set. Run Piglings ▸ UI ▸ 3 for the font, look, then save the scene.");
            else Debug.LogError($"night summary: {_missing} thing(s) missing, see the errors above. Put them right and run this again.");
            return _missing == 0;
        }

        private static void Board(RectTransform parent, string name, Sprite round, Color colour, float bottom, float top)
        {
            var image = NightBoardTool.Paint(parent, name, round, colour);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 0.5f;
            NightBoardTool.Stretch(image.rectTransform, 0f, bottom, 0f, top);
        }

        private static Sprite Picture(string name) => Need(AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}{name}.png"), $"{Art}{name}.png");

        private static T Need<T>(T thing, string what) where T : Object
        {
            if (thing != null) return thing;
            Debug.LogError("night summary: missing " + what);
            _missing++;
            return null;
        }

        private static void Set(Object target, params (string field, Object value)[] values)
        {
            if (target == null) { Debug.LogError("night summary: a part of it lost its component. Delete \"" + PageName + "\" and run this again."); _missing++; return; }
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var p = so.FindProperty(field);
                if (p == null) { Debug.LogError($"night summary: {target.GetType().Name} has no field '{field}'"); _missing++; continue; }
                p.objectReferenceValue = value;
            }
            so.ApplyModifiedProperties();
        }
    }
}
