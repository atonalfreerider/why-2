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
                CollectionAssert.IsOrdered(some.Select(i => b.Grade(i)), about);
                Assert.IsTrue(some.All(i => i.deed.Length > 0 && b.Grade(i) < 2), about);
            }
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
            const string Head = "{\"grades\":{\"strong\":\"a\",\"fair\":\"b\",\"weak\":\"c\",\"fell\":\"d\"},\"records\":{\"good\":\"good\"},\"kinds\":{\"state\":\"S\",\"firm\":\"F\",\"person\":\"P\"},\"forecasters\":[],\"ideas\":[";
            const string Whole = "{\"id\":\"x\",\"about\":\"firm\",\"name\":\"X\",\"grade\":\"fair\",\"tests\":[{\"who\":\"A\",\"year\":2020,\"result\":\"r\",\"for\":-1}]}";
            WinsBook b = WinsBook.Load(Head + Whole + "]}");
            Assert.AreEqual(1, b.ideas.Length);
            Assert.AreEqual(1, b.ideas[0].Against);
            LogAssert.Expect(LogType.Error, "[Why] " + WinsBook.Path + ": 'x' is left out, nobody knows its grade");
            Assert.AreEqual(0, WinsBook.Load(Head + Whole.Replace("fair", "good") + "]}").ideas.Length);
            LogAssert.Expect(LogType.Error, "[Why] " + WinsBook.Path + ": no four grades and three kinds; the picture is left out");
            Assert.IsNull(WinsBook.Load("{}"));
        }
    }
}
