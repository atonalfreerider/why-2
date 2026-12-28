using System;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// What a point of the red tier's plane stands for in metres and years, read off the law that places the blades on it (<see cref="SpaceLaw.Now"/>):
    /// every place beside our line lies on the blade of one size, and half of that size is how far away things are there. The HUD's probe and the
    /// readout of the screen's centre say it in words. Main thread.
    /// </summary>
    public sealed class MatterScale
    {
        /// <summary>The radius of everything that can be seen today (metres).</summary>
        public const double ObservableRadiusM = 4.4e26;

        /// <summary>The same as a size of <see cref="SpaceLaw"/>: log10 of the metres across.</summary>
        public static readonly double UniverseSize = Math.Log10(2 * ObservableRadiusM);

        static readonly double Half = Math.Log10(0.5);

        readonly MatterLayout layout;

        public MatterScale(MatterLayout layout) => this.layout = layout;

        /// <summary>The size (log10 of the metres across) of the blade that runs through a place beside our line: data units outward.</summary>
        public double SizeAt(float u, float rho) => SpaceLaw.Now.SizeAt(SpaceLaw.Now.PathAt(u), rho * GraphWarp.Current.RhoScale);

        /// <summary>log10 of how far away (metres) things are at a place; on our line the reach of our own matter then.</summary>
        public double Log10Radius(float u, float rho) => SizeAt(u, rho) + Half;

        /// <summary>log10 of the metres a world unit of the way outward to there stands for: how far away things are there, over how far out it is drawn.</summary>
        public double Log10MetresPerUnit(float u, float rho) => Log10Radius(u, rho) - Math.Log10(rho * GraphWarp.Current.RhoScale + SpaceLaw.Now.Depth);

        /// <summary>The place lies on the fan of the blades: not beyond the tips, nor beyond all we can see.</summary>
        public bool Holds(float u, float rho) => SpaceLaw.Now.After(rho * GraphWarp.Current.RhoScale) <= SpaceLaw.Now.Ends && SizeAt(u, rho) <= SpaceLaw.GreatestSize + 0.05;

        /// <summary>The smallest thing our own matter was part of that is as wide as a size (log10 metres), or everything that can be seen.</summary>
        public string Inside(double size)
        {
            for (int i = layout.Path.Count - 1; i > 0; i--)
                if (layout.BandOf(layout.Path[i]).Size >= size) return layout.Path[i].DisplayName;
            return "observable universe";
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
