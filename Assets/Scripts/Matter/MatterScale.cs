using System;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// What a point of the red tier's plane stands for in metres and years, read off the law that places everything on it
    /// (<see cref="SpaceLaw.Now"/>): at every moment a distance outward is a size, growing exponentially, from our own place at
    /// rho = 0 to the edge of what can be seen. The HUD's probe and the readout of the screen's centre say it in words.
    /// Main thread.
    /// </summary>
    public sealed class MatterScale
    {
        /// <summary>The radius of everything that can be seen today (metres).</summary>
        public const double ObservableRadiusM = 4.4e26;

        /// <summary>The same as a size of <see cref="SpaceLaw"/>: log10 of the metres across.</summary>
        public static readonly double UniverseSize = Math.Log10(2 * ObservableRadiusM);

        static readonly double Half = Math.Log10(0.5);

        /// <summary>A shell with a name: where it stands, its radius then (log10 metres) and what it is.</summary>
        public struct Knot
        {
            public float Rho;
            public double Log10Radius;
            public string Name;
            public bool Bound;
        }

        readonly MatterLayout layout;

        public MatterScale(MatterLayout layout) => this.layout = layout;

        /// <summary>Where the edge of everything that can be seen stands at arc u.</summary>
        public float EnvelopeAt(float u) => SpaceLaw.Now.Rho(u, UniverseSize);

        /// <summary>log10 of the radius (metres) at arc u of what we can see today.</summary>
        public double Log10UniverseRadius(float u) => UniverseSize + Half + MatterLayout.Log10Expansion(u);

        /// <summary>log10 of the radius (metres, at that moment) of the shell at (u, rho); at 0 of our own place.</summary>
        public double Log10Radius(float u, float rho) => SpaceLaw.Then(u, SpaceLaw.Now.SizeAt(u, rho)) + Half;

        /// <summary>Metres per world unit outward at (u, rho): the local scale of the map.</summary>
        public double MetresPerUnit(float u, float rho) => Math.Pow(10, Log10MetresPerUnit(u, rho));

        /// <summary>log10 of <see cref="MetresPerUnit"/>, without forming the power.</summary>
        public double Log10MetresPerUnit(float u, float rho)
        {
            double step = 1e-3 * (rho + SpaceLaw.Now.Reach), at = Log10Radius(u, rho), decades = Math.Max(Log10Radius(u, (float)(rho + step)) - at, 1e-9);
            return at + Math.Log10(Math.Log(10) * decades / step);
        }

        /// <summary>How fast that scale grows outward: the decades it gains over a world unit at (u, rho).</summary>
        public double DecadesPerUnit(float u, float rho)
        {
            float step = 0.02f * (rho + (float)SpaceLaw.Now.Reach), before = Mathf.Min(step, rho);
            return (Log10MetresPerUnit(u, rho + step) - Log10MetresPerUnit(u, rho - before)) / (step + before);
        }

        /// <summary>The smallest body of our lineage whose shell encloses rho at arc u, or everything that can be seen.</summary>
        public Knot Region(float u, float rho)
        {
            double size = SpaceLaw.Now.SizeAt(u, rho);
            for (int i = layout.Path.Count - 1; i > 0; i--)
            {
                MatterBand band = layout.BandOf(layout.Path[i]);
                if (band.Size < size || u > band.UStart || (!band.Extant && u < band.UEnd)) continue;
                return new Knot { Rho = SpaceLaw.Now.Rho(u, band.Size), Log10Radius = SpaceLaw.Then(u, band.Size) + Half, Name = band.Item.DisplayName, Bound = band.Item.Bound };
            }

            return new Knot { Rho = EnvelopeAt(u), Log10Radius = Log10UniverseRadius(u), Name = "observable universe" };
        }

        /// <summary>Years of the clock per world unit along the path at arc u (the map's scale along time).</summary>
        public static double YearsPerUnit(float u)
        {
            const float du = 1e-4f;
            double ya0 = DeepTime.YearsAgo(Mathf.Min(u + du, 1f)), ya1 = DeepTime.YearsAgo(Mathf.Max(u - du, 1e-6f));
            return Math.Abs(ya0 - ya1) / (2 * du * GraphWarp.BasePath.SigmaPerArc);
        }
    }
}
