using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Simulation;
using TMPro;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The words and the light on what lands on the roof after the night (#148, RoofNews): "+1 stone" over the pile, "+1 peg" over a peg type, with
    /// a few sparkles; and the ghosts of the next ones, which fill up as far as tonight brought them. Sizes go with the picture, so they read the
    /// same in the roof's close-up and in the night's frame. Reads only.
    /// </summary>
    public sealed class RoofNewsView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private RoofNews news;
        [SerializeField] private Camera cam;
        [SerializeField] private Sprite sparkle;       // fx_sparkle
        [Tooltip("Sprite-Unlit-Default. Empty = the default.")]
        [SerializeField] private Material material;

        [Header("The words")]
        [Tooltip("Their height, as a share of the picture's.")]
        [SerializeField, Range(0.01f, 0.2f)] private float wordHeight = 0.05f;
        [SerializeField, Min(0.1f)] private float wordSeconds = 1.8f;
        [Tooltip("The game font's outline: these words stand straight on the roof. Set by Piglings > UI > 3.")]
        [SerializeField] private Material wordMaterial;

        [Header("The next one, filling up")]
        [SerializeField, Range(0f, 1f)] private float emptyGhost = 0.15f;
        [SerializeField, Range(0f, 1f)] private float fullGhost = 0.85f;
        [SerializeField, Min(0.01f)] private float ghostSeconds = 0.6f;

        [Header("Sparkles")]
        [SerializeField, Min(0)] private int sparkles = 9;
        [SerializeField] private FxMotion sparkleMotion = new FxMotion { seconds = 0.6f, startScale = 0.5f, endScale = 0.1f, rise = 0.25f, spin = 120f };

        [Header("Sorting")]
        [SerializeField] private string sortingLayer = "PopUp";
        [SerializeField] private int sortingOrder = 50;

        private FxSprites _fx;
        private readonly List<(TextMeshPro text, Vector2 at, float born)> _words = new List<(TextMeshPro, Vector2, float)>();
        private readonly List<SpriteRenderer> _ghosts = new List<SpriteRenderer>();

        private void Awake() => _fx = new FxSprites(transform, material);
        private void OnEnable() { if (news != null) news.Landed += OnLanded; }
        private void OnDisable() { if (news != null) news.Landed -= OnLanded; }

        private void OnLanded(Vector2 at, int count, bool stones)
        {
            var texts = session.Texts;
            var text = new GameObject("Word").AddComponent<TextMeshPro>();
            text.transform.SetParent(transform, worldPositionStays: false);
            if (wordMaterial != null) text.fontSharedMaterial = wordMaterial;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.Center;
            text.sortingLayerID = SortingLayer.NameToID(sortingLayer);
            text.sortingOrder = sortingOrder + 5;
            string one = stones ? texts.roofStone : texts.roofPeg, many = stones ? texts.roofStones : texts.roofPegs;
            text.text = count == 1 ? one : UiText.Fill(many, ("count", Numbers.Thousands(count)));
            text.color = Color.clear;
            _words.Add((text, at, Time.time));
            for (int i = 0; i < sparkles && sparkle != null; i++)
                _fx.Spawn(sparkle, at + Random.insideUnitCircle * 0.3f, session.Visuals.Gold, sparkleMotion, SortingLayer.NameToID(sortingLayer), sortingOrder);
        }

        private void LateUpdate()
        {
            _fx.Update(Time.deltaTime);
            if (cam == null || news == null || flow == null) return;
            float tall = cam.orthographicSize * 2f, height = wordHeight * tall;
            for (int i = _words.Count - 1; i >= 0; i--)
            {
                var (text, at, born) = _words[i];
                float t = (Time.time - born) / wordSeconds;
                if (t >= 1f) { Destroy(text.gameObject); _words.RemoveAt(i); continue; }
                float up = 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 4f), 3f);
                text.fontSize = height * 10f;       // a world text's point is a tenth of a unit
                text.rectTransform.sizeDelta = new Vector2(height * 9f, height * 1.4f);
                text.transform.position = at + Vector2.up * (height * (0.6f + 0.9f * up));
                var gold = session.Visuals.Gold;
                text.color = new Color(gold.r, gold.g, gold.b, Mathf.Clamp01(t * 8f) * Mathf.Clamp01((1f - t) * 5f));
            }
            DrawGhosts();
        }

        private void DrawGhosts()
        {
            var ghosts = news.Ghosts;
            // Until the night is left, or the next stone is really there.
            bool shown = news.GhostSeconds >= 0f && flow.State != FlowState.Leaving;
            while (_ghosts.Count < ghosts.Count)
            {
                var like = ghosts[_ghosts.Count].Like;
                var go = new GameObject("The next one");
                go.transform.SetParent(transform, worldPositionStays: false);
                var sr = go.AddComponent<SpriteRenderer>();
                if (like != null)
                {
                    sr.sprite = like.sprite;
                    sr.sharedMaterial = like.sharedMaterial;
                    sr.sortingLayerID = like.sortingLayerID;
                    sr.sortingOrder = like.sortingOrder;
                    go.transform.localScale = like.transform.lossyScale;
                }
                go.transform.position = ghosts[_ghosts.Count].At;
                _ghosts.Add(sr);
            }
            for (int i = 0; i < _ghosts.Count; i++)
            {
                _ghosts[i].enabled = shown;
                float t = Mathf.Clamp01(news.GhostSeconds / ghostSeconds);
                float filled = Mathf.Lerp(ghosts[i].Before, ghosts[i].After, t * t * (3f - 2f * t));
                _ghosts[i].color = new Color(1f, 1f, 1f, Mathf.Lerp(emptyGhost, fullGhost, filled) * Mathf.Clamp01(news.GhostSeconds * 5f));
            }
        }
    }
}
