using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Why.Laws;

namespace Why.Tests
{
    /// <summary>The file behind "What holds" is what its pictures need: a room for every idea, a floor, a record for everybody who foretells.</summary>
    public sealed class WinsTests
    {
        static WinsBook Book => WinsBook.Load(Resources.Load<TextAsset>(WinsBook.Path).text);

        [Test]
        public void EveryIdeaHasARoomAFloorAndTests()
        {
            WinsBook b = Book;
            CollectionAssert.AreEqual(new[] { "strong", "fair", "weak", "fell" }, b.Grades, "the best tested first");
            CollectionAssert.AreEqual(new[] { "state", "firm", "person" }, b.Kinds, "from above to below");
            Assert.AreEqual(b.ideas.Length, b.ideas.Select(i => i.id).Distinct().Count(), "no idea twice");
            foreach (WinsBook.Idea i in b.ideas)
            {
                Assert.Greater(i.tests.Length, 0, i.id);
                Assert.IsNotEmpty(i.claim, i.id);
                Assert.LessOrEqual(i.name.Length, 40, i.id + ": a name that stands at a plate");
                CollectionAssert.IsOrdered(i.tests.Select(t => t.year), i.id + ": the oldest first");
            }
        }

        [Test]
        public void FourteenNamesAtFirstEightThatHoldAndSixThatFell()
        {
            WinsBook b = Book;
            Assert.AreEqual(8, b.ideas.Count(i => i.first && b.Grade(i) == 0));
            Assert.AreEqual(6, b.ideas.Count(i => i.first && b.Grade(i) == 3));
            Assert.AreEqual(14, b.ideas.Count(i => i.first));
        }

        [Test]
        public void InTimesOfChangeEveryKindHasAdviceTheBestTestedFirst()
        {
            WinsBook b = Book;
            foreach (string about in b.Kinds)
            {
                var some = b.Changing(about);
                Assert.GreaterOrEqual(some.Count, 5, about);
                CollectionAssert.IsOrdered(some.Select(i => 100 * b.Grade(i) + i.Against - i.For), about + ": by grade, then by how many more tests speak for it");
                Assert.IsTrue(some.All(i => i.deed.Length > 0 && b.Grade(i) < 2), about);
                Assert.IsTrue(some.Take(5).All(i => i.For > i.Against), about + ": none of the first is as much refuted as borne out");
            }
        }

        [Test]
        public void WhatEverybodyCallsItLeadsToTheIdea()
        {
            WinsBook b = Book;
            foreach (string name in new[] { "five forces", "blue ocean strategy", "marshmallow test", "10,000 hours", "resource curse", "creative destruction" })
                Assert.AreEqual(1, b.ideas.Count(i => i.known.Contains(name)), name);
            // the name of its subject, or of something near it, leads there too, but the card does not say that the idea is known by it
            foreach (string subject in new[] { "mergers and acquisitions", "regulatory capture", "salary negotiation" })
            {
                Assert.AreEqual(1, b.ideas.Count(i => i.Also.Contains(subject)), subject);
                Assert.AreEqual(0, b.ideas.Count(i => i.known.Contains(subject)), subject);
            }

            Assert.IsTrue(b.ideas.SelectMany(i => i.known.Concat(i.sought)).All(k => k.Trim().Length > 0 && !k.Contains("|")));
        }

        [Test]
        public void WhoForetoldBadlyHasNoStatements()
        {
            WinsBook b = Book;
            foreach (WinsBook.Voice v in b.voices.Where(v => b.Record(v) > 1)) Assert.AreEqual(0, v.says.Length, v.id);
        }

        [Test]
        public void WhatCannotBeDrawnIsLeftOut()
        {
            const string Head = "{\"grades\":{\"strong\":\"a\",\"fair\":\"b\",\"weak\":\"c\",\"fell\":\"d\"},\"records\":{\"good\":\"good\",\"mixed\":\"m\",\"poor\":\"p\",\"not scored\":\"n\"},\"kinds\":{\"state\":\"S\",\"firm\":\"F\",\"person\":\"P\"},\"forecasters\":[],\"ideas\":[";
            const string Whole = "{\"id\":\"x\",\"about\":\"firm\",\"name\":\"X\",\"grade\":\"fair\",\"tests\":[{\"who\":\"A\",\"year\":2020,\"result\":\"r\",\"for\":-1}]}";
            WinsBook b = WinsBook.Load(Head + Whole + "]}");
            Assert.AreEqual(1, b.ideas.Length);
            Assert.AreEqual(1, b.ideas[0].Against);
            LogAssert.Expect(LogType.Error, "[Why] " + WinsBook.Path + ": 'x' is left out, nobody knows its grade");
            Assert.AreEqual(0, WinsBook.Load(Head + Whole.Replace("fair", "good") + "]}").ideas.Length);
            LogAssert.Expect(LogType.Error, "[Why] " + WinsBook.Path + ": no four grades, four records and three kinds; the picture is left out");
            Assert.IsNull(WinsBook.Load("{}"));
        }

        [Test]
        public void WhatIsNullInTheFileIsAsIfItWereNotThere()
        {
            const string Text = "{\"grades\":{\"strong\":\"a\",\"fair\":\"b\",\"weak\":\"c\",\"fell\":\"d\"},\"records\":{\"good\":\"g\",\"mixed\":\"m\",\"poor\":\"p\",\"not scored\":\"n\"},\"kinds\":{\"state\":\"S\",\"firm\":\"F\",\"person\":\"P\"},"
                + "\"ideas\":[{\"id\":\"x\",\"about\":\"firm\",\"name\":\"X\",\"grade\":\"fair\",\"when\":null,\"url\":null,\"known_as\":null,\"sought_as\":null,\"tests\":[{\"who\":\"A\",\"year\":2020,\"cases\":null,\"result\":\"r\",\"url\":null,\"for\":1},null]}],"
                + "\"forecasters\":[{\"id\":\"y\",\"name\":\"Y\",\"grade\":\"good\",\"says\":null,\"counts\":[{\"by\":null,\"result\":\"r\",\"against\":null,\"says_what\":null,\"url\":null}]}]}";
            WinsBook b = WinsBook.Load(Text);
            Assert.AreEqual("", b.ideas[0].when);
            Assert.AreEqual("", b.ideas[0].tests.Single().cases);
            Assert.AreEqual("", b.voices[0].counts.Single().against);
            Assert.AreEqual("", b.voices[0].counts.Single().saysWhat);
            Assert.AreEqual(0, b.ideas[0].known.Length + b.ideas[0].sought.Length);
            Assert.AreEqual(0, b.voices[0].says.Length);
        }

        [Test]
        public void EveryRowStandsOnOneSheet([Values(40, 54, 71, 17, 1)] int of, [Values(1, 7, 8, 9, 14, 17)] int most)
        {
            int[] filled = Enumerable.Range(0, WinsSheets.Count(of, most)).SelectMany(k => Enumerable.Range(k * most, Mathf.Min(most, of - k * most))).ToArray();
            CollectionAssert.AreEqual(Enumerable.Range(0, of), filled);
            int[] even = WinsSheets.Even(of, most);
            Assert.AreEqual(of, even.Sum());
            Assert.LessOrEqual(even.Max() - even.Min(), 1);
            Assert.LessOrEqual(even.Max(), most);
        }

        [Test]
        public void AsManyRowsAsFit()
        {
            Assert.AreEqual(7, WinsSheets.Fit(454, 60, 9), "a short window that stands upright");
            Assert.AreEqual(9, WinsSheets.Fit(562, 60, 9), "a phone");
            Assert.AreEqual(1, WinsSheets.Fit(10, 60, 9), "one always");
            Assert.AreEqual("17 of 59", WinsSheets.Says(16, 1, 59));
            Assert.AreEqual("1 to 14 of 71", WinsSheets.Says(0, 14, 71));
        }
    }
}
