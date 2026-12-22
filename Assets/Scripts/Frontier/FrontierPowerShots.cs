using System;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>What the checking tool can ask of the lands' sizes: "over=USA" flies to a land, "as=pay" lays them out by a measure, "pickland=CHN" picks one, "test=1" checks them.</summary>
    static class FrontierPowerShots
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Offer()
        {
            FrontierShots.Setting("over", v => Why.UI.FrontierPlaces.GoLand(FrontierRoot.Land.ZoneOf(v)));
            FrontierShots.Setting("as", v => FrontierRoot.Measure = (Measure)Enum.Parse(typeof(Measure), v, true));
            FrontierShots.Setting("test", v => FrontierLandCheck.Run());
            FrontierShots.Setting("pickland", v =>
            {
                if (v.Length == 0)
                {
                    FrontierState.Picked = null;
                    return;
                }

                FrontierLand land = FrontierRoot.Land;
                int zone = land.ZoneOf(v);
                FrontierState.Picked = new Pick { Kind = "zone", Zone = zone, Tile = land.Zones[zone].Tiles[0], Name = land.Zones[zone].name, Data = land.Zones[zone] };
            });
        }
    }
}
