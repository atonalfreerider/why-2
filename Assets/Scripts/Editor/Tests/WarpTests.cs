using System;
using NUnit.Framework;
using UnityEngine;

namespace Why.Tests
{
    /// <summary>
    /// Everything on the clock is placed by one mapping, in the shader and on the CPU (<see cref="GraphWarp"/>, its arithmetic
    /// compiled by Burst in WarpMath). In every view it must be the path it claims to be, turn back to the place it came from,
    /// and land on the pixel where the camera sees it (<see cref="ScreenMap"/>).
    /// </summary>
    public sealed class WarpTests
    {
        static readonly float[] Arcs = { 0.257f, 0.27f, 0.3f, 0.33f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 0.99f };

        WarpState before;

        [SetUp]
        public void Keep() => before = GraphWarp.Current;

        [TearDown]
        public void Restore() => GraphWarp.Set(before);

        [Test]
        public void WorldPlace_OfTheCurrentWarp_IsTheOneAnyWarpGives()
        {
            foreach (ViewPreset view in ViewPresets.All)
            {
                WarpState w = view.Warp();
                GraphWarp.Set(WarpState.Polar);
                Vector3[] other = Array.ConvertAll(Arcs, u => GraphWarp.ToWorld(u, 0.3f, 1.7f, w));
                GraphWarp.Set(w);
                for (int i = 0; i < Arcs.Length; i++) Assert.AreEqual(0, (GraphWarp.ToWorld(Arcs[i], 0.3f, 1.7f) - other[i]).magnitude, 0, $"{view.Id} at arc {Arcs[i]}");
            }
        }

        /// <summary>A card says a year as history does: 431 BCE is told as 431 BCE, though the clock has a year 0 between the eras.</summary>
        [Test]
        public void Years_AreToldAsHistoryCountsThem()
        {
            const double now = 2026.99;
            string Told(double year) => DeepTime.FormatYearsAgo(DeepTime.YearsAgoFromCalendar(year, now), now);
            Assert.AreEqual("431 BCE", Told(-431));
            Assert.AreEqual("1 BCE", Told(-1));
            Assert.AreEqual("1 CE", Told(1));
            Assert.AreEqual("476 CE", Told(476));
            Assert.AreEqual("1453", Told(1453));
        }

        /// <summary>What a source knows only in steps is told in round years with "about", never with a year that nobody read there.</summary>
        [Test]
        public void Years_KnownInSteps_AreToldRound()
        {
            double now = DeepTime.NowYear;
            string Stream(double year, double step) => new Anchor { Step = step }.When(now - year);
            Assert.AreEqual("about 2000 BCE", Stream(-1976, 50));
            Assert.AreEqual("about 750 BCE", Stream(-726, 50));
            Assert.AreEqual("about 1450", Stream(1474, 50));
            Assert.AreEqual("about 1775", Stream(1774, 25));
            Assert.AreEqual("1774", Stream(1774, 0));
            foreach (double year in new[] { -9999.4, -2999.6, -100.2, -3, 0.4, 7, 1474, 2026.99 })
            {
                foreach (double step in new[] { 1.0, 10, 50, 100 })
                {
                    double told = DeepTime.RoundYear(year, step);
                    Assert.LessOrEqual(Math.Abs(told - year), step, $"{year} in steps of {step}");
                    Assert.AreEqual(told, Math.Round(told), 1e-9);
                }
            }
        }

        [Test]
        public void Normal_StandsSquareOnThePath()
        {
            foreach (ViewPreset view in ViewPresets.All)
            {
                WarpState w = view.Warp();
                foreach (float u in Arcs)
                {
                    Vector3 along = GraphWarp.ToWorld(u + 1e-3f, 0, 0, w) - GraphWarp.ToWorld(u - 1e-3f, 0, 0, w);
                    if (along.magnitude < 1e-3f) continue; // squeezed to a point by the lens
                    Assert.AreEqual(0, Vector3.Dot(along.normalized, GraphWarp.NormalAt(u, w)), 0.02f, $"{view.Id} at arc {u}");
                }
            }
        }

        [Test]
        public void Inverse_LeadsBackToThePlace()
        {
            foreach (ViewPreset view in ViewPresets.All)
            {
                GraphWarp.Set(view.Warp());
                foreach (float u in Arcs)
                {
                    foreach (float rho in new[] { 0f, 0.5f, 2f })
                    {
                        Vector3 at = GraphWarp.ToWorld(u, 0, rho);
                        GraphWarp.Inverse(at, out float back, out float up);
                        // where the path bends round on itself another arc may lie as near: the place is what counts
                        float off = (GraphWarp.ToWorld(back, 0, up) - at).magnitude;
                        Assert.Less(off, 2e-4f * Mathf.Max(1, at.magnitude), $"{view.Id} at arc {u}, rho {rho}: came back to arc {back}, rho {up}");
                    }
                }
            }
        }

        [Test]
        public void ScreenMap_LandsOnTheCamerasPixel()
        {
            GameObject go = new GameObject("WarpTests camera");
            try
            {
                Camera cam = go.AddComponent<Camera>();
                cam.fieldOfView = CameraRig.FieldOfView;
                cam.nearClipPlane = 0.001f;
                System.Random dice = new System.Random(7);
                float Any(float reach) => (float)(dice.NextDouble() * 2 - 1) * reach;
                for (int pose = 0; pose < 20; pose++)
                {
                    go.transform.SetPositionAndRotation(new Vector3(Any(12), Any(12), Any(12)), Quaternion.Euler(Any(80), Any(180), 0));
                    ScreenMap map = new ScreenMap(cam);
                    for (int i = 0; i < 50; i++)
                    {
                        Vector3 p = go.transform.TransformPoint(new Vector3(Any(8), Any(5), 5.5f + Any(5)));
                        Vector3 engine = cam.WorldToScreenPoint(p), own = map.Point(p);
                        float size = Mathf.Max(cam.pixelWidth, Mathf.Abs(engine.x), Mathf.Abs(engine.y));
                        Assert.AreEqual(engine.x, own.x, 1e-4f * size);
                        Assert.AreEqual(engine.y, own.y, 1e-4f * size);
                        Assert.AreEqual(engine.z, own.z, 1e-4f);
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
