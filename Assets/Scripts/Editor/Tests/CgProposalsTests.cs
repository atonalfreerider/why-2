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
        public void MultiAuthorAndCommercialStreamProposalsReadCleanly()
        {
            var faults = new List<string>();
            CgBook book = Book();
            string json = "{\"proposals\":[{\"id\":\"ag-1\",\"name\":\"Foundry\",\"line\":\"Migrate orgs\",\"stream\":\"migration\",\"author\":\"Antigravity\",\"mode\":\"Solo + Swarm\",\"leverage\":\"10x\",\"critique\":\"Beats micro-tools\"}]}";
            List<CgProposal> all = CgProposals.Read(json, book, faults);
            Assert.IsEmpty(faults);
            Assert.AreEqual(1, all.Count);
            Assert.AreEqual("Antigravity", all[0].author);
            Assert.AreEqual("Solo + Swarm", all[0].mode);
            Assert.AreEqual("10x", all[0].leverage);
            Assert.AreEqual("Beats micro-tools", all[0].critique);
            CgProposals.Put(book, all);
            List<CgListed> rows = CgScreenList.Rows(book);
            StringAssert.Contains("Antigravity", rows[0].Stream);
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

        // ------------------------------------------------------------------ the list (order S45)

        static CgBook Listed()
        {
            CgBook book = Book();
            CgProposals.Put(book, CgProposals.Read(Example(), book, new List<string>()));
            CgState.ShutAll();
            CgState.ListGroup = book.GroupOf("streams");
            CgState.Ask(CgState.ListGroup, true);
            CgState.Go(CgState.Graph);
            return book;
        }

        static void Left()
        {
            CgState.ShutAll();
            CgState.Go(CgState.Clock);
            CgState.ListGroup = -1;
        }

        [Test]
        public void TheListHasEveryProposalByRankWithItsStreamAndItsShare()
        {
            try
            {
                CgBook book = Listed();
                List<CgListed> rows = CgScreenList.Rows(book);
                Assert.AreEqual(3, CgScreenList.Count(book));
                Assert.AreEqual(3, rows.Count);
                for (int i = 0; i < rows.Count; i++)
                {
                    Assert.AreEqual(i + 1, rows[i].Rank);
                    Assert.IsNotEmpty(rows[i].Stream);
                    // (the examples are counted anew now and then: the number is read, not written here)
                    CgTries tries = CgProposals.Of(book.nodes[rows[i].Node]).tries;
                    Assert.AreEqual(tries != null && tries.Good ? (100 - tries.year[0]) / 100f : -1, rows[i].Share, 0.001f);
                }

                Assert.That(rows[0].Share, Is.GreaterThan(0).And.LessThan(1));
                Assert.AreEqual("12 in this landscape", CgScreenList.Under(12, false));
                Assert.AreEqual("Examples, made up", CgScreenList.Under(3, true));
                Assert.AreEqual("1 proposal \u203A", CgScreenList.Line(1));
                Assert.AreEqual("12 proposals \u203A", CgScreenList.Line(12));
            }
            finally
            {
                Left();
            }
        }

        [Test]
        public void ARowWithoutTriesHasNoShareAndItsNameIsNoMarkup()
        {
            CgBook book = Book();
            CgProposals.Put(book, CgProposals.Read("{\"proposals\":[{\"id\":\"a\",\"name\":\"<b>x\",\"line\":\"l\",\"stream\":\"checking\"}]}", book, new List<string>()));
            CgListed row = CgScreenList.Rows(book)[0];
            Assert.Less(row.Share, 0);
            StringAssert.DoesNotContain("<", row.Name);
        }

        [Test]
        public void ARowPointsAtItsRingAndARingAtItsRow()
        {
            try
            {
                List<CgListed> rows = CgScreenList.Rows(Listed());
                CgState.PointRow(rows[1].Node);
                Assert.AreEqual(rows[1].Node, CgState.Hot);
                CgState.PointRow(-1);
                Assert.AreEqual(-1, CgState.Hot);
                CgState.Point(rows[2].Node);
                Assert.IsTrue(CgScreenList.Lit(rows[2].Node));
                Assert.IsFalse(CgScreenList.Lit(rows[0].Node));
            }
            finally
            {
                Left();
            }
        }

        [Test]
        public void AnAnswerWithListsInItIsToldInWords()
        {
            var all = CgFace.Fields("{\"days\":3,\"found\":[{\"store\":\"search_index\",\"people\":3}],\"clean\":[\"copy\",\"memory\"],\"sealed\":true,\"price\":null,\"missing\":[]}");
            var told = new List<string>();
            foreach ((string name, string value) in all) told.Add(name + "=" + value);
            Assert.AreEqual("days=3|found=store search_index, people 3|clean=copy, memory|sealed=yes|price=none|missing=none", string.Join("|", told));
            Assert.AreEqual("no object", CgFace.Fields("no object")[0].value);
        }

        [Test]
        public void PutAwayItStaysAwayUntilTheStreamsAreOpenedAnew()
        {
            try
            {
                CgBook book = Listed();
                Assert.IsTrue(CgScreenList.Shows(book, false));
                Assert.IsFalse(CgScreenList.Shows(book, true));
                CgState.ShowList(true);
                Assert.IsTrue(CgScreenList.Shows(book, true));
                CgState.ShowList(false);
                Assert.IsFalse(CgScreenList.Shows(book, false));
                // another group does not bring it back
                CgState.Ask(book.GroupOf("swarm"), true);
                Assert.IsFalse(CgScreenList.Shows(book, false));
                CgState.Ask(CgState.ListGroup, false);
                Assert.IsFalse(CgScreenList.Shows(book, false));
                CgState.Ask(CgState.ListGroup, true);
                Assert.IsTrue(CgScreenList.Shows(book, false));
                Assert.IsFalse(CgScreenList.Shows(book, true));
            }
            finally
            {
                Left();
            }
        }
    }
}
