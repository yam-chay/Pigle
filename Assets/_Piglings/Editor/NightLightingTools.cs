using System.Collections.Generic;
using System.IO;
using System.Linq;
using Piglings.Definitions;
using Piglings.Presentation;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering.Universal;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The night lighting's editor half (#92, option B of the #81 spike). Three menu items, run in this order:
    ///   1. Create night lighting asset — the NightLightingDefinition, seeded with the spike's 18 map sources.
    ///   2. Generate normal maps — a normal map per source, generated from the sprite's silhouette and flat tones, saved
    ///      as a NEW file and attached to the art as its `_NormalMap` secondary texture. The art's pixels are never edited.
    ///   3. Add night lights to open scene — the two global lights, the four lights, the floor-line template and the NightLighting component,
    ///      wired; the danger line and the effects are switched to the Unlit material.
    /// Every step is safe to run again. The generator is the spike's (LightingSpikeBuilder, option B), unchanged in its
    /// maths, with one fix: map sizes are rounded up to a multiple of 4 so every map compresses.
    /// </summary>
    internal static class NightLightingTools
    {
        private const string AssetPath = "Assets/_Piglings/Definitions/NightLighting.asset";
        private const string MapFolder = "Assets/_Piglings/Art/Lighting/Normals";
        private const string Art = "Assets/_Piglings/Art/";
        private const string RootName = "NightLighting";
        private const string UnlitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        // Seed only: the spike's option B list (path, map scale, bevel in map pixels, how much the inner tones count).
        // After seeding, these live in the asset; edit them there.
        private static readonly (string path, float scale, float bevel, float tones)[] SpikeSources =
        {
            ("Barn/Slices/barn_slice.png", 0.4f, 10, 1f), ("Barn/Slices/barn_slice_brick.png", 0.4f, 10, 1f),
            ("Barn/Slices/barn_slice_straw.png", 0.4f, 10, 1f), ("Barn/Slices/barn_slice_wood.png", 0.4f, 10, 1f),
            ("Barn/Slices/barn_top.png", 0.4f, 10, 1f), ("Barn/barn_perch.png", 1f, 12, 0.5f), ("Barn/barn_perch_sign.png", 1f, 10, 0.3f),
            ("Pegs/peg_plain.png", 1f, 14, 0.3f), ("Pegs/peg_bouncy.png", 1f, 14, 0.3f), ("Pegs/peg_bomb.png", 1f, 14, 0.3f),
            ("Pegs/peg_splitter.png", 1f, 14, 0.3f), ("Pegs/peg_shelf.png", 1f, 10, 0.4f),
            ("Props/Weapons/Stone/stone_lv1.png", 1f, 24, 0.4f), ("Props/Weapons/Stone/stone_lv2.png", 1f, 24, 0.4f),
            ("Props/Weapons/Stone/stone_lv3.png", 1f, 24, 0.4f), ("Props/Weapons/Stone/stone_lv4.png", 1f, 24, 0.4f),
            ("Pig/pig_rig.psb", 1f, 14, 0.2f), ("WolfBot/wolfbot_rig.psb", 1f, 14, 0.2f),
        };

        // ---------- 1. the asset ----------

        [MenuItem("Piglings/Lighting/1. Create night lighting asset")]
        public static void CreateAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<NightLightingDefinition>(AssetPath);
            if (existing != null) { Selection.activeObject = existing; Debug.Log("night lighting: the asset already exists — selected it"); return; }
            var def = ScriptableObject.CreateInstance<NightLightingDefinition>();
            var sources = new List<NormalMapSource>();
            foreach (var s in SpikeSources)
            {
                var obj = AssetDatabase.LoadMainAssetAtPath(Art + s.path);
                if (obj == null) { Debug.LogWarning("night lighting: no art at " + Art + s.path + " — left out of the list"); continue; }
                sources.Add(new NormalMapSource { source = obj, scale = s.scale, bevel = s.bevel, tones = s.tones });
            }
            def.SetNormalMaps(sources.ToArray());
            AssetDatabase.CreateAsset(def, AssetPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = def;
            Debug.Log($"night lighting: created {AssetPath} with {sources.Count} normal map sources");
        }

        private static NightLightingDefinition FindDefinition()
        {
            var def = Selection.activeObject as NightLightingDefinition;
            if (def != null) return def;
            def = AssetDatabase.LoadAssetAtPath<NightLightingDefinition>(AssetPath);
            if (def != null) return def;
            var guid = AssetDatabase.FindAssets("t:NightLightingDefinition").FirstOrDefault();
            return guid == null ? null : AssetDatabase.LoadAssetAtPath<NightLightingDefinition>(AssetDatabase.GUIDToAssetPath(guid));
        }

        // ---------- 2. the normal maps ----------

        [MenuItem("Piglings/Lighting/2. Generate normal maps")]
        public static void GenerateMaps()
        {
            var def = FindDefinition();
            if (def == null) { Debug.LogError("night lighting: no NightLightingDefinition — run step 1 first"); return; }
            Generate(def.NormalMaps);
        }

        /// <summary>
        /// Art added after the asset was made (#147): each path goes on the asset's list, and one without a map gets it. The maps
        /// that are already there are left alone. False = no asset.
        /// </summary>
        public static bool AddSources(string[] artPaths, float scale, float bevel, float tones)
        {
            var def = AssetDatabase.LoadAssetAtPath<NightLightingDefinition>(AssetPath);
            if (def == null) { Debug.LogError("night lighting: no asset at " + AssetPath); return false; }
            var list = def.NormalMaps.ToList();
            var missing = new List<NormalMapSource>();
            foreach (var path in artPaths)
            {
                var obj = AssetDatabase.LoadMainAssetAtPath(path);
                if (obj == null) continue;
                var entry = list.FirstOrDefault(s => s != null && s.source == obj);
                if (entry == null) { entry = new NormalMapSource { source = obj, scale = scale, bevel = bevel, tones = tones }; list.Add(entry); }
                if (AssetDatabase.LoadAssetAtPath<Texture2D>($"{MapFolder}/{Path.GetFileNameWithoutExtension(path)}_n.png") == null) missing.Add(entry);
            }
            if (list.Count != def.NormalMaps.Length) { def.SetNormalMaps(list.ToArray()); EditorUtility.SetDirty(def); }
            if (missing.Count > 0) Generate(missing);
            return true;
        }

        private static void Generate(IEnumerable<NormalMapSource> sources)
        {
            Directory.CreateDirectory(MapFolder);

            var made = new List<(string artPath, string mapPath)>();
            foreach (var s in sources)
            {
                if (s == null || s.source == null) continue;
                string artPath = AssetDatabase.GetAssetPath(s.source);
                var src = MainTexture(artPath);
                if (src == null) { Debug.LogError("night lighting: no texture in " + artPath); continue; }
                // Rounded UP to a multiple of 4 (the spike left perch, sign and shelf at odd sizes, so they stayed
                // uncompressed). Resampled, not padded: the map is read with the sprite's own UVs, so padding would slide
                // the relief off the art; a few pixels of stretch over the whole map is invisible.
                int w = RoundUp4(Mathf.RoundToInt(src.width * s.scale)), h = RoundUp4(Mathf.RoundToInt(src.height * s.scale));
                var px = Read(src, w, h);
                string mapPath = $"{MapFolder}/{src.name}_n.png";
                SaveNormal(mapPath, Normals(Bevel(px, w, h, s.bevel, s.tones), w, h), w, h);
                made.Add((artPath, mapPath));
            }
            AssetDatabase.Refresh();

            long total = 0; int odd = 0;
            foreach (var (artPath, mapPath) in made)
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(mapPath);
                imp.textureType = TextureImporterType.NormalMap;
                imp.mipmapEnabled = false; imp.wrapMode = TextureWrapMode.Clamp; imp.npotScale = TextureImporterNPOTScale.None;
                imp.textureCompression = TextureImporterCompression.Compressed;
                imp.SaveAndReimport();
                var map = AssetDatabase.LoadAssetAtPath<Texture2D>(mapPath);
                if (map.width % 4 != 0 || map.height % 4 != 0) odd++;
                long bytes = Profiler.GetRuntimeMemorySizeLong(map); total += bytes;
                Debug.Log($"night lighting: {mapPath} {map.width}×{map.height} {map.format} {bytes / 1024f:0} KB");
                Attach(artPath, map);
            }
            Debug.Log($"night lighting: {made.Count} normal maps, {total / (1024f * 1024f):0.00} MB in the editor, {odd} not a multiple of 4 " +
                      "(should be 0). Put these numbers in #92.");
        }

        private static int RoundUp4(int v) => (Mathf.Max(4, v) + 3) / 4 * 4;

        // The map becomes the art's `_NormalMap` secondary texture (Sprite Editor ▸ Secondary Textures): an import setting,
        // not an edit of the art. Sprite-Lit-Default reads it on every sprite of that texture, so nothing at runtime has to
        // swap materials. Works for .png (TextureImporter) and .psb (PSDImporter) through the same data provider.
        private static void Attach(string artPath, Texture2D map)
        {
            var importer = AssetImporter.GetAtPath(artPath);
            var factory = new SpriteDataProviderFactories(); factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dp == null) { Debug.LogError("night lighting: can't attach a secondary texture to " + artPath); return; }
            dp.InitSpriteEditorDataProvider();
            var secondary = dp.GetDataProvider<ISecondaryTextureDataProvider>();
            if (secondary == null) { Debug.LogError("night lighting: " + artPath + " has no secondary textures support"); return; }
            var list = (secondary.textures ?? new SecondarySpriteTexture[0]).Where(t => t.name != "_NormalMap").ToList();
            list.Add(new SecondarySpriteTexture { name = "_NormalMap", texture = map });
            secondary.textures = list.ToArray();
            dp.Apply();
            importer.SaveAndReimport();
        }

        // ---------- the generator (the spike's option B, unchanged) ----------

        private static float[] Bevel(Color[] px, int w, int h, float bevel, float tones)
        {
            var inside = new bool[w * h]; var lum = new float[w * h];
            for (int i = 0; i < px.Length; i++) { inside[i] = px[i].a > 0.5f; lum[i] = px[i].a > 0.5f ? px[i].grayscale : 0.5f; }
            var dist = Distance(inside, w, h); lum = Blur(lum, w, h, 2);
            var height = new float[w * h];
            for (int i = 0; i < height.Length; i++)
            {
                float t = Mathf.Clamp01(dist[i] / bevel);
                height[i] = bevel * 0.7f * Mathf.Sqrt(1f - (1f - t) * (1f - t)) + tones * 16f * lum[i];
            }
            return Blur(height, w, h, 1);
        }

        private static Vector3[] Normals(float[] height, int w, int h)
        {
            var n = new Vector3[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float dx = (height[y * w + Mathf.Min(w - 1, x + 1)] - height[y * w + Mathf.Max(0, x - 1)]) * 0.5f;
                float dy = (height[Mathf.Min(h - 1, y + 1) * w + x] - height[Mathf.Max(0, y - 1) * w + x]) * 0.5f;
                var s = Vector2.ClampMagnitude(new Vector2(dx, dy), 2.2f);   // never fully side-on: that would turn black
                n[y * w + x] = new Vector3(-s.x, -s.y, 1f).normalized;
            }
            return n;
        }

        private static float[] Blur(float[] a, int w, int h, int passes)
        {
            for (int p = 0; p < passes; p++)
            {
                var b = new float[a.Length];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) b[y * w + x] = (a[y * w + Mathf.Max(0, x - 1)] + 2f * a[y * w + x] + a[y * w + Mathf.Min(w - 1, x + 1)]) * 0.25f;
                var c = new float[a.Length];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) c[y * w + x] = (b[Mathf.Max(0, y - 1) * w + x] + 2f * b[y * w + x] + b[Mathf.Min(h - 1, y + 1) * w + x]) * 0.25f;
                a = c;
            }
            return a;
        }

        // Distance to the nearest outside pixel (two-pass chamfer; the image border counts as outside).
        private static float[] Distance(bool[] inside, int w, int h)
        {
            var d = new float[w * h]; const float D = 1.41421f;
            float At(int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? 0f : d[y * w + x];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                d[y * w + x] = inside[y * w + x] ? Mathf.Min(Mathf.Min(At(x - 1, y) + 1f, At(x, y - 1) + 1f), Mathf.Min(At(x - 1, y - 1) + D, At(x + 1, y - 1) + D)) : 0f;
            for (int y = h - 1; y >= 0; y--) for (int x = w - 1; x >= 0; x--)
                if (inside[y * w + x]) d[y * w + x] = Mathf.Min(d[y * w + x], Mathf.Min(Mathf.Min(At(x + 1, y) + 1f, At(x, y + 1) + 1f), Mathf.Min(At(x + 1, y + 1) + D, At(x - 1, y + 1) + D)));
            return d;
        }

        // The biggest texture in the asset: the .png itself, or a .psb's packed layer texture (what its sprites' UVs use).
        private static Texture2D MainTexture(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Texture2D>().OrderByDescending(t => t.width * t.height).FirstOrDefault();

        // Through the GPU, so the art doesn't need its Read/Write import setting changed. Also does the resampling.
        private static Color[] Read(Texture2D src, int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt); var old = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
            RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels(); Object.DestroyImmediate(t); return px;
        }

        private static void SaveNormal(string path, Vector3[] n, int w, int h)
        {
            var px = new Color[n.Length];
            for (int i = 0; i < n.Length; i++) px[i] = new Color(n[i].x * 0.5f + 0.5f, n[i].y * 0.5f + 0.5f, n[i].z * 0.5f + 0.5f, 1f);
            var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.SetPixels(px); t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t);
        }

        // ---------- 3. the lights in the open scene ----------

        [MenuItem("Piglings/Lighting/3. Add night lights to open scene")]
        public static void BuildScene()
        {
            var def = FindDefinition();
            if (def == null) { Debug.LogError("night lighting: no NightLightingDefinition — run step 1 first"); return; }
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            foreach (var old in roots.Where(r => r.name == RootName)) Undo.DestroyObjectImmediate(old);
            roots = scene.GetRootGameObjects();

            T One<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();
            Transform Named(string n) => roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(x => x.name == n);

            var world = roots.SelectMany(r => r.GetComponentsInChildren<Light2D>(true)).FirstOrDefault(l => l.lightType == Light2D.LightType.Global);
            if (world == null) { Debug.LogError("night lighting: the scene has no Global Light 2D"); return; }
            var cam = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).FirstOrDefault(c => c.CompareTag("MainCamera"));
            var hole = Named("HoleMask"); var line = Named("DangerLine");
            if (cam == null || hole == null || line == null) Debug.LogWarning("night lighting: MainCamera, HoleMask or DangerLine not found — set those fields by hand");

            var actorLayers = def.ActorLayers ?? new string[0];
            var allLayers = SortingLayer.layers.Select(l => l.name).ToArray();
            Layers(world, allLayers.Where(n => !actorLayers.Contains(n)).ToArray(), undo: true);   // two global lights may not share a layer

            var root = new GameObject(RootName); Undo.RegisterCreatedObjectUndo(root, "Night lighting");
            var actors = NewLight(root, "Actors Global Light", Light2D.LightType.Global);
            Layers(actors, actorLayers);

            var moon = Point(root, "Moon", def.Moon, allLayers);
            var pig = Point(root, "Pig hole", def.PigHole, allLayers);
            var fire = Point(root, "Yard fire", def.YardFire, allLayers);
            var danger = NewLight(root, "Danger line", Light2D.LightType.Freeform);
            var half = def.DangerLineSize * 0.5f;
            danger.SetShapePath(new[] { new Vector3(-half.x, -half.y), new Vector3(half.x, -half.y), new Vector3(half.x, half.y), new Vector3(-half.x, half.y) });
            Normals(danger, def.DangerLine.normalMapDistance); Layers(danger, allLayers);

            // Floor lines: the slices are built at runtime, so this is one inactive template that NightLighting clones per
            // slice. Same family as the danger line (freeform rectangle, normal-mapped, every layer); its own size.
            var floorLine = NewLight(root, "Floor line (template)", Light2D.LightType.Freeform);
            var fh = def.FloorLineSize * 0.5f;
            floorLine.SetShapePath(new[] { new Vector3(-fh.x, -fh.y), new Vector3(fh.x, -fh.y), new Vector3(fh.x, fh.y), new Vector3(-fh.x, fh.y) });
            floorLine.color = def.FloorLineColour; floorLine.shapeLightFalloffSize = def.FloorLineFalloff;
            Normals(floorLine, def.FloorLineNormalMapDistance); Layers(floorLine, allLayers);
            floorLine.gameObject.SetActive(false);
            var tower = One<TowerBuilder>();
            if (tower == null) Debug.LogWarning("night lighting: no TowerBuilder in the scene — the floor lines need one (NightLighting ▸ Tower)");

            var lighting = root.AddComponent<NightLighting>();
            var so = new SerializedObject(lighting);
            so.FindProperty("session").objectReferenceValue = One<NightSession>();
            so.FindProperty("flow").objectReferenceValue = One<NightFlow>();
            so.FindProperty("definition").objectReferenceValue = def;
            so.FindProperty("worldGlobal").objectReferenceValue = world;
            so.FindProperty("actorsGlobal").objectReferenceValue = actors;
            so.FindProperty("moon").objectReferenceValue = moon;
            so.FindProperty("pigHole").objectReferenceValue = pig;
            so.FindProperty("yardFire").objectReferenceValue = fire;
            so.FindProperty("dangerLine").objectReferenceValue = danger;
            so.FindProperty("cameraTransform").objectReferenceValue = cam != null ? cam.transform : null;
            so.FindProperty("pigHoleTarget").objectReferenceValue = hole;
            so.FindProperty("dangerLineTarget").objectReferenceValue = line;
            so.FindProperty("tower").objectReferenceValue = tower;
            so.FindProperty("spawner").objectReferenceValue = One<RobotSpawner>();
            so.FindProperty("screenFlashMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(UnlitPath);
            so.FindProperty("floorLineTemplate").objectReferenceValue = floorLine;
            so.ApplyModifiedPropertiesWithoutUndo();

            // The big combo's freeze (#92): ThrowController owns the time scale, and reads the freeze values and the
            // milestones from this same asset, so the flash and the freeze always fire on the same wolfbot.
            var thrower = One<ThrowController>();
            if (thrower != null)
            {
                var tso = new SerializedObject(thrower);
                tso.FindProperty("comboDefinition").objectReferenceValue = def;
                tso.ApplyModifiedProperties();
            }
            else Debug.LogWarning("night lighting: no ThrowController in the scene — the big combo's freeze needs one (ThrowController ▸ Combo Definition)");

            // Things that are light themselves stay bright at night (the spike's "glow sprites"): the danger line's own
            // sprite and every one-shot effect (hit stars, sparkles, rings).
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitPath);
            if (line != null && line.TryGetComponent(out SpriteRenderer lineSprite)) { Undo.RecordObject(lineSprite, "Night lighting"); lineSprite.sharedMaterial = unlit; }
            int views = 0;
            foreach (var view in roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true))
                         .Where(m => m is PegBoardView || m is StoneHitFx || m is StonePileMasteryView || m is MaterialsPileView))
            {
                var vso = new SerializedObject(view); vso.FindProperty("fxMaterial").objectReferenceValue = unlit; vso.ApplyModifiedProperties(); views++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeObject = root;
            Debug.Log($"night lighting: lights added to {scene.name}, {views} effect views set to Unlit. Save the scene (Ctrl+S).");
        }

        private static Light2D NewLight(GameObject root, string name, Light2D.LightType type)
        {
            var go = new GameObject(name); go.transform.SetParent(root.transform, false);
            var l = go.AddComponent<Light2D>(); l.lightType = type;
            return l;
        }

        private static Light2D Point(GameObject root, string name, NightLightSettings s, string[] layers)
        {
            var l = NewLight(root, name, Light2D.LightType.Point);
            l.pointLightInnerRadius = s.innerRadius; l.pointLightOuterRadius = s.outerRadius; l.color = s.colour; l.intensity = s.intensity;
            Normals(l, s.normalMapDistance); Layers(l, layers);
            return l;
        }

        // Light2D keeps its normal map settings private; the spike set them the same way.
        private static void Normals(Light2D l, float distance)
        {
            var so = new SerializedObject(l);
            so.FindProperty("m_NormalMapQuality").intValue = 1;   // Accurate (0 = Fast, 2 = Disabled)
            so.FindProperty("m_NormalMapDistance").floatValue = distance;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // undo: the scene's own global light (Ctrl+Z restores its layers); the lights this tool creates are undone with their root.
        private static void Layers(Light2D l, string[] names, bool undo = false)
        {
            var so = new SerializedObject(l); var p = so.FindProperty("m_ApplyToSortingLayers");
            p.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++) p.GetArrayElementAtIndex(i).intValue = SortingLayer.NameToID(names[i]);
            if (undo) so.ApplyModifiedProperties(); else so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
