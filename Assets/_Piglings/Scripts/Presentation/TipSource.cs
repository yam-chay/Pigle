using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>One thing with a tag (#162): which words, and where it is on the screen now.</summary>
    public struct TipSpot
    {
        /// <summary>The words in Definitions/Tips.asset.</summary>
        public string Id;
        /// <summary>Tells apart things with the same words (which star, which wolfbot).</summary>
        public int Nth;
        /// <summary>Screen pixels: TipPoint.Of makes it.</summary>
        public Rect Area;
        /// <summary>A row among rows: the tag tries its sides first.</summary>
        public bool Row;
        /// <summary>A held finger means something else here (it starts the night, it aims), so no tag for it.</summary>
        public bool MouseOnly;
        /// <summary>What {night}, {hour}, {mult} and {name} say.</summary>
        public int Night, Hour;
        public float Mult;
        public string Name;
        /// <summary>Words of its own (the oak's abilities have theirs in Oak.asset). Then Id only has to be different for each.</summary>
        public string Title, Line;
    }

    /// <summary>Where the hand is, and how to say where a thing is.</summary>
    public readonly struct TipPoint
    {
        public readonly Vector2 Screen, World;
        public readonly bool Finger;
        private readonly Camera _cam;

        public TipPoint(Camera cam, Vector2 screen, bool finger) { _cam = cam; Screen = screen; World = cam.ScreenToWorldPoint(screen); Finger = finger; }

        /// <summary>A thing in the world, as it is on the screen.</summary>
        public Rect Of(Bounds world)
        {
            Vector2 a = _cam.WorldToScreenPoint(world.min), b = _cam.WorldToScreenPoint(world.max);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        /// <summary>The same rectangle for TipPlace.</summary>
        public static TipBox Box(Rect r) => new TipBox(r.x, r.y, r.width, r.height);

        public Rect Of(Vector2 middle, float radius) => Of(new Bounds(middle, Vector3.one * (radius * 2f)));

        /// <summary>A thing on a canvas.</summary>
        public Rect Of(RectTransform ui)
        {
            var canvas = ui.GetComponentInParent<Canvas>();
            canvas = canvas != null ? canvas.rootCanvas : null;
            var eye = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var rect = ui.rect;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(eye, ui.TransformPoint(rect.min)), b = RectTransformUtility.WorldToScreenPoint(eye, ui.TransformPoint(rect.max));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        public bool On(Bounds world, float reach = 0f) =>
            World.x >= world.min.x - reach && World.x <= world.max.x + reach && World.y >= world.min.y - reach && World.y <= world.max.y + reach;
        public bool On(RectTransform ui, out Rect area)
        {
            area = ui != null && ui.gameObject.activeInHierarchy ? Of(ui) : default;
            return area.width > 0f && area.Contains(Screen);
        }
    }

    /// <summary>
    /// A place whose things have tags (#162). A new screen makes one of these: answer TryTip with what is under the hand, put its words in
    /// Tips.asset (or in the spot itself), and set Tips in the Inspector. Asked every frame while a hand may rest, in no fixed order, so a place answers
    /// only while it is the one the player looks at. For one thing that never changes there is TipArea, with no code at all.
    /// </summary>
    public abstract class TipSource : MonoBehaviour
    {
        [Tooltip("The scene's TipsView.")]
        [SerializeField] private TipsView tips;

        protected virtual void OnEnable() { if (tips != null) tips.Add(this); }
        protected virtual void OnDisable() { if (tips != null) tips.Remove(this); }

        /// <summary>What is under the hand, the front one first. False = nothing of this place.</summary>
        public abstract bool TryTip(in TipPoint hand, out TipSpot spot);
    }
}
