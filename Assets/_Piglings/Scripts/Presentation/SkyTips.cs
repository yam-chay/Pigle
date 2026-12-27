using Piglings.Meta;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>The night map's tags (#162): the moon, the nights' stars, the sign on the tower, the barn. Reads only.</summary>
    public sealed class SkyTips : TipSource
    {
        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private NightMoon moon;
        [SerializeField] private NightSignBoard sign;
        [Tooltip("How near a star the hand must be (world units).")]
        [SerializeField, Min(0.05f)] private float starReach = 0.4f;
        [Tooltip("From the top floor to the roof's top (world units).")]
        [SerializeField, Min(0f)] private float roofHeight = 2.6f;

        public override bool TryTip(in TipPoint hand, out TipSpot spot)
        {
            spot = default;
            if (session == null || flow == null || flow.State != FlowState.NightMap || moon == null || moon.Path == null || moon.Moving || moon.Fill > 0f) return false;

            Vector2 at = moon.PointAt(moon.Position);
            if ((hand.World - at).magnitude < moon.MoonRadius)
            {
                spot.Id = "mapMoon";
                spot.MouseOnly = true;      // a held finger fills it
                spot.Area = hand.Of(at, moon.MoonRadius);
                return true;
            }
            for (int i = 0; i < moon.Nights.Count && i < moon.Path.Count; i++)
            {
                at = moon.PointAt(i);
                if ((hand.World - at).magnitude > starReach) continue;
                spot.Id = moon.Nights[i].Status == NightStatus.Locked ? "mapLocked" : "mapStar";
                spot.Nth = i;
                spot.Night = i + 1;
                spot.Area = hand.Of(at, 0.28f);
                return true;
            }
            if (sign != null && sign.TryPlaces(out var plank, out _, out var gifts, out bool hasGifts))
            {
                spot.Night = sign.NightShown;
                if (hasGifts && hand.On(gifts)) { spot.Id = "mapGift"; spot.Area = hand.Of(gifts); return true; }
                if (hand.On(plank)) { spot.Id = "mapSign"; spot.Area = hand.Of(plank); return true; }
            }
            var tower = session.Tower;
            if (tower == null) return false;
            float top = tower.RoofY + roofHeight;
            var barn = new Bounds(new Vector3(tower.CentreX, top / 2f, 0f), new Vector3(tower.Width.Wall, top, 0f));
            if (!hand.On(barn)) return false;
            spot.Id = "mapBarn";
            spot.Row = true;       // tall: beside it, not over the sky's stars
            spot.Area = hand.Of(barn);
            return true;
        }
    }
}
