using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>The way to a moat seen from near, for whoever leads there: its rings when they are clicked, a name, a line of words, a search.</summary>
    public static class ChainMoat
    {
        /// <summary>A pick of this kind is no thing of its own: it means the moat of the thing it carries.</summary>
        public const string Kind = "moat";

        /// <summary>Whether there is anything to tell of a thing today.</summary>
        public static bool Known(ChainNet.Node n) => ChainField.Now?.Of(n) != null;

        /// <summary>The word that leads to it, for whoever tells of a thing: "Deep moat, ≈ 11 years ›"; empty where nothing is known.</summary>
        public static string Way(ChainNet.Node n) => ChainField.Now?.Of(n) is ChainField.Moat m ? char.ToUpperInvariant(m.Name[0]) + ChainMoatWords.Depth(m).Substring(1) + " \u203A" : "";

        /// <summary>What stands after the name of a thing one points at: ", deep moat, ≈ 11 years"; nothing where nobody looked it up.</summary>
        public static string Beside(Pick over) => over?.Data is ChainNet.Node n && ChainField.Now?.Of(n) is ChainField.Moat m ? ", " + ChainMoatWords.Depth(m) : "";

        /// <summary>Goes down to the moat of a thing: it is picked, so that one step back is the thing itself.</summary>
        public static void Open(ChainNet.Node n)
        {
            if (!Known(n) || ChainLayer.PickOf(n) is not Pick pick) return;
            FrontierState.Picked = pick;
            ChainScene.Begin(Scene.Moat);
        }

        internal static void Start(ChainNet net)
        {
            FrontierState.PickedChanged += p =>
            {
                if (p != null && p.Kind == Kind && p.Data is ChainNet.Node n) Open(n);
            };
            FrontierSearchables.Register(Kind, () => All(net));
            FrontierShots.Setting("moat", v =>
            {
                if (v == "none") ChainScene.End(Scene.Moat);
                else Open(net.Of(v));
            });
        }

        /// <summary>All things that are known, the deepest first: "Deep moat: ASML". The years would be cut off at the edge of the list.</summary>
        static IEnumerable<Pick> All(ChainNet net)
        {
            List<(ChainNet.Node n, ChainField.Moat m)> all = new List<(ChainNet.Node, ChainField.Moat)>();
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (n.Here && ChainField.Now?.Of(n) is ChainField.Moat m) all.Add((n, m));
            }

            all.Sort((a, b) => b.m.years.CompareTo(a.m.years));
            foreach ((ChainNet.Node n, ChainField.Moat m) in all)
            {
                Pick at = ChainLayer.PickOf(n);
                yield return new Pick
                {
                    Kind = Kind, Id = n.id, Data = n, Zone = n.Zone, Stand = at.Stand, Reach = at.Reach, Steps = 0.01f * m.years,
                    Name = $"{(m.IsDeep ? "Deep" : m.Any ? "Shallow" : "No")} moat: {ChainWords.Title(n)}"
                };
            }
        }
    }
}
