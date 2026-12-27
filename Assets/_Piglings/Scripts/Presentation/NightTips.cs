using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The night's tags (#162): the hour board, the sky, the roof, the wall and who climbs it, the wolf's hill; and the heap after a dawn.
    /// TipHand has already made sure nothing flies or falls. On the wall a finger always aims, so only a mouse has tags there. Reads only.
    /// </summary>
    public sealed class NightTips : TipSource
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private NightScoreboard board;
        [SerializeField] private HourStarsView stars;
        [SerializeField] private WolfHillView hill;
        [SerializeField] private RobotSpawner spawner;
        [SerializeField] private StonePile pile;
        [SerializeField] private PegShelf shelf;
        [Tooltip("The pig on the roof: every sprite under it counts.")]
        [SerializeField] private Transform pig;
        [SerializeField] private DangerZone line;
        [SerializeField] private WolfHeapView heap;

        [Header("How near the hand must be (world units)")]
        [SerializeField, Min(0.05f)] private float wolfbotReach = 0.36f;
        [Tooltip("The one it already rests on climbs on: it stays under the hand a little longer.")]
        [SerializeField, Min(0.05f)] private float wolfbotStays = 0.55f;
        [SerializeField, Min(0.05f)] private float pegReach = 0.2f;
        [SerializeField, Min(0.02f)] private float lineReach = 0.12f;

        private RobotController _on;
        private Bounds _pig;
        private bool _hasPig;
        private float _pigReadAt = float.NegativeInfinity;

        public override bool TryTip(in TipPoint hand, out TipSpot spot)
        {
            spot = default;
            if (session == null || flow == null) return false;
            if (flow.State == FlowState.Home || flow.State == FlowState.Summary) return Heap(hand, ref spot);
            if (flow.State != FlowState.Night) return false;
            var tower = session.Tower;
            spot.MouseOnly = tower != null && Mathf.Abs(hand.World.x - tower.CentreX) < tower.Width.Wall / 2f + 0.6f && hand.World.y < tower.TopY;
            return Wolfbot(hand, ref spot) || Roof(hand, ref spot) || Wall(tower, hand, ref spot) || Board(hand, ref spot) || Sky(hand, ref spot) || Hill(hand, ref spot);
        }

        /// <summary>A kind's words, by its save id: the plain one is "wolfbot", the one with the dish "listener", the others by their names.</summary>
        private static string KindId(RobotDefinition kind)
        {
            string id = kind != null ? kind.Id : "";
            switch (id)
            {
                case "wolfbot_jumper": return "jumper";
                case "wolfbot_plungers": return "plungers";
                case "wolfbot_dish": return "listener";
                case "wolfbot_pathfinder": return "pathfinder";
                case "wolfbot_dodger": return "dodger";
                default: return "wolfbot";
            }
        }

        private bool Wolfbot(in TipPoint hand, ref TipSpot spot)
        {
            if (spawner == null) return false;
            bool still = _on != null && _on.CanLoseGrip && ((Vector2)_on.transform.position - hand.World).magnitude < wolfbotStays;
            if (!still) _on = spawner.ClimbingAt(hand.World, wolfbotReach);
            if (_on == null) return false;
            spot.Id = KindId(_on.Definition);
            spot.Nth = _on.Id.Value;
            spot.Area = hand.Of(_on.transform.position, 0.3f);
            return true;
        }

        private bool Roof(in TipPoint hand, ref TipSpot spot)
        {
            if (pile != null)
            {
                bool any = false;
                Bounds all = default;
                foreach (var stone in pile.Stones)
                {
                    if (stone == null) continue;
                    var one = new Bounds(stone.transform.position, Vector3.one * 0.24f);
                    if (any) all.Encapsulate(one); else { all = one; any = true; }
                }
                if (any && Is("nightPile", all, hand, ref spot)) return true;
            }
            if (shelf != null)
            {
                bool any = false;
                Bounds all = default;
                foreach (var peg in shelf.ShelfPegs)
                    if (any) all.Encapsulate(peg.bounds); else { all = peg.bounds; any = true; }
                if (any && Is("nightPegs", all, hand, ref spot)) return true;
            }
            // He stands still but for his arm: read now and then, not every frame.
            if (Time.unscaledTime > _pigReadAt + 1f)
            {
                _pigReadAt = Time.unscaledTime;
                _hasPig = BarnBounds.TryOf(pig, out _pig);
            }
            return _hasPig && Is("pig", _pig, hand, ref spot);
        }

        private bool Wall(TowerBuilder tower, in TipPoint hand, ref TipSpot spot)
        {
            if (tower == null || Mathf.Abs(hand.World.x - tower.CentreX) > tower.Width.Wall / 2f) return false;
            var pegs = session.Board;
            var sockets = session.State.Sockets;
            for (int i = 0; pegs != null && i < pegs.SocketCount; i++)
            {
                Vector2 at = pegs.Position(i);
                if ((at - hand.World).magnitude > pegReach) continue;
                // An empty hold is a plain peg: it scores like one.
                var peg = i < sockets.Length && !sockets[i].IsEmpty ? session.FindPeg(sockets[i].PegId) : null;
                spot.Id = peg != null ? BarnTips.PegId(peg.Effect) : "pegPlain";
                spot.Nth = i;
                spot.Area = hand.Of(at, pegReach);
                return true;
            }
            if (line != null && Is("line", new Bounds(new Vector3(tower.CentreX, line.LineY, 0f), new Vector3(tower.Width.Wall, lineReach * 2f, 0f)), hand, ref spot)) return true;
            return BarnTips.Wall(session, hand, ref spot);
        }

        private bool Board(in TipPoint hand, ref TipSpot spot)
        {
            if (board == null || !board.Reads) return false;
            int now = board.Clock.Hour;
            if (now < 1 || now > board.Hours) return false;
            var whole = hand.Of(board.RungOf(now));
            spot.Row = true;
            spot.Hour = now;
            spot.Mult = session.HourMultiplierAt(now);
            if (On(board.HourPlace, whole, hand, ref spot)) { spot.Id = "hour"; return true; }
            if (now < board.Hours && On(board.GiftsPlace, whole, hand, ref spot)) { spot.Id = "nextHour"; return true; }
            for (int i = 1; i <= board.Hours; i++)
            {
                if (!On(board.RungOf(i), whole, hand, ref spot)) continue;
                spot.Nth = i;
                spot.Hour = i;
                spot.Mult = session.HourMultiplierAt(i);
                spot.Id = i < now ? "passedHour" : i > now ? "laterHour" : now < board.Hours ? "toHour" : "toDawn";
                if (i == now) spot.Hour = i + 1;
                return true;
            }
            if (On(board.DawnGiftPlace, whole, hand, ref spot)) { spot.Id = "dawnGift"; return true; }
            if (On(board.DawnPlace, whole, hand, ref spot)) { spot.Id = "dawn"; return true; }
            if (On(board.BestLabelPlace, whole, hand, ref spot) || On(board.BestPlace, whole, hand, ref spot)) { spot.Id = "best"; return true; }
            spot.Row = false;
            return false;
        }

        // The tag stands beside the whole ladder, so it never covers another hour's numbers.
        private static bool On(RectTransform row, Rect whole, in TipPoint hand, ref TipSpot spot)
        {
            if (!hand.On(row, out var area)) return false;
            spot.Area = Rect.MinMaxRect(Mathf.Min(whole.xMin, area.xMin), area.yMin, Mathf.Max(whole.xMax, area.xMax), area.yMax);
            return true;
        }

        private bool Sky(in TipPoint hand, ref TipSpot spot)
        {
            if (stars == null || board == null || !board.Reads) return false;
            if (stars.TryMoon(out var moon, out float radius) && (moon - hand.World).magnitude < radius)
            {
                spot.Id = "moon";
                spot.Area = hand.Of(moon, radius);
                return true;
            }
            if (!stars.TryStar(hand.World, out var at, out radius, out int hour)) return false;
            spot.Id = "star";
            spot.Nth = spot.Hour = hour;
            spot.Area = hand.Of(at, radius);
            return true;
        }

        private bool Hill(in TipPoint hand, ref TipSpot spot)
        {
            if (hill == null) return false;
            if (hill.TryHanging(hand.World, out var kind, out var bot)) return Is(KindId(kind), bot, hand, ref spot);
            if (hill.TryWolf(out var wolf) && Is("wolf", wolf, hand, ref spot)) return true;
            return hill.TryTree(out var tree) && Is("tree", tree, hand, ref spot);
        }

        private bool Heap(in TipPoint hand, ref TipSpot spot)
        {
            spot.MouseOnly = true;      // a touch goes on to the next step
            return heap != null && heap.TryBounds(out var bounds) && Is("heap", bounds, hand, ref spot);
        }

        private static bool Is(string id, Bounds bounds, in TipPoint hand, ref TipSpot spot)
        {
            if (!hand.On(bounds)) return false;
            spot.Id = id;
            spot.Area = hand.Of(bounds);
            return true;
        }
    }
}
