using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Why.Laws;
using Why.UI;

namespace Why.Tests
{
    /// <summary>What somebody finds who types a word (the search box, without its screen).</summary>
    public class FinderTests
    {
        /// <summary>The words of the owner's message of 27 December 2026 (Tools/laws/find.py), but for two the book has no law for.</summary>
        static readonly string[] Owner =
        {
            "E8", "holofractal", "light cone", "future cone", "equations before the Big Bang", "strong force", "charge of the ion", "atom",
            "expansion of space", "gravity", "galaxy", "star collapse", "solar system", "sexual selection", "sexual diversity",
            "population growth", "cell growth", "pH", "acid", "homeostasis", "multicellular", "shared walls", "resource intensity",
            "predator", "prey", "food chain", "cephalization", "neurons", "brain", "perception", "eye", "light-sensitive", "sensory organs",
            "fossil", "Dawkins", "game theory", "Pareto", "Pareto frontier", "kinship", "kin selection", "division of labour", "roles",
            "insects", "ants", "bees", "queen", "drone", "parental investment", "alpha", "beta", "gamma", "delta", "tribe", "mate value",
            "social market value", "Nash equilibrium", "information asymmetry", "government", "moral code", "supply and demand",
            "organisations", "states", "choke point", "prediction"
        };

        static Finder WithLaws()
        {
            var finder = new Finder();
            finder.AddLaws(LawBook.Load(Resources.Load<TextAsset>(LawBook.Path).text));
            return finder;
        }

        static List<string> Names(Finder finder, string typed) => finder.Find(typed, 7).Select(e => e.Name).ToList();

        [Test]
        public void EveryWordOfTheOwnersMessageFindsSomething()
        {
            Finder finder = WithLaws();
            var nothing = Owner.Where(w => finder.Find(w, 1).Count == 0).ToList();
            Assert.IsEmpty(nothing, "nothing for: " + string.Join(", ", nothing));
        }

        [Test]
        public void TheOwnersWordsLeadToTheirLaws()
        {
            Finder finder = WithLaws();
            foreach ((string word, string first) in new[]
            {
                ("bees", "When to move on"), ("pH", "What holds the sourness"), ("Pareto", "The second city is about half"), ("tribe", "Circles of friends")
            })
            {
                Assert.AreEqual(first, Names(finder, word)[0], word);
            }

            CollectionAssert.AreEqual(new[] { "When to move on", "Sisters closer than daughters" }, Names(finder, "bees"));
        }

        [Test]
        public void EveryWayAWordCanFitInItsOrder()
        {
            var finder = new Finder();
            // from the worst to the best
            finder.Add("Andromarsupial", "a part", Finder.Kind.Person);
            finder.Add("What begins", "begins a further word", Finder.Kind.Person, new[] { "marsupials" });
            finder.Add("What has it", "a further word", Finder.Kind.Person, new[] { "the Mars rover" });
            finder.Add("Marsala wine", "begins a word of the name", Finder.Kind.Person);
            finder.Add("A red world", "a name it is known by", Finder.Kind.Person, new[] { "planets", "Mars, by day" }, null, 1);
            finder.Add("Water on Mars", "a word of the name", Finder.Kind.Person);
            finder.Add("Mars", "the name", Finder.Kind.Person);
            // a part of a word is not asked while something fits better
            CollectionAssert.AreEqual(new[] { "Mars", "Water on Mars", "A red world", "Marsala wine", "What has it", "What begins" }, Names(finder, "mars"));
            CollectionAssert.AreEqual(new[] { "Andromarsupial" }, Names(finder, "romarsupi"));
            Assert.IsEmpty(Names(finder, "roma"), "a few letters in the middle of a word are no word");
        }

        [Test]
        public void TheKindsInTheirTwoOrders()
        {
            var finder = new Finder();
            string[] present = { "Sun people", "Sun goods", "Famous Sun", "Sun King", "Sun Inc", "First sun", "Sun law", "Sun rule", "Sun view", "Sun price", "Sun guess", "Deep moat: Sun" };
            var kinds = new[]
            {
                Finder.Kind.Person, Finder.Kind.Goods, Finder.Kind.Famous, Finder.Kind.Life, Finder.Kind.Firm, Finder.Kind.Moment, Finder.Kind.Law, Finder.Kind.Law, Finder.Kind.View,
                Finder.Kind.Other, Finder.Kind.Guess, Finder.Kind.Last
            };
            for (int i = present.Length - 1; i >= 0; i--) finder.Add(present[i], "", kinds[i]).Proof = present[i] == "Sun law" ? 10 : 0;
            CollectionAssert.AreEqual(present, finder.Find("sun", 20).Select(e => e.Name).ToArray());
            finder.Clock = true;
            CollectionAssert.AreEqual(new[] { "Sun view", "First sun", "Sun King", "Sun law", "Sun rule", "Sun people", "Sun Inc", "Famous Sun", "Sun goods", "Sun price", "Sun guess", "Deep moat: Sun" },
                finder.Find("sun", 20).Select(e => e.Name).ToArray());
        }

        [Test]
        public void OnTheClockWhoIsFamousTodayComesLast()
        {
            var finder = new Finder { Clock = true };
            finder.Add("Roman Reigns", "famous today", Finder.Kind.Famous);
            finder.Add("Rare earths", "raw material", Finder.Kind.Goods);
            finder.Add("Augustus", "a life, 63 BCE", Finder.Kind.Life, new[] { "Romans" });
            finder.Add("Roman peace", "moment", Finder.Kind.Moment, new[] { "rome" });
            finder.Add("Early Earth", "view", Finder.Kind.View, null, "earth");
            finder.Add("Earth", "view", Finder.Kind.View, null, "earth");
            CollectionAssert.AreEqual(new[] { "Roman peace", "Augustus", "Roman Reigns" }, Names(finder, "romans"));
            CollectionAssert.AreEqual(new[] { "Roman peace" }, Names(finder, "rome"));
            CollectionAssert.AreEqual(new[] { "Earth", "Rare earths" }, Names(finder, "earth"));
            // but who types a whole name means it
            Assert.AreEqual("Roman Reigns", Names(finder, "roman reigns")[0]);
            finder.Clock = false;
            CollectionAssert.AreEqual(new[] { "Roman Reigns", "Roman peace", "Augustus" }, Names(finder, "romans"));
        }

        [Test]
        public void AMomentBeforeItsLawsAndAGuessLast()
        {
            Finder finder = WithLaws();
            finder.Add("First World War", "moment", Finder.Kind.Moment);
            finder.Add("War over Taiwan", "could happen", Finder.Kind.Other);
            foreach (bool clock in new[] { true, false })
            {
                finder.Clock = clock;
                var found = finder.Find("war", 30);
                Assert.AreEqual("First World War", found[0].Name);
                int guess = found.FindIndex(e => e.Tag is Law l && l.Grade == LawGrade.Conjecture);
                Assert.IsTrue(guess > found.FindIndex(e => e.Name == "War over Taiwan"), "a guess before what has the word too");
            }
        }

        [Test]
        public void WhatItWasFoundBy()
        {
            Finder finder = WithLaws();
            Finder.Entry bees = finder.Find("bees", 1)[0];
            StringAssert.Contains("bees", bees.By);
            finder.Add("Supply & demand", "law", Finder.Kind.Law);
            Assert.IsNull(finder.Find("supply and demand", 1)[0].By, "its own name has it");
        }

        [Test]
        public void TwoNamesOfOneThingAreFoundOnce()
        {
            var finder = new Finder();
            object land = new object();
            finder.Add("United States", "land", Finder.Kind.Firm, null, land);
            finder.Add("USA", "United States", Finder.Kind.Firm, null, land);
            finder.Add("US", "United States", Finder.Kind.Firm, null, land);
            finder.Add("Austria", "land", Finder.Kind.Firm);
            CollectionAssert.AreEqual(new[] { "US" }, Names(finder, "us"));
        }

        [Test]
        public void APluralIsNoBeginningOfAnotherWord()
        {
            var finder = new Finder();
            foreach (string name in new[] { "Madison Beer", "Ludwig van Beethoven", "Vladimir Lenin", "Khabib Nurmagomedov", "Mark Rober", "David Warner" }) finder.Add(name, "a life", Finder.Kind.Life);
            finder.Add("Where the bee goes", "law", Finder.Kind.Law);
            finder.Add("How a lens bends light", "law", Finder.Kind.Law);
            finder.Add("How often wars come", "law", Finder.Kind.Law);
            finder.Add("When a neuron fires", "law", Finder.Kind.Law);
            CollectionAssert.AreEqual(new[] { "Where the bee goes" }, Names(finder, "bees"));
            CollectionAssert.AreEqual(new[] { "How a lens bends light" }, Names(finder, "lens"));
            CollectionAssert.AreEqual(new[] { "How a lens bends light" }, Names(finder, "lenses"));
            CollectionAssert.AreEqual(new[] { "How often wars come" }, Names(finder, "wars"));
            Assert.IsEmpty(Names(finder, "mars"));
            Assert.AreEqual("Khabib Nurmagomedov", Names(finder, "nurm")[0]);
            // the words before the last one may stand in the plural
            CollectionAssert.AreEqual(new[] { "When a neuron fires" }, Names(finder, "neurons fir"));
        }

        [Test]
        public void OddPluralsAndTheSignForAnd()
        {
            var finder = new Finder();
            finder.Add("A virus finds its way", "law", Finder.Kind.Law);
            finder.Add("Before a crisis", "law", Finder.Kind.Law);
            finder.Add("Natural gas", "raw material", Finder.Kind.Goods);
            finder.Add("Supply and demand", "law", Finder.Kind.Law);
            finder.Add("What causes what", "law", Finder.Kind.Law);
            Assert.AreEqual("A virus finds its way", Names(finder, "viruses")[0]);
            Assert.AreEqual("Before a crisis", Names(finder, "crises")[0]);
            Assert.AreEqual("Natural gas", Names(finder, "gases")[0]);
            Assert.AreEqual("Supply and demand", Names(finder, "supply & demand")[0]);
            Assert.AreEqual("What causes what", Names(finder, "cause")[0]);
        }

        [Test]
        public void APersonComesBeforeWhatOnlyBeginsLikeThem()
        {
            var finder = new Finder();
            finder.Add("Nursery schools", "trade", Finder.Kind.Person);
            finder.Add("Hospital nurse", "a person today", Finder.Kind.Person);
            Assert.AreEqual("Hospital nurse", Names(finder, "nurse")[0]);
            // "A nurse" is the whole name, and comes before a trade that only has the word
            finder.Add("Doctors and nurses", "people", Finder.Kind.Person);
            finder.Add("A nurse", "a person today", Finder.Kind.Person);
            Assert.AreEqual("A nurse", Names(finder, "nurse")[0]);
        }

        [Test]
        public void AShortWordFindsItselfBeforeLongerOnes()
        {
            var finder = new Finder();
            finder.Add("Warm-blooded animals", "moment", Finder.Kind.Moment);
            finder.Add("The world wars", "moment", Finder.Kind.Moment);
            finder.Add("How often wars come", "law", Finder.Kind.Law);
            var found = Names(finder, "war");
            Assert.AreEqual("Warm-blooded animals", found[2]);
        }

        [Test]
        public void ALifeComesBeforeItsLaws()
        {
            Finder finder = WithLaws();
            finder.Add("Isaac Newton", "a life, 1643", Finder.Kind.Life);
            var found = finder.Find("Newton", 7);
            Assert.AreEqual("Isaac Newton", found[0].Name);
            finder.Clock = true;
            Assert.AreEqual("Isaac Newton", Names(finder, "Newton")[0]);
            Assert.IsTrue(found.Count > 1 && found.Skip(1).All(e => e.Note == "law"));
        }

        [Test]
        public void ALawByItsAuthorBeforeWhatOnlyBeginsLikeThem()
        {
            Finder finder = WithLaws();
            finder.Add("Nashville", "city", Finder.Kind.Firm);
            finder.Add("Leopold Aschenbrenner", "a life, 2001", Finder.Kind.Life);
            Assert.AreEqual("nash", ((Law)finder.Find("nash", 7)[0].Tag).id);
            Assert.AreEqual("nash", ((Law)finder.Find("Nash equilibrium", 7)[0].Tag).id);
            Assert.AreEqual("Nashville", Names(finder, "nashv")[0]);
            Assert.AreEqual("tribal-copying", ((Law)finder.Find("asch", 7)[0].Tag).id);
            Assert.AreEqual("Leopold Aschenbrenner", Names(finder, "asche")[0]);
        }

        [Test]
        public void AFirmByItsWholeName()
        {
            var finder = new Finder();
            finder.Add("Deep moat: TSMC", "moat", Finder.Kind.Last);
            finder.Add("TSMC", "firm", Finder.Kind.Firm);
            Assert.AreEqual("TSMC", Names(finder, "tsmc")[0]);
        }

        [Test]
        public void TwoLettersThatAreAWord()
        {
            var found = WithLaws().Find("pH", 7);
            Assert.GreaterOrEqual(found.Count, 2);
            foreach (Finder.Entry e in found) Assert.IsTrue(((Law)e.Tag).words.Split('\u00B7').Concat(new[] { e.Name, ((Law)e.Tag).title }).Any(w => (" " + Finder.Fold(w) + " ").Contains(" ph ")), e.Name);
        }

        [Test]
        public void PluralsAccentsAndHyphens()
        {
            var finder = new Finder();
            finder.Add("Monopoly", "law", Finder.Kind.Law);
            finder.Add("Salary", "law", Finder.Kind.Law);
            finder.Add("Where the bee goes", "law", Finder.Kind.Law);
            finder.Add("S\u00E3o Paulo", "city", Finder.Kind.Firm);
            finder.Add("Light-sensitive cells", "law", Finder.Kind.Law);
            Assert.AreEqual("Monopoly", Names(finder, "monopolies")[0]);
            Assert.AreEqual("Salary", Names(finder, "salaries")[0]);
            Assert.AreEqual("Where the bee goes", Names(finder, "bees")[0]);
            Assert.AreEqual("S\u00E3o Paulo", Names(finder, "sao paulo")[0]);
            Assert.AreEqual("Light-sensitive cells", Names(finder, "light sensitive")[0]);
            Assert.IsEmpty(Names(finder, "x"));
        }
    }
}
