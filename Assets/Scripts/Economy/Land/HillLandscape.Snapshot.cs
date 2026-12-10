using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Economy.Land
{
    /// <summary>
    /// The snapshot: the crest year's economy blown up into a block of its own ahead of the crest (drawn by
    /// <c>HillSnapshotLayer</c>). It is an instantaneous cross-section given depth, not a span of time.
    /// <list type="bullet">
    /// <item><b>z, front to back, is the dependency hierarchy:</b> raw materials at the back, tech at the front, each tier a
    /// band as deep as its share of the year's value added, stepping up toward the front like the wave's own strata.</item>
    /// <item><b>x, left to right, runs from consumer-facing to business- and state-facing industries:</b> within a tier's band
    /// the industries stand in order of the share of what they sell that households buy (<see cref="ConsumerShare"/>), each as
    /// wide as its share of the tier, so a footprint's area is its share of the year's value added.</item>
    /// <item><b>The engine</b> (<see cref="EngineCore"/>, <see cref="EngineAffinity"/>) is the cluster the moment is built
    /// around: AI development from the AI build-out's year on (chips, software and cloud), none before it. Every other
    /// industry's affinity is how closely it trades with the engine in the input-output table.</item>
    /// </list>
    /// Pure math from the crest's slice and the economy's data, built with the landscape (any thread). The input-output
    /// table and final demand are the 2024 table's, so consumer shares and affinities are the same structure in every
    /// year; only the value-added shares, the heights and the engine's note follow the year.
    /// </summary>
    public sealed partial class HillLandscape
    {
        /// <summary>The snapshot's center line (x), and how far its block stands ahead of the crest (past the crest face's
        /// future arcs), how deep it is (risers included), a riser's half width, how far its front falls into the future
        /// and its sides fall away.</summary>
        public const float SnapXc = FootX + WidthNow * .5f;
        public const float SnapGap = 36, SnapDepth = 120, SnapRiser = 4, SnapFall = 8, SnapSide = 12;

        /// <summary>The block's span across (x) and along (z, from the back to the front's edge); its summit.</summary>
        public float SnapX0 => SnapXc - WidthNow * .5f;
        public float SnapX1 => SnapXc + WidthNow * .5f;
        public float SnapZ0 => CrestZ + SnapGap;
        public float SnapZ1 { get; private set; }
        public float SnapTop { get; private set; }

        /// <summary>The block's middle, for distances.</summary>
        public Vector3 SnapCenter => new Vector3(SnapXc, SnapTop * .5f, .5f * (SnapZ0 + SnapZ1));

        /// <summary>Each tier's band along z (tiers 1-4; 0 is unused).</summary>
        public float[] SnapT0 { get; private set; }
        public float[] SnapT1 { get; private set; }

        /// <summary>Per industry: the share of what it sells (intermediate sales and final demand) that households buy, in
        /// [0, 1], and its closeness to the engine in [0, 1] (1 for the engine itself).</summary>
        public float[] ConsumerShare { get; private set; }
        public float[] EngineAffinity { get; private set; }

        /// <summary>The industries the engine is made of, its name and a line on its size ("none" when the year has no engine).</summary>
        public bool[] EngineCore { get; private set; }
        public string EngineName { get; private set; } = "none";
        public string EngineNote { get; private set; } = "";

        static readonly string[] SnapEngineIndustries = { "hardware", "software", "internet" };
        float[] snapStep;
        Vector4[] snapFootprint;

        /// <summary>An industry's footprint on the block: center x, half width, center z, half depth (zero for government,
        /// which has no band).</summary>
        public Vector4 SnapFootprint(int industry) =>
            snapFootprint != null && industry >= 0 && industry < snapFootprint.Length ? snapFootprint[industry] : Vector4.zero;

        /// <summary>The top of an industry's footprint.</summary>
        public Vector3 SnapSummit(int industry)
        {
            Vector4 f = SnapFootprint(industry);
            return new Vector3(f.x, SnapGround(f.x, f.z), f.z);
        }

        /// <summary>The block's height at a land-local point: the tiers' steps rising toward the front, falling away at the
        /// sides and beyond the front's edge (0 where there is no block).</summary>
        public float SnapGround(float x, float z)
        {
            if (snapStep == null) return 0;
            float y = 0;
            for (int k = 1; k <= 4; k++) y += snapStep[k] * Smooth((z - SnapT0[k] + 2 * SnapRiser) / (2 * SnapRiser));
            float side = Smooth((x - (SnapX0 - SnapSide)) / SnapSide) * (1 - Smooth((x - SnapX1) / SnapSide));
            return y * side * (1 - Smooth((z - SnapZ1) / SnapFall));
        }

        void BuildSnapshot(Data.EconomyData data)
        {
            var industries = data.Industries; int n = industries.Count; var c = Crest;
            SnapDemand(data, n);

            // The crest year's value-added shares: the wave's own (a band is half its industry's share of the width).
            var share = new float[n]; var tierShare = new float[5];
            for (int i = 0; i < n; i++)
            {
                if (tierOf[i] == 0) continue;
                share[i] = c.Band[i] / Mathf.Max(1e-6f, .5f * c.W); tierShare[tierOf[i]] += share[i];
            }

            // Bands along z, back (raw) to front (tech), a riser before each; the strata's thicknesses are the wave's.
            float usable = SnapDepth - 8 * SnapRiser, z = SnapZ0;
            SnapT0 = new float[5]; SnapT1 = new float[5]; snapStep = new float[5];
            for (int k = 1; k <= 4; k++)
            {
                z += 2 * SnapRiser; SnapT0[k] = z;
                z += usable * Mathf.Max(.02f, tierShare[k]); SnapT1[k] = z;
                snapStep[k] = c.H * TierThickness[k];
            }
            SnapZ1 = z; SnapTop = c.H;

            // Footprints across x: consumer-facing first, each as wide as its share of its tier's band.
            snapFootprint = new Vector4[n];
            for (int k = 1; k <= 4; k++)
            {
                var row = new List<int>();
                for (int i = 0; i < n; i++) if (tierOf[i] == k) row.Add(i);
                row.Sort((a, b) => { int r = ConsumerShare[b].CompareTo(ConsumerShare[a]); return r != 0 ? r : a.CompareTo(b); });
                float x = SnapX0, zc = .5f * (SnapT0[k] + SnapT1[k]), hz = .5f * (SnapT1[k] - SnapT0[k]);
                foreach (int i in row)
                {
                    float w = WidthNow * share[i] / Mathf.Max(1e-6f, tierShare[k]);
                    snapFootprint[i] = new Vector4(x + w * .5f, Mathf.Max(w * .5f - .3f, w * .25f), zc, Mathf.Max(hz - .3f, hz * .5f));
                    x += w;
                }
            }
        }

        /// <summary>Consumer shares from the final demand and the input-output table, the engine and its affinities.</summary>
        void SnapDemand(Data.EconomyData data, int n)
        {
            var industries = data.Industries;
            var byId = new Dictionary<string, int>();
            for (int i = 0; i < n; i++) byId[industries[i].Id] = i;

            // What each industry sells to each other (the 2024 table, $B), and its intermediate sales in all.
            var flow = new double[n, n]; var sold = new double[n];
            var io = data.Circuit?.Io;
            if (io != null)
                foreach (var (supplier, user, value) in io.Flows())
                {
                    if (value <= 0 || !byId.TryGetValue(supplier, out int a) || !byId.TryGetValue(user, out int b)) continue;
                    flow[a, b] += value; sold[a] += value;
                }

            // Households' share of everything the industry's products are bought for.
            var consumer = new float[n]; var demand = data.Circuit?.FinalDemand;
            for (int i = 0; i < n; i++)
            {
                if (demand == null || !demand.TryGetValue(industries[i].Id, out var d) || d == null) continue;
                double pce = SnapPart(d, "pce"), total = pce + SnapPart(d, "investment") + SnapPart(d, "government") + SnapPart(d, "exports") + sold[i];
                if (total > 0) consumer[i] = (float)(pce / total);
            }
            ConsumerShare = consumer;

            // The engine of the moment: the AI build-out's industries from its year on.
            var core = new bool[n]; var affinity = new float[n];
            Data.Overlay ai = null; var overlays = data.IndustriesFile?.Overlays;
            if (overlays != null) foreach (var o in overlays) if (o != null && o.Id == "ai") ai = o;
            EngineCore = core; EngineAffinity = affinity;
            if (ai == null || Year < ai.Year)
            {
                EngineName = "none";
                EngineNote = ai == null ? "no engine is named" : "no engine is named before the AI build-out of " + ai.Year;
                return;
            }
            foreach (string id in SnapEngineIndustries) if (byId.TryGetValue(id, out int j)) core[j] = true;

            // Affinity: the larger of the share of the engine's purchases this industry supplies and the share of the engine's
            // sales it buys, as a fraction of the closest industry's (government is left out of the scale, not out of the table).
            var toCore = new double[n]; var fromCore = new double[n]; double buys = 0, sells = 0;
            for (int i = 0; i < n; i++)
            {
                if (core[i]) continue;
                for (int j = 0; j < n; j++) if (core[j]) { toCore[i] += flow[i, j]; fromCore[i] += flow[j, i]; }
                buys += toCore[i]; sells += fromCore[i];
            }
            var closeness = new double[n]; double max = 0;
            for (int i = 0; i < n; i++)
            {
                if (core[i]) continue;
                closeness[i] = Math.Max(buys > 0 ? toCore[i] / buys : 0, sells > 0 ? fromCore[i] / sells : 0);
                if (tierOf[i] > 0) max = Math.Max(max, closeness[i]);
            }
            for (int i = 0; i < n; i++) affinity[i] = core[i] ? 1 : max > 0 ? Mathf.Clamp01((float)(closeness[i] / max)) : 0;

            double capex25 = ai.Figure("capex2025"), capex26 = ai.Figure("capex2026");
            EngineName = "AI development";
            EngineNote = capex25 > 0
                ? "capital spending of the four largest cloud companies: $" + capex25.ToString("F0", LandFacts.Ci) + "B in 2025" +
                  (Year >= 2026 && capex26 > 0 ? ", $" + capex26.ToString("F0", LandFacts.Ci) + "B guided for 2026" : "")
                : "chips, software and cloud";
        }

        static double SnapPart(Dictionary<string, double> d, string key) => d.TryGetValue(key, out double v) ? Math.Max(0, v) : 0;
    }
}
