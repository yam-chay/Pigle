using System.Linq;
using Piglings.Definitions;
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
    /// The loop without buttons (#148), in one click:
    ///   Piglings ▸ Night ▸ Set up the loop without buttons
    /// It makes one root, "Night loop", with the cord and its moon, the floating arrow and its keys, the night's sign, the dawn's sky, the
    /// wolfbots' heap and what lands on the roof; it adds the night's result to the hour ladder; and it wires them to the scene. The old buttons,
    /// the night label and the old post-run are switched off, not deleted. Run it after the barn tool and the night board tool (Test
    /// build ▸ Set up open scene does): they make the drum, the moon, the stars and the ladder it is wired to.
    /// Safe to run again: what's already there keeps its tuning and only its references are set again. One Undo step. It doesn't save the scene.
    /// </summary>
    internal static class NightLoopTool
    {
        private const string Step = "Loop without buttons";
        private const string RootName = "Night loop", LadderName = "Hour ladder";
        private const string Art = "Assets/_Piglings/Art/", Defs = "Assets/_Piglings/Definitions/";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        // The barn as it's drawn: the doorway is 1.93 wide and 2.26 high. Left of the drum, over the pig: the wall right of the drum is kept free.
        private static readonly Vector3 CordPlace = new Vector3(-0.79f, 2.27f, 0f);

        private static int _missing;

        [MenuItem("Piglings/Night/Set up the loop without buttons")]
        private static void Menu() => SetUp();

        /// <summary>False if something is missing (said in the console).</summary>
        public static bool SetUp()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("night loop: leave Play mode first."); return false; }
            _missing = 0;
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            T One<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();

            var session = One<NightSession>();
            var flow = One<NightFlow>();
            var interaction = One<BarnInteraction>();
            var director = One<CameraDirector>();
            var moon = One<NightMoon>();
            var stars = One<HourStarsView>();
            var board = One<NightScoreboard>();
            var pile = One<StonePile>();
            var shelf = One<PegShelf>();
            var tower = One<TowerBuilder>();
            var ladder = roots.SelectMany(r => r.GetComponentsInChildren<NightHudFade>(true)).FirstOrDefault(x => x.name == LadderName);
            if (session == null || flow == null || interaction == null || director == null || moon == null || stars == null || board == null || pile == null || shelf == null
                || tower == null || ladder == null)
            {
                Debug.LogError("night loop: this scene needs the NightSession, NightFlow, BarnInteraction, CameraDirector, NightMoon, HourStarsView, NightScoreboard, StonePile, PegShelf, " +
                               "TowerBuilder and the hour ladder (open TestNight, " +
                               "and run Piglings ▸ Barn ▸ Add barn hub pickers and Piglings ▸ Night ▸ Set up the board and the stars first).");
                return false;
            }
            var cam = director.GetComponent<Camera>();
            var unlit = Need(AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial), UnlitMaterial);

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(Step);
            int group = Undo.GetCurrentGroup();

            var root = roots.FirstOrDefault(r => r.name == RootName);
            if (root == null)
            {
                root = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(root, Step);
            }

            // ---------- in the barn: the cord ----------
            var cord = Part<MoonCordView>(root.transform, "Moon cord", CordPlace);
            Set(cord, ("interaction", interaction), ("moonSprite", Picture("UI/sky_moon")), ("material", unlit));
            Set(interaction, ("cord", cord.transform));

            // ---------- the arrow and the keys ----------
            var touch = Part<WorldTouch>(root.transform, "Way arrow", Vector3.zero);
            Set(touch, ("flow", flow), ("interaction", interaction), ("moon", moon), ("cam", cam), ("tower", tower));
            Set(stars, ("touch", touch));
            var arrow = touch.GetComponent<FloatingArrowView>();
            if (arrow == null) arrow = Undo.AddComponent<FloatingArrowView>(touch.gameObject);
            Set(arrow, ("touch", touch), ("material", unlit));

            // Home, after a loss: a second, smaller one.
            var small = Part<FloatingArrowView>(root.transform, "Small arrow", Vector3.zero);
            Set(small, ("touch", touch), ("material", unlit));
            Tick(small, "small");

            // ---------- after the night: the dawn, the roof, the heap, the result ----------
            Set(Part<DawnSkyView>(root.transform, "Dawn sky", Vector3.zero), ("flow", flow), ("cam", cam), ("material", unlit));
            var news = Part<RoofNews>(root.transform, "Roof news", Vector3.zero);
            Set(news, ("session", session), ("flow", flow), ("pile", pile), ("shelf", shelf));
            var newsView = news.GetComponent<RoofNewsView>();
            if (newsView == null) newsView = Undo.AddComponent<RoofNewsView>(news.gameObject);
            Set(newsView, ("session", session), ("flow", flow), ("news", news), ("cam", cam), ("sparkle", Picture("FX/fx_sparkle")), ("material", unlit));
            Set(Part<WolfHeapView>(root.transform, "Wolfbot heap", Vector3.zero), ("session", session), ("flow", flow), ("wolfSprite", Picture("UI/icon_wolf")), ("material", unlit));
            Result(ladder, board, session, flow, director, cam);

            // ---------- the sign ----------
            var sign = Part<NightSignBoard>(root.transform, "Night sign", Vector3.zero);
            Set(sign, ("session", session), ("flow", flow), ("moon", moon), ("material", unlit));

            // ---------- the moon: how long it's held, and where it goes as the night falls ----------
            Set(moon, ("sky", Need(AssetDatabase.LoadAssetAtPath<NightSkyDefinition>(Defs + "NightSky.asset"), Defs + "NightSky.asset")));
            var moonView = One<NightMoonView>();
            if (moonView != null) Set(moonView, ("stars", stars)); else Need<Object>(null, "the scene's NightMoonView");

            // ---------- what it replaces: off, not deleted ----------
            var buttons = One<FlowButtons>();
            if (buttons != null)
            {
                foreach (var field in new[] { "startNight", "tower", "backToBarn" }) Off(Behind(buttons, field));
                Off(buttons);
            }
            var label = One<NightSignView>();
            if (label != null)
            {
                Off(Behind(label, "panel"));
                Off(Behind(label, "label"));
                Off(label);
            }

            var oldPostRun = One<PostRunView>();
            if (oldPostRun != null) Off(oldPostRun.gameObject);      // the three panels, the dim and the two buttons are under it

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            if (_missing == 0) Debug.Log("night loop: the cord, the arrow, the sign, the held moon and the end of the night are set; the old buttons and panels are off. Look, then save the scene.");
            else Debug.LogError($"night loop: {_missing} thing(s) missing, see the errors above. Put them right and run this again.");
            return _missing == 0;
        }

        // ---------- the result, on the hour ladder ----------

        private static readonly Color Cream = new Color(0.953f, 0.925f, 0.875f), Faint = new Color(0.66f, 0.70f, 0.66f),
                                      Gold = new Color(1f, 0.85f, 0.42f), Ink = new Color(0.16f, 0.13f, 0.19f);

        // The ladder is laid out on 1920×1080, the board is 392×940 with its foot at 762 (NightBoardTool).
        private static void Result(NightHudFade ladder, NightScoreboard board, NightSession session, NightFlow flow, CameraDirector director, Camera cam)
        {
            var frame = (RectTransform)ladder.transform;
            var wood = frame.Find("Board") as RectTransform;
            var post = frame.Find("Board/Post") as RectTransform;
            if (Need(wood, LadderName + "/Board") == null || Need(post, LadderName + "/Board/Post") == null) return;

            Tick(ladder, "showDuringPostRun");
            // Nothing of the board outside the 16:9 picture: its post grows down to the ground when the camera pulls back.
            if (frame.GetComponent<RectMask2D>() == null) Undo.AddComponent<RectMask2D>(frame.gameObject);
            var place = wood.GetComponent<BoardInWorld>();
            if (place == null) place = Undo.AddComponent<BoardInWorld>(wood.gameObject);
            Set(place, ("flow", flow), ("director", director), ("cam", cam), ("post", post));

            var scoreLabel = Words(wood, "Score label", "Score", 34f, TextAlignmentOptions.MidlineLeft, Faint, 52f, 122f, 288f, 40f);
            var score = Words(wood, "Score", "100,400", 88f, TextAlignmentOptions.Midline, Gold, 46f, 164f, 300f, 100f);
            if (score.rectTransform.pivot.x < 0.4f) NightBoardTool.Middle(score.rectTransform);
            var throwLabel = Words(wood, "Best throw label", "Best throw", 30f, TextAlignmentOptions.MidlineLeft, Gold, 52f, 780f, 160f, 38f);
            var throwText = Words(wood, "Best throw", "26,376", 34f, TextAlignmentOptions.MidlineRight, Cream, 204f, 780f, 136f, 38f);
            var chainLabel = Words(wood, "Longest chain label", "Longest chain", 30f, TextAlignmentOptions.MidlineLeft, Gold, 52f, 822f, 190f, 38f);
            var chainText = Words(wood, "Longest chain", "17", 34f, TextAlignmentOptions.MidlineRight, Cream, 244f, 822f, 96f, 38f);

            // The ribbon: two dark red ends behind a gold band.
            var ribbon = wood.Find("Ribbon") as RectTransform;
            if (ribbon == null)
            {
                ribbon = NightBoardTool.New(wood, "Ribbon", typeof(CanvasGroup));
                NightBoardTool.Place(ribbon, -4f, 874f, 400f, 64f);
                NightBoardTool.Middle(ribbon);
                ribbon.localRotation = Quaternion.Euler(0f, 0f, 2.6f);
                var red = new Color(0.54f, 0.18f, 0.16f);
                NightBoardTool.Place(NightBoardTool.Paint(ribbon, "Left end", null, red).rectTransform, -12f, 12f, 34f, 62f);
                NightBoardTool.Place(NightBoardTool.Paint(ribbon, "Right end", null, red).rectTransform, 378f, 12f, 34f, 62f);
                NightBoardTool.Stretch(NightBoardTool.Paint(ribbon, "Edge", null, Ink).rectTransform, 0f, 0f, 0f, 0f);
                NightBoardTool.Stretch(NightBoardTool.Paint(ribbon, "Band", null, new Color(1f, 0.80f, 0.27f)).rectTransform, 4f, 4f, 4f, 4f);
            }
            var ribbonText = Words(ribbon, "Words", "NEW BEST EVER!", 42f, TextAlignmentOptions.Midline, Ink, 14f, 4f, 372f, 56f);

            // What this dawn opens waits on the dawn rung.
            var gift = Pic(wood, "Dawn gift", 268f, 40f, 72f, 72f);

            // Over the barn's middle, as the result comes.
            var shout = Words(frame, "Shout", "I SEE DAWN!", 130f, TextAlignmentOptions.Midline, Gold, 510f, 560f, 900f, 160f);
            if (shout.rectTransform.pivot.x < 0.4f) NightBoardTool.Middle(shout.rectTransform);

            // Over the whole picture: it flies out from there.
            var opened = frame.Find("What opened") as RectTransform;
            if (opened == null)
            {
                opened = NightBoardTool.New(frame, "What opened", typeof(CanvasGroup), typeof(DawnGiftView));
                NightBoardTool.Stretch(opened, 0f, 0f, 0f, 0f);
                NightBoardTool.Stretch(NightBoardTool.Paint(opened, "Dim", null, new Color(0.07f, 0.05f, 0.14f, 0.5f)).rectTransform, 0f, 0f, 0f, 0f);
                var group = opened.GetComponent<CanvasGroup>();
                group.alpha = 0f; group.interactable = group.blocksRaycasts = false;
            }
            var rays = Centred(opened, "Rays", 0f, 30f, 1000f, 1000f, new Color(1f, 0.85f, 0.42f, 0.5f));
            var picture = Centred(opened, "Picture", 0f, 30f, 300f, 300f, Color.white);
            var nameText = Words(opened, "Name", "GRAVITY", 110f, TextAlignmentOptions.Midline, Cream, 460f, 700f, 1000f, 130f);
            var tag = opened.Find("Tag") as RectTransform;
            if (tag == null)
            {
                tag = NightBoardTool.Paint(opened, "Tag", null, new Color(1f, 0.55f, 0.18f)).rectTransform;
                tag.anchoredPosition = new Vector2(190f, 180f);
                tag.sizeDelta = new Vector2(150f, 66f);
                tag.localRotation = Quaternion.Euler(0f, 0f, -8f);
            }
            var tagText = Words(tag, "Words", "NEW", 44f, TextAlignmentOptions.Midline, Cream, 8f, 4f, 134f, 58f);

            Set(opened.GetComponent<DawnGiftView>(), ("session", session), ("flow", flow), ("group", opened.GetComponent<CanvasGroup>()), ("from", gift.rectTransform),
                ("rays", rays), ("picture", picture), ("nameText", nameText), ("badge", tag), ("badgeText", tagText));
            Set(board, ("scoreLabel", scoreLabel), ("scoreText", score), ("throwLabel", throwLabel), ("throwText", throwText), ("chainLabel", chainLabel),
                ("chainText", chainText), ("ribbon", ribbon.GetComponent<CanvasGroup>()), ("ribbonText", ribbonText), ("dawnGift", gift), ("shout", shout));
        }

        // A text by its name: made where the sketch has it, then left where it was put.
        private static TMP_Text Words(Transform parent, string name, string sample, float size, TextAlignmentOptions align, Color colour, float x, float y, float width, float height)
        {
            var at = parent.Find(name);
            if (at != null && at.TryGetComponent(out TMP_Text there)) return there;
            var text = NightBoardTool.Text(parent, name, sample, size, align, colour);
            NightBoardTool.Place(text.rectTransform, x, y, width, height);
            return text;
        }

        private static Image Pic(Transform parent, string name, float x, float y, float width, float height)
        {
            var at = parent.Find(name);
            if (at != null && at.TryGetComponent(out Image there)) return there;
            var image = NightBoardTool.Paint(parent, name, null, Color.white);
            image.preserveAspect = true;
            image.enabled = false;           // until the night says what its dawn opens
            NightBoardTool.Place(image.rectTransform, x, y, width, height);
            return image;
        }

        private static Image Centred(Transform parent, string name, float x, float y, float width, float height, Color colour)
        {
            var at = parent.Find(name);
            if (at != null && at.TryGetComponent(out Image there)) return there;
            var image = NightBoardTool.Paint(parent, name, null, colour);
            image.preserveAspect = true;
            image.rectTransform.anchoredPosition = new Vector2(x, y);
            image.rectTransform.sizeDelta = new Vector2(width, height);
            return image;
        }

        // ---------- pieces ----------

        private static void Tick(Object target, string field)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"night loop: {target.GetType().Name} has no field '{field}'"); _missing++; return; }
            p.boolValue = true;
            so.ApplyModifiedProperties();
        }


        // The part by its name under the root. A new one stands at its place; one that's there stays where it was put.
        private static T Part<T>(Transform root, string name, Vector3 place) where T : Component
        {
            var at = root.Find(name);
            if (at == null)
            {
                var go = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(go, Step);
                go.transform.SetParent(root, false);
                go.transform.position = place;
                at = go.transform;
            }
            var part = at.GetComponent<T>();
            return part != null ? part : Undo.AddComponent<T>(at.gameObject);
        }

        private static Sprite Picture(string name) => Need(AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}{name}.png"), $"{Art}{name}.png");

        private static T Need<T>(T thing, string what) where T : Object
        {
            if (thing != null) return thing;
            Debug.LogError("night loop: missing " + what);
            _missing++;
            return null;
        }

        // What a field of a component points at, as a GameObject.
        private static GameObject Behind(Object target, string field)
        {
            var p = new SerializedObject(target).FindProperty(field);
            if (p == null) { Debug.LogError($"night loop: {target.GetType().Name} has no field '{field}'"); _missing++; return null; }
            var value = p.objectReferenceValue;
            return value is Component c ? c.gameObject : value as GameObject;
        }

        private static void Off(GameObject go)
        {
            if (go == null || !go.activeSelf) return;
            Undo.RecordObject(go, Step);
            go.SetActive(false);
        }

        private static void Off(Behaviour part)
        {
            if (part == null || !part.enabled) return;
            Undo.RecordObject(part, Step);
            part.enabled = false;
        }

        private static void Set(Object target, params (string field, Object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var p = so.FindProperty(field);
                if (p == null) { Debug.LogError($"night loop: {target.GetType().Name} has no field '{field}'"); _missing++; continue; }
                p.objectReferenceValue = value;
            }
            so.ApplyModifiedProperties();
        }
    }
}
