using Piglings.Definitions;
using Piglings.Meta;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The lessons as the player sees them (#190): one small wooden tag on the thing it is about (the same wood as the tags under a hand, TipsView makes
    /// it), and for a throw a ghost hand that drags from the pig to where it should go. LessonGuide says which lesson, where and until when; the ghost's
    /// line is TrajectoryView's, the same one the player gets. "Hold the moon" is hung by WayTags. It makes room for a tag under the hand.
    /// Words: UI Texts. Reads only.
    /// </summary>
    public sealed class LessonTags : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private LessonGuide lessons;
        [SerializeField] private TipsView tips;
        [SerializeField] private NightScoreboard board;
        [Tooltip("Its arrow stands past a tag that is over the lesson's thing.")]
        [SerializeField] private WorldTouch touch;
        [SerializeField] private NightFlow flow;
        [SerializeField] private Camera cam;

        [Header("The tag")]
        [SerializeField, Min(0.01f)] private float popSeconds = 0.4f;
        [SerializeField, Min(0.01f)] private float goSeconds = 0.2f;
        [Tooltip("How hard it swings as it comes out (degrees).")]
        [SerializeField, Range(0f, 30f)] private float swing = 5f;

        [Header("The ghost hand")]
        [Tooltip("Sprite-Unlit-Default, so the night's lights never dim it. Empty = the default.")]
        [SerializeField] private Material material;
        [Tooltip("Its height, as a share of the picture's.")]
        [SerializeField, Range(0.02f, 0.3f)] private float handHeight = 0.11f;
        [SerializeField, Range(0f, 1f)] private float handAlpha = 0.85f;
        [SerializeField] private Color skin = new Color(0.953f, 0.925f, 0.875f);
        [SerializeField] private Color ink = new Color(0.12f, 0.09f, 0.15f);
        [SerializeField] private string sortingLayer = "PopUp";
        [SerializeField] private int sortingOrder = 125;

        private WoodTag _tag;
        private string _lesson, _words;
        private float _letters, _gone = 1f, _top;
        private ShapeArt _art;
        private SpriteRenderer _hand;
        private float _pressed;

        private void OnDestroy() => _art?.Dispose();
        private void OnDisable()
        {
            _tag?.Show(false);
            _gone = 1f;
            _lesson = null;
            if (_hand != null) _hand.enabled = false;
            if (touch != null) touch.LessonTagTop = 0f;
        }

        // After the things it hangs on have moved.
        private void LateUpdate()
        {
            if (session == null || lessons == null || tips == null || cam == null || session.State == null) return;
            Tag();
            Hand();
        }

        private string WordsOf(string lesson)
        {
            var t = session.Texts;
            switch (lesson)
            {
                case Lessons.PullCord: return t.lessonCord;
                case Lessons.Throw: return t.lessonThrow;
                case Lessons.Points: return t.lessonPoints;
                case Lessons.Steals: return t.lessonSteals;
                case Lessons.ThrowPeg: return t.lessonPeg;
                case Lessons.SamePeg: return t.lessonSamePeg;
                case Lessons.Jumper: return t.lessonJumper;
                case Lessons.ToOak: return t.lessonApple;
                case Lessons.TakeBack: return t.lessonTakeBack;
                case Lessons.PlaceFloor: return flow != null && flow.State == FlowState.Tower ? t.lessonFloorDrag : t.lessonFloor;
                case Lessons.HangPeg: return t.lessonHangPeg;
                case Lessons.BombOnStraw: return t.lessonBomb;
                case Lessons.SwapPeg: return SwapWords(t.lessonSwap);
                default: return null;      // one without words here: an arrow, or somebody else's tag
            }
        }

        // Asked every frame: written again only when the number of places changes.
        private string SwapWords(string text)
        {
            if (_swap != null && _places == session.ShelfPlaces) return _swap;
            _places = session.ShelfPlaces;
            return _swap = UiText.Fill(text, ("count", _places.ToString()));
        }
        private string _swap;
        private int _places;

        // ---------- the tag ----------

        private void Tag()
        {
            string now = lessons.Showing;
            // The one before has to be gone first: never two at once.
            if (_gone >= 1f) _lesson = now;
            string words = _lesson != null && _lesson == now ? WordsOf(now) : null;
            bool on = !string.IsNullOrEmpty(words) && !tips.Out && TryPlace(now, out _);
            if (on)
            {
                TryPlace(now, out var thing);
                var picture = cam.pixelRect;
                float letters = lessons.Beside || now == Lessons.Points ? TipPlace.LetterSize(picture.width, Screen.dpi) : TipPlace.HangingLetters(picture.width, Screen.dpi);
                if (_tag == null) _tag = tips.NewTag("Lesson");
                _tag.Show(true);
                if (_words != words || _letters != letters)
                {
                    _words = words;
                    _letters = letters;
                    _tag.Write("", words, letters, TipPlace.MostWide(picture.width, letters));
                }
                var place = PlaceFor(now, thing, picture, letters);
                on = place.Clear;
                if (on)
                {
                    _tag.Lay(place);
                    _top = place.Box.Top;
                    if (_gone >= 1f) _tag.Start(swing);
                }
            }
            if (touch != null) touch.LessonTagTop = on && lessons.Above ? cam.ScreenToWorldPoint(new Vector3(0f, _top + _letters * 0.6f, 0f)).y : 0f;
            if (_tag == null) return;
            _gone = on ? 0f : Mathf.MoveTowards(_gone, 1f, Time.unscaledDeltaTime / goSeconds);
            if (_gone >= 1f) { _tag.Show(false); return; }
            _tag.Step(Time.unscaledDeltaTime, popSeconds, _gone);
        }

        private TipPlace PlaceFor(string lesson, Rect thing, Rect picture, float letters)
        {
            TipBox frame = TipPoint.Box(picture), box = TipPoint.Box(thing);
            // Beside it there is no hand to keep clear of, so its own middle stands for one.
            return lessons.Beside || lesson == Lessons.Points
                ? TipPlace.For(frame, box, thing.center.x, thing.center.y, false, true, _tag.Size.x, _tag.Size.y, letters)
                : TipPlace.Hang(frame, box, lessons.Above, _tag.Size.x, _tag.Size.y, letters);
        }

        // On the screen (pixels).
        private bool TryPlace(string lesson, out Rect thing)
        {
            var point = new TipPoint(cam, Vector2.zero, false);
            thing = default;
            if (lesson == Lessons.Points)
            {
                // The rung of the hour that is played: where its points are counted down.
                int hour = session.State.Hour;
                if (board == null || !board.Reads || hour < 1 || hour > board.Hours) return false;
                thing = point.Of(board.RungOf(hour));
                return thing.width > 0f;
            }
            if (!lessons.HasPlace) return false;
            thing = point.Of(lessons.Place);
            return true;
        }

        // ---------- the ghost hand ----------

        private void Hand()
        {
            float seen = lessons.GhostSeen;
            if (seen <= 0f) { if (_hand != null) _hand.enabled = false; return; }
            if (_hand == null)
            {
                _art = new ShapeArt();
                var go = new GameObject("Ghost hand");
                go.transform.SetParent(transform, worldPositionStays: false);
                _hand = go.AddComponent<SpriteRenderer>();
                if (material != null) _hand.sharedMaterial = material;
                _hand.sprite = _art.MakeColour(192, PictureAt);
                _hand.sortingLayerID = SortingLayer.NameToID(sortingLayer);
                _hand.sortingOrder = sortingOrder;
            }
            _hand.enabled = true;
            _pressed = Mathf.MoveTowards(_pressed, lessons.GhostDown ? 1f : 0f, Time.unscaledDeltaTime / 0.12f);
            // The sprite is one unit across; the finger's tip is the point it touches, and it comes nearer as it presses.
            float size = handHeight * cam.orthographicSize * 2f * (1.12f - 0.12f * _pressed);
            var tip = new Vector2(LessonShapes.TipX, LessonShapes.TipY) * (size * 0.5f);
            Vector2 at = lessons.GhostAt - tip;
            _hand.transform.position = new Vector3(at.x, at.y, 0f);
            _hand.transform.localScale = Vector3.one * size;
            _hand.color = new Color(1f, 1f, 1f, seen * handAlpha);
        }

        private Color PictureAt(float x, float y)
        {
            const float half = 96f;
            float d = LessonShapes.Hand(x, y);
            var c = Color.Lerp(ink, skin, ShapeArt.Edge(-d, half));
            c = Color.Lerp(c, ink, 0.55f * ShapeArt.Edge(0.022f - LessonShapes.Folds(x, y), half) * ShapeArt.Edge(-d, half));
            c.a = ShapeArt.Edge(0.075f - d, half);
            return c;
        }
    }
}
