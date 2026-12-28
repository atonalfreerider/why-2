using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Why.Personal;

namespace Why.Tests
{
    /// <summary>
    /// Unit tests for the standardized offline Personal Causality Profile schema and live unpunctuated
    /// transcript parser. Uses strictly the tracked fictional sample (<c>Data/personal/sample-profile.json</c>)
    /// and synthetic inputs — never touches any user's offline personal profile.
    /// </summary>
    public sealed class PersonalProfileTests
    {
        [Test]
        public void FictionalSampleProfileLoadsAndHasCompleteSchema()
        {
            PersonalProfile p = PersonalProfile.LoadActive(forceSample: true);
            Assert.IsNotNull(p, "Fictional sample-profile.json must load from Resources");
            Assert.IsTrue(p.IsSample);
            Assert.AreEqual("1.0", p.SchemaVersion);
            Assert.IsNotEmpty(p.Identity.DisplayName);
            Assert.GreaterOrEqual(p.Identity.BirthYear, 1940);
            Assert.Greater(p.Timeline.Count, 2, "Sample timeline must contain multiple life chapters");
            Assert.GreaterOrEqual(p.Rivers.Count, 2, "Sample must contain candidate economic rivers");
            Assert.GreaterOrEqual(p.Intelligence.Decisions.Count, 2, "Sample must contain ranked 2026-2027 decisions");
            Assert.Greater(p.Intelligence.Scenarios.Count, 1, "Sample must contain branching future scenarios");

            // Sanity-check score bounds
            Assert.GreaterOrEqual(p.Financial.IncomePercentile, 0f);
            Assert.LessOrEqual(p.Financial.IncomePercentile, 1f);
            Assert.GreaterOrEqual(p.Motives.FearShare + p.Motives.DesireShare, 0.9f);
            Assert.LessOrEqual(p.Motives.FearShare + p.Motives.DesireShare, 1.1f);
            foreach (var r in p.Rivers)
            {
                Assert.GreaterOrEqual(r.JevCompositeScore, 0f);
                Assert.LessOrEqual(r.JevCompositeScore, 4f);
            }
        }

        [Test]
        public void BuildFromUnpunctuatedNarrativeExtractsYearsAndProducesBranches()
        {
            string rawTranscript =
                "so i was born in 1991 and in 2013 i graduated college and moved to chicago for an engineering job " +
                "then in 2019 i founded a small automation software consultancy and grew my savings " +
                "and in 2024 i got really tired of client churn and started building an AI workflow tool " +
                "now in 2026 i want to hit ten thousand a month in remote product revenue and live abroad";

            PersonalProfile p = PersonalProfile.BuildFromNarrative(
                "Jordan Synthetic", 1991, 95000, 120000, 5000, 18500, rawTranscript);

            Assert.IsNotNull(p);
            Assert.AreEqual("Jordan Synthetic", p.Identity.DisplayName);
            Assert.AreEqual(1991, p.Identity.BirthYear);
            Assert.AreEqual("domain_specialist", p.Fame.FameTierId);
            Assert.GreaterOrEqual(p.Timeline.Count, 3, "Should extract 2013, 2019, 2024 chapters from unpunctuated prose");
            Assert.GreaterOrEqual(p.Rivers.Count, 2);
            Assert.GreaterOrEqual(p.Intelligence.Decisions.Count, 2);
            Assert.AreEqual(3, p.Intelligence.Scenarios.Count);

            float probSum = 0f;
            foreach (var s in p.Intelligence.Scenarios) probSum += s.Probability;
            Assert.AreEqual(1f, probSum, 0.05f, "Scenario probabilities should sum to ~1");
        }

        [Test]
        public void PersonalPresetsHaveValidOverviewAndUniqueIds()
        {
            var presets = PersonalPresets.Build();
            Assert.AreEqual("overview", presets[0].Id);
            CollectionAssert.AllItemsAreUnique(presets.Select(v => v.Id));
            foreach (LifePicture which in Enum.GetValues(typeof(LifePicture)))
            {
                var view = presets.Find(v => v.Id == PersonalPresets.IdOf(which));
                Assert.IsNotNull(view, which + " has no view");
                Assert.AreEqual(which, PersonalPresets.PictureOf(view));
            }

            foreach (var pr in presets)
            {
                Assert.IsNotEmpty(pr.Title);
                Assert.IsNotEmpty(PersonalPresets.ShortTitle(pr));
            }
        }

        static string MadeUpYears() => Resources.Load<TextAsset>(AheadBook.SamplePath).text;

        [Test]
        public void MadeUpYearsAheadAreWhole()
        {
            AheadBook b = AheadBook.Parse(MadeUpYears());
            Assert.IsNotNull(b);
            Assert.IsTrue(b.sample, "the tracked file must say that nobody is meant");
            Assert.Greater(b.ways.Length, 1);
            Assert.Greater(b.narrow.Length, 0);
            Assert.AreEqual(b.chosen, b.ways[b.Chosen].id);
            foreach (AheadBook.Way w in b.ways)
            {
                Assert.AreEqual(100, w.lives.Length, w.id);
                foreach (AheadBook.Life life in w.lives)
                {
                    Assert.AreEqual(b.dates.Length, life.m.Length, w.id);
                    Assert.AreEqual(b.dates.Length, life.f.Length, w.id);
                }

                foreach (float[] range in w.money)
                {
                    Assert.AreEqual(5, range.Length, w.id);
                    for (int i = 1; i < 5; i++) Assert.LessOrEqual(range[i - 1], range[i], w.id + ": the quarters stand in order");
                }

                // the hundred that are drawn say about the same as the thousands that were lived
                float last = w.lives.Count(l => l.Feet(b.dates.Length - 1)) / 100f;
                Assert.AreEqual(w.feet[b.dates.Length - 1], last, 0.16f, w.id);
            }
        }

        [Test]
        public void MadeUpYearsNeverStandBesideARealLife()
        {
            string made = MadeUpYears(), file = Path.GetTempFileName();
            try
            {
                File.WriteAllText(file, made.Replace("\"sample\":true", "\"sample\":false").Replace("Alex Mercer", "Somebody Synthetic"));
                Assert.AreEqual("Somebody Synthetic", AheadBook.Load(new[] { file }, false, made, out bool unreadable).who, "one's own years beside one's own life");
                Assert.IsFalse(unreadable);
                Assert.AreEqual("Alex Mercer", AheadBook.Load(new[] { file }, true, made, out _).who, "one's own years never beside the made-up life");
                Assert.IsNull(AheadBook.Load(Array.Empty<string>(), false, made, out _), "no made-up years beside one's own life");
                Assert.IsNull(AheadBook.Load(new[] { file + ".nowhere" }, false, made, out unreadable));
                Assert.IsFalse(unreadable, "no file is not a broken file");
                File.WriteAllText(file, "{ \"sample\": false, ");
                Assert.IsNull(AheadBook.Load(new[] { file }, false, made, out unreadable), "a broken file is not made good by the made-up years");
                Assert.IsTrue(unreadable, "a broken file is said to be broken");
            }
            finally
            {
                File.Delete(file);
            }
        }
    }
}
