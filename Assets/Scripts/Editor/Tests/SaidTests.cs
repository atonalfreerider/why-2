using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Why.Laws;

namespace Why.Tests
{
    /// <summary>
    /// "What we said" (<see cref="SaidBook"/>): every locked forecast is there once, what has not been read says nothing about
    /// who was nearer, and nothing that has been read stands on the far side of the curtain of today.
    /// </summary>
    public sealed class SaidTests
    {
        [Test]
        public void EveryForecastStandsOnceAndOnTheRightSideOfToday()
        {
            TextAsset text = Resources.Load<TextAsset>(SaidBook.Path);
            Assert.IsNotNull(text, "Data/frontier/said.json is missing");
            SaidBook book = SaidBook.Load(text.text);
            Assert.AreEqual(106, book.plates.Count(p => p.edition == 0), "the register of 22 December");
            Assert.AreEqual(522, book.plates.Count(p => p.edition == 1), "the forecasts of 27 December");
            Assert.AreEqual(book.plates.Length, book.plates.Select(p => p.edition + p.id).Distinct().Count(), "a forecast twice");
            foreach (SaidBook.Plate p in book.plates)
            {
                Assert.IsTrue(book.groups.Any(g => g.id == p.group), p.id + " is in no group");
                Assert.AreEqual(p.came != null, p.nearer.HasValue, p.id + ": who was nearer belongs to what came, and only to it");
                if (p.came != null) Assert.LessOrEqual(p.month, book.asof, p.id + " was read after today");
                Assert.IsNotEmpty(p.name, p.id);
                Assert.IsNotEmpty(p.ask, p.id);
                Assert.IsNotEmpty(p.who, p.id);
            }
        }
    }
}
