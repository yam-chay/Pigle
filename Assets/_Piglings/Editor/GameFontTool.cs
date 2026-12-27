using System.Collections.Generic;
using System.Linq;
using System.Text;
using Piglings.Definitions;
using Piglings.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The game's font on every text (#127; Yam picked Lilita One), in one click:
    ///   Piglings ▸ UI ▸ Set the game's font everywhere
    /// First copy in the font file and its licence (Art/Fonts, outside git). Then this:
    ///  1. makes the font asset (SDF) from every character the game's texts use, and the Latin basics. Static: nothing is drawn at
    ///     play and the font file stays out of the build, which WebGL needs. A second material adds the dark outline for the numbers
    ///     that fly over the wall; the boards and buttons stay plain, they're easier to read small that way;
    ///  2. makes it TextMesh Pro's default. That is the one place texts made in code get it from: no script sets a font;
    ///  3. puts it on every text in the open scene (hidden ones and row templates too) and in the game's prefabs;
    ///  4. changes "→" to "›" in the UI Texts and the sample texts (the font has no arrows);
    ///  5. gives the few texts that are too wide in it a new size (Fits, below). Only where the size is still the old one.
    /// It ends with what's left: texts on another font, characters the font doesn't have. Safe to run again; the scene part is one Undo
    /// step. It doesn't save the scene.
    /// </summary>
    internal static class GameFontTool
    {
        private const string Folder = "Assets/_Piglings/Art/Fonts/";
        private const string FontFile = Folder + "LilitaOne-Regular.ttf";
        // Our own file names: "Lilita One" is a reserved font name (OFL), and these assets are made from it.
        private const string AssetFile = Folder + "GameFont SDF.asset";
        private const string OutlineFile = Folder + "GameFont SDF Outline.mat";
        private const string Game = "Assets/_Piglings";

        private const int PointSize = 90, Padding = 12, AtlasSize = 1024;    // 12 px round every letter: room for the outline
        private const float Outline = 0.22f;                                 // of that room; the letter grows by the same, so it stays as bold
        private static readonly Color Ink = new Color(0.14f, 0.11f, 0.18f);

        private const string Basics = "·×—–−›‹…•‘’“”éÉ°";

        [MenuItem("Piglings/UI/3. Set the game's font everywhere")]
        private static void Menu() => SetEverywhere();

        /// <summary>False if something is missing (said in the console).</summary>
        public static bool SetEverywhere()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("game font: leave Play mode first."); return false; }
            var file = AssetDatabase.LoadAssetAtPath<Font>(FontFile);
            if (file == null) { Debug.LogError($"game font: no font file at {FontFile}. Copy it in (with OFL.txt) and run this again."); return false; }

            Arrows();
            var wanted = Characters();
            var font = MakeFont(file, wanted);
            if (font == null) return false;
            var outline = MakeOutline(font);
            Default(font);

            int changed = 0;
            foreach (var path in AssetDatabase.FindAssets("t:Prefab", new[] { Game }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
                changed += DressPrefab(path, font, outline);

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Game font");
            int group = Undo.GetCurrentGroup();
            var scene = EditorSceneManager.GetActiveScene();
            var texts = SceneTexts();
            foreach (var text in texts) if (Dress(text, font, outline)) changed++;
            int sized = Fit(texts);
            RoofWords(outline);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();

            // What's left.
            bool right = true;
            foreach (var text in SceneTexts())
                if (text.font != font) { right = false; Debug.LogError($"game font: {PathOf(text.transform)} is still on {(text.font != null ? text.font.name : "no font")}.", text); }
            Debug.Log($"game font: {font.name} is on all {texts.Count} texts of {scene.name}, the prefabs and TextMesh Pro's default " +
                      $"({changed} changed, {sized} given a new size). Save the scene.");
            return right;
        }

        // ---------- the characters ----------

        // Every string a player can read: the UI Texts (code defaults and assets), the names on the definitions, the texts laid out in the scene
        // and the prefabs. Plus everything on an English keyboard, so a new text never needs a new font asset.
        private static string Characters()
        {
            var all = new HashSet<char>();
            for (char c = ' '; c <= '~'; c++) all.Add(c);
            Add(all, Basics);
            var fresh = ScriptableObject.CreateInstance<UiTextsDefinition>();
            AddStrings(all, fresh);
            Object.DestroyImmediate(fresh);
            foreach (var texts in Assets<UiTextsDefinition>()) AddStrings(all, texts);
            foreach (var peg in Assets<PegDefinition>()) Add(all, peg.DisplayName);
            foreach (var oak in Assets<OakDefinition>()) foreach (var node in oak.Nodes) { Add(all, node.title); Add(all, node.line); }
            foreach (var robot in Assets<RobotDefinition>()) Add(all, robot.DisplayName);
            foreach (var weapon in Assets<ThrowableDefinition>()) Add(all, weapon.DisplayName);
            foreach (var text in SceneTexts()) Add(all, text.text);
            all.Remove('→');   // Dress changes it to › in the scene and prefab texts, after this
            return new string(all.Where(c => !char.IsControl(c)).OrderBy(c => c).ToArray());
        }

        private static void Add(HashSet<char> all, string text) { if (text != null) foreach (char c in text) all.Add(c); }

        private static void AddStrings(HashSet<char> all, Object from)
        {
            foreach (var field in from.GetType().GetFields()) if (field.FieldType == typeof(string)) Add(all, (string)field.GetValue(from));
        }

        // The font has no arrows, and "3 › 4" says the same in its own weight.
        private static void Arrows()
        {
            foreach (var texts in Assets<UiTextsDefinition>())
            {
                var so = new SerializedObject(texts);
                bool changed = false;
                foreach (var field in typeof(UiTextsDefinition).GetFields().Where(f => f.FieldType == typeof(string)))
                {
                    var p = so.FindProperty(field.Name);
                    if (p == null || !p.stringValue.Contains('→')) continue;
                    p.stringValue = p.stringValue.Replace('→', '›');
                    changed = true;
                }
                if (!changed) continue;
                so.ApplyModifiedProperties();
                Debug.Log($"game font: arrows changed to › in {AssetDatabase.GetAssetPath(texts)}.", texts);
            }
        }

        // ---------- the font asset ----------

        private static TMP_FontAsset MakeFont(Font file, string wanted)
        {
            // One that has everything already stays as it is: the scene's links to it too.
            var there = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetFile);
            if (there != null && there.atlasPopulationMode == AtlasPopulationMode.Static && Lacks(there, wanted).Length == 0) return there;

            var font = TMP_FontAsset.CreateFontAsset(file, PointSize, Padding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, false);
            if (font == null) { Debug.LogError($"game font: TextMesh Pro couldn't read {FontFile}."); return null; }
            font.TryAddCharacters(wanted, out string missing, true);   // true: with the kerning
            // Checked with the finished asset, not with what TryAddCharacters says: it's the list a text will use.
            missing = Lacks(font, wanted);
            if (missing.Length > 0)
                Debug.LogError($"game font: the font has no {string.Join(" ", missing.Select(c => $"{c} (U+{(int)c:X4})"))} — a text uses it and will show a box. Change the text.");

            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.name = "GameFont SDF";
            font.atlasTexture.name = "GameFont SDF Atlas";
            font.material.name = "GameFont SDF Material";
            // One weight, already heavy: "bold" stays the same letters instead of a fake, thicker one.
            var so = new SerializedObject(font);
            Zero(so, "boldStyle", "m_BoldStyle", "m_BoldStyleWeight");
            Zero(so, "boldSpacing", "m_BoldStyleSpacing", "m_BoldSpacing");
            var fallbacks = so.FindProperty("m_FallbackFontAssetTable");
            if (fallbacks != null) fallbacks.arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            font.material.SetFloat("_WeightBold", 0f);

            if (there != null) AssetDatabase.DeleteAsset(AssetFile);
            AssetDatabase.CreateAsset(font, AssetFile);
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(AssetFile);
            Debug.Log($"game font: made {AssetFile} with {wanted.Length - missing.Length} characters.");
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetFile);
        }

        private static string Lacks(TMP_FontAsset font, string wanted)
        {
            var lacks = new StringBuilder();
            foreach (char c in wanted) if (!font.HasCharacter(c)) lacks.Append(c);
            return lacks.ToString();
        }

        // The field's name changed between TextMesh Pro versions: the first one there is.
        private static void Zero(SerializedObject so, params string[] names)
        {
            foreach (var name in names)
            {
                var p = so.FindProperty(name);
                if (p == null) continue;
                if (p.propertyType == SerializedPropertyType.Float) p.floatValue = 0f; else p.intValue = 0;
                return;
            }
            Debug.LogWarning($"game font: this TextMesh Pro has no {names[0]} on its font assets — bold texts may look too fat.");
        }

        private static Material MakeOutline(TMP_FontAsset font)
        {
            var outline = AssetDatabase.LoadAssetAtPath<Material>(OutlineFile);
            bool isNew = outline == null;
            if (isNew) outline = new Material(font.material);
            else if (outline.GetTexture("_MainTex") == font.atlasTexture) return outline;     // ours, maybe tuned by hand
            else outline.CopyPropertiesFromMaterial(font.material);
            outline.name = "GameFont SDF Outline";
            outline.EnableKeyword("OUTLINE_ON");
            outline.SetColor("_OutlineColor", Ink);
            outline.SetFloat("_OutlineWidth", Outline);
            outline.SetFloat("_FaceDilate", Outline);
            if (isNew) AssetDatabase.CreateAsset(outline, OutlineFile);
            else EditorUtility.SetDirty(outline);
            return outline;
        }

        private static void Default(TMP_FontAsset font)
        {
            var settings = TMP_Settings.instance;
            if (settings == null) { Debug.LogError("game font: no TMP Settings — texts made in code will have the wrong font."); return; }
            var so = new SerializedObject(settings);
            so.FindProperty("m_defaultFontAsset").objectReferenceValue = font;
            var fallbacks = so.FindProperty("m_fallbackFontAssets");
            if (fallbacks != null) fallbacks.arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        // ---------- the texts ----------

        private static List<TMP_Text> SceneTexts() =>
            EditorSceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TMP_Text>(true)).ToList();

        // The numbers over the wall, and the big words of the night's end (#148; NightLoopTool names them): the shout, and what the dawn opened.
        private static bool OnThePicture(TMP_Text text) =>
            text.GetComponentInParent<ScorePopup>(true) != null || text.name == "Shout"
            || (text.name != "Try next" && text.GetComponentInParent<NightSummaryView>(true) != null)      // #154: all but the plank's sentence
            || (text.name == "Name" && text.transform.parent != null && text.transform.parent.GetComponent<DawnGiftView>() != null);

        /// <summary>The outline for the views that make their words in code. Nothing happens before the font has been made.</summary>
        public static void LinkWords()
        {
            var outline = AssetDatabase.LoadAssetAtPath<Material>(OutlineFile);
            if (outline != null) RoofWords(outline);
        }

        // "+1 stone" over the roof, the stone choice's words (#159), the oak's and the wolf's tree's (#164) and the tags' titles (#162) are made in code, so they ask for the outline by reference.
        private static void RoofWords(Material outline)
        {
            foreach (var view in new MonoBehaviour[] { Object.FindAnyObjectByType<RoofNewsView>(FindObjectsInactive.Include), Object.FindAnyObjectByType<StoneChoiceView>(FindObjectsInactive.Include), Object.FindAnyObjectByType<TipsView>(FindObjectsInactive.Include),
                     Object.FindAnyObjectByType<OakView>(FindObjectsInactive.Include), Object.FindAnyObjectByType<WolfTreeView>(FindObjectsInactive.Include) })
            {
                if (view == null) continue;
                var so = new SerializedObject(view);
                so.FindProperty("wordMaterial").objectReferenceValue = outline;
                so.ApplyModifiedProperties();
            }
        }

        private static bool Dress(TMP_Text text, TMP_FontAsset font, Material outline)
        {
            // Words straight on the picture need the outline; everything else stands on a board, a button or a tag.
            var material = OnThePicture(text) ? outline : font.material;
            bool arrow = text.text != null && text.text.Contains('→');
            if (text.font == font && text.fontSharedMaterial == material && !arrow) return false;
            if (text.gameObject.scene == EditorSceneManager.GetActiveScene()) Undo.RecordObject(text, "Game font");   // a prefab is a file: no undo
            text.font = font;
            text.fontSharedMaterial = material;
            if (arrow) text.text = text.text.Replace('→', '›');
            Dirty(text);
            return true;
        }

        private static int DressPrefab(string path, TMP_FontAsset font, Material outline)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || asset.GetComponentsInChildren<TMP_Text>(true).Length == 0) return 0;
            var root = PrefabUtility.LoadPrefabContents(path);
            int changed = 0;
            try
            {
                foreach (var text in root.GetComponentsInChildren<TMP_Text>(true)) if (Dress(text, font, outline)) changed++;
                if (changed > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            return changed;
        }

        // ---------- the sizes ----------

        // Lilita One is about a fifth wider than the font before it. Measured with the longest real texts (night 3's numbers): these don't fit
        // their place, or touch its edge. From = the size it had when it was measured; a place that has changed since is left alone.
        private static readonly (string path, float from, float to)[] FontSizes =
        {
            ("NightPanel/Result", 50f, 46f),              // OUT OF STONES?!
            ("HourRow/Label", 24f, 22f),                  // Hour 7
            ("HourRow/Detail", 24f, 20f),                 // 104,564
            ("ProgressPanel/WolvesGain", 24f, 22f),       // +141
            ("RertyNightButton/RetryNightText", 36f, 34f), // Try the night again
            ("Frame/HourText", 36f, 34f),                 // HOUR 7 STRIKES · ×4
            ("Frame/ScoreText", 36f, 34f),                // 98,540 / 100,000
            ("BestRow/Lable", 26f, 24f),                  // 1,204 × 12.5 × H7 =
        };
        private const float SignFrom = 300f, SignTo = 370f;                            // NIGHT 3 · 7 HOURS TILL DAWN
        private const float BadgeFrom = 58.21f, BadgeTo = 84f, BadgeHeight = 17f;      // NEW BEST EVER!

        private static int Fit(List<TMP_Text> texts)
        {
            int done = 0;
            foreach (var text in texts)
            {
                string path = PathOf(text.transform);
                foreach (var (end, from, to) in FontSizes)
                {
                    if (!path.EndsWith(end, System.StringComparison.Ordinal) || text.enableAutoSizing || Mathf.Abs(text.fontSize - from) > 0.01f) continue;
                    Undo.RecordObject(text, "Game font");
                    text.fontSize = to;
                    Dirty(text);
                    done++;
                }
                var place = text.transform.parent as RectTransform;
                if (place == null) continue;
                if (path.EndsWith("NightSignPanel/NightSignLabel", System.StringComparison.Ordinal) && Mathf.Abs(place.sizeDelta.x - SignFrom) < 0.5f)
                {
                    Undo.RecordObject(place, "Game font");
                    place.sizeDelta = new Vector2(SignTo, place.sizeDelta.y);
                    Dirty(place);
                    done++;
                }
                if (path.EndsWith("Badge/NEW RECORD", System.StringComparison.Ordinal) && Mathf.Abs(place.sizeDelta.x - BadgeFrom) < 0.5f)
                {
                    Undo.RecordObject(place, "Game font");
                    // It grows to the left: on the right is the board's frame.
                    place.anchoredPosition -= new Vector2((BadgeTo - BadgeFrom) * (1f - place.pivot.x), 0f);
                    place.sizeDelta = new Vector2(BadgeTo, BadgeHeight);
                    Dirty(place);
                    Undo.RecordObject(text, "Game font");
                    text.characterSpacing = 0f;
                    Dirty(text);
                    done++;
                }
            }
            return done;
        }

        // ---------- small things ----------

        private static void Dirty(Object thing)
        {
            EditorUtility.SetDirty(thing);
            if (PrefabUtility.IsPartOfPrefabInstance(thing)) PrefabUtility.RecordPrefabInstancePropertyModifications(thing);
        }

        private static string PathOf(Transform t) => t.parent != null ? PathOf(t.parent) + "/" + t.name : t.name;

        private static IEnumerable<T> Assets<T>() where T : Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { Game }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .Select(AssetDatabase.LoadAssetAtPath<T>).Where(x => x != null);
    }
}
