using NUnit.Framework;
using UnityEngine;
using Why.Director;
using Why.Frontier;

namespace Why.Tests
{
    public sealed class GenesisAndGlobeTests
    {
        [Test]
        public void GenesisUnfold_StartsPureE8ThenAdvancesMonotonicallyThroughAllThreeTiers()
        {
            const float sigmaLife = 12f, sigmaHandoff = 24f, frontEnd = 36f;

            GenesisFlight.UnfoldSample start = GenesisFlight.EvaluateUnfold(0f, sigmaLife, sigmaHandoff, frontEnd);
            Assert.Less(start.Front, 0f, "At u=0 nothing of the graph should be revealed yet");
            Assert.AreEqual(0f, start.BladePeel, 1e-4f, "Cosmos blades stay closed during pure E8 opening");
            Assert.Greater(start.E8Bloom, 2f, "E8 must glow strongly in HDR at opening");
            Assert.AreEqual(1f, start.E8Center, 1e-4f, "E8 starts centered at the Big Bang");
            Assert.AreEqual(0f, start.Pullback, 1e-4f);

            float prevFront = start.Front;
            float prevPeel = start.BladePeel;
            for (int i = 1; i <= 100; i++)
            {
                float u = i / 100f;
                GenesisFlight.UnfoldSample s = GenesisFlight.EvaluateUnfold(u, sigmaLife, sigmaHandoff, frontEnd);
                Assert.IsFalse(float.IsNaN(s.Front) || float.IsNaN(s.BladePeel) || float.IsNaN(s.Pullback));
                Assert.GreaterOrEqual(s.Front, prevFront - 1e-4f, $"Front must be monotonic at u={u:0.00}");
                Assert.GreaterOrEqual(s.BladePeel, prevPeel - 1e-4f, $"BladePeel must be monotonic at u={u:0.00}");
                prevFront = s.Front;
                prevPeel = s.BladePeel;
            }

            GenesisFlight.UnfoldSample midCosmos = GenesisFlight.EvaluateUnfold(0.42f, sigmaLife, sigmaHandoff, frontEnd);
            Assert.Greater(midCosmos.BladePeel, 0.2f);
            Assert.Less(midCosmos.BladePeel, 0.9f);

            GenesisFlight.UnfoldSample midBio = GenesisFlight.EvaluateUnfold(0.70f, sigmaLife, sigmaHandoff, frontEnd);
            Assert.Greater(midBio.Front, sigmaLife);
            Assert.Less(midBio.Front, sigmaHandoff);

            GenesisFlight.UnfoldSample end = GenesisFlight.EvaluateUnfold(1f, sigmaLife, sigmaHandoff, frontEnd);
            Assert.AreEqual(frontEnd, end.Front, 1e-3f);
            Assert.AreEqual(1f, end.BladePeel, 1e-3f);
            Assert.AreEqual(1f, end.Pullback, 1e-3f);
            Assert.AreEqual(0f, end.E8Showcase, 1e-3f);
            Assert.IsTrue(end.ShowPeople);
        }

        [Test]
        public void SpiralRail_MatchesEndpointsAndStaysFinite()
        {
            CameraPose[] knots =
            {
                new CameraPose { Target = new Vector3(0, 0, -4), Yaw = 0, Pitch = 60, Distance = 20 },
                new CameraPose { Target = new Vector3(-4, 0, 0), Yaw = -20, Pitch = 50, Distance = 10 },
                new CameraPose { Target = new Vector3(0, 0.5f, 4), Yaw = 0, Pitch = 52, Distance = 9 },
                new CameraPose { Target = new Vector3(4, 1f, -6), Yaw = 12, Pitch = 48, Distance = 11 }
            };

            CameraPose a = GenesisFlight.SampleRail(knots, 0f);
            CameraPose b = GenesisFlight.SampleRail(knots, 1f);
            Assert.Less(Vector3.Distance(a.Target, knots[0].Target), 1e-4f);
            Assert.Less(Vector3.Distance(b.Target, knots[knots.Length - 1].Target), 1e-4f);
            Assert.AreEqual(knots[0].Distance, a.Distance, 1e-3f);
            Assert.AreEqual(knots[knots.Length - 1].Distance, b.Distance, 1e-3f);

            for (int i = 0; i <= 40; i++)
            {
                CameraPose p = GenesisFlight.SampleRail(knots, i / 40f);
                Assert.IsFalse(float.IsNaN(p.Target.x) || float.IsNaN(p.Yaw) || float.IsNaN(p.Pitch) || float.IsNaN(p.Distance));
                Assert.Greater(p.Distance, 0.5f);
            }
        }

        [Test]
        public void FrontierGlobe_IsIdentityAtZeroAndExactSphereAtOne()
        {
            FrontierGlobe.Reset();
            Assert.AreEqual(0f, FrontierGlobe.Globe, 1e-5f);
            Assert.AreEqual(1f, FrontierGlobe.Spikes, 1e-5f);

            Vector3 sample = new Vector3(-2.4f, 0.35f, 1.1f);
            Assert.AreEqual(sample, FrontierGlobe.Wrap(sample, 0f, 0f), "Globe=0 must preserve flat West-to-East coordinates exactly");

            Vector3 onSphere = FrontierGlobe.Wrap(new Vector3(FrontierGlobe.CentreX + 2.5f, 0f, FrontierGlobe.CentreZ - 0.8f), 1f, 0f);
            Vector3 center = new Vector3(FrontierGlobe.CentreX, FrontierGlobe.DefaultRadius * 0.92f, FrontierGlobe.CentreZ - 0.15f);
            Assert.AreEqual(FrontierGlobe.DefaultRadius, Vector3.Distance(onSphere, center), 1e-3f, "Globe=1 at y=0 must lie on exact sphere radius");

            // Continuity from 0 -> 1 without spikes or NaNs
            Vector3 prev = FrontierGlobe.Wrap(sample, 0f, 0f);
            for (int i = 1; i <= 50; i++)
            {
                Vector3 cur = FrontierGlobe.Wrap(sample, i / 50f, 0.4f);
                Assert.IsFalse(float.IsNaN(cur.x) || float.IsNaN(cur.y) || float.IsNaN(cur.z));
                Assert.Less(Vector3.Distance(prev, cur), 0.35f, $"Discontinuity detected at step {i}");
                prev = cur;
            }

            Mesh ocean = FrontierGlobe.BuildOceanSphere(16, 8);
            Assert.Greater(ocean.vertexCount, 100);
            Assert.Greater(ocean.triangles.Length, 300);
            Object.DestroyImmediate(ocean);
        }
    }
}
