using System;
using System.Globalization;

namespace Why.Matter
{
    /// <summary>
    /// The scale of space of the blade one sees in the middle of the screen, published by <see cref="ExpansionGridLayer"/> (main
    /// thread, from Tick): how long one facet of it is, as wide a stretch of the sky as the facet covers of its shell. The metres
    /// are those of that moment. Not published where no blade is seen, in a headset, or while the graph grows from the Big Bang.
    /// </summary>
    public static class SpaceLod
    {
        /// <summary>The scale of space at one point of a blade.</summary>
        public struct Reading
        {
            /// <summary>Where: clock arc, and how far from our own line (data units).</summary>
            public float U, Rho;

            /// <summary>log10 of the metres across the blade's shell, at that moment.</summary>
            public double Log10Size;

            /// <summary>log10 of the length of one facet there in metres.</summary>
            public double Log10Facet;

            /// <summary>Room on screen (px at 1080p) of a facet.</summary>
            public float FacetPx;

            /// <summary>Years ago at that arc.</summary>
            public double YearsAgo;

            /// <summary>log10 of the metres one screen pixel spans on the blade there, at that moment.</summary>
            public double Log10MetresPerPixel;

            /// <summary>The blade there: log10 of its radius in metres today.</summary>
            public double ComovingLog10;

            /// <summary>log10 of how much smaller it was then than today: the scale factor, for what no gravity holds.</summary>
            public double Log10Then;

            /// <summary>The nearest round size (log10 m) of the blade.</summary>
            public int CrestDecade;

            /// <summary>How much of the blade the picture's own fades leave at the point, 0..1.</summary>
            public float Fade;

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

        /// <summary>
        /// log10 of the length in metres of a facet: a blade is a piece of the shell of its size, from its rim down by <see cref="BladeForm.Reaches"/>
        /// radians in <see cref="BladeForm.Rows"/> facets; one of them spans so much of a shell of this radius (log10 metres).
        /// </summary>
        public static double FacetLog10(double log10Radius, float swing) => log10Radius + Math.Log10(BladeForm.Reaches(swing) / BladeForm.Rows);

        // ------------------------------------------------------------------ text

        static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        /// <summary>An exponent in rich text, larger than the font's own superscript so that it can be read.</summary>
        public static string Raised(string x) => "<voffset=0.38em><size=74%>" + x + "</size></voffset>";

        static string Power(double log10) => "10^" + log10.ToString("0.0", Ci);

        const double LightYear = 9.4607e15;

        /// <summary>A length in the units one thinks in, to two digits (kilometres in the tens of thousands to three): "340,000 light-years", "12,700 km", "30 m".</summary>
        public static string Length(double log10)
        {
            double m = Math.Pow(10, log10);
            if (m >= 0.95 * LightYear) return Amount(m / LightYear, "light-year", "light-years");
            if (m >= 995) return Amount(m / 1000, "km", "km");
            return m >= 0.995 ? Amount(m, "m", "m") : Amount(m * 100, "cm", "cm");
        }

        static string Amount(double v, string one, string many)
        {
            int digits = many == "km" && v >= 1e4 && v < 1e5 ? 3 : 2;
            double digit = Math.Pow(10, Math.Floor(Math.Log10(v)) - (digits - 1));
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
        /// In rich text, for everyone: "One facet here is about 40,000 light-years long." In plain text, for the probe: the area of a pixel and the facet
        /// as powers of ten (<paramref name="here"/>: "1 px² here ≈ ...").
        /// </summary>
        public static string Describe(Reading r, bool rich, bool here = false) => rich
            ? "One facet here is about " + Length(r.Log10Facet) + " long."
            : "1 px²" + (here ? " here" : "") + " ≈ " + Power(r.Log10AreaPerPixel) + " m²  ·  a facet " + Power(r.Log10Facet) + " m long";
    }
}
