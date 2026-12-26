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
    /// Safe to run again: a ladder that is already there keeps its layout and tuning, and only what is empty (a picture that was missing, a lost
    /// reference) is filled. To build it afresh, delete "Hour ladder" and run this. One Undo step. It doesn't save the scene. Test build ▸ Set up open scene runs it too.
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
            if (ladder == null) ladder = Ladder(oldBoard, cam);
            // Every run, on a new ladder and on an old one: the pictures and the references that are still empty.
            Dress(ladder.transform, ref art);
            Wire(ladder.transform, board, session, flow, cam, One<StonePile>(), One<PegShelf>(), ref art);
            UiWordingTool.HourTitle();
            if (oldBoard != null && oldBoard.gameObject.activeSelf)
            {
                Undo.RecordObject(oldBoard.gameObject, Step);
                oldBoard.gameObject.SetActive(false);
            }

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
            if (unlit == null) { art = false; Debug.LogError($"night board: no {UnlitMaterial}: the night's lights will dim the moon. Set HourStarsView ▸ Material to Sprite-Unlit-Default."); }
            Fill(stars, ("places", Places()), ("moonSprite", Picture("UI/sky_moon", ref art)), ("haloSprite", Picture("UI/sky_moon_glow", ref art)), ("material", unlit));

            // ---------- the camera ----------
            var camera = new SerializedObject(director);
            var bottom = camera.FindProperty("nightBottomY");
            if (Mathf.Abs(bottom.floatValue - 2.5f) < 0.001f) { bottom.floatValue = 3f; camera.ApplyModifiedProperties(); }
            else if (Mathf.Abs(bottom.floatValue - 3f) > 0.001f) Debug.LogWarning($"night board: CameraDirector ▸ Night Bottom Y is {bottom.floatValue}, set by hand. Left as it is (the sketch: 3).", director);

            // A long result on a 2-floor night needs smaller letters than 1.2 allowed. Another value was set by hand.
            var popups = One<ScorePopupSpawner>();
            if (popups != null)
            {
                var so = new SerializedObject(popups);
                var smallest = so.FindProperty("chainMinFontSize");
                if (Mathf.Abs(smallest.floatValue - 1.2f) < 0.001f) { smallest.floatValue = 0.8f; so.ApplyModifiedProperties(); }
            }

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            if (art) Debug.Log("night board: the hour ladder, the stars and the night's camera are set. Look, then save the scene.");
            else Debug.LogError("night board: not finished, see the errors above. Put them right and run this again: it fills what is missing.");
            return art;
        }

        // ---------- the ladder ----------

        // Laid out on 1920×1080, like the approved sketch, inside the 16:9 picture (GameFrameRect), so it keeps its place next to the barn.
        private static NightHudFade Ladder(NightHudFade oldBoard, Camera cam)
        {
            var frame = New(oldBoard.transform.parent, LadderName, typeof(CanvasGroup), typeof(NightHudFade), typeof(GameFrameRect));
            frame.sizeDelta = new Vector2(1920f, 1080f);
            var fade = frame.GetComponent<NightHudFade>();
            ComponentUtility.CopyComponent(oldBoard);              // its flow and its timing, as tuned
            ComponentUtility.PasteComponentValues(fade);
            Set(frame.GetComponent<GameFrameRect>(), ("cam", cam));

            var wood = New(frame, "Board");
            Place(wood, 44f, 74f, 392f, 940f);
            Place(Paint(wood, "Post", null, Color.white).rectTransform, 168f, 920f, 56f, 120f);
            var back = Paint(wood, "Frame", null, Color.white);
            Stretch(back.rectTransform, 0f, 0f, 0f, 0f);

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

            // The sun. Its parts are drawn in this order: the light behind it, then the sun.
            var sunRect = New(wood, "Sun", typeof(LadderSun));
            Place(sunRect, 30f, 38f, 72f, 72f);
            Middle(sunRect);
            Centred(sunRect, "Halo", null, new Color(1f, 0.86f, 0.5f), 200f);
            Centred(sunRect, "Rays", null, new Color(1f, 0.85f, 0.42f, 0f), 190f);
            Centred(sunRect, "Ring", null, new Color(1f, 0.85f, 0.42f, 0f), 60f);
            Centred(sunRect, "Sparkle", null, Gold, 38f);
            Centred(sunRect, "Disc", null, Color.white, 72f);
            var top = Text(wood, "Dawn", "DAWN", 40f, TextAlignmentOptions.MidlineLeft, new Color(0.79f, 0.71f, 0.47f));
            Place(top.rectTransform, 114f, 50f, 226f, 50f);

            // The hour being played: it moves with the tall rung.
            var now = New(wood, "Now", typeof(CanvasGroup));
            Place(now, 52f, 118f, 288f, 240f);
            var gifts = New(now, "Next hour gives");
            Place(gifts, 46f, 10f, 242f, 52f);
            var giftMult = Text(gifts, "Mult", "×1.5", 36f, TextAlignmentOptions.MidlineLeft, Cream);
            Place(giftMult.rectTransform, 0f, 0f, 88f, 52f);
            var stone = Paint(gifts, "Stones", null, Color.white);
            Place(stone.rectTransform, 94f, 7f, 38f, 38f);
            stone.preserveAspect = true;
            var peg = Paint(gifts, "Peg", null, Color.white);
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

            return fade;
        }

        // Its pictures, by place. Only where there is none yet.
        private static readonly (string place, string picture)[] Pictures =
        {
            ("Board/Post", "UI/board_post"), ("Board/Frame", "UI/board_frame"),
            ("Board/Sun/Halo", "UI/sky_moon_glow"), ("Board/Sun/Ring", "FX/fx_burst_ring"), ("Board/Sun/Sparkle", "FX/fx_sparkle"), ("Board/Sun/Disc", "UI/icon_sun"),
            ("Board/Now/Next hour gives/Stones", "Props/Weapons/Stone/stone_lv1"), ("Board/Now/Next hour gives/Peg", "Pegs/peg_bouncy"),
        };

        private static void Dress(Transform ladder, ref bool art)
        {
            foreach (var (place, picture) in Pictures)
            {
                var image = Part<Image>(ladder, place, ref art);
                if (image == null || image.sprite != null) continue;
                var sprite = Picture(picture, ref art);
                if (sprite == null) continue;
                Undo.RecordObject(image, Step);
                image.sprite = sprite;
                if (place == "Board/Frame" && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
                EditorUtility.SetDirty(image);
            }
        }

        private static void Wire(Transform ladder, NightScoreboard board, NightSession session, NightFlow flow, Camera cam, StonePile pile, PegShelf shelf, ref bool art)
        {
            var rung = Part<HourRung>(ladder, "Board/Rung", ref art);
            var sun = Part<LadderSun>(ladder, "Board/Sun", ref art);
            var stone = Part<Image>(ladder, "Board/Now/Next hour gives/Stones", ref art);
            var peg = Part<Image>(ladder, "Board/Now/Next hour gives/Peg", ref art);
            var gifts = Part<RectTransform>(ladder, "Board/Now/Next hour gives", ref art);
            if (rung != null)
                Fill(rung, ("fill", Part<Image>(ladder, "Board/Rung/Track/Fill", ref art)), ("line", Part<Image>(ladder, "Board/Rung/Line", ref art)),
                     ("label", Part<TMP_Text>(ladder, "Board/Rung/Label", ref art)), ("mult", Part<TMP_Text>(ladder, "Board/Rung/Mult", ref art)));
            if (sun != null)
                Fill(sun, ("sun", Part<Image>(ladder, "Board/Sun/Disc", ref art)), ("halo", Part<Image>(ladder, "Board/Sun/Halo", ref art)),
                     ("rays", Part<Image>(ladder, "Board/Sun/Rays", ref art)), ("ring", Part<Image>(ladder, "Board/Sun/Ring", ref art)),
                     ("sparkle", Part<Image>(ladder, "Board/Sun/Sparkle", ref art)));
            // The old board's texts have the same field name (hourText): on the first run it points at them, so it is set, not filled.
            Set(board, ("session", session), ("flow", flow), ("hourText", Part<TMP_Text>(ladder, "Board/Now/Hour", ref art)));
            Fill(board, ("rung", rung), ("now", Part<CanvasGroup>(ladder, "Board/Now", ref art)), ("leftText", Part<TMP_Text>(ladder, "Board/Now/Left", ref art)),
                 ("gifts", gifts != null ? gifts.gameObject : null), ("giftMult", Part<TMP_Text>(ladder, "Board/Now/Next hour gives/Mult", ref art)),
                 ("giftStone", stone), ("giftPeg", peg != null ? peg.gameObject : null), ("sun", sun), ("topText", Part<TMP_Text>(ladder, "Board/Dawn", ref art)),
                 ("bestLabel", Part<TMP_Text>(ladder, "Board/Best label", ref art)), ("bestText", Part<TMP_Text>(ladder, "Board/Best", ref art)));

            // The next hour's gifts fly from the board to the pile and the shelf.
            if (pile == null || shelf == null) { art = false; Debug.LogError("night board: no StonePile or PegShelf in the scene, so the hour's gifts have nowhere to fly."); }
            if (!ladder.TryGetComponent(out HourGifts flight)) flight = Undo.AddComponent<HourGifts>(ladder.gameObject);
            Fill(flight, ("session", session), ("cam", cam), ("pile", pile), ("shelf", shelf), ("stone", stone), ("peg", peg), ("sparkle", Picture("FX/fx_sparkle", ref art)));
        }

        private static T Part<T>(Transform ladder, string place, ref bool art) where T : Component
        {
            var at = ladder.Find(place);
            if (at != null && at.TryGetComponent(out T part)) return part;
            Debug.LogError($"night board: \"{LadderName}/{place}\" is gone or changed ({typeof(T).Name}). Delete \"{LadderName}\" and run this again to build it afresh.", ladder);
            art = false;
            return null;
        }

        // ---------- pieces ----------

        internal static RectTransform New(Transform parent, string name, params System.Type[] parts)
        {
            var go = new GameObject(name, new[] { typeof(RectTransform) }.Concat(parts).ToArray());
            Undo.RegisterCreatedObjectUndo(go, Step);
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            return (RectTransform)go.transform;
        }

        internal static Image Paint(Transform parent, string name, Sprite sprite, Color colour)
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
        internal static TMP_Text Text(Transform parent, string name, string sample, float size, TextAlignmentOptions align, Color colour)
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
        internal static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        // The same place, but it grows and turns around its middle.
        internal static void Middle(RectTransform rect)
        {
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition += new Vector2(rect.sizeDelta.x, -rect.sizeDelta.y) / 2f;
        }

        internal static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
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
