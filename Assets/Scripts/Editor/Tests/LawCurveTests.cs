using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Why.Laws;

namespace Why.Tests
{
    /// <summary>The line of a law's picture, from which its miss is drawn (LawPlot), and what the book sets right as it is read.</summary>
    public class LawCurveTests
    {
        /// <summary>A curve as it comes out of a book of one law.</summary>
        static LawCurve Read(string curve) => LawBook.Load("{\"eras\":[{\"id\":\"t\"}],\"laws\":[{\"id\":\"a\",\"era\":\"t\",\"forms\":[],\"curve\":" + curve + "}]}").laws[0].curve;

        [Test]
        public void EveryLineRunsFromLeftToRight()
        {
            LawCurve c = Read("{\"line\":[[1,0.3],[0,0.9]],\"second\":[[1,0.1],[0,0.2]],"
                + "\"turn\":{\"values\":[\"1\",\"2\"],\"says\":[\"a\",\"b\"],\"start\":0,\"lines\":[[[1,0.3],[0,0.9]],[[0,0.5],[1,0.6]]],\"seconds\":[[[1,0.1],[0,0.2]],[[0,0.4],[1,0.7]]]}}");
            Assert.AreEqual(0.9f, c.At(0), 1e-5f);
            foreach (float[][] l in c.turn.lines.Concat(c.turn.seconds).Append(c.line).Append(c.second)) Assert.Less(l[0][0], l[l.Length - 1][0]);
        }

        [Test]
        public void WhatIsNotWholeIsLeftOut()
        {
            Assert.IsNull(Read("{\"line\":[[0,0.3],[1,0.9]],\"turn\":{\"values\":[\"1\",\"2\"],\"says\":[\"a\",\"b\"],\"start\":0,\"lines\":[[[0,0.3],[1,0.9]],null]}}").turn);
            Assert.IsNull(Read("{\"line\":[[0,0.3],[1,0.9]],\"turn\":{\"values\":[\"1\",\"2\"],\"says\":[\"a\"],\"start\":0,\"lines\":[[[0,0.3],[1,0.9]],[[0,0.3],[1,0.9]]]}}").turn);
            LawCurve bare = Read("{\"line\":[[0,0.3]],\"second\":[null,[1,0.9]]}");
            Assert.AreEqual(0, bare.line.Length);
            Assert.IsNull(bare.second);
        }

        [Test]
        public void WhatRulesInAViewStandsInItsListOfAllOnce()
        {
            LawBook book = LawBook.Load(Resources.Load<TextAsset>(LawBook.Path).text);
            foreach (string view in book.times.Keys)
            {
                List<string> all = book.Times(view).SelectMany(t => t.laws).Select(l => l.id).ToList();
                foreach (Law l in book.In(view)) CollectionAssert.Contains(all, l.id, view);
                Assert.AreEqual(all.Count, all.Distinct().Count(), view);
            }
        }

        [Test]
        public void AViewWithoutTimesHasNoList()
        {
            LawBook book = LawBook.Load("{\"eras\":[{\"id\":\"t\"}],\"laws\":[{\"id\":\"a\",\"era\":\"t\",\"forms\":[]}],\"times\":{\"x\":null}}");
            Assert.AreEqual(0, book.Times("x").Count);
            Assert.AreEqual(0, book.Times("y").Count);
            Assert.AreEqual(0, book.Times(null).Count);
        }

        static LawCurve Curve(params float[][] points) => new LawCurve { line = new[] { new[] { 0f, 0.2f }, new[] { 0.5f, 0.4f }, new[] { 1f, 1f } }, points = points };

        [Test]
        public void TheLineIsReadBetweenItsPointsAndHeldBeyondThem()
        {
            LawCurve c = Curve();
            Assert.AreEqual(0.2f, c.At(0), 1e-5f);
            Assert.AreEqual(0.3f, c.At(0.25f), 1e-5f);
            Assert.AreEqual(0.7f, c.At(0.75f), 1e-5f);
            Assert.AreEqual(0.2f, c.At(-1), 1e-5f);
            Assert.AreEqual(1f, c.At(2), 1e-5f);
        }

        [Test]
        public void AMissIsToldOnlyWhereSomethingStandsOffTheLine()
        {
            Assert.IsFalse(Curve().Misses);
            Assert.IsFalse(Curve(new[] { 0.25f, 0.31f }).Misses);
            Assert.IsTrue(Curve(new[] { 0.25f, 0.31f }, new[] { 0.75f, 0.5f }).Misses);
        }

        [Test]
        public void NothingIsMissedWhereThereIsNoLine()
        {
            var late = new LawCurve { line = new[] { new[] { 0.6f, 0.5f }, new[] { 1f, 0.6f } }, points = new[] { new[] { 0.1f, 0.05f }, new[] { 0.6f, 0.5f } } };
            Assert.IsFalse(late.Reaches(0.1f));
            Assert.IsTrue(late.Reaches(0.59f));
            Assert.IsTrue(late.Reaches(1f));
            Assert.IsFalse(late.Misses);
        }
    }
}
