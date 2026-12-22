using System;
using System.Globalization;

namespace Why.Matter
{
    /// <summary>
    /// The scale of space of the shell one sees in the middle of the screen, published by <see cref="ExpansionGridLayer"/> (main
    /// thread, from Tick) and shown above the HUD's legend, e.g. "Space here: a cell of the grid ≈ 340,000 light-years wide". The metres
    /// are those of that moment. Not published where no shell is seen, in a headset, or while the graph grows from the Big Bang.
    ///
    /// Also the rule by which the shells' shader opens the weave: a quarter circle of a shell holds <see cref="CellsPerQuarter"/>
    /// cells; one splits into four as its room on screen grows past <see cref="SplitPx"/> pixels, those into four again, and so on.
    /// </summary>
    public static class SpaceLod
    {
        /// <summary>The scale of space at one point of a shell.</summary>
        public struct Reading
        {
            /// <summary>Where: clock arc, and how far from our own line (data units).</summary>
            public float U, Rho;

            /// <summary>log10 of the metres across the shell itself, at that moment.</summary>
            public double Log10Size;

            /// <summary>Room on screen (px at 1080p) of a cell that has not split.</summary>
            public float CellPx;

            /// <summary>Years ago at that arc.</summary>
            public double YearsAgo;

            /// <summary>log10 of the metres one screen pixel spans on the shell there, at that moment.</summary>
            public double Log10MetresPerPixel;

            /// <summary>The shell there: log10 of its radius in metres today.</summary>
            public double ComovingLog10;

            /// <summary>log10 of how much smaller it was then than today: the scale factor, for what no gravity holds.</summary>
            public double Log10Then;

            /// <summary>How often the shell's cells have split there (0: not yet), -1 where they are too small to see.</summary>
            public int FinestLevel;

            /// <summary>log10 of the width of those cells in metres; NaN where none can be seen.</summary>
            public double Log10WaveSpacing;

            /// <summary>The nearest shell with a round size (log10 m) and its rho.</summary>
            public int CrestDecade;

            public float CrestRho;

            /// <summary>How much of the shells the picture's own fades leave at the point, 0..1.</summary>
            public float Fade;

            /// <summary>How the scale itself changes from one pixel to the next: not at all, for all the cells of a shell are as wide.</summary>
            public double DecadesPerPixel => 0;

            /// <summary>log10 of the area one screen pixel covers there (m²).</summary>
            public double Log10AreaPerPixel => 2 * Log10MetresPerPixel;
        }

        /// <summary>True while a reading of the centre of the screen is published.</summary>
        public static bool Published { get; private set; }

        /// <summary>The last reading published (meaningful while <see cref="Published"/>).</summary>
        public static Reading Current { get; private set; }

        public static void Publish(Reading reading)
        {
            Current = reading;
            Published = true;
        }

        public static void Clear() => Published = false;

        // ------------------------------------------------------------------ the shader's rule (Why/SpaceShell)

        /// <summary>Cells across a quarter of a shell before the first split.</summary>
        public const int CellsPerQuarter = 6;

        /// <summary>Room (px at 1080p) a cell of a level needs: at <see cref="Begins"/> times this it begins to show, at <see cref="Whole"/> times it is all there.</summary>
        public const float SplitPx = 26, Begins = 0.75f, Whole = 1.7f;

        /// <summary>Levels the shader draws at most.</summary>
        public const int Levels = 9;

        /// <summary>The finest level all there where the coarsest cell has so much room (px at 1080p), or -1.</summary>
        public static int FinestLevel(double roomPx)
        {
            int level = (int)Math.Floor(Math.Log(Math.Max(roomPx, 1e-6) / (SplitPx * Whole), 2));
            return Math.Min(Math.Max(level, -1), Levels - 1);
        }

        /// <summary>log10 of the width in metres of a cell of a level on a shell of the given radius (log10 metres).</summary>
        public static double CellLog10(double log10Radius, int level) => log10Radius + Math.Log10(0.5 * Math.PI / CellsPerQuarter / Math.Pow(2, level));

        // ------------------------------------------------------------------ text

        static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        /// <summary>An exponent in rich text, larger than the font's own superscript so that it can be read.</summary>
        public static string Raised(string x) => "<voffset=0.38em><size=74%>" + x + "</size></voffset>";

        static string Power(double log10) => "10^" + log10.ToString("0.0", Ci);

        const double LightYear = 9.4607e15;

        /// <summary>A length in the units one thinks in, to two digits: "340,000 light-years", "1.5 billion km", "30 m".</summary>
        public static string Length(double log10)
        {
            double m = Math.Pow(10, log10);
            if (m >= 0.95 * LightYear) return Amount(m / LightYear, "light-year", "light-years");
            if (m >= 995) return Amount(m / 1000, "km", "km");
            return m >= 0.995 ? Amount(m, "m", "m") : Amount(m * 100, "cm", "cm");
        }

        static string Amount(double v, string one, string many)
        {
            double digit = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1);
            v = Math.Round(v / digit) * digit;
            string word = "";
            foreach ((double size, string name) in Words)
            {
                if (v < size) continue;
                v /= size;
                word = " " + name;
                break;
            }

            string number = v.ToString(v < 9.95 ? "0.#" : "#,0", Ci) + word;
            return number + " " + (number == "1" ? one : many);
        }

        static readonly (double size, string name)[] Words = { (1e12, "trillion"), (1e9, "billion"), (1e6, "million") };

        /// <summary>
        /// In rich text, for everyone: "a cell of the grid ≈ 340,000 light-years wide", or how wide the shell itself is where its cells are too small to
        /// see. In plain text, for the probe: the area of a pixel and the cells as powers of ten (<paramref name="here"/>: "1 px² here ≈ ...").
        /// </summary>
        public static string Describe(Reading r, bool rich, bool here = false)
        {
            bool cells = r.FinestLevel >= 0 && !double.IsNaN(r.Log10WaveSpacing) && !double.IsInfinity(r.Log10WaveSpacing);
            if (rich) return cells ? "a cell of the grid ≈ " + Length(r.Log10WaveSpacing) + " wide" : "a shell ≈ " + Length(r.Log10Size) + " across";
            string text = "1 px²" + (here ? " here" : "") + " ≈ " + Power(r.Log10AreaPerPixel) + " m²";
            return cells ? text + "  ·  cells " + Power(r.Log10WaveSpacing) + " m wide" : text;
        }
    }
}
