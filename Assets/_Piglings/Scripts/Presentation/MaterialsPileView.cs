using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The materials pile in the barn room's corner (M10.F): it says "click me" without words. Idle: a faint glow behind it
    /// (room_materials_glow, white, tinted). Hovered (BarnInteraction): it lifts, pops a little, the glow comes up full and
    /// sparkles rise off it; the camera leans in (BarnInteraction → CameraDirector). Reads only.
    ///
    /// Since #107 the same "click me" look serves every barn spot (the peg shelf, the stones, the pig): pick the Spot. The
    /// pile's glow is drawn art, made for its shape; the other spots make their own from their own outline (Own Outline,
    /// RimGlow) with the same rim, measured on the pile's. A thing that moves on its own (the pig breathes) gets one glow per
    /// step of its loop, made as each step first comes round, so the rim stays even through the whole breath.
    /// When its picker's choice is made, the thing answers: a hop and a burst of sparkles (Visuals ▸ Picking).
    /// Runs after the other views: the peg drum is only drawn in its first LateUpdate, and its glow is made from what's drawn.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class MaterialsPileView : MonoBehaviour
    {
        [SerializeField] private BarnInteraction interaction;
        [Tooltip("Which barn spot this is the look of (#107). The materials pile = Materials, as before.")]
        [SerializeField] private BarnSpot spot = BarnSpot.Materials;
        [Tooltip("What lifts and pops: the pile's sprite (room_materials, pivot Bottom).")]
        [SerializeField] private Transform pile;
        [Tooltip("The glow behind it (room_materials_glow): its alpha is driven here.")]
        [SerializeField] private SpriteRenderer glow;
        [SerializeField] private Color glowColour = new Color(1f, 0.85f, 0.45f, 1f);
        [SerializeField, Range(0f, 1f)] private float idleGlow = 0.25f;
        [SerializeField, Range(0f, 1f)] private float hoverGlow = 1f;
        [Tooltip("How far it lifts on hover (world units) and how much bigger it gets (0.04 = 4%).")]
        [SerializeField] private float lift = 0.04f;
        [SerializeField, Range(0f, 0.3f)] private float pop = 0.04f;
        [Tooltip("Seconds to ease in and out of the hover look.")]
        [SerializeField, Min(0.01f)] private float easeSeconds = 0.12f;

        [Header("A glow from its own outline (the spots without drawn glow art)")]
        [Tooltip("On: the Glow's sprite is made at play from what the thing looks like, and follows it. Off: the Glow's own art.")]
        [SerializeField] private bool ownOutline;
        [Tooltip("Draws the silhouette (Sprites/Default; the barn hub menu step sets it).")]
        [SerializeField] private Shader silhouetteShader;
        [Tooltip("Where the fade starts, from the outline (world units; negative = a little inside it), and where the glow is " +
                 "gone. The defaults are the materials pile's own rim.")]
        [SerializeField] private float rimSolid = -0.016f;
        [SerializeField, Min(0.001f)] private float rimReach = 0.07f;
        [Tooltip("The glow picture's detail. It's all soft: 160 is plenty.")]
        [SerializeField, Range(32f, 400f)] private float rimPixelsPerUnit = 160f;
        [Tooltip("The thing's Animator, if it moves on its own (the pig). Empty = one glow, made once.")]
        [SerializeField] private Animator animated;
        [Tooltip("How many glows one loop of the animation gets.")]
        [SerializeField, Range(1, 24)] private int loopSteps = 10;

        [Header("When its picker's choice is made")]
        [Tooltip("The spot's picker. Empty = no answer.")]
        [SerializeField] private BarnPicker picker;
        [SerializeField] private NightSession session;
        [Tooltip("Its hop × Visuals ▸ Picking ▸ Hop Height. 0 = it stays (the pegboard: its pegs hop instead).")]
        [SerializeField, Min(0f)] private float hop = 1f;

        [Header("The pig's answer (spot Pig): two jumps, arms up")]
        [Tooltip("The first jump (world units; the second is a bit over half of it) and how long it all takes.")]
        [SerializeField, Min(0f)] private float cheerHeight = 0.24f;
        [SerializeField, Min(0.1f)] private float cheerSeconds = 1.1f;
        [Tooltip("How far he squashes before a jump and stretches in it (0.12 = 12%).")]
        [SerializeField, Range(0f, 0.4f)] private float cheerSquash = 0.12f;
        [Tooltip("How far the arms swing up (degrees).")]
        [SerializeField, Range(0f, 180f)] private float cheerArms = 125f;

        [Header("Sparkles while hovered")]
        [SerializeField] private Sprite sparkle;   // fx_sparkle
        [SerializeField, Min(0f)] private float sparklesPerSecond = 6f;
        [SerializeField] private FxMotion sparkleMotion = new FxMotion { seconds = 0.6f, startScale = 0.25f, endScale = 0.1f, rise = 0.25f, spin = 90f };

        private Vector3 _restPosition, _restScale;
        private Transform _armRight, _armLeft;      // the pig's (null on the other spots): his idle doesn't move them, so their rest is fixed
        private Quaternion _armRightRest, _armLeftRest;
        private float _hover, _hoverVelocity, _sparkleDue, _calling = 1f;
        private float _pickedAt = float.NegativeInfinity;   // unscaled time of the last choice
        private float _calledAt = float.NegativeInfinity;   // a press hit nothing: "touch me" (#148)

        [Tooltip("The effects' material: Sprite-Unlit-Default, so the night lighting (#92) never dims them. Empty = the default (lit).")]
        [SerializeField] private Material fxMaterial;

        private FxSprites _fx;
        private RimGlow _rim;
        private Sprite[] _rims;    // one per step of the loop (one in all for a still thing); null = not made yet
        private int _loop;         // the Animator state the steps belong to (0 = not seen yet)

        private void Awake() => _fx = new FxSprites(transform, fxMaterial);

        private void Start()
        {
            if (pile == null) return;
            _restPosition = pile.localPosition;
            _restScale = pile.localScale;
            if (spot == BarnSpot.Pig)
                foreach (var part in pile.GetComponentsInChildren<Transform>(true))
                {
                    if (part.name == "arm_R_upper_1") { _armRight = part; _armRightRest = part.localRotation; }
                    else if (part.name == "arm_L_upper_1") { _armLeft = part; _armLeftRest = part.localRotation; }
                }
            if (!ownOutline || glow == null) return;
            if (silhouetteShader == null)
            {
                Debug.LogWarning($"MaterialsPileView ({spot}): Own Outline is on but Silhouette Shader is empty — no glow. Run " +
                                 "Piglings ▸ Barn ▸ Add barn hub pickers to open scene.", this);
                return;
            }
            _rim = new RimGlow(silhouetteShader);
            _rims = new Sprite[animated != null ? loopSteps : 1];
        }

        private void OnEnable()
        {
            if (picker != null) picker.Picked += OnPicked;
            if (interaction == null) return;
            interaction.Touched += OnTouched;
            interaction.EmptyTouched += OnEmptyTouched;
        }

        private void OnDisable()
        {
            if (picker != null) picker.Picked -= OnPicked;
            if (interaction == null) return;
            interaction.Touched -= OnTouched;
            interaction.EmptyTouched -= OnEmptyTouched;
        }

        // The pig opens nothing yet (his own menu is still being designed): he cheers. The others answer by opening.
        private void OnTouched(BarnSpot touched) { if (touched == spot && spot == BarnSpot.Pig) OnPicked(0); }
        private void OnEmptyTouched() => _calledAt = Time.time;

        private void OnDestroy()
        {
            if (_rims != null) foreach (var rim in _rims) RimGlow.Release(rim);
            _rim?.Dispose();
        }

        private void OnPicked(int entry)
        {
            _pickedAt = Time.unscaledTime;
            if (session == null) return;
            for (int i = 0; i < session.Visuals.Picking.sparkles; i++) Sparkle();
        }

        private void LateUpdate()
        {
            bool hovered = interaction != null && interaction.Hovered == spot;
            _hover = Mathf.SmoothDamp(_hover, hovered ? 1f : 0f, ref _hoverVelocity, easeSeconds);

            float size = 1f + pop * _hover;
            if (pile != null)
            {
                float hopped = session != null ? session.Visuals.Picking.HopAt(Time.unscaledTime - _pickedAt) * hop : 0f;
                float squash = 0f;
                if (spot == BarnSpot.Pig) Cheer(Time.unscaledTime - _pickedAt, out hopped, out squash);
                pile.localPosition = _restPosition + Vector3.up * (lift * _hover + hopped);
                pile.localScale = Vector3.Scale(_restScale * size, new Vector3(1f - squash * 0.7f, 1f + squash, 1f));
            }
            if (_rims != null) FollowOutline(size);
            if (glow != null)
            {
                var c = glowColour;
                // Nothing else can be clicked from a close-up or the night map, so nothing glows there.
                _calling = Mathf.MoveTowards(_calling, interaction == null || interaction.InRoom ? 1f : 0f, Time.deltaTime / 0.3f);
                float called = Mathf.Clamp01(1f - (Time.time - _calledAt) / 0.6f);
                c.a *= Mathf.Lerp(idleGlow, hoverGlow, Mathf.Max(_hover, called)) * _calling;
                glow.color = c;
            }

            if (hovered && sparklesPerSecond > 0f && Time.time >= _sparkleDue)
            {
                _sparkleDue = Time.time + 1f / sparklesPerSecond;
                Sparkle();
            }
            _fx.Update(Time.deltaTime);
        }

        // Down, a jump, down, a smaller jump, and still. Squash: below 0 = low and wide, above = long and thin.
        private void Cheer(float since, out float height, out float squash)
        {
            float t = since / cheerSeconds;
            bool on = t >= 0f && t < 1f;
            height = squash = 0f;
            if (on)
            {
                if (t < 0.14f) squash = -Mathf.Sin(t / 0.14f * Mathf.PI);
                else if (t < 0.5f) Jump((t - 0.14f) / 0.36f, 1f, ref height, ref squash);
                else if (t < 0.6f) squash = -Mathf.Sin((t - 0.5f) / 0.1f * Mathf.PI);
                else if (t < 0.88f) Jump((t - 0.6f) / 0.28f, 0.55f, ref height, ref squash);
                else squash = -0.4f * Mathf.Sin((t - 0.88f) / 0.12f * Mathf.PI);
                height *= cheerHeight;
                squash *= cheerSquash;
            }
            float up = on ? Mathf.SmoothStep(0f, 1f, t / 0.2f) * Mathf.SmoothStep(0f, 1f, (1f - t) / 0.15f) : 0f;
            // Before the first touch 'since' is infinite, and the sine of that is not a number.
            float wave = on ? up * (cheerArms + 12f * Mathf.Sin(since * 22f)) : 0f;
            if (_armRight != null) _armRight.localRotation = _armRightRest * Quaternion.Euler(0f, 0f, -wave);
            if (_armLeft != null) _armLeft.localRotation = _armLeftRest * Quaternion.Euler(0f, 0f, wave);
        }

        private static void Jump(float t, float share, ref float height, ref float squash)
        {
            height = share * 4f * t * (1f - t);
            squash = share * 0.6f * Mathf.Abs(1f - 2f * t);
        }

        // The glow for this step of the loop, made the first time the step comes round (LateUpdate: the Animator has posed the
        // thing, and what other views build at Start or in their own first LateUpdate — the rug's stones, the peg drum — is there).
        private void FollowOutline(float size)
        {
            int step = Step();
            if (step >= 0)
            {
                if (_rims[step] == null) _rims[step] = _rim.Make(pile, size, rimSolid, rimReach, rimPixelsPerUnit);
                if (_rims[step] == null)
                {
                    Debug.LogWarning($"MaterialsPileView ({spot}): nothing drawn under {pile.name}, so there's no outline to glow.", this);
                    glow.sprite = null;
                    foreach (var made in _rims) RimGlow.Release(made);
                    _rims = null;   // once, not every frame
                    return;
                }
                glow.sprite = _rims[step];
            }
            glow.transform.position = pile.position;
            glow.transform.localScale = Vector3.one * size;
        }

        // Where in its loop the thing is; -1 = in another animation: the last glow stays.
        private int Step()
        {
            if (animated == null) return 0;
            var state = animated.GetCurrentAnimatorStateInfo(0);
            if (_loop == 0) _loop = state.fullPathHash;
            if (state.fullPathHash != _loop) return -1;
            return Mathf.Min(_rims.Length - 1, Mathf.FloorToInt(Mathf.Repeat(state.normalizedTime, 1f) * _rims.Length));
        }

        private void Sparkle()
        {
            var source = glow != null ? glow : (pile != null ? pile.GetComponent<SpriteRenderer>() : null);
            if (sparkle == null || source == null || source.sprite == null) return;
            var b = source.bounds;
            var at = new Vector3(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.center.y + b.extents.y * 0.5f), b.center.z);
            _fx.Spawn(sparkle, at, glowColour, sparkleMotion, source.sortingLayerID, source.sortingOrder + 5);
        }
    }
}
