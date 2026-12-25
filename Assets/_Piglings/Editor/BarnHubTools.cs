using System.Linq;
using Piglings.Definitions;
using Piglings.Presentation;
using Piglings.Simulation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The barn hub's editor half (#107 / #108): one menu item wires the open scene (TestNight) so the peg shelf, the stone
    /// pile and the pig open their pickers, the same way the materials pile opens the Tower.
    ///   Piglings ▸ Barn ▸ Add barn hub pickers to open scene
    /// It builds one root, "BarnHub": the three pickers (Simulation); the peg drum in the pegboard's place (which it switches off) with
    /// tonight's shelf under it, and the moon for the night map (#125: no panels, the things themselves); a screen-space panel for the weapon
    /// picker (title + a row template, filled from the Campaign); a hover look per spot (the materials pile's colours and sparkles, with
    /// a glow each spot makes from its own outline at play); the tower's change; and wires NightFlow, BarnInteraction and the
    /// CameraDirector's picker spots. It also runs "Set peg families". Safe to run again: the old root is removed first, every scene
    /// change is one Undo step. Placeholder look until the art direction (#106). Tune the
    /// drum in Definitions/PegDrum.asset and the night map's sky in Definitions/NightSky.asset: made here once, never written over.
    /// </summary>
    internal static class BarnHubTools
    {
        private const string RootName = "BarnHub";
        private const float PanelLeft = 0.56f;      // where the panels begin, as a share of the 16:9 frame
        private const float PegShelfPop = 0.015f;   // seed only: the drum look's Pop, tune it on the look afterwards
        private const string ArtFolder = "Assets/_Piglings/Art/";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string Defs = "Assets/_Piglings/Definitions/";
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

            // The three things in the room. The drum takes the pegboard's place; the stones are the rug's view.
            var pegboardView = One<BarnPegboardView>();
            Transform oldBoard = pegboardView != null
                ? (new SerializedObject(pegboardView).FindProperty("pegboard").objectReferenceValue as SpriteRenderer)?.transform ?? pegboardView.transform
                : Named("room_pegboard");
            var rug = One<RugStonesView>();
            Transform stones = rug != null ? rug.transform : Named("RugAnchor");
            Transform pig = Named("RoomPig");
            if (oldBoard == null || stones == null || pig == null)
                Debug.LogWarning($"barn hub: not found — pegboard {(oldBoard != null)}, stones {(stones != null)}, pig (RoomPig) {(pig != null)}. " +
                                 "Set BarnInteraction ▸ Stones / Pig and CameraDirector ▸ Picker spots by hand; without the pegboard the drum hangs at its usual place.");

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Barn hub pickers");

            // ---------- the pickers (Simulation) ----------
            var pickers = Child(root.transform, "Pickers");
            var nightMap = pickers.AddComponent<NightMapPicker>();
            var pegPicker = pickers.AddComponent<PegPicker>();
            var weaponPicker = pickers.AddComponent<WeaponPicker>();
            foreach (var p in new BarnPicker[] { nightMap, pegPicker, weaponPicker })
                Set(p, ("session", session), ("flow", flow));

            // ---------- the peg drum (#125): in the pegboard's place, with the shelf for the night under it ----------
            var gameCam = director.GetComponent<Camera>();
            var lockSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LockSprite);
            var boardLook = oldBoard != null ? oldBoard.GetComponent<SpriteRenderer>() : null;
            var drumGo = Child(root.transform, "Peg drum");
            drumGo.transform.position = oldBoard != null ? new Vector3(oldBoard.position.x, oldBoard.position.y, oldBoard.position.z) : new Vector3(0f, 1.793f, 0f);
            var sizes = Asset<PegDrumDefinition>("PegDrum");
            var drum = drumGo.AddComponent<PegDrum>();
            Set(drum, ("definition", sizes), ("session", session), ("picker", pegPicker), ("cam", gameCam));
            var drumView = drumGo.AddComponent<PegDrumView>();
            Set(drumView, ("drum", drum), ("flow", flow), ("shelfSprite", Art("Pegs/peg_shelf")), ("lockSprite", lockSprite), ("plainPeg", Art("Pegs/peg_plain")),
                ("material", boardLook != null ? boardLook.sharedMaterial : null));
            Transform pegShelf = drumGo.transform;
            // Off, not deleted: turn room_pegboard back on to see the old board.
            if (oldBoard != null) { Undo.RecordObject(oldBoard.gameObject, "Barn hub pickers"); oldBoard.gameObject.SetActive(false); }
            if (pegboardView != null && pegboardView.gameObject.activeInHierarchy) { Undo.RecordObject(pegboardView, "Barn hub pickers"); pegboardView.enabled = false; }

            // ---------- the panel (Presentation): only the weapon picker still has one ----------
            var canvas = Canvas(root.transform, gameCam);
            var texts = new SerializedObject(session).FindProperty("uiTexts").objectReferenceValue as UiTextsDefinition;

            var weaponPanel = Panel(canvas, "Weapon picker", weaponPicker, texts, UiLabel.Equipped, out var weaponGroup, out var weaponTitle, out var weaponRow);
            var weaponView = weaponPanel.AddComponent<WeaponPickerView>();
            Set(weaponView, ("session", session), ("group", weaponGroup), ("title", weaponTitle), ("row", weaponRow), ("picker", weaponPicker));

            // ---------- the flow, the input, the camera ----------
            var towerChange = Child(root.transform, "Tower change").AddComponent<TowerChange>();
            Set(towerChange, ("tower", One<TowerBuilder>()));
            Set(flow, ("pegPicker", pegPicker), ("weaponPicker", weaponPicker), ("nightMap", nightMap), ("towerChange", towerChange));

            // Nothing of the fight under the moon: the danger line and the sign that explains it.
            var sky = Asset<NightSkyDefinition>("NightSky");
            var lighting = One<NightLighting>();
            if (lighting != null) Set(lighting, ("sky", sky));
            var popups = One<ScorePopupSpawner>();
            if (popups != null)
            {
                Set(popups, ("cam", gameCam));
                var so = new SerializedObject(popups);
                // 18 was a screen font's size: more than the popup's own 3, so a long result never shrank.
                var smallest = so.FindProperty("chainMinFontSize");
                if (smallest.floatValue > 3f) smallest.floatValue = 1.2f;
                so.ApplyModifiedProperties();
            }
            BackButton(Named("BackButton"));

            // The night map (#125): the moon over the barn, driving the same tower change by hand.
            var moonGo = Child(root.transform, "Night moon");
            var moon = moonGo.AddComponent<NightMoon>();
            Set(moon, ("session", session), ("flow", flow), ("picker", nightMap), ("towerChange", towerChange), ("director", director), ("cam", gameCam));
            var moonView = moonGo.AddComponent<NightMoonView>();
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            if (unlit == null) Debug.LogWarning($"barn hub: no {UnlitMaterial} — the night's lights will dim the moon. Set NightMoonView ▸ Material to Sprite-Unlit-Default.");
            Set(moonView, ("session", session), ("moon", moon), ("moonSprite", Art("UI/sky_moon")), ("sky", sky),
                ("lockSprite", lockSprite), ("wolfSprite", Art("UI/icon_wolf")), ("material", unlit));
            var moonSo = new SerializedObject(moonView);
            var fight = new[] { Named("DangerLine"), Named("barn_perch_sign_0") }.Select(t => t != null ? t.GetComponent<Renderer>() : null).Where(r => r != null).ToArray();
            var hidden = moonSo.FindProperty("hidden");
            hidden.arraySize = fight.Length;
            for (int i = 0; i < fight.Length; i++) hidden.GetArrayElementAtIndex(i).objectReferenceValue = fight[i];
            moonSo.ApplyModifiedPropertiesWithoutUndo();
            if (fight.Length < 2) Debug.LogWarning("barn hub: DangerLine or barn_perch_sign_0 not found, so it still shows under the moon. Set NightMoonView ▸ Hidden by hand.");

            Set(interaction, ("pegShelf", pegShelf), ("stones", stones), ("pig", pig));
            // The frames themselves are worked out at play, from the thing's size and the window (CameraFraming.SpotBeside).
            Spot(director, "pegShelfSpot", pegShelf, 0.02f, 0.98f, sizes.CloseUpAir);   // no panel beside it: the drum has the whole picture
            Spot(director, "stonesSpot", stones, 0.03f, PanelLeft - 0.03f);
            if (gameCam == null || gameCam.GetComponent<FixedAspect>() == null)
                Debug.LogWarning("barn hub: the main camera has no FixedAspect, so a window that isn't 16:9 shows the barn cropped or past its " +
                                 "sides, with the panel over it. Add FixedAspect to the camera (M11.T8-b).");

            // ---------- the hover looks: the materials pile's, copied ----------
            var materialsLook = roots.SelectMany(r => r.GetComponentsInChildren<MaterialsPileView>(true)).FirstOrDefault();
            int looks = 0;
            if (materialsLook != null)
            {
                var looksRoot = Child(root.transform, "Hover looks");
                // The drum is big: the materials pile's 4% pop reads heavy on it (review of #118) — a smaller one, in its look.
                looks += HoverLook(looksRoot.transform, materialsLook, interaction, session, BarnSpot.PegShelf, pegShelf, pegPicker, PegShelfPop, boardLook) ? 1 : 0;
                looks += HoverLook(looksRoot.transform, materialsLook, interaction, session, BarnSpot.Stones, stones, weaponPicker) ? 1 : 0;
                looks += HoverLook(looksRoot.transform, materialsLook, interaction, session, BarnSpot.Pig, pig, nightMap) ? 1 : 0;
            }
            else Debug.LogWarning("barn hub: no MaterialsPileView to copy the hover look from — the spots work, without a glow.");

            SetPegFamilies();   // the drum hangs pegs by family

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeObject = root;
            Debug.Log($"barn hub: the peg drum, the night moon and the weapon picker are in {scene.name}, {looks} hover looks. Save the scene (Ctrl+S), " +
                      "then Play: click the drum, the stones, the pig; Back or Esc returns.");
        }

        /// <summary>
        /// What each peg does, on the assets (#120, Yam's families): only where nothing is ticked yet, so a hand-set family stays. And three
        /// peg types a night (Yam, 2026-12-24) if the campaign still has the old two.
        /// </summary>
        [MenuItem("Piglings/Barn/Set peg families")]
        public static void SetPegFamilies()
        {
            int set = 0;
            foreach (var path in AssetDatabase.FindAssets("t:PegDefinition").Select(AssetDatabase.GUIDToAssetPath))
            {
                var peg = AssetDatabase.LoadAssetAtPath<PegDefinition>(path);
                if (peg == null || peg.Families != PegFamily.None) continue;
                PegFamily families;
                switch (peg.Id)
                {
                    case "peg_plain": families = PegFamily.Score; break;
                    case "peg_bouncy": families = PegFamily.Score | PegFamily.Manipulation; break;
                    case "peg_splitter": families = PegFamily.Manipulation; break;
                    case "peg_bomb": families = PegFamily.Environmental; break;
                    case "peg_gravity": families = PegFamily.Manipulation; break;   // #120
                    default: Debug.LogWarning($"peg families: {peg.name} isn't in the list — tick its Families by hand.", peg); continue;
                }
                var so = new SerializedObject(peg);
                so.FindProperty("families").intValue = (int)families;
                so.ApplyModifiedProperties();
                Debug.Log($"peg families: {peg.name} = {families}", peg);
                set++;
            }
            foreach (var path in AssetDatabase.FindAssets("t:CampaignDefinition").Select(AssetDatabase.GUIDToAssetPath))
            {
                var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<CampaignDefinition>(path));
                var places = so.FindProperty("pegTypesOnShelf");
                if (places.intValue != 2) continue;
                places.intValue = 3;
                so.ApplyModifiedProperties();
                Debug.Log($"peg families: {path} — 3 peg types a night (was 2).");
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"peg families: {set} set.");
        }

        private static Sprite Art(string name)
        {
            string path = $"{ArtFolder}{name}.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning($"barn hub: no sprite at {path}.");
            return sprite;
        }

        // A tuning asset: made with the code's defaults the first time, then left alone.
        private static T Asset<T>(string name) where T : ScriptableObject
        {
            string path = $"{Defs}{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // Where it stood it covered the drum's shelf and the wolfbots by the barn. To the corner, under the night's sign; only if nobody moved it.
        private static void BackButton(Transform button)
        {
            if (!(button is RectTransform rect) || Mathf.Abs(rect.anchoredPosition.x + 400f) > 1f || rect.anchorMin.x != 0.5f) return;
            Undo.RecordObject(rect, "Barn hub pickers");
            rect.anchorMin = new Vector2(0f, rect.anchorMin.y);
            rect.anchorMax = new Vector2(0f, rect.anchorMax.y);
            rect.anchoredPosition = new Vector2(20f + rect.pivot.x * rect.sizeDelta.x, 20f);
        }

        // ---------- pieces ----------

        private static GameObject Child(Transform parent, string name, params System.Type[] components)
        {
            var go = new GameObject(name, components);
            Undo.RegisterCreatedObjectUndo(go, "Barn hub pickers");
            go.transform.SetParent(parent, false);
            return go;
        }

        // Same scaler as the game's other canvases (1920×1080, match 0.5), and a game-frame child that keeps the panels on
        // the 16:9 camera rect (GameFrameRect): never over the black bars, one layout in any window shape.
        private static RectTransform Canvas(Transform parent, Camera gameCam)
        {
            var go = Child(parent, "Picker canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;   // over the barn room's buttons' canvas, under nothing the night shows (it's hidden then)
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var frame = Child(go.transform, "Game frame", typeof(RectTransform), typeof(GameFrameRect));
            var frameRt = (RectTransform)frame.transform;
            frameRt.sizeDelta = new Vector2(1920f, 1080f);
            Set(frame.GetComponent<GameFrameRect>(), ("cam", gameCam));
            return frameRt;
        }

        // A right-hand panel (laid out at 1920×1080): a title and a scrolling list with one row template
        // (icon | name / detail / note | tag). Detail and note wrap, the name shrinks to fit — nothing is cut with "…".
        private static GameObject Panel(RectTransform frame, string name, BarnPicker picker, UiTextsDefinition texts, UiLabel tagKey,
                                        out CanvasGroup group, out TMP_Text title, out TemplateSlot row)
        {
            var panel = Child(frame, name, typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = new Vector2(PanelLeft, 0.1f);
            rt.anchorMax = new Vector2(0.97f, 0.9f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f, 0.8f);
            group = panel.GetComponent<CanvasGroup>();
            group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false;
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 21, 21);
            layout.spacing = 12f;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;

            title = Text(panel.transform, "Title", 45f, FontStyles.Bold, TextAlignmentOptions.Left, wrap: false);
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;

            // The list scrolls when the rows don't fit (a longer campaign); the template sits in its content.
            var scroll = Child(panel.transform, "Scroll", typeof(RectTransform), typeof(RectMask2D), typeof(ScrollRect), typeof(LayoutElement));
            scroll.GetComponent<LayoutElement>().flexibleHeight = 1f;
            var content = Child(scroll.transform, "Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            var contentRt = (RectTransform)content.transform;
            contentRt.anchorMin = new Vector2(0f, 1f); contentRt.anchorMax = new Vector2(1f, 1f); contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = contentRt.offsetMax = Vector2.zero;
            var list = content.GetComponent<VerticalLayoutGroup>();
            list.spacing = 12f;
            list.childControlWidth = true; list.childControlHeight = true; list.childForceExpandWidth = true; list.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = scroll.GetComponent<ScrollRect>();
            sr.content = contentRt; sr.viewport = (RectTransform)scroll.transform;
            sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40f;

            var rowGo = Child(content.transform, "Row (template)", typeof(RectTransform), typeof(Image), typeof(Button),
                              typeof(HorizontalLayoutGroup), typeof(LayoutElement), typeof(TemplateSlot), typeof(PickerRow));
            rowGo.GetComponent<LayoutElement>().minHeight = 117f;   // grows when the detail or note wraps
            var h = rowGo.GetComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(15, 15, 9, 9); h.spacing = 15f;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            h.childAlignment = TextAnchor.MiddleLeft;
            var bg = rowGo.GetComponent<Image>();
            bg.color = new Color(0.16f, 0.12f, 0.09f, 0.85f);
            rowGo.GetComponent<Button>().targetGraphic = bg;

            var icon = Child(rowGo.transform, "Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            var iconLayout = icon.GetComponent<LayoutElement>();
            iconLayout.preferredWidth = iconLayout.minWidth = 90f; iconLayout.preferredHeight = 90f;
            icon.GetComponent<Image>().preserveAspect = true;

            var words = Child(rowGo.transform, "Words", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            words.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var v = words.GetComponent<VerticalLayoutGroup>();
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            var label = Text(words.transform, "Name", 33f, FontStyles.Bold, TextAlignmentOptions.Left, wrap: false);
            var detail = Text(words.transform, "Detail", 24f, FontStyles.Normal, TextAlignmentOptions.Left, wrap: true);
            var note = Text(words.transform, "Note", 21f, FontStyles.Italic, TextAlignmentOptions.Left, wrap: true);

            var badge = Child(rowGo.transform, "Tag", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            var badgeLayout = badge.GetComponent<LayoutElement>();
            badgeLayout.preferredWidth = badgeLayout.minWidth = 135f; badgeLayout.preferredHeight = 42f;
            badge.GetComponent<Image>().color = new Color(1f, 0.75f, 0.25f, 0.9f);
            var tagText = Text(badge.transform, "Text", 21f, FontStyles.Bold, TextAlignmentOptions.Center, wrap: false);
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

        // Wrapping texts grow their row; a one-line text (a name, a title, a tag) shrinks to fit instead of being cut.
        private static TMP_Text Text(Transform parent, string name, float size, FontStyles style, TextAlignmentOptions align, bool wrap)
        {
            var go = Child(parent, name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var t = go.GetComponent<TextMeshProUGUI>();
            t.fontSize = size; t.fontStyle = style; t.alignment = align; t.color = new Color(1f, 0.95f, 0.85f);
            t.raycastTarget = false;
            t.overflowMode = TextOverflowModes.Overflow;
            if (wrap) t.textWrappingMode = TextWrappingModes.Normal;
            else
            {
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * 0.6f;
            }
            return t;
        }

        // The thing, and the part of the picture the panel leaves for it (a small gap before the panel).
        private static void Spot(CameraDirector director, string field, Transform target, float from, float to, float padding = -1f)
        {
            var so = new SerializedObject(director);
            var spot = so.FindProperty(field);
            spot.FindPropertyRelative("target").objectReferenceValue = target;
            spot.FindPropertyRelative("freeFrom").floatValue = from;
            spot.FindPropertyRelative("freeTo").floatValue = to;
            if (padding >= 0f) spot.FindPropertyRelative("padding").floatValue = padding;
            so.ApplyModifiedProperties();
        }

        // The materials pile's "click me" look on another spot: the same colours and sparkles, and a glow the view makes at play
        // from the spot's own outline (MaterialsPileView ▸ Own Outline). Here it only gets its renderer: right behind the thing.
        private static bool HoverLook(Transform parent, MaterialsPileView materials, BarnInteraction interaction, NightSession session, BarnSpot spot,
                                      Transform target, BarnPicker picker, float pop = -1f, SpriteRenderer likeThis = null)
        {
            if (target == null) return false;
            var src = new SerializedObject(materials);
            var srcGlow = src.FindProperty("glow").objectReferenceValue as SpriteRenderer;

            var look = Child(parent, $"Hover look ({spot})");
            var glow = Child(look.transform, "Glow", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            if (srcGlow != null) glow.sharedMaterial = srcGlow.sharedMaterial;
            // The drum is drawn at play, so there's nothing on it to sort by yet: behind where the board was.
            if (likeThis != null) { glow.sortingLayerID = likeThis.sortingLayerID; glow.sortingOrder = likeThis.sortingOrder; }
            else Behind(glow, target);

            var view = look.AddComponent<MaterialsPileView>();
            Set(view, ("interaction", interaction), ("session", session), ("pile", target), ("glow", glow), ("picker", picker),
                ("animated", target.GetComponentInChildren<Animator>()), ("silhouetteShader", Shader.Find("Sprites/Default")),
                ("sparkle", src.FindProperty("sparkle").objectReferenceValue), ("fxMaterial", src.FindProperty("fxMaterial").objectReferenceValue));
            var so = new SerializedObject(view);
            so.FindProperty("spot").intValue = (int)spot;
            so.FindProperty("ownOutline").boolValue = true;
            // Tuned on the pile = the same on every spot.
            foreach (var same in new[] { "idleGlow", "hoverGlow" }) so.FindProperty(same).floatValue = src.FindProperty(same).floatValue;
            so.FindProperty("glowColour").colorValue = src.FindProperty("glowColour").colorValue;
            if (pop >= 0f) so.FindProperty("pop").floatValue = pop;   // else the code default (the materials pile's 4%)
            if (spot == BarnSpot.PegShelf) so.FindProperty("hop").floatValue = 0f;   // the pegs on it move, not the drum
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        // Sorted just behind everything the thing draws. A SortingGroup (the pig's prefab) sorts as one; the rug's stones are
        // spawned at play with the sorting their view says.
        private static void Behind(SpriteRenderer glow, Transform target)
        {
            var rug = target.GetComponentInChildren<RugStonesView>();
            var group = target.GetComponentInChildren<SortingGroup>();
            if (group != null) { glow.sortingLayerID = group.sortingLayerID; glow.sortingOrder = group.sortingOrder - 1; }
            else if (rug != null)
            {
                var so = new SerializedObject(rug);
                glow.sortingLayerName = so.FindProperty("sortingLayer").stringValue;
                glow.sortingOrder = so.FindProperty("sortingOrder").intValue - 1;
            }
            else
            {
                var back = target.GetComponentsInChildren<SpriteRenderer>()
                    .OrderBy(r => SortingLayer.GetLayerValueFromID(r.sortingLayerID)).ThenBy(r => r.sortingOrder).FirstOrDefault();
                if (back != null) { glow.sortingLayerID = back.sortingLayerID; glow.sortingOrder = back.sortingOrder - 1; }
            }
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
