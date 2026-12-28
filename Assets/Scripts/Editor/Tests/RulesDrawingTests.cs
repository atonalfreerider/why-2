using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Why.Laws;

namespace Why.Tests
{
    /// <summary>
    /// The drawing of the rules (<see cref="RootsData"/>): its middle is E8, 240 points each joined to its 56 nearest and the same again after a turn
    /// by a thirtieth; every law of the book is written in it or counted where its kind says how many more there are, and has its equation in the near look
    /// at its question; and the view's camera counts from the same Big Bang as the layouts.
    /// </summary>
    public sealed class RulesDrawingTests
    {
        static RootsData Load()
        {
            TextAsset text = Resources.Load<TextAsset>(RootsData.Path);
            Assert.IsNotNull(text, "Data/laws/shapes.json is missing");
            RootsData data = RootsData.Load(text.text);
            Assert.IsNotNull(data);
            return data;
        }

        static LawBook Book() => LawBook.Load(Resources.Load<TextAsset>(LawBook.Path).text);

        [Test]
        public void ItsMiddleIsE8()
        {
            RootsData d = Load();
            Assert.AreEqual(240, d.Points.Length);
            Assert.AreEqual(6720 * 2, d.Edges.Length);
            HashSet<(int, int)> edges = new HashSet<(int, int)>();
            int[] joined = new int[240];
            for (int e = 0; e < d.Edges.Length; e += 2)
            {
                int a = Mathf.Min(d.Edges[e], d.Edges[e + 1]), b = Mathf.Max(d.Edges[e], d.Edges[e + 1]);
                Assert.IsTrue(a != b && edges.Add((a, b)), $"edge {a} to {b} is there twice");
                joined[a]++;
                joined[b]++;
            }

            foreach (int n in joined) Assert.AreEqual(RootsData.Neighbours, n);
            // a turn by a thirtieth of a circle takes every edge to an edge
            int Turn(int p) => p / RootsData.Around * RootsData.Around + (p + 1) % RootsData.Around;
            foreach ((int a, int b) in edges) Assert.IsTrue(edges.Contains((Mathf.Min(Turn(a), Turn(b)), Mathf.Max(Turn(a), Turn(b)))));
            Assert.AreEqual(0, d.Points[d.Outer(Vector2.up)].x, 1e-4f, "one point of the outermost ring stands at the top, where the Big Bang is");
        }

        [Test]
        public void ALightFindsItsWayThroughIt()
        {
            RootsData d = Load();
            int[] way = new int[16];
            int from = d.Outer(Vector2.right), to = d.Outer(Vector2.up), n = d.Through(from, to, way);
            Assert.IsTrue(n > 1 && way[0] == from && way[n - 1] == to);
            for (int i = 1; i < n; i++) Assert.IsTrue(Array.IndexOf(d.Near, way[i], way[i - 1] * RootsData.Neighbours, RootsData.Neighbours) >= 0, "each step is an edge");
            Assert.IsTrue(way[d.Through(from, -1, way) - 1] < RootsData.Around, "the way in ends on the innermost ring");
        }

        [Test]
        public void EveryLawHasItsPlace()
        {
            RootsData d = Load();
            LawBook book = Book();
            foreach (string shape in new[] { "wide", "tall" })
            {
                RootsData.Layout whole = d.Of("rules-" + shape);
                foreach (LawForm f in book.forms)
                {
                    Assert.IsTrue(whole.eqs.ContainsKey(RootsData.KindKey + f.id), $"{f.id} has no equation, {shape}");
                    int left = Array.FindAll(book.laws, l => l.forms[0] == f.id && !whole.eqs.ContainsKey(l.id)).Length;
                    Assert.AreEqual(left, whole.more.TryGetValue(f.id, out float[] more) ? (int)more[5] : 0, $"laws of {f.id} that are not written, {shape}");
                }

                foreach (Law l in book.laws)
                {
                    RootsData.Layout near = d.Of($"near-{shape}-{d.questions[d.QuestionOf(l.forms[0])].id}");
                    Assert.IsTrue(near.eqs.ContainsKey(l.id) && near.names.ContainsKey(l.id), $"{l.id} is not written in its near look, {shape}");
                }
            }
        }

        [Test]
        public void TheCameraCountsFromTheSameBigBang()
        {
            RootsData d = Load();
            foreach (bool tall in new[] { false, true })
            {
                RootsData.Layout l = d.Of(tall ? "rules-tall" : "rules-wide");
                Vector2 middle = new Vector2(l.corner[0] + l.size[0] * 0.5f, l.corner[1] - l.size[1] * 0.5f);
                Assert.Less((middle - RootsFrame.Middle(tall)).magnitude, 0.05f);
                Assert.AreEqual(0, l.star[1] + l.star[2], 0.05f, "the topmost point of E8 is the Big Bang");
            }
        }
    }
}
