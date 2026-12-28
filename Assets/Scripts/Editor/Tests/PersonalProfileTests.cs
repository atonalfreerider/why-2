using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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
            Assert.GreaterOrEqual(p.Financial.IncomePercentile.Value, 0f);
            Assert.LessOrEqual(p.Financial.IncomePercentile.Value, 1f);
            Assert.GreaterOrEqual(p.Motives.FearShare.Value + p.Motives.DesireShare.Value, 0.9f);
            Assert.LessOrEqual(p.Motives.FearShare.Value + p.Motives.DesireShare.Value, 1.1f);
            foreach (var r in p.Rivers)
            {
                Assert.GreaterOrEqual(r.JevCompositeScore.Value, 0f);
                Assert.LessOrEqual(r.JevCompositeScore.Value, 4f);
            }
        }

        [Test]
        public void TheMadeUpPersonReadsAsBefore()
        {
            PersonalProfile p = PersonalProfile.LoadActive(forceSample: true);
            string overview = PersonalPanel.OverviewText(p), decisions = PersonalPanel.DecisionsText(p);
            string ways = PersonalPanel.WaysText(p), story = PersonalPanel.StoryText(p);
            StringAssert.Contains("</b> · age 35 · Austin, Texas", overview);
            StringAssert.Contains("Value Capture <b>≈72/100</b> · Happiness <b>≈79/100</b> · Autonomy <b>≈74/100</b>", overview);
            StringAssert.Contains("Income <b>68%ile</b> · NW <b>$140K</b> · Target Burn <b>$5,200/mo</b>", overview);
            StringAssert.Contains("<b>14.2K</b> followers (domain specialist) · 95 mutuals · <b>4</b> global cloud bridges", overview);
            StringAssert.Contains("(p ≈52%): Econ ≈84%, Happy ≈86%", overview);
            StringAssert.DoesNotContain("not told", overview + decisions + ways + story);
            StringAssert.Contains("Scored by Jev", decisions);
            StringAssert.Contains("Jev Priority 3.8/4 · Happiness 3.4/4", decisions);
            StringAssert.Contains("Scored by Jev", ways);
            StringAssert.Contains("Jev composite <b>3.40/4</b> (Cash 3.7, Pareto 3.1, Auto 3.2)", ways);
            StringAssert.Contains("Econ ≈22% · Happy ≈68% · Jev Leverage 3.1/4", story);
        }

        [Test]
        public void ATypedStoryKeepsOnlyWhatWasTyped()
        {
            string rawTranscript =
                "so i was born in 1991 and in 2013 i graduated college and moved to chicago for an engineering job " +
                "then in 2019 i founded a small automation software consultancy and lost my savings " +
                "and in 2024 i got really tired of client churn and started building an AI workflow tool";

            PersonalProfile p = PersonalProfile.BuildFromNarrative("Jordan Synthetic", 1991, 95000, null, null, 18500, rawTranscript);

            Assert.AreEqual("Jordan Synthetic", p.Identity.DisplayName);
            Assert.AreEqual(1991, p.Identity.BirthYear);
            Assert.AreEqual(95000, p.Financial.AnnualIncome);
            Assert.AreEqual(18500, p.Fame.Followers);
            Assert.IsNull(p.Identity.Age);
            Assert.IsNull(p.Financial.NetWorth);
            Assert.IsNull(p.Financial.MonthlyTargetBurn);
            Assert.IsNull(p.Financial.IncomePercentile);
            Assert.IsFalse(p.Motives.Told);
            Assert.AreEqual("", p.Fame.FameTierId);
            Assert.AreEqual(4, p.Timeline.Count, "one chapter for each year from the birth on");
            foreach (PersonalProfile.LifeChapter c in p.Timeline)
            {
                Assert.LessOrEqual(c.Title.Length, 44);
                StringAssert.Contains(c.Title.TrimEnd('…').Substring(1), c.Summary);
                StringAssert.Contains(c.Summary, rawTranscript);
                Assert.AreEqual("milestone", c.Category);
                Assert.IsNull(c.EconomicLevel);
                Assert.IsNull(c.Happiness);
                Assert.IsNull(c.EndYear);
                Assert.AreEqual("", c.JevCausalRole);
            }
            // a year's words are its own: from its clause to the next year's
            Assert.AreEqual("so i was born in 1991", p.Timeline[0].Summary);
            Assert.AreEqual("in 2013 i graduated college and moved to chicago for an engineering job", p.Timeline[1].Summary);
            Assert.AreEqual("in 2019 i founded a small automation software consultancy and lost my savings", p.Timeline[2].Summary);
            Assert.AreEqual("in 2024 i got really tired of client churn and started building an AI workflow tool", p.Timeline[3].Summary);
            // the year stands before a chapter's name, so the name begins behind it
            Assert.AreEqual("I graduated college and moved to chicago…", p.Timeline[1].Title);
            // a birth that is told counts where no year is typed; a child's is not one's own
            PersonalProfile Told(int? typed, string story) => PersonalProfile.BuildFromNarrative("", typed, null, null, null, null, story);
            Assert.AreEqual(1960, Told(null, "I was born in 1960. In 1978 I went to sea.").Identity.BirthYear);
            Assert.AreEqual(1961, Told(1961, "I was born in 1960. In 1978 I went to sea.").Identity.BirthYear);
            foreach (string another in new[] { "In 2003 our first child was born. In 2009 we moved.", "We had a daughter. Born in 2010, she was early.",
                         "so i was born in ohio and in 1998 i finished school", "I was born in Ohio, my sister in 1985 in Texas." })
                Assert.IsNull(Told(null, another).Identity.BirthYear, another);
            foreach (string own in new[] { "i was born in march 1980 and moved in 1999", "I was born in Ohio in 1980.", "Born 3 May 1980 in Lodz.",
                         "my brother was born in 1978 and i was born in 1980" })
                Assert.AreEqual(1980, Told(null, own).Identity.BirthYear, own);
            Assert.AreEqual("I sat on the town council.", Told(null, "From 2010 to 2014 I sat on the town council.").Timeline[0].Title);
            var written = PersonalProfile.BuildFromNarrative("", null, null, null, null, null,
                "I moved to Boston in 2012. It was cold. Sara and I opened a shop in 2018.");
            Assert.AreEqual("I moved to Boston in 2012. It was cold.", written.Timeline[0].Summary);
            Assert.AreEqual("Sara and I opened a shop in 2018.", written.Timeline[1].Summary);
            // told year by year, without a word or a stop between
            var bare = PersonalProfile.BuildFromNarrative("", null, null, null, null, null,
                "born in a small town in 1985 and in 2004 i learned carpentry then in 2010 i opened a workshop in 2019 i lost the lease");
            Assert.AreEqual("born in a small town in 1985", bare.Timeline[0].Summary);
            Assert.AreEqual("in 2010 i opened a workshop", bare.Timeline[2].Summary);
            Assert.AreEqual("in 2019 i lost the lease", bare.Timeline[3].Summary);
            var mixed = PersonalProfile.BuildFromNarrative("", null, null, null, null, null, "In 2010 I opened a shop. I met Kim in 2012 the year of the flood");
            Assert.AreEqual("I met Kim in 2012 the year of the flood", mixed.Timeline[1].Summary);
            // a sentence with two years and no word between them is told under both
            var shared = PersonalProfile.BuildFromNarrative("", null, null, null, null, null, "In 2010 I opened a shop that closed in 2012.");
            Assert.AreEqual("In 2010 I opened a shop that closed in 2012.", shared.Timeline[0].Summary);
            Assert.AreEqual(shared.Timeline[0].Summary, shared.Timeline[1].Summary);
            Assert.AreEqual(0, p.Rivers.Count + p.Intelligence.Decisions.Count + p.Intelligence.Scenarios.Count);
            Assert.IsNull(p.Intelligence.HappinessScore);
            Assert.AreEqual(PersonalPanel.NothingWorkedOut, PersonalPanel.WaysText(p));
            Assert.AreEqual(PersonalPanel.NothingWorkedOut, PersonalPanel.DecisionsText(p));
            StringAssert.DoesNotContain("Jev", Words(p));
        }

        [Test]
        public void TheMadeUpPersonsNumbersNeverBecomeSomebodysOwn()
        {
            PersonalProfile sample = PersonalProfile.LoadActive(forceSample: true);
            Assert.AreEqual("", string.Concat(PersonalPanel.BoxTexts(sample)), "no box and no story is filled with his");

            // only a name and a story typed over those empty boxes
            PersonalProfile p = PersonalProfile.BuildFromNarrative("Jane Doe", null, PersonalPanel.ReadNumber(""), null, null, null,
                "In 2010 I opened a bakery and in 2016 I sold it");
            Assert.IsNull(p.Identity.BirthYear);
            Assert.IsNull(p.Financial.AnnualIncome);
            Assert.IsNull(p.Financial.NetWorth);
            Assert.IsNull(p.Financial.MonthlyTargetBurn);
            Assert.IsNull(p.Fame.Followers);
            Assert.AreEqual("Jane Doe", PersonalPanel.BoxTexts(p)[0]);
        }

        [Test]
        public void ASpanOfYearsIsOneChapterWithItsEnd()
        {
            foreach ((string story, string said) in new[]
                     {
                         ("In 2010 I finished school and then worked as a nurse 2014-2018.", "2010- In 2010 I finished school | 2014-2018 worked as a nurse 2014-2018."),
                         ("I was born in Ohio in 1991. I studied biology from 2010-2014. I was a nurse from 2014-2018.",
                             "1991- I was born in Ohio in 1991. | 2010-2014 I studied biology from 2010-2014. | 2014-2018 I was a nurse from 2014-2018."),
                         ("I worked at a bank 2014-2018", "2014-2018 I worked at a bank 2014-2018"),
                         ("In 2010 I worked as a nurse. From 2010 to 2014 I sat on the town council.",
                             "2010- In 2010 I worked as a nurse. | 2010-2014 From 2010 to 2014 I sat on the town council."),
                         ("From 1998 to 2002 I studied. From 2002 to 2010 I worked at a bank.",
                             "1998-2002 From 1998 to 2002 I studied. | 2002-2010 From 2002 to 2010 I worked at a bank."),
                         ("Between 1998 and 2002 I studied and in 2005 I left", "1998-2002 Between 1998 and 2002 I studied | 2005- in 2005 I left"),
                         ("2015-2010 was a mistake", "2010- 2015-2010 was a mistake | 2015- 2015-2010 was a mistake"),
                         ("2014", "2014- 2014"),
                     })
                Assert.AreEqual(said, Chapters(story), story);
        }

        static string Chapters(string story) => string.Join(" | ", PersonalProfile.BuildFromNarrative("", null, null, null, null, null, story)
            .Timeline.ConvertAll(c => c.Year + "-" + c.EndYear + " " + c.Summary));

        [Test]
        public void NoStoryStopsTheReading()
        {
            string[] parts =
            {
                "1991", "2004", "2010", "2010", "2012", "2018", "2026", "2029", "in", "from", "to", "and", "then", "between", "until", "-", "–", "/", ",", ".", "!", " ", "  ",
                "I", "we", "moved", "to Boston", "the shop", "$", "2000 euros", "Oak Street", "it was cold", "Sara and I", "3.5", "",
            };
            var dice = new System.Random(7);
            for (int n = 0; n < 4000; n++)
            {
                var story = new System.Text.StringBuilder();
                for (int k = dice.Next(14); k >= 0; k--) story.Append(parts[dice.Next(parts.Length)]).Append(dice.Next(4) == 0 ? "" : " ");
                PersonalProfile p = null;
                Assert.DoesNotThrow(() => p = PersonalProfile.BuildFromNarrative("", dice.Next(3) == 0 ? 1995 : (int?)null, null, null, null, null, story.ToString()), story.ToString());
                foreach (PersonalProfile.LifeChapter c in p.Timeline) Assert.IsNotEmpty(c.Summary, story.ToString());
            }
        }

        [Test]
        public void ANumberThatIsNoYearBecomesNoChapter()
        {
            foreach (string story in new[]
                     {
                         "In 2012 I had 2000 euros", "In 2018 my channel had 1990 followers", "In 2015 we lived at 1999 Oak Street",
                         "In 2010 i took a job for $2000 a month", "In 2011 I earned 2000 a month", "In 2009 I put in 2000 euros",
                     })
            {
                PersonalProfile p = PersonalProfile.BuildFromNarrative("", 1991, null, null, null, null, story);
                Assert.AreEqual(1, p.Timeline.Count, story);
                Assert.AreEqual(story, p.Timeline[0].Summary, "its words are not lost");
            }

            // years stay years, also before the age of twelve; only those before the birth and after this year fall away
            PersonalProfile early = PersonalProfile.BuildFromNarrative("", 1991, null, null, null, null,
                "In 1980 my parents met. In 1998 we moved to Spain. In 2001 my father died. In 2012 people left. In 2029 I will rest.");
            CollectionAssert.AreEqual(new[] { 1998, 2001, 2012 }, early.Timeline.ConvertAll(c => c.Year));
            Assert.AreEqual(1930, PersonalProfile.BuildFromNarrative("", 1930, null, null, null, null, "").Identity.BirthYear);
        }

        [Test]
        public void TypedNumbersAreReadOrLeftAlone()
        {
            Assert.AreEqual(95000, PersonalPanel.ReadNumber("95k"));
            Assert.AreEqual(95000, PersonalPanel.ReadNumber("$95,000"));
            Assert.AreEqual(1200000, PersonalPanel.ReadNumber("1.2m"));
            Assert.AreEqual(-5000, PersonalPanel.ReadNumber("-$5,000"));
            foreach (string unclear in new[] { "", "about 5", "1,2m", "95.000", "€95" }) Assert.IsNull(PersonalPanel.ReadNumber(unclear), unclear);
        }

        /// <summary>A file with things told beside the fields the drawer shows first, and with some the app does not know.</summary>
        const string FullerFile = @"{""identity"":{""displayName"":""Nobody Atall""},""generatedAt"":""2020-01-02"",
            ""financialState"":{""debt"":18000,""secondaryIndustries"":[""bread""]},""fameProfile"":{""following"":310},
            ""motives"":{""dominantFears"":[""being alone""],""dominantDesires"":[""a garden""]},
            ""calendarActivity"":[{""year"":2019,""eventCount"":3}],""jevMeta"":{""model"":""m""},""ofMyOwn"":{""kept"":true}}";

        /// <summary>A life opened while the scene runs finds its own years ahead, never those of another.</summary>
        [Test]
        public void AnOpenedLifeFindsOnlyItsOwnYearsAhead()
        {
            string home = Path.Combine(Path.GetTempPath(), "why-home"), other = Path.Combine(Path.GetTempPath(), "why-other");
            string[] lives = { Path.Combine(home, "profile.json") }, books = { Path.Combine(home, "ahead.json"), Path.Combine(home, "more", "ahead.json") };
            PersonalProfile At(string folder, string file, bool madeUp = false)
            {
                PersonalProfile p = PersonalProfile.Parse(BareFile);
                p.IsSample = madeUp;
                p.SourcePath = Path.Combine(folder, file);
                return p;
            }

            CollectionAssert.AreEqual(new[] { Path.Combine(other, "ahead.json") }, AheadBook.PathsFor(At(other, "profile.json"), lives, books));
            // the life the app finds by itself: beside it first, then wherever the app looks
            string[] own = AheadBook.PathsFor(At(home, "profile.json"), lives, books);
            Assert.AreEqual(3, own.Length);
            Assert.AreEqual(Path.Combine(home, "ahead.json"), own[0]);
            // a second life in the same folder: the book there is not its own
            CollectionAssert.IsEmpty(AheadBook.PathsFor(At(home, "friend.json"), lives, books));
            CollectionAssert.IsEmpty(AheadBook.PathsFor(At(home, "profile.json", true), lives, books));
            CollectionAssert.IsEmpty(AheadBook.PathsFor(PersonalProfile.BuildFromNarrative("Nobody Atall", null, null, null, null, null, "In 2010 I moved."), lives, books));
        }

        [Test]
        public void NothingToldIsCalledNotToldAndSavingLosesNothing()
        {
            PersonalProfile p = PersonalProfile.Parse(FullerFile);
            string overview = PersonalPanel.OverviewText(p);
            StringAssert.Contains("debt $18K", overview);
            StringAssert.Contains("follows 310", overview);
            StringAssert.Contains("Fear: being alone", overview);
            StringAssert.Contains("Wish: a garden", overview);
            StringAssert.DoesNotContain("Money: not told", overview);
            StringAssert.DoesNotContain("Reach: not told", overview);

            string folder = Path.Combine(Path.GetTempPath(), "why-full-" + System.Guid.NewGuid().ToString("N"));
            string file = Path.Combine(folder, "profile.json");
            try
            {
                PersonalProfile.SaveOffline(p, file);
                string saved = File.ReadAllText(file);
                foreach (string held in new[] { "being alone", "a garden", "bread", "calendarActivity", "jevMeta", "ofMyOwn", "\"2020-01-02\"" })
                    StringAssert.Contains(held, saved);
                // read again it is the same life; another's is not, and a typed one is no file's
                PersonalProfile again = PersonalProfile.TryLoadFile(file), typed = PersonalProfile.BuildFromNarrative("Nobody Atall", null, null, null, null, null, "In 2010 I moved.");
                Assert.IsTrue(p.Same(again) && again.Same(p) && p.Same(p));
                Assert.IsFalse(p.Same(PersonalProfile.Parse(BareFile)) || p.Same(typed) || typed.Same(p) || p.Same(null));
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        const string BareFile = @"{""identity"":{""displayName"":""Nobody Atall""},
            ""timeline"":[{""year"":2015,""title"":""A first thing""},{""year"":2019,""title"":""A second thing""}]}";

        /// <summary>All the words of the drawer's four tabs.</summary>
        static string Words(PersonalProfile p) => PersonalPanel.OverviewText(p) + "\n" + PersonalPanel.DecisionsText(p) + "\n" +
                                                   PersonalPanel.WaysText(p) + "\n" + PersonalPanel.StoryText(p);

        static void AssertBare(PersonalProfile p)
        {
            Assert.IsNull(p.Identity.BirthYear);
            Assert.IsNull(p.Identity.Age);
            Assert.AreEqual("", p.Identity.Location + p.Identity.HomeRegion + p.Identity.Bio);
            Assert.IsNull(p.Financial.AnnualIncome);
            Assert.IsNull(p.Financial.MonthlyTargetBurn);
            Assert.IsNull(p.Financial.IncomePercentile);
            Assert.IsNull(p.Fame.Followers);
            Assert.IsNull(p.Intelligence.ValueCaptureScore);
            Assert.IsFalse(p.Motives.Told);
            Assert.AreEqual(2, p.Timeline.Count);
            foreach (PersonalProfile.LifeChapter c in p.Timeline)
            {
                Assert.IsNull(c.EndYear);
                Assert.IsNull(c.EconomicLevel);
                Assert.IsNull(c.Happiness);
                Assert.IsNull(c.JevEconomicLeverage);
                Assert.AreEqual("", c.JevCausalRole + c.Category + c.IndustryId);
            }

            string words = Words(p);
            StringAssert.Contains("not told", words);
            StringAssert.DoesNotContain("Jev", words);
            // no number but the years the file holds
            string plain = Regex.Replace(words, "<[^>]+>", "").Replace("2015", "").Replace("2019", "");
            Assert.IsFalse(Regex.IsMatch(plain, @"\d"), plain);
        }

        [Test]
        public void ABareFileShowsNoNumberAndSavingAddsNone()
        {
            PersonalProfile p = PersonalProfile.Parse(BareFile);
            AssertBare(p);

            string folder = Path.Combine(Path.GetTempPath(), "why-bare-" + System.Guid.NewGuid().ToString("N"));
            string file = Path.Combine(folder, "profile.json");
            try
            {
                PersonalProfile.SaveOffline(p, file, out string kept);
                Assert.IsNull(kept);
                string saved = File.ReadAllText(file);
                StringAssert.DoesNotContain("null", saved);
                StringAssert.DoesNotContain("\"\"", saved);
                StringAssert.DoesNotContain("[]", saved);
                StringAssert.DoesNotContain("{}", saved);
                StringAssert.DoesNotContain("financialState", saved);
                PersonalProfile again = PersonalProfile.TryLoadFile(file);
                AssertBare(again);
                Assert.AreEqual(Words(p), Words(again));

                PersonalProfile.SaveOffline(again, file, out kept);
                Assert.AreEqual(saved, File.ReadAllText(kept), "the file that lay there is kept beside it");
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void JevIsNamedOnlyBesideWhatTheFileHoldsInHisFields()
        {
            PersonalProfile p = PersonalProfile.Parse(@"{""projectsAndRivers"":[
                {""name"":""Scored way"",""jevCompositeScore"":3.1},{""name"":""Other way"",""why"":""because""}],
                ""jevMeta"":{""used"":true,""model"":""m""}}");
            string[] parts = PersonalPanel.WaysText(p).Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries);
            var named = new List<string>();
            foreach (string part in parts)
            {
                if (part.Contains("Jev")) named.Add(part);
            }

            Assert.AreEqual(2, named.Count, "the line under the heading and the one row");
            StringAssert.Contains("Scored by Jev", named[0]);
            StringAssert.Contains("Scored way", named[1]);
            StringAssert.Contains("Jev composite <b>3.10/4</b>", named[1]);
            StringAssert.Contains("<b>Other way</b>\n<size=86%><color=#9AB0C8>because", PersonalPanel.WaysText(p));
            // a verdict is no score: no line under the heading and no number
            PersonalProfile verdict = PersonalProfile.Parse(@"{""projectsAndRivers"":[{""name"":""First""},{""name"":""Second"",""jevVerdict"":""prioritize_now""}]}");
            StringAssert.DoesNotContain("Scored by Jev", PersonalPanel.WaysText(verdict));
            StringAssert.DoesNotContain("2. ", PersonalPanel.WaysText(verdict));
            StringAssert.DoesNotContain("Jev", PersonalPanel.OverviewText(p) + PersonalPanel.DecisionsText(p) + PersonalPanel.StoryText(p));
        }

        [Test]
        public void TheBareMadeUpPersonHasANameABirthYearAndChaptersOnly()
        {
            PersonalProfile whole = PersonalProfile.LoadActive(forceSample: true), p = whole.Bare();
            Assert.AreEqual(whole.Identity.DisplayName, p.Identity.DisplayName);
            Assert.AreEqual(whole.Identity.BirthYear, p.Identity.BirthYear);
            Assert.AreEqual(whole.Timeline.Count, p.Timeline.Count);
            Assert.IsNull(p.Identity.Age);
            Assert.IsNull(p.Financial.IncomePercentile);
            Assert.IsNull(p.Fame.Followers);
            foreach (PersonalProfile.LifeChapter c in p.Timeline) Assert.IsNull(c.EconomicLevel);
            StringAssert.Contains("born 1991", PersonalPanel.OverviewText(p));
            StringAssert.Contains("Money: not told.", PersonalPanel.OverviewText(p));
            StringAssert.Contains("What you fear and want: not told.", PersonalPanel.OverviewText(p));
            StringAssert.DoesNotContain("Jev", Words(p));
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

        /// <summary>What the pictures would stumble over in every frame is refused when the file is read.</summary>
        [Test]
        public void YearsAheadThatAreNotWholeAreRefused()
        {
            const string row = "[1,2,3,4,5]", life = "{\"m\":[1,2],\"f\":\"01\"}";
            string Book(string feet = "[0,1]", string money = "[" + row + "," + row + "]", string lives = "[" + life + "]", string lines = "[\"a\"]", string more = "") =>
                "{\"dates\":[\"Today\",\"Mid 2027\"],\"own\":2416.67,\"chosen\":null,\"ways\":[{\"id\":\"x\",\"short\":null,\"feet\":" + feet + ",\"money\":" + money + ",\"lives\":" + lives +
                ",\"lines\":" + lines + "}]" + more + "}";

            AheadBook whole = AheadBook.Parse(Book(more: ",\"narrow\":[{\"name\":\"n\",\"rows\":null,\"test\":null}]"));
            Assert.AreEqual(2416.67, whole.own, 1e-9, "a month may cost a sum that is not round");
            Assert.AreEqual("", whole.ways[0].@short, "what is null counts as not told");
            Assert.AreEqual(0, whole.narrow[0].rows.Length);
            foreach (string broken in new[]
                     {
                         Book(feet: "[1]"), Book(money: "[" + row + ",[0]]"), Book(money: "[" + row + ",null]"), Book(money: "[" + row + ",[1,2,NaN,4,5]]"), Book(lives: "[{}]"),
                         Book(lives: "[null]"), Book(lives: "[{\"m\":[1]}]"), Book(lines: "[null]"), Book(more: ",\"narrow\":[null]"), Book(more: ",\"heights\":[null]"),
                         Book(more: ",\"narrow\":[{\"rows\":[null]}]"), Book(more: ",\"narrow\":[{\"rows\":[{\"k\":\"a\",\"v\":[null]}]}]")
                     })
                Assert.Throws<InvalidDataException>(() => AheadBook.Parse(broken), broken);
            Assert.Throws<InvalidDataException>(() => AheadBook.Parse(Book().Replace("\"Mid 2027\"", "\"\"")), "a date without a name");
            Assert.IsNull(AheadBook.Parse("{}"));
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
