using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Why.Laws;

namespace Why.Tests
{
    /// <summary>The file behind "Six months" holds together, and its numbers are written as a viewer reads them.</summary>
    public sealed class MonthsTests
    {
        static MonthsBook Book => MonthsBook.Load(Resources.Load<TextAsset>(MonthsBook.Path).text);

        [Test]
        public void EveryLineHasWhatItsPictureNeeds()
        {
            MonthsBook b = Book;
            Assert.Greater(b.end, b.today);
            foreach (MonthsBook.Line l in b.lines)
            {
                Assert.IsTrue(b.groups.Contains(l.group), l.id + ": no group " + l.group);
                Assert.Greater(l.points.Length, 1, l.id);
                if (l.counted)
                {
                    Assert.AreEqual(0, l.eighty.Length, l.id + ": of a counted line nothing is foretold");
                    continue;
                }

                Assert.IsTrue(b.laws.ContainsKey(l.law), l.id + ": no sentence for its law " + l.law);
                Assert.AreEqual(2, l.half.Length, l.id);
                Assert.AreEqual(2, l.eighty.Length, l.id);
                Assert.IsTrue(l.eighty[0] <= l.half[0] && l.half[0] <= l.half[1] && l.half[1] <= l.eighty[1], l.id + ": the half lies in the range");
                if (l.Tens) Assert.Greater(l.eighty[0], 0, l.id + ": a scale of tens has no nought");
                foreach (string id in l.asks) Assert.IsNotNull(b.Asked(id), l.id + ": no question " + id);
            }

            Assert.AreEqual(14, b.lines.Count(l => l.glance > 0));
            foreach (MonthsBook.Ask a in b.asks) Assert.IsTrue(a.said >= 0 && a.said <= 1, a.id);
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4 }, b.asks.Where(a => a.matters > 0).Select(a => a.matters), "four questions have their names at rest");
        }

        [Test]
        public void ACountedLineComesThroughAndHasNothingOfWhatMayCome()
        {
            const string Head = "{\"for\":\"2027-06-30\",\"today\":2026.99,\"end\":2027.494,\"groups\":[\"Robots\"],\"laws\":{},\"asks\":[],\"lines\":[";
            const string Only = "{\"id\":\"r\",\"name\":\"R\",\"counted\":true,\"now\":8,\"middle\":9,\"eighty\":[7,9],\"past\":[[1,2,3,4]],\"points\":[[2024,2],[2025,4],[2026,8]]}";
            MonthsBook b = MonthsBook.Load(Head + Only + "]}");
            MonthsBook.Line l = b.lines[0];
            Assert.AreEqual(0, l.eighty.Length + l.half.Length + l.past.Length, "no range and no marks");
            Assert.AreEqual(0, l.middle);
            Assert.AreEqual("\u00D7 2.0 in a year", MonthsNumbers.Yearly(l));
            l.points = new[] { new[] { 2025.5f, 4f }, new[] { 2026f, 8f } };
            Assert.IsNull(MonthsNumbers.Yearly(l), "no count is a year older");
            Assert.AreEqual(10, Book.lines.Count(x => x.counted));
        }

        /// <summary>The canvas of a wide screen and of a phone, and from where to where the picture of the dates stands on them.</summary>
        static readonly (Vector2 canvas, bool tall, float top, float foot)[] Screens =
        {
            (new Vector2(1920, 1080), false, 166, 904), (new Vector2(500, 889), true, 224, 705), (new Vector2(1728, 1080), false, 166, 904), (new Vector2(1620, 1080), false, 166, 904),
            (new Vector2(1554, 1080), false, 166, 904), (new Vector2(1512, 1080), false, 166, 904), (new Vector2(1440, 1080), false, 166, 904)
        };

        /// <summary>A question leads to the day that answers it, however many days come before; and a line to the days of its questions.</summary>
        [Test]
        public void AQuestionLeadsToTheDayThatAnswersIt()
        {
            MonthsBook b = Book;
            foreach (MonthsBook.Ask a in b.asks)
            {
                List<MonthsBook.Date> set = b.SetFor(a.id, 2);
                Assert.LessOrEqual(set.Count, 2, a.id);
                if (Array.Exists(b.dates, d => d.hangs == a.id && d.day == a.by)) Assert.IsTrue(set.Exists(d => d.day == a.by), a.id + " does not name " + a.by);
            }

            Assert.AreEqual("2027-01-27 2027-06-09", string.Join(" ", b.SetFor("fed-475", 2).ConvertAll(d => d.day)));
            Assert.IsNotEmpty(b.SetFor("rate_fed", 2), "the line is met on the days of its question");
        }

        [Test]
        public void EveryDateHasItsPlateOverItsWeek()
        {
            MonthsBook b = Book;
            Assert.Greater(b.dates.Length, 70);
            foreach ((Vector2 canvas, bool tall, float top, float foot) in Screens)
            {
                MonthsCalendar.Layout l = MonthsCalendar.Of(b, canvas, tall, top, foot);
                for (int i = 0; i < b.dates.Length; i++)
                {
                    Vector2 at = l.At[i];
                    Assert.IsTrue(at.x > l.Left && at.x < l.Right && at.y < l.Ground && at.y - 0.5f * l.Size.y > l.Top - 1, b.dates[i].id + " stands outside");
                    for (int j = 0; j < i; j++) Assert.Greater(Vector2.Distance(at, l.At[j]), Mathf.Min(l.Size.y, l.Size.x), b.dates[i].id + " lies on " + b.dates[j].id);
                }
            }
        }

        [Test]
        public void TheWallGivesItsListsRoomBitByBitAndNeverTurnsOver()
        {
            MonthsBook b = Book;
            (Vector2 canvas, bool tall, float top, float foot) = Screens[1];
            float before = MonthsCalendar.Of(b, canvas, tall, top, foot).Ground;
            for (int i = 1; i <= 10; i++)
            {
                MonthsCalendar.Layout l = MonthsCalendar.Of(b, canvas, tall, top, foot, false, 1 - i / 10f);
                Assert.That(l.Ground - before, Is.InRange(0, 40), "no jump");
                before = l.Ground;
            }

            Assert.Greater(MonthsCalendar.Of(b, canvas, tall, top, top + 100).Pitch, 0, "too little room");
        }

        [Test]
        public void NoTwoNamesAtRestLieOnOneAnother()
        {
            MonthsBook b = Book;
            foreach ((Vector2 canvas, bool tall, float top, float foot) in Screens)
            {
                MonthsCalendar.Layout l = MonthsCalendar.Of(b, canvas, tall, top, foot);
                for (int i = 0; i < b.dates.Length; i++)
                {
                    Assert.AreEqual(b.dates[i].named, l.Names[i] != null, b.dates[i].id + " (" + canvas + ")");
                    MonthsCalendar.Name name = l.Names[i];
                    if (name == null) continue;
                    Assert.IsTrue(name.Box.xMin >= (tall ? 10 : 24) && name.Box.xMax <= canvas.x - (tall ? 10 : 24) && name.Box.yMax <= foot + 8, b.dates[i].id + " too near an edge");
                    if (tall) Assert.GreaterOrEqual(name.Box.height, 44, "a target for a finger");
                    for (int j = 0; j < b.dates.Length; j++)
                    {
                        if (j == i || l.Names[j] == null) continue;
                        Assert.IsFalse(name.Box.Overlaps(l.Names[j].Box), b.dates[i].id + " on " + b.dates[j].id);
                        Assert.IsFalse(MonthsCalendar.Crosses(name.Lead, l.Names[j].Box), b.dates[i].id + ": its hairline runs through " + b.dates[j].id);
                    }
                }
            }
        }

        [Test]
        public void EveryPageSaysItsAnswer()
        {
            MonthsBook b = Book;
            foreach (string page in b.groups.Concat(new[] { "At a glance", "Dates", "Yes or no" })) Assert.IsTrue(b.titles.ContainsKey(page), page);
            foreach (MonthsBook.Date d in b.dates)
            {
                Assert.IsTrue(b.sure.ContainsKey(d.sure), d.id);
                Assert.IsTrue(d.hangs.Length == 0 || b.Of(d.hangs) != null || b.Asked(d.hangs) != null, d.id + ": nothing called " + d.hangs);
            }
        }

        [Test]
        public void AValueBetweenTwoCountsLiesOnItsScale()
        {
            MonthsBook.Line l = new MonthsBook.Line { scale = "log", points = new[] { new[] { 2025f, 1f }, new[] { 2026f, 100f } } };
            Assert.AreEqual(10, MonthsBook.At(l, 2025.5f), 0.01f);
            Assert.AreEqual(100, MonthsBook.At(l, 2027), 0.01f);
            Assert.IsTrue(float.IsNaN(MonthsBook.At(l, 2024)));
        }

        [Test]
        public void NumbersAreWrittenInTheirOwnUnit()
        {
            MonthsBook.Line minutes = new MonthsBook.Line { unit = "minutes", now = 2416, middle = 4583, eighty = new[] { 3120f, 7930f } };
            Assert.AreEqual("40.3 hours", MonthsNumbers.Now(minutes), "nobody can feel two thousand minutes");
            Assert.AreEqual("76 hours", MonthsNumbers.Middle(minutes));
            Assert.AreEqual(("52", "130"), MonthsNumbers.Range(minutes));
            Assert.AreEqual(("\u00D7 1.9", "(1.3 to 3.3)"), MonthsNumbers.Factor(minutes));
            Assert.AreEqual("7.1 minutes", MonthsNumbers.Told(minutes, 7.1f));
            Assert.AreEqual("1 hour", MonthsNumbers.Told(minutes, 60));
            // a count in thousands that has grown past a thousand of them is said in millions
            MonthsBook.Line jobs = new MonthsBook.Line { unit = "thousand people", now = 2351, middle = 2349, eighty = new[] { 2318f, 2380f } };
            Assert.AreEqual("2.351 million people", MonthsNumbers.Now(jobs));
            Assert.AreEqual(("2.318", "2.380"), MonthsNumbers.Range(jobs));
            // less than a dollar is said in cents; what it cost before may be dollars
            MonthsBook.Line price = new MonthsBook.Line { unit = "dollars for a million pieces of words", now = 0.175f, middle = 0.1226f, eighty = new[] { 0.005805f, 0.175f } };
            Assert.AreEqual("17.5 cents for a million pieces of words", MonthsNumbers.Now(price));
            Assert.AreEqual("12", MonthsNumbers.Middle(price, false));
            Assert.AreEqual("60 dollars", MonthsNumbers.Told(price, 60));
            Assert.AreEqual("for a million pieces of words", MonthsNumbers.Over(price));
            // a unit that explains the number is said after "now"
            MonthsBook.Line adverts = new MonthsBook.Line { unit = ", where February 2020 was 100", now = 82, middle = 85.9f, eighty = new[] { 78.8f, 93.8f } };
            Assert.AreEqual("82 now, where February 2020 was 100", MonthsNumbers.Today(adverts));
        }

        [Test]
        public void ARangeEndsWhereARecordStandsAndNeverAtAll()
        {
            MonthsBook.Line task = new MonthsBook.Line { unit = "minutes", now = 2416, middle = 5886, eighty = new[] { 2416f, 52530f } };
            Assert.AreEqual(("40.3", "880"), MonthsNumbers.Range(task), "a record cannot fall");
            MonthsBook.Line exam = new MonthsBook.Line { unit = "of 100", scale = "share", now = 86.6f, middle = 98.61f, eighty = new[] { 86.6f, 100f } };
            Assert.AreEqual(("86.6", "nearly 100"), MonthsNumbers.Range(exam));
        }

        [Test]
        public void ANumberBetweenTwoIsRoundedUpFromItsOwnDigits()
        {
            // in single precision both lie a hair lower
            Assert.AreEqual("51.9", MonthsNumbers.Digits(51.85f, 3));
            Assert.AreEqual("45.6", MonthsNumbers.Digits(45.55f, 3));
            Assert.AreEqual("2,416", MonthsNumbers.Digits(2416f, 4));
            Assert.AreEqual("0", MonthsNumbers.Digits(0f, 3));
        }

        [Test]
        public void PowersOfTenAreWrittenAsSuch()
        {
            StringAssert.StartsWith("1 \u00D7 10<sup>", MonthsNumbers.Digits(9.9999998e26, 4), "not ten times the power below");
            StringAssert.Contains(">27<", MonthsNumbers.Digits(9.9999998e26, 4));
            StringAssert.DoesNotContain("^", MonthsNumbers.Raised("A training run of more than 10^27 calculations is known."));
            Assert.AreEqual("The best mark on <nobr>ARC-AGI-3</nobr> is 95 per cent or more.", MonthsNumbers.Raised("The best mark on ARC-AGI-3 is 95 per cent or more."));
        }

        [Test]
        public void TheNamesStandInTheOrderOneReads()
        {
            MonthsBook.Line firms = new MonthsBook.Line { unit = "of 100", scale = "share", now = 24.7f, middle = 25.74f, eighty = new[] { 17.82f, 35.65f } };
            Assert.AreEqual("\u00D7 1.04", MonthsNumbers.Factor(firms).middle);
        }

        [Test]
        public void ALineThatCannotBeDrawnIsLeftOut()
        {
            const string Head = "{\"for\":\"2027-06-30\",\"today\":2026.99,\"end\":2027.494,\"groups\":[\"Work\"],\"laws\":{},\"asks\":[],\"lines\":[";
            const string Whole = "{\"id\":\"a\",\"name\":\"A\",\"now\":2,\"middle\":3,\"half\":[2,4],\"eighty\":[1,5],\"asks\":null,\"past\":null,\"points\":[[2025,1],[2026,2],[2027.2,9]]}";
            MonthsBook b = MonthsBook.Load(Head + Whole + "]}");
            Assert.AreEqual(1, b.lines.Length);
            Assert.AreEqual(2, b.lines[0].points.Length, "what is dated after today was not counted");
            Assert.IsNotNull(b.lines[0].asks);

            LogAssert.ignoreFailingMessages = true;
            Assert.AreEqual(1, MonthsBook.Load(Head + Whole + "," + Whole.Replace("\"half\":[2,4],", "") + "," + Whole.Replace("\"now\":2", "\"now\":0") + "," + Whole.Replace("[[2025,1],[2026,2],[2027.2,9]]", "null") + "]}").lines.Length);
            Assert.IsNull(MonthsBook.Load(Head.Replace("2027-06-30", "soon") + Whole + "]}"), "no day");
            Assert.IsNull(MonthsBook.Load(Head.Replace("2027.494", "2026.5") + Whole + "]}"), "the last day is not after today");
            Assert.IsNull(MonthsBook.Load("{}"));
            LogAssert.ignoreFailingMessages = false;
        }

        [Test]
        public void AUnitGivesWayWhereThereIsNoRoom()
        {
            MonthsBook.Line words = new MonthsBook.Line { unit = "trillion pieces of words a month", now = 3200, middle = 11600, eighty = new[] { 1430f, 94000f } };
            Assert.AreEqual("12,000 trillion pieces of words a month", MonthsNumbers.Middle(words, 60));
            Assert.AreEqual("12,000", MonthsNumbers.Middle(words, 35), "half a unit is another unit");
            MonthsBook.Line steps = new MonthsBook.Line { unit = "steps", now = 9.4e26f, middle = 9.4e26f, eighty = new[] { 9.4e26f, 1.5e27f } };
            StringAssert.EndsWith(" steps", MonthsNumbers.Middle(steps, 20), "signs of how letters look are no letters");
        }

        [Test]
        public void AChanceIsNeverQuiteNoneOrAll()
        {
            Assert.AreEqual("less than 1 of 100", MonthsNumbers.Chance(0));
            Assert.AreEqual("41 of 100", MonthsNumbers.Chance(0.41f));
            Assert.AreEqual("more than 99 of 100", MonthsNumbers.Chance(0.994f));
        }

        [Test]
        public void AYearWithItsFractionIsADay()
        {
            Assert.AreEqual("30 June 2027", MonthsNumbers.Day(2027.494f));
            Assert.AreEqual("3 September 2026", MonthsNumbers.Day(2026.672f));
            Assert.AreEqual("30 June 2027", MonthsNumbers.Day("2027-06-30"));
        }

        [Test]
        public void NamesPushOneAnotherApart()
        {
            float[] at = { 10, 11, 12, 100 };
            MonthsLayer.Apart(at, 20, 0, 200);
            for (int i = 1; i < at.Length; i++) Assert.GreaterOrEqual(at[i] - at[i - 1], 20 - 1e-3f);
            Assert.AreEqual(100, at[3], 1e-3f);
        }
    }
}
