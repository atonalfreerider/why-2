using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Why.Matter;

namespace Why.Tests
{
    /// <summary>
    /// The way of the blades (<see cref="SpaceLaw"/>) in every view that has one of its own, and on the way between two: a blade leaves our line where the line
    /// has its size, runs with it for a while, then bends outward and back, exponentially farther out; none crosses another and none reaches back before the
    /// Big Bang; the way back from a place to a size is exact; and what is said about sizes and distances is what is drawn (<see cref="MatterScale"/>,
    /// <see cref="SpaceLod"/>). That the shaders' law is the same is checked where there is a graphics card.
    /// </summary>
    public sealed class MatterScaleTests
    {
        static readonly double[] Sizes = { 27, 25, 24.02, 23, 22, 20.98, 18, 15.98, 14.48, 12.95, 11.17, 9.14, 7.105, 6, 3, 0.2 };

        static readonly string[] Views = { "overview", "cosmos", "stars", "earth" };

        static readonly (string a, string b)[] Ways =
            { ("overview", "cosmos"), ("cosmos", "stars"), ("stars", "earth"), ("earth", "life"), ("cosmos", "earth"), ("overview", "stars"), ("overview", "earth") };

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

        static IEnumerable<(string view, SpaceLaw law, WarpState warp)> Laws()
        {
            foreach (string id in Views)
            {
                ViewPreset preset = ViewPresets.All.FirstOrDefault(p => p.Id == id);
                Assert.IsNotNull(preset, id);
                yield return (id, SpaceLaw.For(id, preset.Warp()), preset.Warp());
            }
        }

        /// <summary>The laws of the views, and those on the way between two of them, there and back.</summary>
        static IEnumerable<(string view, SpaceLaw law, WarpState warp)> AllLaws()
        {
            foreach ((string view, SpaceLaw law, WarpState warp) in Laws()) yield return (view, law, warp);
            foreach ((string a, string b) in Ways)
            foreach ((string from, string to) in new[] { (a, b), (b, a) })
            {
                WarpState start = ViewPresets.Get(from).Warp(), end = ViewPresets.Get(to).Warp();
                for (int i = 1; i < 10; i++)
                {
                    WarpState now = WarpState.Lerp(start, end, i / 10f);
                    yield return ($"{from} to {to}, {i * 10} %", SpaceLaw.Between(from, start, to, end, now), now);
                }
            }
        }

        [Test]
        public void ABladeLeavesOurLineWhereTheLineHasItsSize()
        {
            foreach ((string view, SpaceLaw law, WarpState _) in Laws())
            {
                double before = double.NegativeInfinity;
                foreach (double size in Sizes) // the largest first
                {
                    double start = law.Start(size);
                    Assert.That(start, Is.GreaterThan(before), $"{view}: the larger blade leaves first, 10^{size} m");
                    before = start;
                    Assert.That(law.Along(size, 0), Is.EqualTo(start).Within(1e-9), view);
                    Assert.That(law.Outward(0), Is.EqualTo(0), view);
                    Assert.That(law.SizeAt(start, 0), Is.EqualTo(size).Within(1e-9), view);
                }
            }

            SpaceLaw clock = SpaceLaw.For("overview", WarpState.Polar);
            Assert.That(clock.Start(SpaceLaw.GreatestSize), Is.EqualTo(clock.First).Within(1e-6), "everything we can see: at the Big Bang itself");
            Assert.That(clock.HomeAt(DeepTime.ArcD(MatterLayout.AgeYears)), Is.EqualTo(SpaceLaw.GreatestSize).Within(1e-6));
            Assert.That(clock.HomeAt(DeepTime.ArcD(SpaceLaw.PeopleYa)), Is.EqualTo(SpaceLaw.PersonSize).Within(1e-3), "the last blade is as wide as one of us, when people begin");
        }

        [Test]
        public void TheEarthsSizeLeavesOurLineWhenTheEarthForms()
        {
            Assert.That(SpaceLaw.EarthSize, Is.EqualTo(Load().Find("earth").Size).Within(0.001));
            foreach ((string view, SpaceLaw law, WarpState _) in Laws()) Assert.That(law.HomeAt(DeepTime.ArcD(4.54e9)), Is.EqualTo(SpaceLaw.EarthSize).Within(0.01), view);
        }

        /// <summary>The pace the help quotes: how far the hand of the clock turns while our own matter fills a tenth of the space.</summary>
        [Test]
        public void ThePaceOfZoomingInIsWhatTheHelpSays()
        {
            SpaceLaw clock = SpaceLaw.For("overview", WarpState.Polar);
            double Degrees(double large, double small) => (clock.Start(small) - clock.Start(large)) / GraphStyle.R0 * Mathf.Rad2Deg / (large - small);
            Assert.That(Degrees(27, 8), Is.EqualTo(UI.HudHelp.DegreesToTheEarth).Within(0.5), "until the Earth forms");
            Assert.That(Degrees(7, 1), Is.EqualTo(UI.HudHelp.DegreesAfterIt).Within(0.5), "after it");
        }

        /// <summary>On the clock a blade runs with our line for about fifty degrees, close outside it, then bends back; its tip comes back to 0.72 of the way it had come
        /// since the Big Bang where it left the line. Where the line is laid out straight the tips come back farther, to a half and to three tenths.</summary>
        [Test]
        public void ABladeRunsWithOurLineFirstAndThenFallsBehind()
        {
            foreach ((string view, SpaceLaw law, WarpState _) in Laws())
            {
                foreach (double size in new double[] { 27, 24, 21, 18, 15, 12, 9 })
                {
                    double start = law.Start(size), farthest = start, at = 0, before = 0;
                    if (start < law.First - 1e-6) continue; // it left before the picture begins
                    for (double s = 0; s <= law.Ends + 1e-9; s += law.Ends / 200)
                    {
                        double along = law.Along(size, s), outward = law.Outward(s);
                        Assert.That(outward, Is.GreaterThanOrEqualTo(before), $"{view}: 10^{size} m comes nearer again");
                        before = outward;
                        if (along <= farthest) continue;
                        farthest = along;
                        at = s;
                    }

                    Assert.That(at, Is.GreaterThan(0.05 * law.Ends).And.LessThan(0.6 * law.Ends), $"{view}: 10^{size} m turns back too early or too late");
                    Assert.That(law.Outward(at), Is.LessThan(0.15 * law.Outward(law.Ends)), $"{view}: 10^{size} m is far out before it turns back");
                    double back = view == "overview" ? 0.72 : view == "cosmos" ? 0.5 : 0.3;
                    Assert.That(law.Along(size, law.Ends) - law.First, Is.EqualTo(back * (start - law.First)).Within(1e-6), $"{view}: the tip of 10^{size} m");
                    if (view == "overview" && size > 20)
                        Assert.That((farthest - start) / GraphStyle.R0 * Mathf.Rad2Deg, Is.InRange(32, 68), $"10^{size} m runs with our line for so many degrees");
                }
            }
        }

        /// <summary>No two blades cross, in no view and on no way between two: of what is drawn of them neither, down to the feet and out to the lips.</summary>
        [Test]
        public void NoTwoBladesEverCross()
        {
            double[] blades = SpaceShells.All(Load()).Select(b => b.Size).OrderByDescending(s => s).ToArray();
            foreach ((string view, SpaceLaw law, WarpState _) in AllLaws())
            {
                foreach (float deep in BladeForm.Cuts)
                for (int k = 0; k <= 60; k++)
                {
                    float s = (float)(law.Ends * k / 60);
                    double before = double.NegativeInfinity, outward = double.NaN;
                    foreach (double size in blades)
                    {
                        BladeForm.Corner(law, size, s, deep, 1, out double along, out double out1, out float _);
                        // at the same distance from our line, the smaller always on the same side of the larger
                        if (!double.IsNaN(outward)) Assert.That(out1, Is.EqualTo(outward).Within(1e-9), view);
                        Assert.That(along, Is.GreaterThan(before), $"{view}: 10^{size} m crosses the next larger, {s:0.0} e-folds out, {deep} units down");
                        before = along;
                        outward = out1;
                    }
                }
            }
        }

        /// <summary>There was nothing before the Big Bang: no blade and no foot of one reaches back past it.</summary>
        [Test]
        public void NothingLiesBeforeTheBigBang()
        {
            double[] blades = SpaceShells.All(Load()).Select(b => b.Size).ToArray();
            foreach ((string view, SpaceLaw law, WarpState _) in Laws())
            {
                if (view is not ("overview" or "cosmos")) continue; // the other two begin later
                foreach (double size in blades)
                foreach (float deep in BladeForm.Cuts)
                for (int k = 0; k <= 200; k++)
                {
                    BladeForm.Corner(law, size, (float)(law.Ends * k / 200), deep, 1, out double along, out double _, out float _);
                    Assert.That(along, Is.GreaterThan(law.First - 0.02), $"{view}: 10^{size} m, {deep} units down");
                }
            }
        }

        [Test]
        public void ThePlaceOfASizeAndTheSizeOfAPlaceAreOneMap()
        {
            foreach ((string view, SpaceLaw law, WarpState _) in AllLaws())
            foreach (double size in Sizes)
            for (double s = 0; s < law.Ends; s += 0.2)
            {
                Assert.That(law.After(law.Outward(s)), Is.EqualTo(s).Within(1e-9), view);
                Assert.That(law.SizeAt(law.Along(size, s), law.Outward(s)), Is.EqualTo(size).Within(1e-6), $"{view}: 10^{size} m, {s:0.0} e-folds out");
            }
        }

        /// <summary>So far from its middle a picture shows our line, and the longest stretch of it that may stand without a blade beside it (world units).</summary>
        const float Frame = 6, Dark = 1.3f;

        /// <summary>On the way from one view to another blades stand beside our line wherever the picture shows it: it never goes dark. And none stands before the Big Bang.</summary>
        [Test]
        public void NoPictureOnTheWayIsWithoutBlades()
        {
            double[] blades = SpaceShells.All(Load()).Select(b => b.Size).ToArray();
            List<string> wrong = new List<string>();
            foreach ((string view, SpaceLaw law, WarpState warp) in AllLaws())
            {
                if (law.Start(SpaceLaw.GreatestSize) < law.PathAt(DeepTime.ArcD(MatterLayout.AgeYears)) - 1e-3) wrong.Add($"{view}: the greatest blade leaves before the Big Bang");
                double middle = law.PathAt(warp.FocusArc), dark = 0, longest = 0;
                for (double along = Math.Max(middle - Frame, law.First + 0.3); along < Math.Min(middle + Frame, law.Start(1)); along += 0.05)
                {
                    // a blade runs over this place of the line, close enough to be seen beside it
                    bool any = false;
                    foreach (double size in blades)
                        for (double s = 0.1; s < 0.8 * law.Ends && !any; s += 0.05)
                            any = Math.Abs(law.Along(size, s) - along) < 0.15 && law.Outward(s) < 3.5;
                    dark = any ? 0 : dark + 0.05;
                    longest = Math.Max(longest, dark);
                }

                if (longest > Dark) wrong.Add($"{view}: {longest:0.0} units of our line without a blade beside it");
            }

            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        /// <summary>The line of each icon ends on our own line at the moment the data says our matter was that thing: within two pixels, from the view's own camera. In Early Earth
        /// that of the Earth ends at the first Earth, which stands there where Theia strikes it.</summary>
        [Test]
        public void TheLineOfEachIconEndsAtItsTrueTime()
        {
            MatterFile file = MatterFile.Parse(Resources.Load<TextAsset>(MatterLayer.DataPath).text, out _);
            Dictionary<string, double> dates = file.Items.ToDictionary(i => i.Id, i => i.StartYa);
            Dictionary<string, double> epochs = file.Epochs.ToDictionary(e => e.Id, e => e.Ya);
            Dictionary<string, double> want = new Dictionary<string, double>
            {
                ["everything"] = dates["universe"], ["supercluster"] = dates["virgo_supercluster"], ["milky_way"] = dates["milky_way"], ["cloud"] = dates["solar_nebula"],
                ["solar_system"] = epochs["solar_system_forms"], ["rocky"] = epochs["solar_system_forms"], ["sun"] = dates["sun"], ["earth"] = dates["earth"],
                ["village"] = epochs["holocene"], ["you"] = SpaceLaw.PeopleYa
            };
            int lines = 0;
            foreach ((string view, string thing, float u) in MatterBodiesLayer.Ends(file))
            {
                lines++;
                double ya = want[thing];
                if (view == "earth" && thing == "earth")
                {
                    Assert.That(MatterBodiesLayer.StruckYa, Is.LessThan(ya).And.GreaterThan(0.99 * ya), "Theia strikes the young Earth");
                    ya = MatterBodiesLayer.StruckYa;
                }

                Assert.That(DeepTime.YearsAgo(u), Is.EqualTo(ya).Within(0.01).Percent, $"{view}: {thing}");
                ViewPreset preset = ViewPresets.Get(view);
                WarpState warp = preset.Warp();
                Vector3 drawn = GraphWarp.ToWorld(u, GraphStyle.MatterY, 0, warp), true1 = GraphWarp.OnPath(SpaceLaw.For(view, warp).PathAt(DeepTime.ArcD(ya)), 0, GraphStyle.MatterY, warp);
                Vector2 a = SpaceChain.Project(drawn, preset.Pose(), 1920, 1080), b = SpaceChain.Project(true1, preset.Pose(), 1920, 1080);
                Assert.That((a - b).magnitude, Is.LessThan(2), $"{view}: the line of {thing} ends {(a - b).magnitude:0.0} px from its moment");
            }

            Assert.That(lines, Is.GreaterThan(15));
        }

        /// <summary>The search for the places of the icons of the whole graph: each that must stand there does, none lies on another, and none stands in the line of another, on wide
        /// screens and on squarish ones.</summary>
        [Test]
        public void EveryIconHasAPlaceOfItsOwn()
        {
            MatterFile file = MatterFile.Parse(Resources.Load<TextAsset>(MatterLayer.DataPath).text, out _);
            Dictionary<string, float> ends = MatterBodiesLayer.Ends(file).Where(e => e.view == "overview").ToDictionary(e => e.thing, e => e.u);
            // (the size of each, half of its picture and half of its name: px at 1080p, 0 for one that has none there and that the picture can do without)
            (string thing, double size, float half, float name)[] things =
            {
                ("everything", 27, 37, 89), ("supercluster", 24.02, 39, 0), ("milky_way", 20.98, 40, 63), ("cloud", 14.98, 31, 0), ("rocky", 12, 34, 0), ("sun", 9.14, 27, 40),
                ("earth", 7.11, 25, 30), ("village", 3, 29, 0), ("you", 0.2, 29, 0)
            };
            (string _, SpaceLaw law, WarpState warp) = Laws().First(l => l.view == "overview");
            CameraPose pose = ViewPresets.Get("overview").Pose();
            foreach ((float wide, float high) in new[] { (1920f, 1080f), (1280f, 720f), (1600f, 1200f) })
            {
                SpaceChain.Room room = new SpaceChain.Room { Wide = wide, High = high, Ui = Mathf.Min(wide, high) / 1080 };
                room.Keep = room.Part(0.02f, 0.05f, 0.98f, 0.93f);
                List<SpaceChain.Body> bodies = things.Select(t => new SpaceChain.Body
                {
                    Size = t.size, ToU = ends[t.thing], Radius = t.half * room.Ui, Height = t.half * room.Ui, Name = t.name * room.Ui, Needed = t.name > 0
                }).ToList();
                SpaceChain.Place[] places = new SpaceChain.Place[things.Length];
                SpaceChain.Solve(bodies, law, warp, pose, room, places);
                for (int a = 0; a < things.Length; a++)
                {
                    if (places[a].Screen.z <= 0)
                    {
                        Assert.That(bodies[a].Needed, Is.False, $"{things[a].thing} has no place, {wide} by {high}");
                        continue;
                    }

                    Vector2 at = places[a].Screen, end = SpaceChain.Project(GraphWarp.ToWorld(ends[things[a].thing], GraphStyle.MatterY, 0, warp), pose, wide, high);
                    for (int b = 0; b < things.Length; b++)
                    {
                        if (b == a || places[b].Screen.z <= 0) continue;
                        Vector2 other = places[b].Screen;
                        Assert.That((at - other).magnitude, Is.GreaterThan(bodies[a].Radius + bodies[b].Radius), $"{things[a].thing} lies on {things[b].thing}, {wide} by {high}");
                        Assert.That(SpaceChain.FromSegment(other, at, end), Is.GreaterThan(bodies[b].Radius), $"the line of {things[a].thing} runs through {things[b].thing}, {wide} by {high}");
                    }
                }
            }
        }

        /// <summary>Every blade is a thousand times wider than the next, and that is what is said of them.</summary>
        [Test]
        public void EveryBladeIsAThousandTimesWiderThanTheNext() =>
            Assert.That(SpaceShells.All(Load()).Select(b => b.Size), Is.EqualTo(Enumerable.Range(0, 10).Select(i => 3.0 * i)));

        /// <summary>
        /// The lines between two blades count the way from one to the next: as on logarithmic paper, two bright ones at ten and at a hundred times, so that three equal
        /// steps lie between; each says how far it is to the one after it, and the last ends at the next blade.
        /// </summary>
        [Test]
        public void BetweenTwoBladesOneCountsThreeStepsOfTen()
        {
            List<(double above, double next)> lines = BladeForm.Between().ToList();
            double[] bright = lines.Where(l => l.next == 1).Select(l => l.above).ToArray();
            Assert.That(bright, Is.EqualTo(new double[] { 1, 2 }), "the bright lines, in powers of ten above the smaller blade");
            Assert.That(SpaceShells.Step, Is.EqualTo(bright.Length + 1), "so many steps from one blade to the next");
            foreach (double ten in new double[] { 0, 1, 2 })
            for (int times = 2; times < 10; times++)
                Assert.That(lines.Count(l => Math.Abs(l.above - ten - Math.Log10(times)) < 1e-9), Is.EqualTo(1), $"{times} times 10^{ten}");
            Assert.That(lines.Count, Is.EqualTo(26), "and no others");
            double at = Math.Log10(2);
            foreach ((double above, double next) in lines)
            {
                Assert.That(above, Is.EqualTo(at).Within(1e-9), "one after the other");
                at = above + (next == 1 ? Math.Log10(2) : next);
            }

            Assert.That(at, Is.EqualTo(3).Within(1e-9), "the last ends at the next blade");
            // and where they are drawn the three steps are equally far apart along our line, wherever its pace is even
            SpaceLaw clock = SpaceLaw.For("overview", WarpState.Polar);
            double Step(double small) => clock.Along(small, 1.5) - clock.Along(small + 1, 1.5);
            Assert.That(Step(16), Is.EqualTo(Step(15)).Within(1).Percent);
            Assert.That(Step(17), Is.EqualTo(Step(15)).Within(1).Percent);
        }

        /// <summary>A blade hangs straight down from its rim and has no end: what ends is its light, and the mesh reaches far below the last of it.</summary>
        [Test]
        public void ABladeHangsStraightDownAndOnlyItsLightEnds()
        {
            SpaceLaw law = SpaceLaw.For("overview", WarpState.Polar);
            // At each blade's start point (s=0), height starts at 0 for every depth cut
            foreach (float deep in BladeForm.Cuts.Where(d => d >= 0))
            {
                BladeForm.Corner(law, 21, 0f, deep, 1, out _, out _, out float atStart);
                Assert.That(atStart, Is.EqualTo(0f).Within(1e-6f), "every blade starts at zero height at its own start point");
            }

            float prevTipDepth = 0f;
            foreach (float s in new[] { 0.2f, 1f, 2f, (float)law.Ends })
            {
                BladeForm.Corner(law, 21, s, 0, 1, out double along, out double outward, out float rim);
                Assert.That(rim, Is.EqualTo(0), "the rim lies at the height of our own line");
                float grow = BladeForm.DepthGrowth(s / (float)law.Ends);
                foreach (float deep in BladeForm.Cuts.Where(d => d > 0))
                {
                    BladeForm.Corner(law, 21, s, deep, 1, out double a, out double o, out float high);
                    Assert.That((a, o), Is.EqualTo((along, outward)), $"{deep} units down it stands under its rim");
                    Assert.That(high, Is.EqualTo(-deep * grow).Within(1e-4f));
                }
                BladeForm.Corner(law, 21, s, 100f, 1, out _, out _, out float bottom);
                Assert.That(-bottom, Is.GreaterThan(prevTipDepth), "depth grows monotonically along each blade");
                prevTipDepth = -bottom;
            }
            Assert.That(prevTipDepth, Is.EqualTo(100f).Within(1e-4f), "reaches 100m depth at the outer sweep");

            float before = 2;
            for (float deep = 0; deep <= BladeForm.Gone; deep += 1)
            {
                float light = BladeForm.Light(deep) * BladeForm.There(deep);
                Assert.That(light, Is.LessThan(before), $"darker all the way down, {deep} units");
                before = light;
            }

            Assert.That(BladeForm.Light(0) * BladeForm.There(0), Is.EqualTo(1));
            Assert.That(BladeForm.There(20), Is.EqualTo(1), "full opacity near the rim");
            Assert.That(BladeForm.There(95), Is.GreaterThan(0).And.LessThan(0.1f), "fades toward zero approaching 100m depth");
            Assert.That(BladeForm.There(100), Is.EqualTo(0), "opacity reaches zero at 100m depth");
            Assert.That(BladeForm.Cuts.Last(), Is.EqualTo(BladeForm.Gone), "last cut sits at 100m depth");
        }

        /// <summary>What a place says of itself: half the size of the blade that runs through it is how far away things are there.</summary>
        [Test]
        public void HowFarAwayThingsAreIsHalfTheSizeOfTheBladeThere()
        {
            MatterScale scale = new MatterScale(Load());
            SpaceLaw law = SpaceLaw.Now;
            foreach (double size in new double[] { 24, 21, 15, 12 })
            for (double s = 0.2; s < law.Ends; s += 0.4)
            {
                float u = (float)law.ArcAt(law.Along(size, s)), rho = (float)law.Outward(s) / GraphWarp.Current.RhoScale;
                Assert.That(scale.Log10Radius(u, rho), Is.EqualTo(size + Math.Log10(0.5)).Within(2e-3), $"10^{size} m, {s:0.0} e-folds out");
                Assert.That(Math.Pow(10, scale.Log10MetresPerUnit(u, rho)) * (law.Outward(s) + law.Depth), Is.EqualTo(0.5 * Math.Pow(10, size)).Within(1).Percent);
                Assert.That(scale.Holds(u, rho), Is.True);
            }
        }

        /// <summary>"One facet here is about so long": the same share of how far away things are on its blade, wherever it is.</summary>
        [Test]
        public void AFacetIsAsLongAsItsShareOfTheDistance()
        {
            // of what is 1 km across, 500 m away
            Assert.That(Math.Pow(10, SpaceLod.FacetLog10(3)), Is.EqualTo(500 * BladeForm.FacetLong).Within(1e-3).Percent);
            // from one end of a facet to the other the distance outward, counted from the depth of the law, grows by so much
            SpaceLaw law = SpaceLaw.For("overview", WarpState.Polar);
            Assert.That((law.Outward(1.5 + BladeForm.FacetLong) + law.Depth) / (law.Outward(1.5) + law.Depth), Is.EqualTo(Math.Exp(BladeForm.FacetLong)).Within(1e-6));
            Assert.That(BladeForm.Along * BladeForm.FacetLong, Is.GreaterThanOrEqualTo(law.Ends + BladeForm.FacetLong), "the facets reach the tip");
            SpaceLod.Reading reading = new SpaceLod.Reading { Log10Facet = Math.Log10(4.2e20) };
            Assert.That(SpaceLod.Describe(reading, true), Is.EqualTo("One facet here is about 44,000 light-years long."));
        }

        /// <summary>The widths under the names of the blades are round words for the marks of the ruler; what lies between two has the data's own.</summary>
        [Test]
        public void TheWidthsUnderTheNamesAreWhatPeopleSay()
        {
            MatterLayout layout = Load();
            Dictionary<string, string> widths = SpaceShells.All(layout).Concat(SpaceShells.Between(layout)).ToDictionary(b => b.Key, b => b.Width);
            Assert.That(widths["everything"], Is.EqualTo("93 billion light-years"));
            Assert.That(widths["milky_way"], Is.EqualTo("100,000 light-years"));
            Assert.That(widths["sun"], Is.EqualTo("1 million km"));
            Assert.That(widths["earth"], Is.EqualTo("12,700 km"));
            Assert.That(widths["solar_system"], Is.EqualTo("9 billion km"));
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
