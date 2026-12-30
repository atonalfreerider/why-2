using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Why.CauseGraph;

namespace Why.Tests
{
    /// <summary>The reading of proposals (order S43): missing fields, unknown streams, broken files, and nothing of a file in any line that is told.</summary>
    public sealed class CgProposalsTests
    {
        const string Secret = "MUSTNOTBESEEN";

        static CgBook Book() => CgBook.Load(Resources.Load<TextAsset>(CgBook.Path).text);

        static string Example() => Resources.Load<TextAsset>(CgProposals.SamplePath).text;

        static string Bare(string id, string stream) => "{\"id\":\"" + id + "\",\"name\":\"" + Secret + "\",\"line\":\"" + Secret + "\",\"stream\":\"" + stream + "\"}";

        [Test]
        public void TheExampleReadsWholeAndItsIdsAreInTheGraph()
        {
            var faults = new List<string>();
            CgBook book = Book();
            List<CgProposal> all = CgProposals.Read(Example(), book, faults);
            Assert.IsEmpty(faults);
            Assert.AreEqual(3, all.Count);
            foreach (CgProposal p in all)
                foreach (CgShare s in p.pushed_by) Assert.IsNotNull(book.Of(s.drive), s.drive);
        }

        [Test]
        public void AllButIdNameLineAndStreamMayBeMissing()
        {
            var faults = new List<string>();
            List<CgProposal> all = CgProposals.Read("{\"proposals\":[" + Bare("a", "reputation") + ",{\"id\":\"b\",\"name\":\"n\",\"line\":\"l\",\"stream\":\"checking\"," +
                                                   "\"marks\":null,\"first_30_days\":[null],\"sources\":[null],\"surprise\":{}}]}", Book(), faults);
            Assert.IsEmpty(faults);
            Assert.AreEqual(2, all.Count);
            Assert.IsEmpty(all[1].first_30_days);
            Assert.IsNotNull(all[1].marks);
        }

        [Test]
        public void AFaultIsToldByItsPlaceAndNotByItsWords()
        {
            var faults = new List<string>();
            string text = "{\"proposals\":[" + Bare("a", Secret) + ",{\"id\":\"" + Secret + "\"}," + Bare("c", "reputation") + "," + Bare("c", "reputation") + ",\"" + Secret + "\"]}";
            List<CgProposal> all = CgProposals.Read(text, Book(), faults);
            Assert.AreEqual(1, all.Count);
            Assert.AreEqual(4, faults.Count);
            StringAssert.Contains("number 1 names a stream", faults[0]);
            foreach (string f in faults) StringAssert.DoesNotContain(Secret, f);
        }

        [Test]
        public void ABrokenOwnFileGivesTheExampleAndOneLineWithoutItsContents()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "why-proposals-" + Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "proposals.json");
            try
            {
                foreach (string broken in new[] { "{\"proposals\":[{\"name\":\"" + Secret, "{\"" + Secret + "\":1}", "[\"" + Secret + "\"]" })
                {
                    File.WriteAllText(path, broken);
                    var said = new List<string>();
                    var loud = new List<bool>();
                    List<CgProposal> all = CgProposals.Load(new[] { path }, Example(), Book(), false, (bad, line) =>
                    {
                        said.Add(line);
                        loud.Add(bad);
                    }, out bool own);
                    // a file that cannot be read is an error; that the example shows instead is not
                    CollectionAssert.AreEqual(new[] { true, false }, loud);
                    Assert.IsFalse(own);
                    Assert.AreEqual(3, all.Count);
                    Assert.AreEqual(2, said.Count);
                    StringAssert.Contains("could not be read", said[0]);
                    foreach (string line in said)
                    {
                        StringAssert.DoesNotContain(Secret, line);
                        StringAssert.DoesNotContain(folder, line);
                    }
                }

                File.WriteAllText(path, "{\"note\":\"" + Secret + "\",\"proposals\":[" + Bare("a", "reputation") + "]}");
                var told = new List<string>();
                List<CgProposal> mine = CgProposals.Load(new[] { path }, Example(), Book(), false, (bad, line) => told.Add(line), out bool isOwn);
                Assert.IsTrue(isOwn);
                Assert.AreEqual(1, mine.Count);
                CollectionAssert.AreEqual(new[] { "proposals: an own file" }, told);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void APictureRunReadsNoOwnFileUnlessOneIsNamedByAWholePath()
        {
            Assert.IsEmpty(CgProposals.Paths(true, new[] { "app", "-screenshots", "/x" }, "/home"));
            Assert.IsEmpty(CgProposals.Paths(true, new[] { "app", CgProposals.Switch, "relative.json" }, "/home"));
            Assert.IsEmpty(CgProposals.Paths(true, new[] { "app", CgProposals.Switch }, "/home"));
            CollectionAssert.AreEqual(new[] { "/a/mine.json" }, CgProposals.Paths(true, new[] { "app", CgProposals.Switch, "/a/mine.json" }, "/home"));
            CollectionAssert.AreEqual(new[] { Path.Combine("/home", "proposals.json") }, CgProposals.Paths(false, new[] { "app" }, "/home"));
        }

        [Test]
        public void SixRingsAtOneThroatStayBetweenTheNarrowPlaceAndTheSellers()
        {
            CgBook book = Book();
            var six = new List<string>();
            for (int i = 0; i < 6; i++) six.Add(Bare("p" + i, "reputation"));
            CgProposals.Put(book, CgProposals.Read("{\"proposals\":[" + string.Join(",", six) + "]}", book, new List<string>()));
            CgNode good = book.Of("good:reputation");
            float before = 0;
            for (int i = 0; i < 6; i++)
            {
                CgNode n = book.Of("proposal:p" + i);
                float far = Vector2.Distance(new Vector2(n.wide[0], n.wide[1]), new Vector2(good.wide[0], good.wide[1]));
                Assert.Greater(far, before);
                Assert.LessOrEqual(far, CgProposals.LastRing + 0.001f);
                before = far;
            }
        }

        [Test]
        public void RingsStandOneBehindTheOtherTheBestNearest()
        {
            CgBook book = Book();
            CgProposals.Put(book, CgProposals.Read(Example(), book, new List<string>()));
            CgNode good = book.Of("good:reputation"), first = book.Of("proposal:record-of-sellers"), second = book.Of("proposal:deposit-promise");
            float Far(CgNode n) => Vector2.Distance(new Vector2(n.wide[0], n.wide[1]), new Vector2(good.wide[0], good.wide[1]));
            Assert.Less(Far(first), Far(second));
            Assert.AreEqual(CgKind.Proposal, first.Kind);
            Assert.AreEqual(book.GroupOf("streams"), first.Group);
        }
    }
}
