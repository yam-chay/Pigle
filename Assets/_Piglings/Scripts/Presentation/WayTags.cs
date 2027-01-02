using Piglings.Meta;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The way on in a few words, for whoever hasn't been there (#181): "Hold the moon" under the night map's moon until the first night has started;
    /// after a loss "Try again" under the moon and "To the barn" over its doors, as soon as the camera stands. Small wooden tags like the ones a
    /// resting hand brings out (TipsView makes them), but nobody has to ask for these. Each is gone for good once the player has done the thing
    /// (NightSession.Learn, in the save) and makes room for a tag under the hand. They are lessons, not tips, so the TIPS sign doesn't hide them (#190). They are signs, not buttons: the moon and the barn are what's
    /// touched. WorldTouch is told how much room they take, so its arrow, which still comes when nobody touches anything, stands past them.
    /// Words: UI Texts. Reads only.
    /// </summary>
    public sealed class WayTags : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private NightMoon moon;
        [SerializeField] private WorldTouch touch;
        [SerializeField] private TipsView tips;
        [SerializeField] private Camera cam;
        [Tooltip("The lessons (#190): \"Hold the moon\" is one of them, and there is only ever one. Empty = it asks nobody.")]
        [SerializeField] private LessonGuide lessons;

        [Tooltip("The barn's open doors, that \"To the barn\" stands on: width and height (world units, from the barn's middle on the ground).")]
        [SerializeField] private Vector2 doors = new Vector2(1.7f, 2.5f);

        [Header("Moves")]
        [SerializeField, Min(0.01f)] private float popSeconds = 0.4f;
        [SerializeField, Min(0.01f)] private float goSeconds = 0.2f;
        [Tooltip("How hard it swings as it comes out (degrees).")]
        [SerializeField, Range(0f, 30f)] private float swing = 5f;

        private sealed class Way
        {
            public WoodTag Tag;
            public string Words;
            public float Letters, Gone = 1f;
            public TipPlace Place;
            public Rect Thing;
        }

        private readonly Way _hold = new Way(), _again = new Way(), _home = new Way();

        private void OnDisable()
        {
            foreach (var way in new[] { _hold, _again, _home }) { way.Tag?.Show(false); way.Gone = 1f; }
            if (touch != null) { touch.TagUnderMoon = Vector2.zero; touch.TagOverDoors = 0f; }
        }

        // After the moon has moved (NightMoon, HourStarsView: Update and their own reading).
        private void LateUpdate()
        {
            if (session == null || flow == null || moon == null || touch == null || tips == null || cam == null || session.State == null) return;
            bool on = !session.PanelOpen;
            bool hold = on && moon.Path != null && moon.Asks && !session.Knows(Ways.HoldMoon) && (lessons == null || lessons.Showing == Ways.HoldMoon);
            bool lost = on && flow.Lost && flow.State == FlowState.Summary && !flow.CameraMoving;
            bool again = lost && touch.NightMoon != null && !session.Knows(Ways.TryAgain), home = lost && session.Tower != null && !session.Knows(Ways.ToBarn);

            var point = new TipPoint(cam, Vector2.zero, false);
            if (hold) _hold.Thing = point.Of(moon.PointAt(moon.Position), moon.MoonRadius);
            if (again) { var m = touch.NightMoon(); _again.Thing = point.Of(new Vector2(m.x, m.y), m.z); }
            if (home) _home.Thing = point.Of(new Bounds(new Vector3(session.Tower.CentreX, doors.y / 2f, 0f), new Vector3(doors.x, doors.y, 0f)));

            Step(_hold, "Way: hold the moon", session.Texts.wayHoldMoon, hold, false);
            Step(_again, "Way: try again", session.Texts.buttonRetry, again, false);
            Step(_home, "Way: to the barn", session.Texts.buttonToBarn, home, true);

            touch.TagUnderMoon = hold ? Under(_hold) : again ? Under(_again) : Vector2.zero;
            touch.TagOverDoors = home && _home.Letters > 0f ? cam.ScreenToWorldPoint(new Vector3(0f, _home.Place.Box.Top + Air(_home), 0f)).y : 0f;
        }

        private void Step(Way way, string name, string words, bool on, bool above)
        {
            // Never two tags at once: the one under the hand was asked for.
            on &= !tips.Out && !string.IsNullOrEmpty(words);
            float dt = Time.unscaledDeltaTime;
            if (on)
            {
                var picture = cam.pixelRect;
                float letters = TipPlace.HangingLetters(picture.width, Screen.dpi);
                if (way.Tag == null) way.Tag = tips.NewTag(name);
                way.Tag.Show(true);
                if (way.Words != words || way.Letters != letters)
                {
                    way.Words = words;
                    way.Letters = letters;
                    way.Tag.Write("", words, letters, float.MaxValue);
                }
                var place = TipPlace.Hang(TipPoint.Box(picture), TipPoint.Box(way.Thing), above, way.Tag.Size.x, way.Tag.Size.y, letters);
                on = place.Clear;
                if (on)
                {
                    way.Place = place;
                    way.Tag.Lay(place);
                    if (way.Gone >= 1f) way.Tag.Start(swing);
                }
            }
            if (way.Tag == null) return;
            // The words come with the pop; only the going fades.
            way.Gone = on ? 0f : Mathf.MoveTowards(way.Gone, 1f, dt / goSeconds);
            if (way.Gone >= 1f) { way.Tag.Show(false); return; }
            way.Tag.Step(dt, popSeconds, way.Gone);
        }

        // Between the tag and the arrow, which hops toward it (pixels).
        private static float Air(Way way) => way.Letters * 0.6f;

        // Half its width, and how far under the moon's middle it reaches (world units).
        private Vector2 Under(Way way) => way.Letters <= 0f ? Vector2.zero
            : new Vector2(way.Place.Box.W / 2f, way.Thing.center.y - way.Place.Box.Y + Air(way)) * (cam.orthographicSize * 2f / cam.pixelRect.height);
    }
}
