using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Why.Matter;

namespace Why.Tests
{
    /// <summary>
    /// The law of space (<see cref="SpaceLaw"/>) in every view that has one of its own: a blade leaves our line when the line has its size,
    /// swings outward exponentially and without a step, and none ever crosses another; what no gravity holds follows the measured scale
    /// factor; the way back from a place to a size is exact; and the scale the readout reports is the true derivative
    /// (<see cref="MatterScale"/>, <see cref="SpaceLod"/>). That the shaders' law is the same is checked where there is a graphics card.
    /// </summary>
    public sealed class MatterScaleTests
    {
        static readonly double[] Sizes = { 26.94, 25, 24.69, 24.02, 23.5, 23, 22.98, 22.5, 22.2, 22, 20.98, 18, 15.98, 14.48, 12.95, 11.17, 9.14, 7.105, 6, 3, 0.2 };

        static MatterLayout Load()
        {
            TextAsset text = Resources.Load<TextAsset>(MatterLayer.DataPath);
            Assert.IsNotNull(text, "Data/matter.json is missing");
            MatterFile file = MatterFile.Parse(text.text, out string error);
            Assert.IsNotNull(file, error);
            MatterLayout layout = MatterLayout.Build(file);
            Assert.IsFalse(layout.IsEmpty);
            return layout;
        }

        /// <summary>The laws, each with the arcs its view shows, from early to late.</summary>
        static IEnumerable<(string view, SpaceLaw law, float[] arcs)> Laws()
        {
            foreach (string id in new[] { "overview", "cosmos", "stars", "earth" })
            {
                ViewPreset preset = ViewPresets.All.FirstOrDefault(p => p.Id == id);
                Assert.IsNotNull(preset, id);
                float from = preset.Polar ? DeepTime.Arc(13.7e9) : DeepTime.Arc(preset.YaOld) - 1e-4f, to = preset.Polar ? MatterLayout.EndArc : DeepTime.Arc(preset.YaNew);
                float[] arcs = new float[41];
                for (int i = 0; i < arcs.Length; i++) arcs[i] = Mathf.Lerp(from, to, i / (float)(arcs.Length - 1));
                yield return (id, SpaceLaw.For(id, preset.Warp()), arcs);
            }
        }

        [Test]
        public void ABladeLeavesOurLineWhenTheLineHasItsSize()
        {
            foreach ((string view, SpaceLaw law, float[] arcs) in Laws())
            {
                double before = double.PositiveInfinity;
                foreach (float u in arcs)
                {
                    double home = law.HomeAt(u);
                    Assert.That(home, Is.LessThan(before), $"{view}: our place must shrink at every moment, u={u}");
                    before = home;
                    Assert.That(law.Rho(u, home), Is.EqualTo(0f).Within(1e-4f), $"{view}: the shell of our own size lies on our line, u={u}");
                    Assert.That(law.Rho(u, home - 1), Is.EqualTo(0f), $"{view}: a smaller shell has not opened yet, u={u}");
                    Assert.That(law.Rho(u, home + 1), Is.GreaterThan(0f), $"{view}: a larger one has, u={u}");
                }
            }

            SpaceLaw clock = SpaceLaw.For("overview", WarpState.Polar);
            Assert.That(clock.HomeAt(DeepTime.Arc(2.8e6)), Is.EqualTo(SpaceLaw.PersonSize).Within(0.02), "the last shell is as large as one of us, when people begin");
            Assert.That(clock.HomeAt(DeepTime.Arc(13.78662e9)), Is.EqualTo(MatterScale.UniverseSize).Within(0.02), "it begins at first light with all there is to see");
        }

        [Test]
        public void TheEarthsShellLeavesOurLineWhenTheEarthForms()
        {
            Assert.That(SpaceLaw.EarthSize, Is.EqualTo(Load().Find("earth").Size).Within(0.001));
            foreach ((string view, SpaceLaw law, float[] _) in Laws()) Assert.That(law.HomeAt(DeepTime.ArcD(4.54e9)), Is.EqualTo(SpaceLaw.EarthSize).Within(0.01), view);
        }

        /// <summary>The pace the help quotes: how far the hand of the clock turns while our own place shrinks tenfold.</summary>
        [Test]
        public void ThePaceOfZoomingInIsWhatTheHelpSays()
        {
            SpaceLaw clock = SpaceLaw.For("overview", WarpState.Polar);
            double Degrees(double oldYa, double newYa)
            {
                double a = DeepTime.ArcD(oldYa), b = DeepTime.ArcD(newYa);
                return (a - b) * GraphWarp.BasePath.SigmaPerArc / GraphStyle.R0 * Mathf.Rad2Deg / (clock.HomeAt(a) - clock.HomeAt(b));
            }

            Assert.That(Degrees(13.2e9, 4.9e9), Is.EqualTo(7).Within(0.6), "until the Earth forms");
            Assert.That(Degrees(4.54e9, 2.8e6), Is.EqualTo(17).Within(0.6), "after it");
        }

        /// <summary>So far from its middle a picture shows our line (world units), and so near the Big Bang no blade has opened yet.</summary>
        const float Frame = 6, AllBegins = 1.5f;

        /// <summary>On the way from one view to another blades stand open beside nearly all of our line that the picture shows: it never goes dark.
        /// A blade is there only as far as it reaches: to its tip, not as far as its shell goes on.</summary>
        [Test]
        public void NoPictureOnTheWayIsWithoutBlades()
        {
            List<double> blades = SpaceShells.All(Load()).Select(s => s.Size).ToList();
            List<string> dark = new List<string>();
            foreach ((string a, string b) in new[] { ("overview", "cosmos"), ("cosmos", "stars"), ("stars", "earth"), ("earth", "life"), ("cosmos", "earth"), ("overview", "stars"), ("overview", "earth") })
            {
                foreach ((string from, string to) in new[] { (a, b), (b, a) })
                {
                    WarpState start = ViewPresets.Get(from).Warp(), end = ViewPresets.Get(to).Warp();
                    for (int i = 0; i <= 10; i++)
                    {
                        WarpState now = WarpState.Lerp(start, end, i / 10f);
                        SpaceLaw law = SpaceLaw.Between(from, start, to, end, now);
                        float ends = Mathf.Lerp(BladeForm.EndsInLens, BladeForm.EndsOnClock, law.OnTheClock);
                        Vector3 middle = GraphWarp.ToWorld(now.FocusArc, 0, 0, now), bang = GraphWarp.ToWorld(1, 0, 0, now);
                        float shown = 0, open = 0;
                        Vector3 before = middle;
                        for (float u = 0.97f; u > 0.32f; u -= 0.0005f)
                        {
                            Vector3 at = GraphWarp.ToWorld(u, 0, 0, now);
                            float step = (at - before).magnitude;
                            before = at;
                            if ((at - middle).magnitude > Frame || (at - bang).magnitude < AllBegins) continue;
                            shown += step;
                            if (blades.Any(size => law.Swing(u, size) > 0.3 && law.Swing(u, size) < ends)) open += step;
                        }

                        if (open < 0.85f * shown) dark.Add($"{from} to {to}, {i * 10} %: {100 * open / shown:0} % of our line in the picture has blades standing open beside it");
                    }
                }
            }

            Assert.That(dark, Is.Empty, string.Join("\n", dark));
        }

        /// <summary>The words between two blades say how many times wider the outer one is, rounded as one would say it, and there is one fin for
        /// each zero of that number: three fins, three zeros.</summary>
        [Test]
        public void TheFinsCountTheZerosOfTheWords()
        {
            List<SpaceShell> blades = SpaceShells.All(Load());
            List<SpaceGap> gaps = SpaceShells.Gaps(blades);
            Assert.That(blades.Select(b => b.Size), Is.Ordered.Ascending);
            Assert.That(gaps.Count, Is.EqualTo(blades.Count - 1));
            foreach (SpaceGap gap in gaps)
            {
                double true_ = Math.Pow(10, gap.Larger.Size - gap.Smaller.Size);
                Assert.That(gap.Times, Is.EqualTo(true_).Within(11).Percent, gap.Words);
                Assert.That(gap.Fins, Is.EqualTo(gap.Words.Contains("million") ? 6 : gap.Words.Split(' ')[0].Replace(",", "").Length - 1), gap.Words);
                for (int k = 0; k < gap.Fins; k++) Assert.That(gap.FinSize(k), Is.GreaterThan(gap.Smaller.Size).And.LessThan(gap.Larger.Size), gap.Words);
            }

            SpaceGap galaxy = gaps.First(g => g.Larger.Key == "milky_way");
            Assert.That(galaxy.Words, Is.EqualTo("1,000 times wider"));
            Assert.That(galaxy.Fins, Is.EqualTo(3));
        }

        [Test]
        public void ShellsSwingOutwardAndNeverCross()
        {
            foreach ((string view, SpaceLaw law, float[] arcs) in Laws())
            {
                for (int s = 0; s < Sizes.Length; s++)
                {
                    float before = 0;
                    foreach (float u in arcs)
                    {
                        float rho = law.Rho(u, Sizes[s]);
                        Assert.That(rho, Is.GreaterThanOrEqualTo(before), $"{view}: 10^{Sizes[s]} m turns back at u={u}");
                        if (before > 0) Assert.That(rho, Is.GreaterThan(before), $"{view}: 10^{Sizes[s]} m stands still at u={u}");
                        before = rho;
                        if (s > 0 && rho > 0) Assert.That(law.Rho(u, Sizes[s - 1]), Is.GreaterThan(rho), $"{view}: 10^{Sizes[s]} m crosses the next larger at u={u}");
                    }
                }
            }
        }

        [Test]
        public void TheSwingIsExponential()
        {
            // along the clock's path equal steps multiply (rho + reach) of a shell held by gravity by the same number
            SpaceLaw law = SpaceLaw.For("overview", WarpState.Polar);
            const double step = 0.01;
            double first = 0;
            for (double u = 0.75; u > GraphWarp.BasePath.HandoffArc + step; u -= step)
            {
                double ratio = (law.Rho(u - step, 20.98) + law.Reach) / (law.Rho(u, 20.98) + law.Reach);
                if (first == 0) first = ratio;
                Assert.That(ratio, Is.GreaterThan(1.05).And.EqualTo(first).Within(0.01).Percent, $"at u={u}");
            }
        }

        [Test]
        public void WhatNoGravityHoldsFollowsTheScaleFactor()
        {
            MatterLayout layout = Load();
            foreach (float u in new[] { 0.9f, 0.7f, 0.5f, 0.35f })
            {
                double log10 = Math.Log10(layout.ScaleFactor(u));
                Assert.That(MatterLayout.Log10Expansion(u), Is.EqualTo(log10).Within(1e-4), $"u={u}");
                Assert.That(SpaceLaw.Then(u, 26.94), Is.EqualTo(26.94 + log10).Within(1e-4), $"u={u}");
                Assert.That(SpaceLaw.Then(u, 20.98), Is.EqualTo(20.98), $"u={u}");
            }

            Assert.That(MatterLayout.Log10Expansion(DeepTime.Arc(0)), Is.EqualTo(0).Within(1e-6));
        }

        [Test]
        public void ThePlaceOfASizeAndTheSizeOfAPlaceAreOneMap()
        {
            foreach ((string view, SpaceLaw law, float[] arcs) in Laws())
            {
                foreach (float u in arcs)
                {
                    foreach (double size in Sizes)
                    {
                        if (law.Swing(u, size) < 1e-3) continue;
                        Assert.That(law.SizeAt(u, Math.Exp(law.Swing(u, size)) * law.Reach - law.Reach), Is.EqualTo(size).Within(1e-3), $"{view}: 10^{size} m at u={u}");
                    }
                }

                foreach (double size in Sizes)
                {
                    float at = law.ArcAfter(size, 1);
                    if (at > arcs[0] || at < arcs[arcs.Length - 1]) continue;
                    // an arc is a float: a lens spreads the last of its digits over the frame
                    Assert.That(law.Swing(at, size), Is.EqualTo(1).Within(0.02), $"{view}: 10^{size} m an e-fold after its birth");
                }
            }
        }

        [Test]
        public void ReportedScaleIsTheDerivative()
        {
            MatterScale scale = new MatterScale(Load());
            foreach (float u in new[] { 0.9f, 0.8f, 0.7f, 0.6f, 0.5f, 0.4f })
            {
                float envelope = scale.EnvelopeAt(u);
                Assert.That(scale.Log10Radius(u, envelope), Is.EqualTo(scale.Log10UniverseRadius(u)).Within(1e-3), $"the edge of what can be seen, u={u}");
                for (int i = 1; i < 30; i++)
                {
                    float rho = envelope * i / 30f, h = 0.01f * (rho + 0.1f);
                    double slope = (scale.Log10Radius(u, rho + h) - scale.Log10Radius(u, rho - h)) / (2 * h);
                    double numeric = Math.Pow(10, scale.Log10Radius(u, rho)) * Math.Log(10) * slope;
                    Assert.That(scale.MetresPerUnit(u, rho), Is.EqualTo(numeric).Within(4).Percent, $"u={u}, rho={rho}");
                }
            }
        }

        /// <summary>The legend says how far a finger's width reaches outward: from the scale at its middle and how fast that grows.</summary>
        [Test]
        public void ASpanOutwardIsWhatItsEndsSay()
        {
            MatterScale scale = new MatterScale(Load());
            foreach (float u in new[] { 0.9f, 0.8f, 0.7f, 0.6f, 0.5f, 0.4f })
            {
                float envelope = scale.EnvelopeAt(u);
                for (int i = 1; i < 20; i++)
                {
                    float rho = envelope * i / 20f, reach = 0.05f * (rho + (float)SpaceLaw.Now.Reach);
                    double k = Math.Log(10) * scale.DecadesPerUnit(u, rho) * reach, span = scale.MetresPerUnit(u, rho) * 2 * reach * Math.Sinh(k) / k;
                    double ends = Math.Pow(10, scale.Log10Radius(u, rho + reach)) - Math.Pow(10, scale.Log10Radius(u, rho - reach));
                    Assert.That(span, Is.EqualTo(ends).Within(5).Percent, $"u={u}, rho={rho}");
                }
            }
        }

        /// <summary>"One facet here is about so long": a blade is a piece of the shell of its size, three facets down from its rim.</summary>
        [Test]
        public void AFacetIsAsLongAsItsShareOfTheShell()
        {
            // a shell of 1 km across (radius 500 m), at its root and past the narrowing of its blade
            Assert.That(Math.Pow(10, SpaceLod.FacetLog10(Math.Log10(500), 0)), Is.EqualTo(500 * BladeForm.RootAngle / BladeForm.Rows).Within(1e-3).Percent);
            Assert.That(Math.Pow(10, SpaceLod.FacetLog10(Math.Log10(500), 3)), Is.EqualTo(500 * BladeForm.TipAngle / BladeForm.Rows).Within(1e-3).Percent);
            SpaceLod.Reading reading = new SpaceLod.Reading { Log10Facet = Math.Log10(4.2e20) };
            Assert.That(SpaceLod.Describe(reading, true), Is.EqualTo("One facet here is about 44,000 light-years long."));
        }

        /// <summary>The widths under the names at the tips are the data's, rounded as people say them.</summary>
        [Test]
        public void TheWidthsUnderTheNamesAreWhatPeopleSay()
        {
            Dictionary<string, string> widths = SpaceShells.All(Load()).ToDictionary(b => b.Key, b => b.Width);
            Assert.That(widths["everything"], Is.EqualTo("93 billion light-years"));
            Assert.That(widths["milky_way"], Is.EqualTo("100,000 light-years"));
            Assert.That(widths["stars"], Is.EqualTo("100 light-years"));
            Assert.That(widths["sun"], Is.EqualTo("1.4 million km"));
            Assert.That(widths["earth"], Is.EqualTo("12,700 km"));
            Assert.That(widths["village"], Is.EqualTo("1 km"));
        }

        [Test]
        public void TimeScaleFollowsTheClock()
        {
            foreach (float u in new[] { 0.99f, 0.95f, 0.9f, 0.8f, 0.7f, 0.6f, 0.5f, 0.4f, 0.35f, 0.31f })
            {
                double du = 1e-4;
                double expected = Math.Abs(DeepTime.YearsAgo(u + du) - DeepTime.YearsAgo(u - du)) / (2 * du * GraphWarp.BasePath.SigmaPerArc);
                Assert.That(MatterScale.YearsPerUnit(u), Is.EqualTo(expected).Within(1).Percent);
            }
        }
    }
}
