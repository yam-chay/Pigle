using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The barn room's rug (M10.F, PROTOTYPE_V2.md §5): tonight's stones as a real pile — exactly as many as the night
    /// starts with, in the same hand-laid pyramid as the perch's pile (PileLayout.Loose, #147), at the stone's level and size — plus ONE stone set
    /// apart with a badge: the hourly refill (Refill Badges: +1, +2, +3, +4 — the evolutions raise it). Every stone shows the
    /// level's sprite. No text: the pile is the number. Built once, at Start. Reads only.
    /// Gravel (#159): one place is one throw, so a whole handful lies there, as in the stone choice (StoneHeap). The stone choice starts from
    /// this very pile: it asks Lay where every stone lies, and hides these while it draws its own.
    /// </summary>
    public sealed class RugStonesView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [Tooltip("Where the pile's bottom row is centred (on the rug). Stones are drawn under this object.")]
        [SerializeField] private Transform anchor;
        [Tooltip("Sorting for the stones (the badge goes one above).")]
        [SerializeField] private string sortingLayer = "Default";
        [SerializeField] private int sortingOrder = 10;

        [Header("Pile (multiples of a stone's diameter, so an evolved stone spreads it out)")]
        [Tooltip("The widest bottom row. Fewer stones get a shorter one, so they still look like a pile (PileLayout.BottomRow).")]
        [SerializeField, Min(1)] private int bottomRow = 6;
        [SerializeField, Min(0.1f)] private float spacing = 0.95f;
        [SerializeField, Min(0.1f)] private float rowHeight = 0.8f;
        [Tooltip("A stone's size on the rug × its size in play (1 = the same).")]
        [SerializeField, Min(0.1f)] private float stoneScale = 1f;

        [Header("The refill stone, set apart")]
        [Tooltip("Where it sits, from the anchor (world units).")]
        [SerializeField] private Vector2 apartOffset = new Vector2(0.6f, 0f);
        [Tooltip("The refill badge per refill amount: entry 0 = +1, entry 1 = +2… A refill past the list uses the last badge.")]
        [SerializeField] private Sprite[] refillBadges = new Sprite[0];
        [Tooltip("The badge's offset from the refill stone (world units) and its scale.")]
        [SerializeField] private Vector2 badgeOffset = new Vector2(0.06f, 0.06f);
        [SerializeField, Min(0.01f)] private float badgeScale = 1f;

        /// <summary>One stone on the rug: where (world), how wide, its turn (degrees, + = left) and which of the evolution's drawings.</summary>
        public readonly struct Laid
        {
            public readonly Vector2 At;
            public readonly float Diameter, Turn;
            public readonly int Variant;
            public Laid(Vector2 at, float diameter, float turn, int variant) { At = at; Diameter = diameter; Turn = turn; Variant = variant; }
        }

        private const float HandfulsAcross = 0.72f;      // a gravel pile's width, x a pile of stones at full spread (world units at Stone Scale 1)
        private readonly List<SpriteRenderer> _looks = new List<SpriteRenderer>();
        private int _refillFrom;     // the first of the looks that is the refill's

        /// <summary>The middle of the pile, on the ground (world).</summary>
        public Vector2 Ground => anchor != null ? anchor.position : transform.position;
        public float StoneScale => stoneScale;

        /// <summary>Where a pile of this kind lies on the rug, throw by throw, bottom row first.</summary>
        public List<Laid> Lay(ThrowableDefinition kind, int stones, int level)
        {
            var laid = new List<Laid>();
            float diameter = 2f * kind.RadiusAt(level) * stoneScale;
            int pieces = kind.StonesPerThrowAt(level);
            if (pieces == 1)
            {
                int row = PileLayout.BottomRow(stones, bottomRow);
                for (int i = 0; i < stones; i++)
                {
                    var spot = PileLayout.Loose(i, row, spacing, rowHeight, diameter);
                    laid.Add(new Laid(Ground + new Vector2(spot.X, spot.Y + diameter / 2f), diameter * spot.Size, spot.Turn, i));
                }
                return laid;
            }
            foreach (var place in StoneHeap.Places(stones, pieces, diameter, HandfulsAcross * stoneScale))
                for (int i = 0; i < pieces; i++)
                {
                    StoneHeap.InHand(pieces, i, out float x, out float up);
                    laid.Add(new Laid(Ground + new Vector2(place.X + x * diameter * 0.8f, place.Up + up * diameter * 0.8f), diameter,
                                      -(place.Turn + i * 1.3f) * Mathf.Rad2Deg, i));
                }
            return laid;
        }

        /// <summary>The stones set apart with their badge: what every hour gives back (world). For its tag (#162). False = none.</summary>
        public bool TryRefill(out Bounds bounds)
        {
            bounds = default;
            for (int i = _refillFrom; i < _looks.Count; i++)
                if (i == _refillFrom) bounds = _looks[i].bounds; else bounds.Encapsulate(_looks[i].bounds);
            return _refillFrom < _looks.Count;
        }

        /// <summary>The stone choice draws the pile itself meanwhile. Transparent, not switched off: the hit area and the camera use what is drawn here.</summary>
        public void Show(bool shown)
        {
            foreach (var look in _looks) if (look != null) look.color = shown ? Color.white : Color.clear;
        }

        private void Start()
        {
            if (anchor == null) { Debug.LogWarning("RugStonesView: set Anchor (where the pile sits on the rug).", this); return; }
            var throwable = session.Weapon;
            var stone = session.StoneAtStart;
            var sprite = throwable.SpriteFor(stone.Level);
            if (sprite == null) { Debug.LogWarning($"RugStonesView: {throwable.name} has no sprite for level {stone.Level}.", this); return; }

            float diameter = 2f * throwable.RadiusAt(stone.Level) * stoneScale;
            var pile = Lay(throwable, stone.Stones, stone.Level);
            for (int i = 0; i < pile.Count; i++)
                Place(throwable.SpriteFor(stone.Level, pile[i].Variant), pile[i].At, pile[i].Diameter, sortingOrder + i, "Stone", pile[i].Turn);

            var apart = anchor.position + (Vector3)apartOffset + new Vector3(0f, diameter / 2f, 0f);
            int pieces = throwable.StonesPerThrowAt(stone.Level);
            _refillFrom = _looks.Count;
            for (int i = 0; i < pieces; i++)
            {
                StoneHeap.InHand(pieces, i, out float x, out float up);
                Place(throwable.SpriteFor(stone.Level, i), apart + new Vector3(x, up + (pieces > 1 ? 0.35f : 0f), 0f) * (diameter * 0.8f), diameter, sortingOrder + i, "Refill stone",
                      i * -75f);
            }
            var badge = refillBadges.Length > 0 ? refillBadges[Mathf.Clamp(stone.Refill - 1, 0, refillBadges.Length - 1)] : null;
            if (stone.Refill > 0 && badge != null)
                PlaceScaled(badge, apart + (Vector3)badgeOffset, badgeScale, sortingOrder + pile.Count + 1, "Refill badge");
        }

        // A stone sprite exactly `diameter` wide in the world (like Throwable.ApplyLevel: the sprite matches the stone's size).
        private void Place(Sprite sprite, Vector3 position, float diameter, int order, string name, float turn = 0f)
        {
            float width = Mathf.Max(0.0001f, sprite.bounds.size.x);
            PlaceScaled(sprite, position, diameter / width, order, name, turn);
        }

        private void PlaceScaled(Sprite sprite, Vector3 position, float worldScale, int order, string name, float turn = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(anchor, worldPositionStays: false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, 0f, turn);
            float parent = Mathf.Max(0.0001f, Mathf.Abs(anchor.lossyScale.x));
            go.transform.localScale = Vector3.one * (worldScale / parent);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = order;
            _looks.Add(sr);
        }
    }
}
