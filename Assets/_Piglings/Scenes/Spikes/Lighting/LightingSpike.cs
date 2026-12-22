using System;
using System.Collections.Generic;
using Piglings.Simulation;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// SPIKE ONLY (#81/#82): switches the night between the lighting options, so every capture is the same scene and throw.
// Not for Production. It swaps materials on renderers from the outside, by texture, because the spike may not touch the
// shared prefabs, sprites or their import settings; a real rollout would put secondary textures on the sprites instead.
public sealed class LightingSpike : MonoBehaviour
{
    public enum Option { Before, LightsOnly, GeneratedMaps, AuthoredMaps }

    // The tower grows with its slices and the camera moves, so a light keeps its place next to what it belongs to.
    [Serializable] public struct Follow { public Transform light; public Transform target; public Vector2 offset; }
    [Serializable] public struct Swap { public Texture2D texture; public Material material; }

    [SerializeField] private Option option = Option.LightsOnly;
    [Tooltip("The day (barn, dawn) goes back to full white light.")]
    [SerializeField] private NightFlow flow;
    [SerializeField] private Light2D global;
    [SerializeField] private Color nightColour = new Color(0.40f, 0.45f, 0.72f);
    [SerializeField] private float nightIntensity = 0.85f;
    [Tooltip("B and C: less flat light, so the light from the side (the relief) shows.")]
    [SerializeField] private float nightIntensityWithMaps = 0.5f;
    [Tooltip("Lights for A: sprites without normal maps.")]
    [SerializeField] private GameObject flatRig;
    [Tooltip("The same lights for B and C, reading normal maps.")]
    [SerializeField] private GameObject normalRig;
    [Tooltip("C only: the moon's rim on the hero sprites (Additive with Mask).")]
    [SerializeField] private GameObject rimRig;
    [SerializeField] private Follow[] follow = Array.Empty<Follow>();
    [SerializeField] private Material litDefault;
    [SerializeField] private Material unlit;
    [Tooltip("C: hero-layer sprites with no authored mask, so the rim light skips them (a missing mask counts as white).")]
    [SerializeField] private Material litNoRim;
    [SerializeField] private Swap[] generated = Array.Empty<Swap>();
    [SerializeField] private Swap[] authored = Array.Empty<Swap>();
    [Tooltip("Sprites that are light themselves: drawn unlit in A, B and C. Matched by the start of the sprite's name.")]
    [SerializeField] private string[] glowSprites = Array.Empty<string>();
    [SerializeField] private string[] glowSpritesAuthored = Array.Empty<string>();

    private readonly Dictionary<Texture, Material> _generated = new Dictionary<Texture, Material>();
    private readonly Dictionary<Texture, Material> _authored = new Dictionary<Texture, Material>();
    private readonly List<GameObject> _roots = new List<GameObject>();
    private readonly List<SpriteRenderer> _sprites = new List<SpriteRenderer>();
    private Light2D[] _lights;
    private float[] _full;

    public Option Current { get => option; set => option = value; }

    private void Awake()
    {
        foreach (var s in generated) if (s.texture) _generated[s.texture] = s.material;
        foreach (var s in authored) if (s.texture) _authored[s.texture] = s.material;
        var all = new List<Light2D>();
        foreach (var rig in new[] { flatRig, normalRig, rimRig }) all.AddRange(rig.GetComponentsInChildren<Light2D>(true));
        _lights = all.ToArray();
        _full = Array.ConvertAll(_lights, l => l.intensity);
    }

    private void LateUpdate()
    {
        bool on = option != Option.Before;
        float day = on && flow != null ? flow.Daylight : 1f;
        global.color = Color.Lerp(nightColour, Color.white, day);
        global.intensity = Mathf.Lerp(option == Option.LightsOnly ? nightIntensity : nightIntensityWithMaps, 1f, day);
        flatRig.SetActive(option == Option.LightsOnly);
        normalRig.SetActive(option == Option.GeneratedMaps || option == Option.AuthoredMaps);
        rimRig.SetActive(option == Option.AuthoredMaps);
        for (int i = 0; i < _lights.Length; i++) _lights[i].intensity = _full[i] * (1f - day);

        foreach (var f in follow)
            if (f.light && f.target) f.light.position = new Vector3(f.target.position.x + f.offset.x, f.target.position.y + f.offset.y, 0f);

        // Robots and stones come and go all night, so every frame checks every sprite. Fine for a spike, not for the game.
        gameObject.scene.GetRootGameObjects(_roots);
        foreach (var root in _roots)
        {
            root.GetComponentsInChildren(true, _sprites);
            foreach (var r in _sprites) Apply(r);
        }
    }

    private void Apply(SpriteRenderer r)
    {
        if (r.sprite == null) return;
        var current = r.sharedMaterial;
        if (current != litDefault && current != unlit && current != litNoRim && !IsOurs(current)) return;   // not a plain lit sprite
        var want = MaterialFor(r);
        if (current != want) r.sharedMaterial = want;
    }

    private bool IsOurs(Material m) => m != null && (_generated.ContainsValue(m) || _authored.ContainsValue(m));

    private Material MaterialFor(SpriteRenderer r)
    {
        if (option == Option.Before) return litDefault;
        string name = r.sprite.name;
        if (StartsWithAny(name, glowSprites)) return unlit;
        if (option == Option.LightsOnly) return litDefault;
        if (option == Option.AuthoredMaps)
        {
            if (StartsWithAny(name, glowSpritesAuthored)) return unlit;
            if (_authored.TryGetValue(r.sprite.texture, out var hero)) return hero;
            bool rimLayer = r.sortingLayerName == "Pig" || r.sortingLayerName == "Wolf";
            return rimLayer ? litNoRim : litDefault;
        }
        return _generated.TryGetValue(r.sprite.texture, out var m) ? m : litDefault;
    }

    private static bool StartsWithAny(string name, string[] starts)
    {
        foreach (var s in starts) if (name.StartsWith(s, StringComparison.Ordinal)) return true;
        return false;
    }
}
