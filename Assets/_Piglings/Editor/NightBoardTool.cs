using System.Linq;
using Piglings.Definitions;
using Piglings.Presentation;
using Piglings.Simulation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UI;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The night's board and sky (#139), in one click:
    ///   Piglings ▸ Night ▸ Set up the board and the stars
    ///  - builds the hour ladder on the old scoreboard's canvas, wires NightScoreboard to it, and switches the old board off (not deleted);
    ///  - adds the stars and the moon over the barn, with their asset (Definitions/NightStars);
    ///  - moves the night camera's bottom from 2.5 to the first floor's foot, 3.0. A value set by hand stays.
    /// Safe to run again: a ladder that is already there is left as it is, tuning and all, and only the wiring is checked. To build it afresh,
    /// delete "Hour ladder" and run this. One Undo step. It doesn't save the scene. Test build ▸ Set up open scene runs it too.
    /// </summary>
    internal static class NightBoardTool
    {
        private const string Step = "Night board and stars";
        private const string LadderName = "Hour ladder", StarsName = "Hour stars";
        private const string Defs = "Assets/_Piglings/Definitions/", Art = "Assets/_Piglings/Art/";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        private static readonly Color Cream = new Color(0.953f, 0.925f, 0.875f), Gold = new Color(1f, 0.85f, 0.42f);

        [MenuItem("Piglings/Night/Set up the board and the stars")]
        private static void Menu() => SetUp();

        /// <summary>False if something is missing (said in the console).</summary>
        public static bool SetUp()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("night board: leave Play mode first."); return false; }
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            T One<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();

            var session = One<NightSession>();
            var flow = One<NightFlow>();
            var director = One<CameraDirector>();
            var board = One<NightScoreboard>();
            var fades = roots.SelectMany(r => r.GetComponentsInChildren<NightHudFade>(true)).ToList();
            var ladder = fades.FirstOrDefault(f => f.name == LadderName);
            var oldBoard = fades.FirstOrDefault(f => f.name != LadderName);
            if (session == null || flow == null || director == null || board == null || (ladder == null && oldBoard == null))
            {
                Debug.LogError("night board: this scene needs a NightSession, NightFlow, CameraDirector, NightScoreboard and the board's NightHudFade (open TestNight).");
                return false;
            }
            var cam = director.GetComponent<Camera>();

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(Step);
            int group = Undo.GetCurrentGroup();

            bool art = true;
            if (ladder == null) ladder = Ladder(oldBoard, board, cam, ref art);
            if (oldBoard != null && oldBoard.gameObject.activeSelf)
            {
                Undo.RecordObject(oldBoard.gameObject, Step);
                oldBoard.gameObject.SetActive(false);
            }
            Set(board, ("session", session));

            // ---------- the sky ----------
            var stars = One<HourStarsView>();
            if (stars == null)
            {
                var go = new GameObject(StarsName, typeof(HourStarsView));
                Undo.RegisterCreatedObjectUndo(go, Step);
                stars = go.GetComponent<HourStarsView>();
            }
            Set(stars, ("session", session), ("flow", flow), ("director", director), ("cam", cam), ("board", board), ("boardFade", ladder.GetComponent<CanvasGroup>()));
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            if (unlit == null) Debug.LogWarning($"night board: no {UnlitMaterial}: the night's lights will dim the moon. Set HourStarsView ▸ Material to Sprite-Unlit-Default.");
            Fill(stars, ("places", Places()), ("moonSprite", Picture("UI/sky_moon", ref art)), ("haloSprite", Picture("UI/sky_moon_glow", ref art)), ("material", unlit));

            // ---------- the camera ----------
            var camera = new SerializedObject(director);
            var bottom = camera.FindProperty("nightBottomY");
            if (Mathf.Abs(bottom.floatValue - 2.5f) < 0.001f) { bottom.floatValue = 3f; camera.ApplyModifiedProperties(); }
            else if (Mathf.Abs(bottom.floatValue - 3f) > 0.001f) Debug.LogWarning($"night board: CameraDirector ▸ Night Bottom Y is {bottom.floatValue}, set by hand. Left as it is (the sketch: 3).", director);

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("night board: the hour ladder, the stars and the night's camera are set. Look, then save the scene.");
            return art;
        }

        // ---------- the ladder ----------

        // Laid out on 1920×1080, like the approved sketch, inside the 16:9 picture (GameFrameRect), so it keeps its place next to the barn.
        private static NightHudFade Ladder(NightHudFade oldBoard, NightScoreboard board, Camera cam, ref bool art)
        {
            var frame = New(oldBoard.transform.parent, LadderName, typeof(CanvasGroup), typeof(NightHudFade), typeof(GameFrameRect));
            frame.sizeDelta = new Vector2(1920f, 1080f);
            var fade = frame.GetComponent<NightHudFade>();
            ComponentUtility.CopyComponent(oldBoard);              // its flow and its timing, as tuned
            ComponentUtility.PasteComponentValues(fade);
            Set(frame.GetComponent<GameFrameRect>(), ("cam", cam));

            var wood = New(frame, "Board");
            Place(wood, 44f, 74f, 392f, 940f);
            Place(Paint(wood, "Post", Picture("UI/board_post", ref art), Color.white).rectTransform, 168f, 920f, 56f, 120f);
            var back = Paint(wood, "Frame", Picture("UI/board_frame", ref art), Color.white);
            Stretch(back.rectTransform, 0f, 0f, 0f, 0f);
            if (back.sprite != null && back.sprite.border != Vector4.zero) back.type = Image.Type.Sliced;

            // One hour. The code sets its place and height, and clones it.
            var round = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var rungRect = New(wood, "Rung", typeof(HourRung));
            Place(rungRect, 52f, 118f, 288f, 120f);
            var track = Rounded(rungRect, "Track", round, new Color(0.114f, 0.145f, 0.129f));
            track.rectTransform.anchorMin = Vector2.zero;
            track.rectTransform.anchorMax = new Vector2(0f, 1f);
            track.rectTransform.pivot = new Vector2(0f, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(28f, -8f);
            track.rectTransform.anchoredPosition = Vector2.zero;
            var fill = Rounded(track.transform, "Fill", round, Color.white);
            Stretch(fill.rectTransform, 0f, 0f, 0f, 0f);
            var line = Paint(rungRect, "Line", null, Cream);
            line.rectTransform.anchorMin = new Vector2(0f, 1f);
            line.rectTransform.anchorMax = Vector2.one;
            line.rectTransform.offsetMin = new Vector2(40f, -1.5f);
            line.rectTransform.offsetMax = new Vector2(0f, 1.5f);
            var label = Text(rungRect, "Label", "1,000", 30f, TextAlignmentOptions.MidlineLeft, Cream);
            Stretch(label.rectTransform, 46f, 0f, 74f, 0f);
            var mult = Text(rungRect, "Mult", "×2", 30f, TextAlignmentOptions.MidlineRight, Cream);
            Stretch(mult.rectTransform, 216f, 0f, 0f, 0f);
            Set(rungRect.GetComponent<HourRung>(), ("fill", fill), ("line", line), ("label", label), ("mult", mult));

            // The sun. Its parts are drawn in this order: the light behind it, then the sun.
            var sunRect = New(wood, "Sun", typeof(LadderSun));
            Place(sunRect, 30f, 38f, 72f, 72f);
            Middle(sunRect);
            var halo = Centred(sunRect, "Halo", Picture("UI/sky_moon_glow", ref art), new Color(1f, 0.86f, 0.5f), 200f);
            var rays = Centred(sunRect, "Rays", null, new Color(1f, 0.85f, 0.42f, 0f), 190f);
            var ring = Centred(sunRect, "Ring", Picture("FX/fx_burst_ring", ref art), new Color(1f, 0.85f, 0.42f, 0f), 60f);
            var sparkle = Centred(sunRect, "Sparkle", Picture("FX/fx_sparkle", ref art), Gold, 38f);
            var disc = Centred(sunRect, "Disc", Picture("UI/icon_sun", ref art), Color.white, 72f);
            var sun = sunRect.GetComponent<LadderSun>();
            Set(sun, ("sun", disc), ("halo", halo), ("rays", rays), ("ring", ring), ("sparkle", sparkle));
            var top = Text(wood, "Dawn", "DAWN", 40f, TextAlignmentOptions.MidlineLeft, new Color(0.79f, 0.71f, 0.47f));
            Place(top.rectTransform, 114f, 50f, 226f, 50f);

            // The hour being played: it moves with the tall rung.
            var now = New(wood, "Now", typeof(CanvasGroup));
            Place(now, 52f, 118f, 288f, 240f);
            var gifts = New(now, "Next hour gives");
            Place(gifts, 46f, 10f, 242f, 52f);
            var giftMult = Text(gifts, "Mult", "×1.5", 36f, TextAlignmentOptions.MidlineLeft, Cream);
            Place(giftMult.rectTransform, 0f, 0f, 88f, 52f);
            var stone = Paint(gifts, "Stones", Picture("Props/Weapons/Stone/stone_lv1", ref art), Color.white);
            Place(stone.rectTransform, 94f, 7f, 38f, 38f);
            stone.preserveAspect = true;
            var peg = Paint(gifts, "Peg", Picture("Pegs/peg_bouncy", ref art), Color.white);
            Place(peg.rectTransform, 142f, 0f, 52f, 52f);
            peg.preserveAspect = true;
            var left = Text(now, "Left", "500", 72f, TextAlignmentOptions.TopLeft, Cream);
            Place(left.rectTransform, 46f, 64f, 242f, 122f);
            var hour = Text(now, "Hour", "HOUR 1", 32f, TextAlignmentOptions.MidlineLeft, Cream);
            Place(hour.rectTransform, 46f, 192f, 242f, 40f);

            var bestLabel = Text(wood, "Best label", "BEST TONIGHT", 30f, TextAlignmentOptions.MidlineLeft, Gold);
            Place(bestLabel.rectTransform, 52f, 846f, 156f, 40f);
            var best = Text(wood, "Best", "—", 32f, TextAlignmentOptions.MidlineRight, Cream);
            Place(best.rectTransform, 214f, 846f, 126f, 40f);

            Set(board, ("rung", rungRect.GetComponent<HourRung>()), ("now", now.GetComponent<CanvasGroup>()), ("hourText", hour), ("leftText", left),
                ("gifts", gifts.gameObject), ("giftMult", giftMult), ("giftStone", stone), ("giftPeg", peg.gameObject),
                ("sun", sun), ("topText", top), ("bestLabel", bestLabel), ("bestText", best));
            return fade;
        }

        // ---------- pieces ----------

        private static RectTransform New(Transform parent, string name, params System.Type[] parts)
        {
            var go = new GameObject(name, new[] { typeof(RectTransform) }.Concat(parts).ToArray());
            Undo.RegisterCreatedObjectUndo(go, Step);
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            return (RectTransform)go.transform;
        }

        private static Image Paint(Transform parent, string name, Sprite sprite, Color colour)
        {
            var image = New(parent, name, typeof(Image)).GetComponent<Image>();
            image.sprite = sprite;
            image.color = colour;
            image.raycastTarget = false;      // nothing on the board is clicked: a throw goes through
            return image;
        }

        private static Image Rounded(Transform parent, string name, Sprite round, Color colour)
        {
            var image = Paint(parent, name, round, colour);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 0.5f;     // rounder corners than a button's
            return image;
        }

        private static Image Centred(Transform parent, string name, Sprite sprite, Color colour, float size)
        {
            var image = Paint(parent, name, sprite, colour);
            image.rectTransform.sizeDelta = new Vector2(size, size);
            return image;
        }

        // The font is TextMesh Pro's default; the font tool dresses it after this.
        private static TMP_Text Text(Transform parent, string name, string sample, float size, TextAlignmentOptions align, Color colour)
        {
            var text = New(parent, name, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.text = sample;
            text.fontSize = size;
            text.enableAutoSizing = true; text.fontSizeMax = size; text.fontSizeMin = size * 0.5f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = align;
            text.color = colour;
            text.raycastTarget = false;
            return text;
        }

        // From the parent's top left corner, y down, like the sketch.
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        // The same place, but it grows and turns around its middle.
        private static void Middle(RectTransform rect)
        {
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition += new Vector2(rect.sizeDelta.x, -rect.sizeDelta.y) / 2f;
        }

        private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static Sprite Picture(string name, ref bool art)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}{name}.png");
            if (sprite != null) return sprite;
            Debug.LogError($"night board: no sprite at {Art}{name}.png");
            art = false;
            return null;
        }

        // Made once with the sketch's values, then left alone.
        private static NightStarsDefinition Places()
        {
            const string path = Defs + "NightStars.asset";
            var asset = AssetDatabase.LoadAssetAtPath<NightStarsDefinition>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<NightStarsDefinition>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void Set(Object target, params (string field, Object value)[] values) => Write(target, false, values);

        // Only what is still empty: something put there by hand stays.
        private static void Fill(Object target, params (string field, Object value)[] values) => Write(target, true, values);

        private static void Write(Object target, bool onlyEmpty, (string field, Object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var p = so.FindProperty(field);
                if (p == null) { Debug.LogError($"night board: {target.GetType().Name} has no field '{field}'"); continue; }
                if (!onlyEmpty || p.objectReferenceValue == null) p.objectReferenceValue = value;
            }
            so.ApplyModifiedProperties();
        }
    }
}
