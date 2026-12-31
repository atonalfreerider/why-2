using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using Why.Laws;

namespace Why.Tests
{
    /// <summary>
    /// The laws that go along with the story (the book's "tour", "first" and "over"): every law named is in the book, and every stop, moment and
    /// turning point it stands at exists, so that none of them is silently left out.
    /// </summary>
    public sealed class AlongTests
    {
        static LawBook Book() => LawBook.Load(Resources.Load<TextAsset>(LawBook.Path).text);

        static HashSet<string> Ids(string file, string list)
        {
            TextAsset text = Resources.Load<TextAsset>(file);
            Assert.IsNotNull(text, file + " is missing");
            HashSet<string> ids = new HashSet<string>();
            foreach (JToken t in (JArray)JObject.Parse(text.text)[list]) ids.Add((string)t["id"]);
            return ids;
        }

        [Test]
        public void EveryStopOfTheTourIsThereWithItsLaw()
        {
            LawBook book = Book();
            HashSet<string> stops = Ids("Data/Walkthrough/tour", "steps");
            Assert.Greater(book.tour.Count, 0);
            foreach (KeyValuePair<string, string> at in book.tour)
            {
                Assert.IsTrue(stops.Contains(at.Key), "no stop is called " + at.Key);
                Assert.IsNotNull(book.OfStop(at.Key), at.Key + " names a law the book does not have: " + at.Value);
            }
        }

        [Test]
        public void EveryFirstMomentIsThereWithItsLaw()
        {
            LawBook book = Book();
            HashSet<string> moments = Ids("Data/matter", "epochs");
            Assert.Greater(book.first.Count, 0);
            foreach (KeyValuePair<string, string> at in book.first)
            {
                Assert.IsTrue(moments.Contains(at.Key), "no moment is called " + at.Key);
                Assert.IsNotNull(book.OfFirst(at.Key), at.Key + " names a law the book does not have: " + at.Value);
            }
        }

        [Test]
        public void EveryMomentOverAViewIsThereWithItsLaw()
        {
            LawBook book = Book();
            HashSet<string> points = Ids("Data/causes", "nodes");
            Assert.Greater(book.over.Count, 0);
            foreach (KeyValuePair<string, List<List<string>>> view in book.over)
            {
                Assert.IsTrue(book.views.ContainsKey(view.Key), "no view is called " + view.Key);
                List<(string moment, Law law)> here = book.Over(view.Key);
                Assert.AreEqual(view.Value.Count, here.Count, view.Key + " names a law the book does not have");
                foreach ((string moment, Law _) in here) Assert.IsTrue(points.Contains(moment), "no turning point is called " + moment);
            }
        }

        [Test]
        public void TheEquationsOnTheWhiteLineAndTheProposalsAreInTheBook()
        {
            LawBook book = Book();
            foreach (string id in Why.Laws.RootsLayer.FirstLaws) Assert.IsNotNull(book.Of(id)?.formula, id + " has no formula to hang");
            foreach ((string _, string words, string law) in Why.UI.HudLegend.Proposed) Assert.IsNotNull(book.Of(law), words + " opens a law the book does not have");
        }

        [Test]
        public void UnderItAllStandTheLawsFromBeforeTime()
        {
            LawBook book = Book();
            foreach (string view in book.views.Keys)
            {
                List<(LawEra era, List<Law> laws)> times = book.TimesFromTheStart(view);
                Assert.AreEqual(LawBook.BeforeTime, times[0].era.id, view);
                Assert.Greater(times[0].laws.Count, 0, view);
                for (int i = 1; i < times.Count; i++) Assert.AreNotEqual(LawBook.BeforeTime, times[i].era.id, view + " lists it twice");
            }
        }
    }
}
