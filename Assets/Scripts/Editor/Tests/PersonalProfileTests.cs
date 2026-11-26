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
            Assert.AreEqual(4, presets.Count);
            Assert.AreEqual("overview", presets[0].Id);
            foreach (var pr in presets)
            {
                Assert.IsNotEmpty(pr.Title);
                Assert.IsNotEmpty(PersonalPresets.ShortTitle(pr));
            }
        }
    }
}
