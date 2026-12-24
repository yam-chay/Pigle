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
    /// The barn hub's editor half (#107 / #108): one menu item wires the open scene (TestNight) so the peg shelf, the stone
    /// pile and the pig open their pickers, the same way the materials pile opens the Tower.
    ///   Piglings ▸ Barn ▸ Add barn hub pickers to open scene
    /// It builds one root, "BarnHub": the three pickers (Simulation), a screen-space canvas with three placeholder panels
    /// (title + a row template: icon, name, detail, note, tag — each panel's view fills it from the Campaign), a hover
    /// look per spot (the materials pile's glow and sparkles, copied), and wires NightFlow, BarnInteraction and the
    /// CameraDirector's picker spots. Safe to run again: the old root is removed first, every change is one Undo step.
    /// Placeholder look until the art direction (#106). Tune the spots on CameraDirector ▸ Picker spots, the panels by hand.
    /// </summary>
    internal static class BarnHubTools
    {
        private const string RootName = "BarnHub";
        private const string LockSprite = "Assets/_Piglings/Art/Barn/barn_open_doors/icon_lock.png";

        [MenuItem("Piglings/Barn/Add barn hub pickers to open scene")]
        public static void BuildScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Barn hub pickers");
            int undoGroup = Undo.GetCurrentGroup();

            foreach (var old in scene.GetRootGameObjects().Where(r => r.name == RootName)) Undo.DestroyObjectImmediate(old);
            var roots = scene.GetRootGameObjects();
            T One<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();
            Transform Named(string n) => roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(x => x.name == n);

            var session = One<NightSession>();
            var flow = One<NightFlow>();
            var interaction = One<BarnInteraction>();
            var director = One<CameraDirector>();
            if (session == null || flow == null || interaction == null || director == null)
            {
                Debug.LogError("barn hub: this scene needs a NightSession, NightFlow, BarnInteraction and CameraDirector (open TestNight).");
                return;
            }
            if (One<UnityEngine.EventSystems.EventSystem>() == null)
                Debug.LogWarning("barn hub: no EventSystem in the scene — the picker rows can't be clicked. Add one (GameObject ▸ UI ▸ Event System).");

            // The three things in the room. The pegboard's sprite is the BarnPegboardView's; the stones are the rug's view.
            var pegboardView = One<BarnPegboardView>();
            Transform pegShelf = pegboardView != null
                ? (new SerializedObject(pegboardView).FindProperty("pegboard").objectReferenceValue as SpriteRenderer)?.transform ?? pegboardView.transform
                : Named("room_pegboard");
            var rug = One<RugStonesView>();
            Transform stones = rug != null ? rug.transform : Named("RugAnchor");
            Transform pig = Named("RoomPig");
            if (pegShelf == null || stones == null || pig == null)
                Debug.LogWarning($"barn hub: not found — peg shelf {(pegShelf != null)}, stones {(stones != null)}, pig (RoomPig) {(pig != null)}. " +
                                 "Set BarnInteraction ▸ Peg Shelf / Stones / Pig and CameraDirector ▸ Picker spots by hand.");

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Barn hub pickers");

            // ---------- the pickers (Simulation) ----------
            var pickers = Child(root.transform, "Pickers");
            var nightMap = pickers.AddComponent<NightMapPicker>();
            var pegPicker = pickers.AddComponent<PegPicker>();
            var weaponPicker = pickers.AddComponent<WeaponPicker>();
            foreach (var p in new BarnPicker[] { nightMap, pegPicker, weaponPicker })
                Set(p, ("session", session), ("flow", flow));

            // ---------- the panels (Presentation) ----------
            var canvas = Canvas(root.transform);
            var lockSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LockSprite);
            var texts = new SerializedObject(session).FindProperty("uiTexts").objectReferenceValue as UiTextsDefinition;

            var nightPanel = Panel(canvas, "Night map", nightMap, texts, UiLabel.Tonight, out var nightGroup, out var nightTitle, out var nightRow);
            var nightView = nightPanel.AddComponent<NightMapView>();
            Set(nightView, ("session", session), ("group", nightGroup), ("title", nightTitle), ("row", nightRow), ("picker", nightMap), ("lockSprite", lockSprite));

            var pegPanel = Panel(canvas, "Peg picker", pegPicker, texts, UiLabel.Equipped, out var pegGroup, out var pegTitle, out var pegRow);
            var pegView = pegPanel.AddComponent<PegPickerView>();
            Set(pegView, ("session", session), ("group", pegGroup), ("title", pegTitle), ("row", pegRow), ("picker", pegPicker));

            var weaponPanel = Panel(canvas, "Weapon picker", weaponPicker, texts, UiLabel.Equipped, out var weaponGroup, out var weaponTitle, out var weaponRow);
            var weaponView = weaponPanel.AddComponent<WeaponPickerView>();
            Set(weaponView, ("session", session), ("group", weaponGroup), ("title", weaponTitle), ("row", weaponRow), ("picker", weaponPicker));

            // ---------- the flow, the input, the camera ----------
            Set(flow, ("pegPicker", pegPicker), ("weaponPicker", weaponPicker), ("nightMap", nightMap));
            Set(interaction, ("pegShelf", pegShelf), ("stones", stones), ("pig", pig));
            var cam = director.GetComponent<Camera>();
            float aspect = cam != null ? cam.aspect : 16f / 9f;
            Spot(director, "pegShelfSpot", pegShelf, aspect);
            Spot(director, "stonesSpot", stones, aspect);
            Spot(director, "pigSpot", pig, aspect);

            // ---------- the hover looks: the materials pile's, copied ----------
            var materialsLook = roots.SelectMany(r => r.GetComponentsInChildren<MaterialsPileView>(true)).FirstOrDefault();
            int looks = 0;
            if (materialsLook != null)
            {
                var looksRoot = Child(root.transform, "Hover looks");
                looks += HoverLook(looksRoot.transform, materialsLook, interaction, BarnSpot.PegShelf, pegShelf) ? 1 : 0;
                looks += HoverLook(looksRoot.transform, materialsLook, interaction, BarnSpot.Stones, stones) ? 1 : 0;
                looks += HoverLook(looksRoot.transform, materialsLook, interaction, BarnSpot.Pig, pig) ? 1 : 0;
            }
            else Debug.LogWarning("barn hub: no MaterialsPileView to copy the hover look from — the spots work, without a glow.");

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeObject = root;
            Debug.Log($"barn hub: pickers wired in {scene.name} (night map, pegs, weapons), {looks} hover looks. Save the scene (Ctrl+S), " +
                      "then Play: click the pegboard, the stones, the pig; Back or Esc returns.");
        }

        // ---------- pieces ----------

        private static GameObject Child(Transform parent, string name, params System.Type[] components)
        {
            var go = new GameObject(name, components);
            Undo.RegisterCreatedObjectUndo(go, "Barn hub pickers");
            go.transform.SetParent(parent, false);
            return go;
        }

        private static RectTransform Canvas(Transform parent)
        {
            var go = Child(parent, "Picker canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;   // over the barn room's buttons' canvas, under nothing the night shows (it's hidden then)
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        // A right-hand panel: a title and a vertical list with one row template (icon | name / detail / note | tag).
        private static GameObject Panel(RectTransform canvas, string name, BarnPicker picker, UiTextsDefinition texts, UiLabel tagKey,
                                        out CanvasGroup group, out TMP_Text title, out TemplateSlot row)
        {
            var panel = Child(canvas, name, typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = new Vector2(0.58f, 0.12f);
            rt.anchorMax = new Vector2(0.97f, 0.88f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f, 0.8f);
            group = panel.GetComponent<CanvasGroup>();
            group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false;
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 14, 14);
            layout.spacing = 8f;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;

            title = Text(panel.transform, "Title", 30f, FontStyles.Bold, TextAlignmentOptions.Left, 40f);

            var rowGo = Child(panel.transform, "Row (template)", typeof(RectTransform), typeof(Image), typeof(Button),
                              typeof(HorizontalLayoutGroup), typeof(LayoutElement), typeof(TemplateSlot), typeof(PickerRow));
            rowGo.GetComponent<LayoutElement>().preferredHeight = 78f;
            var h = rowGo.GetComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(10, 10, 6, 6); h.spacing = 10f;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            h.childAlignment = TextAnchor.MiddleLeft;
            var bg = rowGo.GetComponent<Image>();
            bg.color = new Color(0.16f, 0.12f, 0.09f, 0.85f);
            rowGo.GetComponent<Button>().targetGraphic = bg;

            var icon = Child(rowGo.transform, "Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            icon.GetComponent<LayoutElement>().preferredWidth = 60f;
            icon.GetComponent<Image>().preserveAspect = true;

            var words = Child(rowGo.transform, "Words", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            words.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var v = words.GetComponent<VerticalLayoutGroup>();
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            var label = Text(words.transform, "Name", 22f, FontStyles.Bold, TextAlignmentOptions.Left, 26f);
            var detail = Text(words.transform, "Detail", 16f, FontStyles.Normal, TextAlignmentOptions.Left, 20f);
            var note = Text(words.transform, "Note", 14f, FontStyles.Italic, TextAlignmentOptions.Left, 18f);

            var badge = Child(rowGo.transform, "Tag", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            badge.GetComponent<LayoutElement>().preferredWidth = 96f;
            badge.GetComponent<Image>().color = new Color(1f, 0.75f, 0.25f, 0.9f);
            var tagText = Text(badge.transform, "Text", 14f, FontStyles.Bold, TextAlignmentOptions.Center, 0f);
            var tagRt = tagText.rectTransform; tagRt.anchorMin = Vector2.zero; tagRt.anchorMax = Vector2.one; tagRt.offsetMin = tagRt.offsetMax = Vector2.zero;
            tagText.color = new Color(0.15f, 0.1f, 0.05f);
            tagText.text = texts != null ? texts.Label(tagKey) : tagKey.ToString();
            var tagLabel = tagText.gameObject.AddComponent<UiTextLabel>();
            Set(tagLabel, ("texts", texts), ("label", tagText));
            var tagSo = new SerializedObject(tagLabel); tagSo.FindProperty("key").intValue = (int)tagKey; tagSo.ApplyModifiedPropertiesWithoutUndo();
            badge.SetActive(false);

            row = rowGo.GetComponent<TemplateSlot>();
            Set(row, ("label", label), ("detail", detail), ("note", note), ("marker", icon.GetComponent<Image>()), ("badge", badge));
            Set(rowGo.GetComponent<PickerRow>(), ("picker", picker), ("button", rowGo.GetComponent<Button>()));
            return panel;
        }

        private static TMP_Text Text(Transform parent, string name, float size, FontStyles style, TextAlignmentOptions align, float height)
        {
            var go = Child(parent, name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var t = go.GetComponent<TextMeshProUGUI>();
            t.fontSize = size; t.fontStyle = style; t.alignment = align; t.color = new Color(1f, 0.95f, 0.85f);
            t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Ellipsis;
            t.raycastTarget = false;
            if (height > 0f) go.AddComponent<LayoutElement>().preferredHeight = height;
            return t;
        }

        // A spot frame on the thing, slid so the thing sits left of centre and the panel (right) has room.
        private static void Spot(CameraDirector director, string field, Transform target, float aspect)
        {
            var so = new SerializedObject(director);
            var spot = so.FindProperty(field);
            spot.FindPropertyRelative("target").objectReferenceValue = target;
            float padding = spot.FindPropertyRelative("padding").floatValue;
            float minSize = spot.FindPropertyRelative("minSize").floatValue;
            float size = BarnBounds.TryOf(target, out var b) ? Mathf.Max(b.extents.y * (1f + padding), minSize) : minSize;
            spot.FindPropertyRelative("offset").vector2Value = new Vector2(size * aspect * 0.35f, 0f);
            so.ApplyModifiedProperties();
        }

        // The materials pile's "click me" look on another spot: the same glow sprite sized to the thing, the same sparkles.
        private static bool HoverLook(Transform parent, MaterialsPileView materials, BarnInteraction interaction, BarnSpot spot, Transform target)
        {
            if (target == null) return false;
            // The rug's stones are spawned at play: nothing drawn yet means a lift without a glow (still the same view).
            bool drawn = BarnBounds.TryOf(target, out var b);
            var src = new SerializedObject(materials);
            var srcGlow = src.FindProperty("glow").objectReferenceValue as SpriteRenderer;
            var targetSprite = target.GetComponentsInChildren<SpriteRenderer>(true).OrderBy(r => r.sortingOrder).FirstOrDefault();

            var look = Child(parent, $"Hover look ({spot})");
            SpriteRenderer glow = null;
            if (drawn && srcGlow != null && srcGlow.sprite != null)
            {
                var glowGo = Child(look.transform, "Glow", typeof(SpriteRenderer));
                glowGo.transform.position = new Vector3(b.center.x, b.center.y, target.position.z);
                glow = glowGo.GetComponent<SpriteRenderer>();
                glow.sprite = srcGlow.sprite;
                glow.sharedMaterial = srcGlow.sharedMaterial;
                var s = srcGlow.sprite.bounds.size;
                glowGo.transform.localScale = new Vector3(b.size.x * 1.3f / Mathf.Max(0.01f, s.x), b.size.y * 1.3f / Mathf.Max(0.01f, s.y), 1f);
                if (targetSprite != null) { glow.sortingLayerID = targetSprite.sortingLayerID; glow.sortingOrder = targetSprite.sortingOrder - 1; }
            }
            var view = look.AddComponent<MaterialsPileView>();
            Set(view, ("interaction", interaction), ("pile", target), ("glow", glow),
                ("sparkle", src.FindProperty("sparkle").objectReferenceValue), ("fxMaterial", src.FindProperty("fxMaterial").objectReferenceValue));
            var so = new SerializedObject(view); so.FindProperty("spot").intValue = (int)spot; so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        private static void Set(Object target, params (string field, Object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var p = so.FindProperty(field);
                if (p == null) { Debug.LogWarning($"barn hub: {target.GetType().Name} has no field '{field}'"); continue; }
                p.objectReferenceValue = value;
            }
            // Objects made in this call are already undone as a whole; existing ones (NightFlow, BarnInteraction) record here.
            so.ApplyModifiedProperties();
        }
    }
}
