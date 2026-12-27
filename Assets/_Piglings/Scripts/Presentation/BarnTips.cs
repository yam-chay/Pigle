using Piglings.Events;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>The barn room's tags (#162), and those of its two close-ups: the peg drum and the wall choice's hoist. Reads only.</summary>
    public sealed class BarnTips : TipSource
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private BarnInteraction interaction;
        [SerializeField] private PegDrum drum;
        [SerializeField] private NightSignBoard sign;
        [SerializeField] private RugStonesView rug;
        [SerializeField] private SliceHoist hoist;

        public override bool TryTip(in TipPoint hand, out TipSpot spot)
        {
            spot = default;
            if (session == null || flow == null) return false;
            switch (flow.State)
            {
                case FlowState.BarnRoom: return Room(hand, ref spot);
                case FlowState.PegPicker: return drum != null && drum.Open && drum.Held == null && Drum(hand, ref spot);
                case FlowState.Tower: return Walls(hand, ref spot);
                default: return false;
            }
        }

        private bool Room(in TipPoint hand, ref TipSpot spot)
        {
            if (Spot(BarnSpot.Tips, "tips", hand, ref spot)) return true;
            if (rug != null && rug.TryRefill(out var refill) && Is("refill", refill, hand, ref spot)) return true;
            if (sign != null && sign.TryPlaces(out var plank, out var stars, out _, out _))
            {
                spot.Night = sign.NightShown;
                if (Is("signStars", stars, hand, ref spot) || Is("sign", plank, hand, ref spot)) return true;
            }
            if (Spot(BarnSpot.Cord, "cord", hand, ref spot)) return true;
            if (Spot(BarnSpot.Pig, "pig", hand, ref spot)) return true;
            if (drum != null && Peg(hand, ref spot)) return true;
            // The order the room itself uses: the stones stand in front of the materials.
            return Spot(BarnSpot.Stones, "pile", hand, ref spot) || Spot(BarnSpot.Materials, "materials", hand, ref spot) || (drum != null && Wood(hand, "drum", ref spot));
        }

        private bool Drum(in TipPoint hand, ref TipSpot spot) => Peg(hand, ref spot) || Wood(hand, "drumRoll", ref spot);

        // The drum's own units go through its transform.
        private bool Wood(in TipPoint hand, string id, ref TipSpot spot)
        {
            var sizes = drum.Sizes;
            if (sizes == null) return false;
            if (Is(id, InWorld(sizes.DrumCentre, new Vector2(sizes.DrumWidth + 2f * sizes.CapWidth, 2f * sizes.DrumRadius)), hand, ref spot)) return true;
            int places = Mathf.Max(1, drum.Places);
            return Is("shelf", InWorld(sizes.ShelfCentre, new Vector2(places * sizes.ShelfGap, sizes.ShelfPegSize * 1.4f)), hand, ref spot);
        }

        private bool Peg(in TipPoint hand, ref TipSpot spot)
        {
            var sizes = drum.Sizes;
            if (sizes == null || drum.Layout == null) return false;
            foreach (var peg in drum.Pegs)
            {
                if (peg.Entry.Peg == null) continue;
                Vector2 at;
                float size;
                if (peg.State == DrumPegState.OnShelf) { at = drum.PlaceAt(peg.Place); size = sizes.ShelfPegSize; }
                else if (peg.State == DrumPegState.OnDrum)
                {
                    at = drum.HomeOf(peg, out float facing);
                    size = drum.Layout.PegSize;
                    if (facing < 0.5f) continue;       // round the back, or edge on
                }
                else continue;
                spot.Nth = peg.Index;
                spot.Night = peg.Entry.UnlockNight;
                if (Is(peg.Entry.Owned ? PegId(peg.Entry.Peg.Effect) : "pegLocked", InWorld(at, Vector2.one * (size * 1.15f)), hand, ref spot)) return true;
            }
            spot.Nth = spot.Night = 0;
            return false;
        }

        private Bounds InWorld(Vector2 at, Vector2 size)
        {
            var scale = drum.transform.lossyScale;
            return new Bounds(drum.transform.TransformPoint(at), new Vector3(size.x * scale.x, size.y * scale.y, 0f));
        }

        // Pieces are dragged from the moment they're pressed, so a finger has no tag here.
        private bool Walls(in TipPoint hand, ref TipSpot spot)
        {
            spot.MouseOnly = true;
            int piece = hoist != null ? hoist.PieceAt(hand.World) : -1;
            if (piece >= 0)
            {
                spot.Nth = piece;
                spot.Area = hand.Of(hoist.PlaceOf(piece));
                spot.Id = piece == SliceHoist.Crate ? "crate" : WallId(hoist.SliceOf(piece));
                return true;
            }
            return Wall(session, hand, ref spot);
        }

        // ---------- shared with the night ----------

        /// <summary>The floor under the hand.</summary>
        internal static bool Wall(NightSession session, in TipPoint hand, ref TipSpot spot)
        {
            var tower = session.Tower;
            if (tower == null) return false;
            int floor = tower.SliceAt(hand.World, tower.Width.Wall / 2f);
            if (floor < 0 || floor >= session.TowerSlices.Count) return false;
            var look = tower.SliceLook(floor);
            if (look == null) return false;
            spot.Id = WallId(session.TowerSlices[floor]);
            spot.Nth = floor;
            spot.Area = hand.Of(look.bounds);
            return true;
        }

        internal static string WallId(Definitions.WallSliceDefinition wall)
        {
            switch (wall != null ? wall.Id : "")
            {
                case "barn_straw": return "wallStraw";
                case "barn_wood": return "wallWood";
                case "barn_brick": return "wallBrick";
                default: return "wallRed";
            }
        }

        internal static string PegId(PegEffect effect)
        {
            switch (effect)
            {
                case PegEffect.Bouncy: return "pegBouncy";
                case PegEffect.Bomb: return "pegBomb";
                case PegEffect.Splitter: return "pegSplitter";
                case PegEffect.Gravity: return "pegGravity";
                default: return "pegPlain";
            }
        }

        private bool Spot(BarnSpot place, string id, in TipPoint hand, ref TipSpot spot) =>
            interaction != null && interaction.TryBoundsOf(place, out var bounds) && Is(id, bounds, hand, ref spot);

        private static bool Is(string id, Bounds bounds, in TipPoint hand, ref TipSpot spot)
        {
            if (!hand.On(bounds)) return false;
            spot.Id = id;
            spot.Area = hand.Of(bounds);
            return true;
        }
    }
}
