using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>The stone choice's tags (#162, #159). StoneChoice already knows what is under the hand; StoneStage where it stands. Reads only.</summary>
    public sealed class StoneTips : TipSource
    {
        [SerializeField] private StoneChoice choice;

        private static readonly string[] Stats = { "statPieces", "statPoints", "statSize", "statWeight", "statPile", "statPerHour" };      // StoneStat's order

        public override bool TryTip(in TipPoint hand, out TipSpot spot)
        {
            spot = default;
            if (choice == null || !choice.Ready || choice.Dragging || !choice.Row.Settled || choice.Open != (choice.WantsOpen ? 1f : 0f)) return false;
            var on = choice.Hovered;
            var facts = choice.Facts;
            spot.Nth = on.Index;
            switch (on.Thing)
            {
                case StoneThing.Back: return Is("back", StoneStage.BackX, StoneStage.BackY, 75f, 37f, hand, ref spot);
                case StoneThing.Pile:
                case StoneThing.OtherPile:
                    var stand = StoneStage.Pile(on.Index, choice.Row.At, 1f, 0f);
                    var entry = choice.Picker.Entries[on.Index];
                    if (entry.Owned) spot.Name = entry.Weapon.DisplayName.ToUpperInvariant();
                    return Is(!entry.Owned ? "stoneLocked" : on.Thing == StoneThing.Pile ? "stoneOn" : "stoneOther",
                              stand.X, stand.Y - 65f * stand.Size, 215f * stand.Size, 165f * stand.Size, hand, ref spot);
                case StoneThing.Big: return Is("stoneNow", StoneStage.BigX, StoneStage.BigY, 110f, 110f, hand, ref spot);
                case StoneThing.Stat:
                    spot.Row = true;
                    return Is(Stats[Mathf.Clamp(on.Index, 0, Stats.Length - 1)], StoneStage.BoardX + StoneStage.BoardWidth / 2f - 44f, StoneStage.BoardY + on.Index * StoneStage.BoardStep,
                              StoneStage.BoardWidth / 2f + 44f, StoneStage.BoardHeight / 2f, hand, ref spot);
                case StoneThing.Evolution:
                    if (facts == null) return false;
                    int ahead = on.Index - facts.Evolution;
                    return Is(ahead < 0 ? "stonePast" : ahead == 0 ? "stoneNow" : ahead == 1 ? "stoneNext" : "stoneLater",
                              new StoneStage.Line(facts.Evolution, facts.Evolutions).X(on.Index), StoneStage.TroughY, 44f, 44f, hand, ref spot);
                case StoneThing.Trough:
                    if (facts == null) return false;
                    var line = new StoneStage.Line(facts.Evolution, facts.Evolutions);
                    return Is("stoneBar", (line.From + line.To) / 2f, StoneStage.TroughY, (line.To - line.From) / 2f, 30f, hand, ref spot);
                default: return false;
            }
        }

        // The stage's own pixels, y down: the middle, and half the size.
        private bool Is(string id, float x, float y, float halfWide, float halfTall, in TipPoint hand, ref TipSpot spot)
        {
            Vector2 middle = choice.ToWorld(x, y);
            spot.Id = id;
            spot.Area = hand.Of(new Bounds(middle, new Vector3(halfWide, halfTall, 0f) * (2f * choice.Pixel)));
            return true;
        }
    }
}
