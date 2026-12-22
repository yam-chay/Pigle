using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// SPIKE ONLY (#81/#82): builds everything the lighting spike needs, into this folder: normal maps, rim masks, material
// copies and the light rigs in LightingSpike.unity. Reads the shared art, never writes to it. Safe to run again.
internal static class LightingSpikeBuilder
{
    private const string Folder = "Assets/_Piglings/Scenes/Spikes/Lighting";
    private const string Scene = "Assets/_Piglings/Scenes/Spikes/LightingSpike.unity";
    private const string Art = "Assets/_Piglings/Art/";

    // B: every sprite family, one rule. (path, map scale, bevel in map pixels, how much the inner tones count)
    private static readonly (string path, float scale, float bevel, float tones)[] Generated =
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

    // C: the heroes, part by part: how round each one is (0 = flat, 1 = a full ball). First matching start wins.
    private static readonly (string part, float round)[] Volume =
    {
        ("eye", 0f), ("mouth", 0f), ("spark", 0f), ("body", 1f), ("stone", 0.9f), ("prop_stone", 0.9f), ("face", 0.5f),
        ("arm", 0.75f), ("leg", 0.75f), ("tail", 0.75f), ("ear", 0.45f), ("antenna", 0.6f), ("", 0.7f),
    };
    private static readonly string[] Heroes = { "Pig/pig_rig.psb", "WolfBot/wolfbot_rig.psb", "Props/Weapons/Stone/stone_lv1.png",
        "Props/Weapons/Stone/stone_lv2.png", "Props/Weapons/Stone/stone_lv3.png", "Props/Weapons/Stone/stone_lv4.png" };

    [MenuItem("Piglings/Spikes/Build lighting maps")]
    public static void BuildMaps()
    {
        Directory.CreateDirectory(Folder + "/Generated"); Directory.CreateDirectory(Folder + "/Authored");
        foreach (var g in Generated)
        {
            var src = Texture(g.path); if (src == null) { Debug.LogError("no texture at " + g.path); continue; }
            int w = Mathf.RoundToInt(src.width * g.scale), h = Mathf.RoundToInt(src.height * g.scale);
            var px = Read(src, w, h);
            SaveNormal(Folder + "/Generated/" + src.name + "_n.png", Normals(Bevel(px, w, h, g.bevel, g.tones), w, h));
        }
        foreach (var path in Heroes) Author(path);
        AssetDatabase.Refresh();
        foreach (var file in Directory.GetFiles(Folder, "*.png", SearchOption.AllDirectories))
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
            bool normal = file.EndsWith("_n.png");
            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = false; imp.mipmapEnabled = false; imp.wrapMode = TextureWrapMode.Clamp; imp.npotScale = TextureImporterNPOTScale.None;
            imp.SaveAndReimport();
        }
        Debug.Log("lighting spike: maps built");
    }

    // ---------- B: silhouette bevel + the edges between the flat tones ----------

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

    // ---------- C: every part of a hero is a volume of its own ----------

    private static void Author(string path)
    {
        var src = Texture(path); int w = src.width, h = src.height; var px = Read(src, w, h);
        var normals = new Vector3[w * h]; var mask = new Color[w * h];
        for (int i = 0; i < normals.Length; i++) { normals[i] = Vector3.forward; mask[i] = Color.black; }
        foreach (var sprite in AssetDatabase.LoadAllAssetsAtPath(Art + path).OfType<Sprite>())
        {
            float round = Volume.First(v => sprite.name.StartsWith(v.part, StringComparison.Ordinal)).round;
            var r = sprite.rect; int x0 = Mathf.FloorToInt(r.x), y0 = Mathf.FloorToInt(r.y), rw = Mathf.CeilToInt(r.width), rh = Mathf.CeilToInt(r.height);
            if (rw < 2 || rh < 2 || round <= 0f) continue;
            var inside = new bool[rw * rh];
            for (int y = 0; y < rh; y++) for (int x = 0; x < rw; x++) { int X = x0 + x, Y = y0 + y; inside[y * rw + x] = X < w && Y < h && px[Y * w + X].a > 0.5f; }
            var part = Normals(Inflate(inside, rw, rh, round), rw, rh); var dist = Distance(inside, rw, rh);
            float band = Mathf.Max(4f, Mathf.Min(rw, rh) * 0.16f);
            for (int y = 0; y < rh; y++) for (int x = 0; x < rw; x++)
            {
                int i = y * rw + x; if (!inside[i]) continue; int I = (y0 + y) * w + x0 + x;
                normals[I] = part[i];
                float edge = 1f - Mathf.Clamp01(dist[i] / band);
                float rim = Mathf.SmoothStep(0f, 1f, edge); mask[I] = new Color(rim, 0f, 0f, 1f);
            }
        }
        SaveNormal(Folder + "/Authored/" + src.name + "_n.png", new NormalSet { n = normals, w = w, h = h });
        Save(Folder + "/Authored/" + src.name + "_rim.png", mask, w, h);
    }

    // A soap film blown up inside the silhouette (Poisson), rounded with a square root: smooth, no ridge down the middle.
    private static float[] Inflate(bool[] inside, int w, int h, float round)
    {
        int step = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(w, h) / 96f)); int sw = w / step + 2, sh = h / step + 2;
        var u = new float[sw * sh]; var solid = new bool[sw * sh];
        for (int y = 1; y < sh - 1; y++) for (int x = 1; x < sw - 1; x++)
        { int X = (x - 1) * step + step / 2, Y = (y - 1) * step + step / 2; solid[y * sw + x] = X < w && Y < h && inside[Y * w + X]; }
        for (int n = 0; n < 1500; n++)
            for (int y = 1; y < sh - 1; y++) for (int x = 1; x < sw - 1; x++)
            { int i = y * sw + x; if (solid[i]) u[i] += 1.8f * ((u[i - 1] + u[i + 1] + u[i - sw] + u[i + sw] + 1f) * 0.25f - u[i]); }
        var height = new float[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            float fx = Mathf.Clamp((x - step / 2f) / step + 1f, 0f, sw - 1.001f), fy = Mathf.Clamp((y - step / 2f) / step + 1f, 0f, sh - 1.001f);
            int ix = (int)fx, iy = (int)fy; fx -= ix; fy -= iy;
            float v = Mathf.Lerp(Mathf.Lerp(u[iy * sw + ix], u[iy * sw + ix + 1], fx), Mathf.Lerp(u[(iy + 1) * sw + ix], u[(iy + 1) * sw + ix + 1], fx), fy);
            height[y * w + x] = Mathf.Sqrt(Mathf.Max(0f, v) * 2f) * step * round;
        }
        return Blur(height, w, h, 2);
    }

    // ---------- shared image maths ----------

    private static NormalSet Normals(float[] height, int w, int h)
    {
        var n = new Vector3[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            float dx = (height[y * w + Mathf.Min(w - 1, x + 1)] - height[y * w + Mathf.Max(0, x - 1)]) * 0.5f;
            float dy = (height[Mathf.Min(h - 1, y + 1) * w + x] - height[Mathf.Max(0, y - 1) * w + x]) * 0.5f;
            var s = Vector2.ClampMagnitude(new Vector2(dx, dy), 2.2f);   // never fully side-on: that would turn black
            n[y * w + x] = new Vector3(-s.x, -s.y, 1f).normalized;
        }
        return new NormalSet { n = n, w = w, h = h };
    }

    private struct NormalSet { public Vector3[] n; public int w, h; public Vector3 this[int i] => n[i]; }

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

    private static Texture2D Texture(string path) => AssetDatabase.LoadAllAssetsAtPath(Art + path).OfType<Texture2D>().OrderByDescending(t => t.width * t.height).FirstOrDefault();

    // Through the GPU, so the art doesn't need its Read/Write import setting changed.
    private static Color[] Read(Texture2D src, int w, int h)
    {
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(src, rt); var old = RenderTexture.active; RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
        var px = t.GetPixels(); UnityEngine.Object.DestroyImmediate(t); return px;
    }

    private static void SaveNormal(string path, NormalSet s) =>
        Save(path, Array.ConvertAll(s.n, v => new Color(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, v.z * 0.5f + 0.5f, 1f)), s.w, s.h);

    private static void Save(string path, Color[] px, int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.SetPixels(px); t.Apply();
        File.WriteAllBytes(path, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
    }

    // ---------- materials and lights ----------

    [MenuItem("Piglings/Spikes/Build lighting scene")]
    public static void BuildScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != Scene) { Debug.LogError("Open LightingSpike.unity first"); return; }
        var lit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
        var unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        var noRim = MaterialAsset("Lit_NoRim", lit); noRim.SetTexture("_MaskTex", Black());

        var roots = scene.GetRootGameObjects();
        foreach (var r in roots.Where(r => r.name == "LightingSpike")) UnityEngine.Object.DestroyImmediate(r);
        roots = scene.GetRootGameObjects();
        var root = new GameObject("LightingSpike"); var spike = root.AddComponent<LightingSpike>(); var so = new SerializedObject(spike);
        so.FindProperty("flow").objectReferenceValue = roots.SelectMany(r => r.GetComponentsInChildren<NightFlow>(true)).FirstOrDefault();
        so.FindProperty("global").objectReferenceValue = roots.SelectMany(r => r.GetComponentsInChildren<Light2D>(true)).First(l => l.lightType == Light2D.LightType.Global);
        so.FindProperty("litDefault").objectReferenceValue = lit; so.FindProperty("unlit").objectReferenceValue = unlit; so.FindProperty("litNoRim").objectReferenceValue = noRim;
        so.FindProperty("flatRig").objectReferenceValue = Rig(root, "Lights_Flat (A)", false);
        so.FindProperty("normalRig").objectReferenceValue = Rig(root, "Lights_Normals (B, C)", true);
        so.FindProperty("rimRig").objectReferenceValue = RimRig(root);
        Follows(so.FindProperty("follow"), root, roots);
        Swaps(so.FindProperty("generated"), Generated.Select(g => g.path), "Generated", lit);
        Swaps(so.FindProperty("authored"), Heroes, "Authored", lit);
        Strings(so.FindProperty("glowSprites"), "fx_", "Square");                          // hit stars, sparkles; the danger line
        Strings(so.FindProperty("glowSpritesAuthored"), "eye_on", "eye_red", "sparks");   // the robots' screens and sparks
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("lighting spike: scene built");
    }

    private static GameObject Rig(GameObject root, string name, bool normals)
    {
        var rig = new GameObject(name); rig.transform.SetParent(root.transform);
        // A lit normal also dims light that comes from the side, so the same mood needs stronger lights with maps.
        float k = normals ? 1.7f : 1f;
        Point(rig, "Moon", Vector2.zero, 3f, 17f, new Color(0.62f, 0.76f, 1f), normals ? 2.1f : 0.75f, normals, 3.2f);
        Point(rig, "Pig hole", Vector2.zero, 0.4f, 2.6f, new Color(1f, 0.74f, 0.42f), 0.95f * k, normals, 1.6f);
        Point(rig, "Yard fire", Vector2.zero, 0.5f, 6.5f, new Color(1f, 0.62f, 0.34f), 0.6f * k, normals, 2.6f);
        var line = Point(rig, "Danger line", Vector2.zero, 0f, 1f, new Color(1f, 0.5f, 0.2f), 0.75f * k, normals, 1f);
        line.lightType = Light2D.LightType.Freeform; line.shapeLightFalloffSize = 0.8f;
        line.SetShapePath(new[] { new Vector3(-2.3f, -0.08f), new Vector3(2.3f, -0.08f), new Vector3(2.3f, 0.08f), new Vector3(-2.3f, 0.08f) });
        return rig;
    }

    private static GameObject RimRig(GameObject root)
    {
        var rig = new GameObject("Lights_Rim (C)"); rig.transform.SetParent(root.transform);
        var moon = Point(rig, "Moon rim", Vector2.zero, 4f, 18f, new Color(0.62f, 0.8f, 1f), 2.6f, true, 1f);
        var so = new SerializedObject(moon); so.FindProperty("m_BlendStyleIndex").intValue = 3;   // Additive with Mask
        Layers(so.FindProperty("m_ApplyToSortingLayers"), "Wolf", "Pig"); so.ApplyModifiedPropertiesWithoutUndo();
        return rig;
    }

    private static Light2D Point(GameObject rig, string name, Vector2 at, float inner, float outer, Color colour, float intensity, bool normals, float distance)
    {
        var go = new GameObject(name); go.transform.SetParent(rig.transform); go.transform.position = at;
        var l = go.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point;
        l.pointLightInnerRadius = inner; l.pointLightOuterRadius = outer; l.color = colour; l.intensity = intensity;
        var so = new SerializedObject(l); so.FindProperty("m_NormalMapQuality").intValue = normals ? 1 : 2; so.FindProperty("m_NormalMapDistance").floatValue = distance;
        Layers(so.FindProperty("m_ApplyToSortingLayers"), SortingLayer.layers.Select(x => x.name).ToArray());
        so.ApplyModifiedPropertiesWithoutUndo(); return l;
    }

    private static void Layers(SerializedProperty p, params string[] names)
    {
        p.arraySize = names.Length; for (int i = 0; i < names.Length; i++) p.GetArrayElementAtIndex(i).intValue = SortingLayer.NameToID(names[i]);
    }

    // Which object each light belongs to (found once, here in the editor; the scene keeps the references).
    private static void Follows(SerializedProperty p, GameObject root, GameObject[] roots)
    {
        Transform Named(string n) => roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).First(x => x.name == n);
        var camera = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).First(c => c.CompareTag("MainCamera")).transform;
        var lights = root.GetComponentsInChildren<Light2D>(true); p.arraySize = lights.Length;
        for (int i = 0; i < lights.Length; i++)
        {
            var (target, offset) = lights[i].name switch
            {
                "Pig hole" => (Named("HoleMask"), Vector2.zero),
                "Danger line" => (Named("DangerLine"), Vector2.zero),
                "Yard fire" => (camera, new Vector2(0f, -5.6f)),
                _ => (camera, new Vector2(-6f, 5.4f)),
            };
            var f = p.GetArrayElementAtIndex(i); f.FindPropertyRelative("light").objectReferenceValue = lights[i].transform;
            f.FindPropertyRelative("target").objectReferenceValue = target; f.FindPropertyRelative("offset").vector2Value = offset;
        }
    }

    private static void Swaps(SerializedProperty p, IEnumerable<string> paths, string kind, Material lit)
    {
        var list = paths.ToList(); p.arraySize = list.Count;
        for (int i = 0; i < list.Count; i++)
        {
            var src = Texture(list[i]); var m = MaterialAsset(kind + "_" + src.name, lit);
            m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{kind}/{src.name}_n.png"));
            var rim = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{kind}/{src.name}_rim.png"); if (rim) m.SetTexture("_MaskTex", rim);
            EditorUtility.SetDirty(m);
            p.GetArrayElementAtIndex(i).FindPropertyRelative("texture").objectReferenceValue = src;
            p.GetArrayElementAtIndex(i).FindPropertyRelative("material").objectReferenceValue = m;
        }
    }

    private static void Strings(SerializedProperty p, params string[] values)
    {
        p.arraySize = values.Length; for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
    }

    private static Material MaterialAsset(string name, Material from)
    {
        Directory.CreateDirectory(Folder + "/Materials"); string path = $"{Folder}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(from) { name = name }; AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    private static Texture2D Black()
    {
        string path = Folder + "/Materials/black.png";
        if (!File.Exists(path)) { Save(path, Enumerable.Repeat(Color.black, 16).ToArray(), 4, 4); AssetDatabase.ImportAsset(path); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
