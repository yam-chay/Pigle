using Piglings.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Piglings.Presentation
{
    /// <summary>
    /// What the dawn opened (#148): it flies out of the ladder's dawn rung, where it waited all night, to the middle of the picture, with rays behind
    /// it, its name and a NEW tag. One after the other if there are more. NightFlow (WhatOpened) says when; a touch skips it. Reads only.
    /// </summary>
    public sealed class DawnGiftView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private CanvasGroup group;
        [Tooltip("Its picture on the ladder: it flies from there.")]
        [SerializeField] private RectTransform from;
        [Tooltip("Its picture is made in code (a burst of rays).")]
        [SerializeField] private Image rays;
        [SerializeField] private Image picture;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private RectTransform badge;
        [SerializeField] private TMP_Text badgeText;

        [Header("Moves")]
        [SerializeField, Min(0.01f)] private float flySeconds = 0.55f;
        [Tooltip("How high it arcs on its way (canvas units).")]
        [SerializeField] private float arc = 160f;
        [SerializeField] private float raysDegreesPerSecond = 16f;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.3f;

        private ShapeArt _art;
        private int _shown = -1;
        private Vector2 _middle;

        private void Awake()
        {
            _art = new ShapeArt();
            if (rays != null) rays.sprite = _art.Make(256, RayAt);
            if (picture != null) _middle = picture.rectTransform.anchoredPosition;
            if (group != null) group.alpha = 0f;
        }

        private void OnDestroy() => _art?.Dispose();

        private void LateUpdate()
        {
            if (flow == null || group == null || picture == null) return;
            bool on = flow.State == FlowState.WhatOpened && flow.Opened.Count > 0;
            // It fades with its last picture still up.
            if (!on) { group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.deltaTime / fadeSeconds); return; }

            int index = Mathf.Min(flow.Opened.Count - 1, Mathf.FloorToInt(flow.StateSeconds / flow.OpenedSeconds));
            float t = flow.StateSeconds - index * flow.OpenedSeconds;
            if (index != _shown) Say(index);
            group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.deltaTime / fadeSeconds);

            float fly = Mathf.Clamp01(t / flySeconds), eased = fly * fly * (3f - 2f * fly), after = Mathf.Clamp01((t - flySeconds) / 0.25f);
            var rect = picture.rectTransform;
            Vector2 start = from != null ? (Vector2)rect.parent.InverseTransformPoint(from.TransformPoint(from.rect.center)) : _middle;
            rect.anchoredPosition = Vector2.Lerp(start, _middle, eased) + Vector2.up * (arc * Mathf.Sin(eased * Mathf.PI));
            float small = from != null ? from.rect.width / Mathf.Max(1f, rect.rect.width) : 0.3f;
            rect.localScale = Vector3.one * (Mathf.Lerp(small, 1f, eased) + 0.18f * Mathf.Sin(after * Mathf.PI));
            if (rays != null)
            {
                rays.rectTransform.anchoredPosition = _middle;
                rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * raysDegreesPerSecond);
                rays.rectTransform.localScale = Vector3.one * Mathf.Max(0.01f, after);
            }
            if (nameText != null) nameText.alpha = after;
            if (badge != null) badge.localScale = Vector3.one * (Mathf.Clamp01((t - flySeconds - 0.15f) / 0.15f) * (1f + 0.25f * (1f - Mathf.Clamp01((t - flySeconds - 0.3f) / 0.2f))));
        }

        private void Say(int index)
        {
            _shown = index;
            var gift = flow.Opened[index];
            picture.sprite = gift.Picture;
            // A big moment is all capitals (UiWording).
            if (nameText != null) nameText.text = string.IsNullOrEmpty(gift.Name) ? session.Texts.openedWall : gift.Name.ToUpperInvariant();
            if (badgeText != null) badgeText.text = session.Texts.openedNew;
        }

        // Ten broad rays, gone at the picture's edge.
        private static float RayAt(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return Mathf.Clamp01(Mathf.Cos(Mathf.Atan2(y, x) * 10f) * 4f) * Mathf.Clamp01((1f - r) * 2.2f) * 0.8f;
        }
    }
}
