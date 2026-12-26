using System.Collections.Generic;
using Piglings.Events;
using Piglings.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace Piglings.Presentation
{
    /// <summary>
    /// The new hour's gifts on their way (#139): as the hour turns, its stones and its pegs fly from the ladder to the pile and the shelf, and
    /// a sparkle shows where each lands. So the player sees that the hour gave them. The real stones are the pile's own (StonePile), and each is
    /// there only once its picture has landed (StonePile.Arrival, #148). These are pictures on the board's canvas, over everything. Reads only.
    /// </summary>
    public sealed class HourGifts : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [Tooltip("The game's camera: it says where the pile and the shelf are in the picture.")]
        [SerializeField] private Camera cam;
        [SerializeField] private StonePile pile;
        [SerializeField] private PegShelf shelf;
        [Tooltip("The board's own gift pictures: a flight starts there and looks like them.")]
        [SerializeField] private Image stone;
        [SerializeField] private Image peg;
        [SerializeField] private Sprite sparkle;

        [Header("The flight")]
        [SerializeField, Min(0.05f)] private float seconds = 0.6f;
        [Tooltip("Between one and the next.")]
        [SerializeField, Min(0f)] private float apart = 0.07f;
        [Tooltip("How high they arc (canvas units).")]
        [SerializeField] private float arc = 110f;
        [Tooltip("At most this many stones fly, however many the hour gives.")]
        [SerializeField, Min(1)] private int mostStones = 6;
        [SerializeField, Min(0.01f)] private float sparkleSeconds = 0.3f;
        [SerializeField, Min(1f)] private float sparkleSize = 70f;

        private sealed class Flight
        {
            public Image Image;
            public Vector2 From;
            public bool Peg;
            public float Age;       // below 0 = its turn hasn't come
            public bool Landed;
        }

        private readonly List<Flight> _flights = new List<Flight>();

        // Start, not Awake: the session's bus is made in its Awake.
        private void Start()
        {
            session.Bus.Subscribe<HourReached>(OnHour);
            if (pile != null) pile.Arrival = Arrival;
        }

        private void OnDestroy()
        {
            session?.Bus?.Unsubscribe<HourReached>(OnHour);
            if (pile != null && pile.Arrival == Arrival) pile.Arrival = null;
        }

        // When the n-th new stone lands. More stones than pictures: the rest come down with the last one.
        private float Arrival(int stoneIndex) => stone != null && stone.sprite != null && isActiveAndEnabled ? seconds + Mathf.Min(stoneIndex, mostStones - 1) * apart : 0f;

        // The round starts here: the refill lands on the pile in the same moment.
        private void OnHour(HourReached e)
        {
            int stones = Mathf.Min(session.StonesPerHour, mostStones);
            for (int i = 0; i < stones; i++) Send(stone, false, i * apart);
            for (int i = 0; i < session.PegsPerHour; i++) Send(peg, true, (stones + i) * apart);
        }

        private void Send(Image like, bool isPeg, float wait)
        {
            if (like == null || like.sprite == null) return;
            var go = new GameObject("Gift", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var image = go.GetComponent<Image>();
            image.sprite = like.sprite;
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.enabled = false;
            image.rectTransform.sizeDelta = like.rectTransform.rect.size;
            Vector2 from = transform.InverseTransformPoint(like.rectTransform.TransformPoint(like.rectTransform.rect.center));
            _flights.Add(new Flight { Image = image, From = from, Peg = isPeg, Age = -wait });
        }

        private void LateUpdate()
        {
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                var f = _flights[i];
                f.Age += Time.deltaTime;
                if (f.Age < 0f) continue;
                f.Image.enabled = true;
                var to = InPicture(f.Peg ? ShelfPlace() : PilePlace());
                var rect = f.Image.rectTransform;
                if (f.Age < seconds)
                {
                    float t = f.Age / seconds, eased = t * t * (3f - 2f * t);
                    rect.anchoredPosition = Vector2.Lerp(f.From, to, eased) + Vector2.up * (arc * Mathf.Sin(eased * Mathf.PI));
                    continue;
                }
                float s = (f.Age - seconds) / sparkleSeconds;
                if (s >= 1f || sparkle == null) { Destroy(f.Image.gameObject); _flights.RemoveAt(i); continue; }
                if (!f.Landed)
                {
                    f.Landed = true;
                    f.Image.sprite = sparkle;
                    rect.sizeDelta = Vector2.one * sparkleSize;
                    rect.anchoredPosition = to;
                }
                rect.localScale = Vector3.one * (0.5f + 0.7f * s);
                f.Image.color = new Color(1f, 1f, 1f, 1f - s * s);
            }
        }

        private Vector3 PilePlace() => pile != null ? pile.NextPlace : cam.transform.position;

        private Vector3 ShelfPlace()
        {
            if (shelf == null) return cam.transform.position;
            foreach (var p in shelf.ShelfPegs) return p.transform.position;
            return shelf.HeldPeg != null ? shelf.HeldPeg.transform.position : shelf.transform.position;
        }

        // A world point on this object's canvas area, which is exactly the camera's picture (GameFrameRect).
        private Vector2 InPicture(Vector3 world)
        {
            Vector2 at = cam.WorldToViewportPoint(world);
            return Vector2.Scale(at - new Vector2(0.5f, 0.5f), ((RectTransform)transform).rect.size);
        }
    }
}
