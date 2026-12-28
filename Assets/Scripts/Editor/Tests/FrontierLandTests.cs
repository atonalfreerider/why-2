using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using Why.Frontier;

namespace Why.Tests
{
    /// <summary>
    /// The map of the present must be as large as it says: the ground of every land its share of the world's power (hegemony.json) in every
    /// year, with one patch for each of its people; and a light the same number of people in a wide land and in a crowded one.
    /// </summary>
    public sealed class FrontierLandTests
    {
        static readonly float[] Years = { 1980f, 1990f, 1995f, 2010f, 2025f };

        FrontierLand land;

        [OneTimeSetUp]
        public void Load()
        {
            string Text(string path) => Resources.Load<TextAsset>(path).text;
            land = FrontierLand.Load(Text(FrontierLand.LandPath), Text(FrontierLand.WorldPath), Text(PowerShares.Path), Resources.Load<TextAsset>(FrontierLand.FieldPath).bytes);
        }

        /// <summary>The ground of a tile above its coast at the 2025 size, counted from the stored field.</summary>
        double Ground(FrontierLand.Tile t)
        {
            int n = land.Size, dry = 0;
            for (int k = 0; k < n * n; k++) dry += land.Field[t.Index * n * n + k].y > 0 ? 1 : 0;
            double cell = 2.0 * t.half / n;
            return dry * cell * cell;
        }

        [Test]
        public void EveryLandIsAsLargeAsItsPower()
        {
            double[] ground = new double[land.Tiles.Count];
            foreach (FrontierLand.Tile t in land.Tiles) ground[t.Index] = Ground(t);
            foreach (float year in Years)
            {
                land.Show(year);
                double[] of = new double[land.Zones.Count];
                double all = 0;
                foreach (FrontierLand.Tile t in land.Tiles)
                {
                    double a = ground[t.Index] * land.Grow(t.Index) * land.Grow(t.Index);
                    of[t.Zone] += a;
                    all += a;
                }

                for (int z = 0; z < of.Length; z++)
                {
                    float share = land.Shares.Share(z, Measure.Power, year);
                    Assert.That(of[z] / all, Is.EqualTo(share).Within(0.01 * share + 1e-5), $"{land.Zones[z].name} in {year}");
                }
            }
        }

        [Test]
        public void EveryPersonHasOnePatch()
        {
            foreach (float year in Years)
            {
                land.Show(year);
                foreach (FrontierLand.Tile t in land.Tiles)
                {
                    double patches = Ground(t) * land.Grow(t.Index) * land.Grow(t.Index) / (land.Side(t.Index) * (double)land.Side(t.Index)), people = 1000 * land.People(t.Index, year);
                    Assert.That(patches, Is.EqualTo(people).Within(0.01 * people), $"{t.id} in {year}");
                }
            }
        }

        /// <summary>Finer than the picture the outlines are cut from, the two straits are drawn in by hand: there must be water in their middle.</summary>
        [TestCase("SEA", 101.7f, 2.45f)]
        [TestCase("MEA", 56.55f, 26.55f)]
        public void ShipsPassTheStraits(string id, float lon, float lat)
        {
            land.Show(FrontierLand.BaseYear);
            foreach (FrontierLand.Tile t in land.Tiles)
            {
                if (t.id != id) continue;
                Vector2 at = land.Place(t.Index, lon, lat);
                Assert.That(land.Rank(t.Index, land.Scaled(t.Index, at.x, at.y)).y, Is.LessThan(-0.01f), id);
            }
        }

        /// <summary>
        /// The stage of one person paints its ground itself (FrontierPersonLayer.Tint), from the colors typed in FrTint (WhyFrontier.hlsl):
        /// here they are read from the shader and laid side by side, up to where only the map turns its crests gold.
        /// </summary>
        [Test]
        public void ThePersonStandsOnTheMapsGround()
        {
            string body = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Shaders/WhyFrontier.hlsl"));
            body = body.Substring(body.IndexOf("float3 FrTint(float h)", System.StringComparison.Ordinal));
            body = body.Substring(0, body.IndexOf("return", System.StringComparison.Ordinal));
            MatchCollection steps = Regex.Matches(body, @"lerp\((float3\([^)]*\)|c), float3\(([^)]*)\), smoothstep\(([-\d.]+), ([-\d.]+), h\)\)");
            Assert.That(steps.Count, Is.GreaterThanOrEqualTo(3), "FrTint is written in another way: adjust this check");
            float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            Color Of(string s)
            {
                string[] v = s.Replace("float3(", "").Replace(")", "").Split(',');
                return new Color(Number(v[0]), Number(v[1]), Number(v[2]));
            }

            MethodInfo tint = typeof(FrontierPersonLayer).GetMethod("Tint", BindingFlags.NonPublic | BindingFlags.Static);
            Color night = new Color(0.012f, 0.015f, 0.026f);
            for (int k = 0; k <= 74; k++)
            {
                float h = -0.2f + 0.05f * k;
                Color c = Of(steps[0].Groups[1].Value);
                foreach (Match m in steps) c = Color.Lerp(c, Of(m.Groups[2].Value), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Number(m.Groups[3].Value), Number(m.Groups[4].Value), h)));
                Color map = 0.6f * Color.Lerp(c, night, 0.5f), stage = (Color)tint.Invoke(null, new object[] { h });
                Assert.That(stage.r, Is.EqualTo(map.r).Within(1e-5f), $"red at {h}");
                Assert.That(stage.g, Is.EqualTo(map.g).Within(1e-5f), $"green at {h}");
                Assert.That(stage.b, Is.EqualTo(map.b).Within(1e-5f), $"blue at {h}");
            }
        }

        [Test]
        public void TheSovietUnionEndsWithAJump()
        {
            float end = land.Until;
            float before = land.Shares.Share(land.ZoneOf(land.Shares.union.land), Measure.Power, end - 0.001f), after = land.Shares.Share(land.ZoneOf(land.Shares.union.land), Measure.Power, end);
            Assert.That(before, Is.EqualTo(0.138f).Within(0.002f));
            Assert.That(after, Is.EqualTo(0.101f).Within(0.002f));
        }
    }
}
