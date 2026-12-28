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
            FrontierShots.Setting("over", v =>
            {
                int zone = Zone(v);
                if (zone >= 0) Why.UI.FrontierPlaces.GoLand(zone);
            });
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
                int zone = Zone(v);
                if (zone < 0) return;
                FrontierState.Picked = new Pick { Kind = "zone", Zone = zone, Tile = land.Zones[zone].Tiles[0], Name = land.Zones[zone].name, Data = land.Zones[zone] };
            });
        }

        /// <summary>The land with this id; -1, and said, where the map has none of that name (a country inside a land has no id of its own).</summary>
        static int Zone(string id)
        {
            int zone = FrontierRoot.Land.ZoneOf(id);
            if (zone < 0) UnityEngine.Debug.LogError($"[Why] no land on the map is called '{id}'");
            return zone;
        }
    }
}
