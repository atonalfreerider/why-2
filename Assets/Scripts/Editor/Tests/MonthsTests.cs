using System.Linq;
using NUnit.Framework;
using UnityEngine;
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
                Assert.IsTrue(b.laws.ContainsKey(l.law), l.id + ": no sentence for its law " + l.law);
                Assert.Greater(l.points.Length, 1, l.id);
                Assert.AreEqual(2, l.half.Length, l.id);
                Assert.AreEqual(2, l.eighty.Length, l.id);
                Assert.IsTrue(l.eighty[0] <= l.half[0] && l.half[0] <= l.half[1] && l.half[1] <= l.eighty[1], l.id + ": the half lies in the range");
                if (l.Tens) Assert.Greater(l.eighty[0], 0, l.id + ": a scale of tens has no nought");
                foreach (string id in l.asks) Assert.IsNotNull(b.Asked(id), l.id + ": no question " + id);
            }

            Assert.AreEqual(14, b.lines.Count(l => l.glance > 0));
            foreach (MonthsBook.Ask a in b.asks) Assert.IsTrue(a.said >= 0 && a.said <= 1, a.id);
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
            Assert.AreEqual("2,416 minutes", MonthsNumbers.Now(minutes));
            Assert.AreEqual("4,600 minutes", MonthsNumbers.Middle(minutes));
            Assert.AreEqual(("3,100", "7,900"), MonthsNumbers.Range(minutes));
            Assert.AreEqual(("\u00D7 1.9", "(1.3 to 3.3)"), MonthsNumbers.Factor(minutes));
            // a count in thousands that has grown past a thousand of them is said in millions
            MonthsBook.Line jobs = new MonthsBook.Line { unit = "thousand people", now = 2351, middle = 2349, eighty = new[] { 2318f, 2380f } };
            Assert.AreEqual("2.351 million people", MonthsNumbers.Now(jobs));
            Assert.AreEqual(("2.318", "2.380"), MonthsNumbers.Range(jobs));
        }

        [Test]
        public void AUnitGivesWayWhereThereIsNoRoom()
        {
            MonthsBook.Line words = new MonthsBook.Line { unit = "trillion pieces of words a month", now = 3200, middle = 11600, eighty = new[] { 1430f, 94000f } };
            Assert.AreEqual("12,000 trillion pieces of words a month", MonthsNumbers.Middle(words, 60));
            Assert.AreEqual("12,000 trillion pieces of words", MonthsNumbers.Middle(words, 35));
            Assert.AreEqual("12,000 trillion pieces", MonthsNumbers.Middle(words, 26));
            Assert.AreEqual("12,000", MonthsNumbers.Middle(words, 3));
            Assert.AreEqual("3,200 trillion", MonthsNumbers.Now(words, 16));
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
