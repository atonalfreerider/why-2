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
            finder.Add("Warm-blooded animals", "moment", Finder.Kind.Law);
            finder.Add("The world wars", "moment", Finder.Kind.Law);
            finder.Add("How often wars come", "law", Finder.Kind.Law);
            var found = Names(finder, "war");
            Assert.AreEqual("Warm-blooded animals", found[2]);
        }

        [Test]
        public void ALifeComesBeforeItsLaws()
        {
            Finder finder = WithLaws();
            finder.Add("Isaac Newton", "life", Finder.Kind.Person);
            var found = finder.Find("Newton", 7);
            Assert.AreEqual("Isaac Newton", found[0].Name);
            Assert.IsTrue(found.Count > 1 && found.Skip(1).All(e => e.Note == "law"));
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
