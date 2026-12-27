using Piglings.Definitions;
using Piglings.Simulation;
using TMPro;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The TIPS sign in the barn (#162): a tag on a nail that turns the little wooden tags on and off. Gold and lit = on, dull wood = off. Touched, it
    /// turns over and swings; under the hand it grows a little. BarnInteraction is the hand on it and NightSession keeps the choice; this
    /// only shows it.
    /// </summary>
    public sealed class TipsSignView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private BarnInteraction interaction;
        [SerializeField] private TipsDefinition definition;
        [Tooltip("The part that swings on the nail: what BarnInteraction ▸ Tips points at (the glow isn't in it: light isn't something to press).")]
        [SerializeField] private Transform swings;
        [SerializeField] private Sprite cord;        // tips_cord: the nail is at its top
        [SerializeField] private Sprite onSprite;    // tips_on
        [SerializeField] private Sprite offSprite;   // tips_off
        [SerializeField] private Sprite glow;        // tips_glow
        [Tooltip("Sprite-Unlit-Default. Empty = the default.")]
        [SerializeField] private Material material;

        [Header("World units, from the nail")]
        [SerializeField, Min(0.01f)] private float width = 0.35f;
        [Tooltip("How far under the nail the board's middle hangs.")]
        [SerializeField, Min(0f)] private float hangs = 0.187f;

        [Header("Moves")]
        [SerializeField, Min(0.01f)] private float turnSeconds = 0.28f;
        [SerializeField, Range(0f, 0.3f)] private float grows = 0.06f;
        [SerializeField, Min(0f)] private float push = 140f;

        [Header("Colours")]
        [SerializeField] private Color onInk = new Color(0.165f, 0.13f, 0.20f);
        [SerializeField] private Color offInk = new Color(1f, 0.965f, 0.90f);

        [Header("Sorting (as the drum: behind the pig and the arrow)")]
        [SerializeField] private string sortingLayer = "Default";
        [SerializeField] private int sortingOrder = 8;

        private Transform _face;
        private SpriteRenderer _board, _glow;
        private TextMeshPro _title, _state;
        private float _turn = 1f, _swing, _speed, _grown, _lit;
        private bool _shows;

        private void OnEnable() { if (interaction != null) interaction.Touched += OnTouched; }
        private void OnDisable() { if (interaction != null) interaction.Touched -= OnTouched; }
        private void OnTouched(BarnSpot spot) { if (spot == BarnSpot.Tips) { _turn = 0f; _speed += push; } }

        // Start, not Awake: the save is read in the session's Awake.
        private void Start()
        {
            if (session == null || definition == null || onSprite == null || swings == null) { Debug.LogWarning("TipsSignView: set Session, Definition, Swings and the sprites.", this); enabled = false; return; }
            float scale = width / onSprite.bounds.size.x;
            _glow = Put("Glow", glow, transform, 0);
            _glow.transform.localScale = Vector3.one * scale;
            Put("Cord", cord, swings, 1).transform.localScale = Vector3.one * scale;
            _face = Child("Face", swings);
            _face.localPosition = Vector3.down * hangs;
            _board = Put("Board", onSprite, _face, 2);
            _board.transform.localScale = Vector3.one * scale;
            float tall = onSprite.bounds.size.y * scale;
            _title = Word("Title", tall * 0.17f, tall * 0.40f);
            _state = Word("State", -tall * 0.21f, tall * 0.40f);
            _title.text = definition.signTitle;
            Dress(session.TipsOn);
            _lit = _shows ? 1f : 0f;
        }

        private void LateUpdate()
        {
            if (_face == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            if (_turn < 1f) _turn = Mathf.Min(1f, _turn + dt / turnSeconds);
            // Its other side comes as its edge is to us.
            if (_shows != session.TipsOn && _turn >= 0.5f) Dress(session.TipsOn);
            _speed = (_speed - _swing * 90f * dt) * Mathf.Exp(-3f * dt);
            _swing += _speed * dt;
            bool under = interaction != null && interaction.Hovered == BarnSpot.Tips;
            _grown = Mathf.Lerp(_grown, under ? 1f : 0f, 1f - Mathf.Exp(-dt / 0.06f));
            _lit = Mathf.MoveTowards(_lit, _shows ? 1f : 0f, dt / 0.2f);
            swings.localRotation = Quaternion.Euler(0f, 0f, _swing);
            swings.localScale = Vector3.one * (1f + grows * _grown);
            _face.localScale = new Vector3(_turn < 1f ? Mathf.Max(0.05f, Mathf.Abs(Mathf.Cos(_turn * Mathf.PI))) : 1f, 1f, 1f);
            _glow.transform.localPosition = Quaternion.Euler(0f, 0f, _swing) * Vector3.down * hangs;
            _glow.color = new Color(1f, 1f, 1f, _lit * (0.55f + 0.45f * _grown));
        }

        private void Dress(bool on)
        {
            _shows = on;
            _board.sprite = on ? onSprite : offSprite;
            _title.color = _state.color = on ? onInk : offInk;
            _state.text = on ? definition.signOn : definition.signOff;
        }

        private static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, worldPositionStays: false);
            return child;
        }

        private SpriteRenderer Put(string name, Sprite sprite, Transform parent, int order)
        {
            var look = Child(name, parent).gameObject.AddComponent<SpriteRenderer>();
            if (material != null) look.sharedMaterial = material;
            look.sprite = sprite;
            look.sortingLayerID = SortingLayer.NameToID(sortingLayer);
            look.sortingOrder = sortingOrder + order;
            return look;
        }

        // The game's font (TMP Settings, #127).
        private TextMeshPro Word(string name, float y, float height)
        {
            var text = Child(name, _face).gameObject.AddComponent<TextMeshPro>();
            text.transform.localPosition = new Vector3(0f, y, 0f);
            text.rectTransform.sizeDelta = new Vector2(width * 0.84f, height);
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.1f;
            text.fontSizeMax = height * 10f;       // a world text's point is a tenth of a unit
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.Center;
            text.sortingLayerID = SortingLayer.NameToID(sortingLayer);
            text.sortingOrder = sortingOrder + 3;
            return text;
        }
    }
}
