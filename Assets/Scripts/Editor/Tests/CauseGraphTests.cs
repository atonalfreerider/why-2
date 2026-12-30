using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Why.CauseGraph;

namespace Why.Tests
{
    /// <summary>
    /// The graph of causes (<see cref="CgBook"/>): what it says must hold together, up must mean "rests on", and every body must find back to its place
    /// from wherever a hand, a group or the clock has taken it (<see cref="CgPlaces"/>).
    /// </summary>
    public sealed class CauseGraphTests
    {
        CgBook book;

        [SetUp]
        public void Open()
        {
            CgState.Reset();
            book = CgBook.Load(Resources.Load<TextAsset>(CgBook.Path).text);
            CgBook.Current = book;
        }

        [TearDown]
        public void Shut()
        {
            CgState.Reset();
            CgBook.Current = null;
        }

        IEnumerable<CgNode> Laws => book.nodes.Where(n => n.IsLaw);

        // ---- what the file says

        [Test]
        public void EveryBodyHasANameAndSaysWhatItIs()
        {
            foreach (CgNode n in book.nodes)
            {
                Assert.IsNotEmpty(n.name, n.id);
                if (n.Kind != CgKind.Named) Assert.IsNotEmpty(n.says, n.id);
                Assert.Greater(n.size, 0, n.id);
                Assert.IsTrue(n.Kind == CgKind.Named || (n.wide != null && n.tall != null), n.id);
            }

            Assert.AreEqual(book.nodes.Length, book.nodes.Select(n => n.id).Distinct().Count());
        }

        [Test]
        public void ChemistryLawsAndCommercialSwarmStreamsAreConnected()
        {
            string[] chemistry = { "gibbs", "arrhenius", "proton-force", "strecker-miller", "space-delivery", "water-origin", "peptide-uphill",
                "molecule-lifetime", "replicator-growth", "autocatalytic-sets", "error-threshold", "genetic-code", "membrane-assembly", "mirror-hand", "how-many-others" };
            foreach (string id in chemistry)
            {
                CgNode n = book.Of(id);
                Assert.IsNotNull(n, $"chemistry law '{id}' must stand in graph.json");
                Assert.Greater(n.Below.Length, 0, $"chemistry law '{id}' must stand on lower laws");
            }

            Assert.Greater(book.Of("gibbs").laws, 100, "Gibbs free energy must support life and chemistry above it");
            foreach (string stream in new[] { "migration", "brokerage", "production", "making" })
            {
                CgNode g = book.Of("good:" + stream);
                Assert.IsNotNull(g, $"commercial swarm stream '{stream}' must stand in graph.json");
                Assert.AreEqual(CgKind.Good, g.Kind);
            }

            foreach (string id in new[] { "synapse-wiring", "present-bias", "gossip-ostracism", "male-reproductive-skew", "story-shield", "tail-overweight",
                "loss-aversion", "hormone-state-switch", "anchoring-pull", "availability-bias", "sunk-cost-trap", "endowment-gap",
                "in-group-bias", "confirmation-filter", "halo-spillover", "story-simulation", "status-quo-inertia", "fundamental-blame",
                "framing-flip", "overconfidence-gap", "survivorship-blind" })
            {
                CgNode n = book.Of(id);
                Assert.IsNotNull(n, $"behavioural/evolutionary law '{id}' must stand in graph.json");
                Assert.Greater(n.Below.Length, 0, $"law '{id}' must stand on lower laws");
            }

            foreach (string cause in new[] { "person:*elite-degree-sorting", "person:*ai-thins-credential-moat", "person:*metro-mate-market-rent",
                "person:*fantasy-self-improvement", "firm:*ad-asymmetry-surveillance", "swarm:*agents-erode-ad-asymmetry",
                "person:*luxury-peer-status-signalling", "person:*longevity-youth-fear-spending", "firm:*consulting-diligence-shield",
                "person:*wealth-fantasy-speculation", "state:*nimby-zoning-asset-shield", "person:*witnessed-reputation-altruism",
                "state:*strategic-aid-and-survival-coalitions" })
            {
                CgNode c = book.Of(cause);
                Assert.IsNotNull(c, $"true-desire/fear case cause '{cause}' must stand in graph.json");
                Assert.AreEqual(CgKind.Cause, c.Kind);
                Assert.Greater(c.Below.Length, 0, $"cause '{cause}' must connect to drives and laws");
            }
        }

        [Test]
        public void WhatCannotDoWithoutSomething_NeverComesRoundToItself()
        {
            // take away, again and again, whatever stands on nothing that is left
            var left = book.nodes.Select(n => n.Below.Length).ToArray();
            var free = new Queue<int>(Enumerable.Range(0, left.Length).Where(i => left[i] == 0));
            int gone = 0;
            while (free.Count > 0)
            {
                gone++;
                foreach (int k in book.nodes[free.Dequeue()].Above)
                    if (--left[book.links[k].B] == 0)
                        free.Enqueue(book.links[k].B);
            }

            Assert.AreEqual(book.nodes.Length, gone, string.Join(", ", book.nodes.Where(n => left[n.Index] > 0).Take(8).Select(n => n.id)));
        }

        [Test]
        public void ALawStandsHigherThanAllItStandsOn()
        {
            foreach (CgLink l in book.links.Where(l => l.Kind == CgLinkKind.Stands))
            {
                CgNode under = book.nodes[l.A], over = book.nodes[l.B];
                float hair = under.IsLaw ? -0.02f : 0.002f; // the wants of two players hang at the same height
                Assert.Greater(over.wide[1] + hair, under.wide[1], $"{over.id} on {under.id}, wide");
                Assert.Greater(over.tall[1] + hair, under.tall[1], $"{over.id} on {under.id}, upright");
            }
        }

        [Test]
        public void ABodyIsAsLargeAsWhatRestsOnIt()
        {
            CgNode[] by = Laws.OrderBy(n => n.count).ToArray();
            for (int i = 1; i < by.Length; i++) Assert.GreaterOrEqual(by[i].size, by[i - 1].size - 0.002f, $"{by[i].id} after {by[i - 1].id}");
            foreach (CgNode n in Laws)
            {
                int[] far = book.RestsOn(n.Index);
                Assert.AreEqual(n.laws, book.nodes.Count(m => m.IsLaw && m != n && far[m.Index] > 0), $"laws on {n.id}");
                Assert.AreEqual(n.people, book.nodes.Count(m => m.Kind == CgKind.Cause && far[m.Index] > 0), $"causes on {n.id}");
            }
        }

        [Test]
        public void EveryPlayerHangsBetweenFiveFearsAndFiveWants()
        {
            foreach (CgNode p in book.nodes.Where(n => n.Kind == CgKind.Player))
            {
                CgNode[] drives = book.nodes.Where(n => n.Kind == CgKind.Drive && n.level == p.id).ToArray();
                foreach (int side in new[] { -1, 1 })
                {
                    CgNode[] mine = drives.Where(d => d.side == side).ToArray();
                    Assert.AreEqual(5, mine.Length, p.id);
                    Assert.AreEqual(1, mine.Sum(d => d.share), 0.005f, p.id);
                    Assert.IsTrue(mine.All(d => Math.Sign(d.wide[0] - p.wide[0]) == side), $"{p.id}: fears to the left, wants to the right");
                }

                foreach (CgNode d in drives) Assert.AreEqual(d.id, book.Of(book.Of(d.id).faces) is CgNode other ? other.faces : null, d.id);
            }

            CollectionAssert.AreEquivalent(new[] { "Food", "Collective", "Law", "Shelter", "Sex", "Starvation", "Isolation", "Murder", "Exposure", "Childless" },
                book.nodes.Where(n => n.Kind == CgKind.Drive && n.level == "person").Select(n => n.name));
        }

        [Test]
        public void EveryCauseWorksThroughAWantOrAFear_LiftsOrLowersOneThing_AndHasASource()
        {
            foreach (CgNode c in book.nodes.Where(n => n.Kind == CgKind.Cause))
            {
                Assert.IsTrue(c.Below.Any(k => book.links[k].Kind == CgLinkKind.Through), c.id);
                Assert.AreEqual(1, c.Beside.Count(k => book.links[k].Kind == CgLinkKind.Acts), c.id);
                Assert.IsNotNull(book.Of(c.outcome), c.id);
                Assert.IsTrue(c.side == 1 || c.side == -1, c.id);
                Assert.IsNotEmpty(c.source, c.id);
                Assert.IsNotEmpty(c.against, $"{c.id}: what speaks against it");
            }

            foreach (CgGroup g in book.groups) Assert.AreEqual(g.many, book.nodes.Count(n => n.Group == book.GroupOf(g.id) && n.Kind != CgKind.Outcome && n.Kind != CgKind.Proposal), g.id);
        }

        [Test]
        public void WhatIsForetoldForSwarms_LiesInItsRange()
        {
            CgNode swarm = book.Of("swarm");
            Assert.GreaterOrEqual(swarm.coming.Length, 6);
            foreach (CgComing c in swarm.coming)
            {
                Assert.IsNotEmpty(c.now, c.name);
                Assert.IsNotEmpty(c.why, c.name);
                Assert.IsTrue(c.then.Length > 0 && c.then.All(t => t.at != "" && t.middle != "" && t.low != "" && t.high != ""), c.name);
            }
        }

        // ---- where the bodies are

        static WarpState Everything => ViewPresets.All.First(v => v.Id == "overview").Warp();

        [Test]
        public void OnTheClockALawStandsAtItsMoment_InTheStairOverIt_InTheGraphAtItsPlace([Values(false, true)] bool upright)
        {
            CgPlaces.Build(book, Everything, upright);
            foreach (CgNode n in Laws)
            {
                Vector3 moment = CgPlaces.Moment(n.Index), graph = CgPlaces.World(upright ? n.tall : n.wide);
                Assert.Less((CgPlaces.Rest(n.Index, 0) - moment).magnitude, 1e-4f, n.id);
                Assert.Less((CgPlaces.Rest(n.Index, 1) - graph).magnitude, 1e-4f, n.id);
                Vector3 stair = CgPlaces.Rest(n.Index, 0.5f);
                Assert.AreEqual(graph.y, stair.y, 1e-3f, $"{n.id}: as high as in the graph");
                if (n.ago < 0) continue; // these come out of the white star and have no moment
                Assert.Less(new Vector2(stair.x - moment.x, stair.z - moment.z).magnitude, 1.1f, $"{n.id}: over its moment");
            }
        }

        [Test]
        public void OpenedAndShut_EveryBodyIsBackWhereItWas()
        {
            CgPlaces.Build(book, Everything, false);
            CgState.Snap(CgState.Graph);
            CgPlaces.Settle();
            Vector3[] was = CgPlaces.At.ToArray();
            for (int g = 0; g < book.groups.Length; g++) CgState.Ask(g, true);
            CgState.Snap(CgState.Graph);
            CgPlaces.Settle();
            Assert.IsTrue(CgPlaces.At.Where((p, i) => (p - was[i]).magnitude > 0.05f).Any(), "opening a group makes room");
            Assert.IsTrue(book.nodes.All(n => CgPlaces.Radius[n.Index] > 0), "with everything open every body is there");
            CgState.ShutAll();
            CgState.Snap(CgState.Graph);
            CgPlaces.Settle();
            for (int i = 0; i < was.Length; i++) Assert.Less((CgPlaces.At[i] - was[i]).magnitude, 1e-4f, book.nodes[i].id);
            Assert.IsTrue(book.nodes.All(n => CgPlaces.Radius[n.Index] > 0 == (n.Group < 0)), "what belongs to a group goes with it");
        }

        [Test]
        public void APulledStoneTakesItsNeighboursAlong_AndComesHome()
        {
            CgPlaces.Build(book, Everything, false);
            CgState.Snap(CgState.Graph);
            CgPlaces.Settle();
            CgNode stone = book.Of("reward-learning");
            Vector3 home = CgPlaces.At[stone.Index];
            int near = book.links[stone.Above[0]].B;
            Vector3 there = CgPlaces.At[near];
            CgPlaces.Pull(stone.Index, home + new Vector3(2, 1, 0));
            for (int f = 0; f < 60; f++) CgPlaces.Step(1 / 60f);
            Assert.Less((CgPlaces.At[stone.Index] - home - new Vector3(2, 1, 0)).magnitude, 1e-3f, "it follows the hand");
            Assert.Greater(CgPlaces.At[near].x, there.x + 0.02f, "what stands on it comes along");
            CgPlaces.LetGo();
            for (int f = 0; f < 180; f++) CgPlaces.Step(1 / 60f);
            Assert.Less((CgPlaces.At[stone.Index] - home).magnitude, 0.01f, "home in three seconds");
            Assert.Less((CgPlaces.At[near] - there).magnitude, 0.01f);
        }

        [Test]
        public void TakenAway_WhatRestsOnItFalls_AndComesBack()
        {
            CgPlaces.Build(book, Everything, false);
            CgState.Snap(CgState.Graph);
            CgState.Choose("reward-learning");
            CgState.TakeAway(true);
            int[] far = book.RestsOn(CgState.Chosen);
            for (int f = 0; f < 240; f++) CgPlaces.Step(1 / 60f);
            foreach (CgNode n in book.nodes) Assert.AreEqual(far[n.Index] >= 0 ? 1 : 0, CgPlaces.Fallen[n.Index], 1e-3f, n.id);
            CgState.TakeAway(false);
            for (int f = 0; f < 240; f++) CgPlaces.Step(1 / 60f);
            Assert.IsTrue(CgPlaces.Fallen.All(x => x == 0));
        }

        // ---- what is asked for

        [Test]
        public void ChoosingAHiddenBody_OpensItsGroup_AndTheClockForgetsIt()
        {
            CgNode cause = book.nodes.First(n => n.Kind == CgKind.Cause);
            CgState.Choose(cause.Index);
            Assert.AreEqual(CgState.Graph, CgState.Want);
            Assert.IsTrue(CgState.Asked[cause.Group]);
            CgState.Ask(cause.Group, false);
            Assert.AreEqual(-1, CgState.Chosen, "a shut group lets go of what was chosen in it");
            CgState.Choose("entropy");
            CgState.TakeAway(true);
            CgState.Go(CgState.Clock);
            Assert.AreEqual((-1, false), (CgState.Chosen, CgState.Without));
        }
    }
}
