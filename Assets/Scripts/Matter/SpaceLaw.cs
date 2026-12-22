using System;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// The law by which space opens inside space: where in the red tier a thing of a given size stands at a given time.
    ///
    /// Our own line is always our own place. As time goes on the picture closes in on it, evenly along the path: from everything
    /// there is at first light, through the galaxy, to the Earth in the moment it forms, and on to a country, a village, one person
    /// (<see cref="HomeAt"/>). A shell of space of one fixed size leaves the line when the line has its size, and from then on swings
    /// outward exponentially, without a step and without an end:
    /// <code>rho(u, size) = R1 (exp(growth(u) - born(size)) - 1)</code>
    /// All shells are one curve, shifted, and each new one opens inside the last. What no gravity holds (<see cref="Bound"/>)
    /// keeps its distance in units of today's size instead, so it also grows by the measured scale factor
    /// (<see cref="MatterLayout.Log10Expansion"/>): the greatest shells leave the Big Bang together and drift outward a little more.
    /// So the swing outward is our own zooming in, and the drift is space itself growing.
    ///
    /// The growth always runs along the path as the picture lays it out just now. On the clock, and wherever life or people are looked
    /// at, that is the clock's own; the three views of cosmic time lay a stretch of it out anew and tell the same story again over that
    /// stretch, so the same picture opens inside itself once more. On the way from one view to another only the births move, each from its
    /// place in the one to its place in the other (<see cref="Now"/>): the shells glide, and no part of the picture is ever without them.
    ///
    /// WhySpace.hlsl is the same law for the shaders; <see cref="ExpansionGridLayer"/> compares the two on the graphics card.
    /// Main thread, but for an instance of one's own (<see cref="For"/>).
    /// </summary>
    public sealed class SpaceLaw
    {
        /// <summary>Sizes are log10 of a diameter in metres. Up to the first (the group of galaxies ours belongs to) gravity holds a thing
        /// together; from the second on (half a billion light-years) nothing does.</summary>
        public const double Bound = 23, Free = 24.7;

        /// <summary>The size of the Earth, at which our line has got when the Earth forms, in every view; and of a grown person.</summary>
        public const double EarthSize = 7.105, PersonSize = 0.2;

        /// <summary>Before the Earth a power of ten takes our line less of the path than after it. The one pace turns into the other over about so many powers
        /// of ten on either side.</summary>
        const double Eases = 0.7;

        /// <summary>First light: everything we can see today has just come into sight, as large as it was then. The Earth forms. People begin: the last
        /// shell, as large as one of us, leaves the clock.</summary>
        const double FirstLightYa = 13.78662e9, EarthYa = 4.54e9, PeopleYa = 2.8e6;

        /// <summary>On the clock: how far a shell swings before it has doubled its pace (world units), and e-folds a world unit of the path, 1 a radian.</summary>
        const double ClockReach = 1.2, ClockRate = 0.5;

        /// <summary>Steps of the shaders' table of times: arcs at equal steps of growth (WHY_SPACE_ARCS).</summary>
        public const int Arcs = 129;

        /// <summary>
        /// What a law is made of: e-folds a unit along the clock's path and along the lens's; the growth at which our line has the Earth's size, and how
        /// much more it takes a power of ten for much larger sizes and for much smaller ones; ln of the reach. Two laws mix by their parts.
        /// </summary>
        struct Parts
        {
            public double Clock, Lens, Earth, Larger, Smaller, LnReach;

            public static Parts Mix(in Parts a, in Parts b, double m)
            {
                double n = 1 - m;
                return new Parts
                {
                    Clock = a.Clock * n + b.Clock * m, Lens = a.Lens * n + b.Lens * m, Earth = a.Earth * n + b.Earth * m, Larger = a.Larger * n + b.Larger * m,
                    Smaller = a.Smaller * n + b.Smaller * m, LnReach = a.LnReach * n + b.LnReach * m
                };
            }
        }

        Parts parts;

        /// <summary>The lens of the picture: its log offset, ln(focus + offset), world units a unit of ln.</summary>
        double lensC = 1, lensFocus, lensK;

        /// <summary>How far a shell swings before it has doubled its pace (data units).</summary>
        public double Reach { get; private set; }

        /// <summary>E-folds a world unit of the path.</summary>
        public double Rate => parts.Clock + parts.Lens;

        /// <summary>How much of the law is the clock's own (0..1); the rest belongs to the views of cosmic time.</summary>
        public float OnTheClock => (float)(parts.Clock / Rate);

        SpaceLaw()
        {
        }

        // ------------------------------------------------------------------ the law

        static double ClockPath(double ya, double u) => u >= GraphWarp.BasePath.HandoffArc
            ? (1 - u) * GraphWarp.BasePath.SigmaPerArc
            : GraphWarp.BasePath.SigmaHandoff + GraphWarp.BasePath.SigmaPerLn * (GraphWarp.BasePath.LnHandoffC - Math.Log(ya + GraphWarp.BasePath.BranchLogOffset));

        double LensPath(double ya) => lensK * (lensFocus - Math.Log(ya + lensC));

        /// <summary>How many e-folds the picture has opened up to arc u.</summary>
        public double Growth(double u)
        {
            double ya = DeepTime.YearsAgo(u), g = 0;
            if (parts.Clock > 0) g += parts.Clock * ClockPath(ya, u);
            if (parts.Lens > 0) g += parts.Lens * LensPath(ya);
            return g;
        }

        /// <summary>The growth at which our line has a size: there the shell of that size leaves it.</summary>
        public double Born(double size)
        {
            double x = size - EarthSize, larger = Larger(x);
            return parts.Earth + parts.Larger * larger + parts.Smaller * (x - larger);
        }

        /// <summary>Powers of ten from the Earth's size on, counted only where a size is larger: 0 at the Earth's, x far beyond it, and hardly less than
        /// nothing far below, with a soft turn between.</summary>
        static double Larger(double x)
        {
            double t = x / Eases;
            return Eases * ((t > 40 ? t : Math.Log(1 + Math.Exp(t))) - Ln2);
        }

        static readonly double Ln2 = Math.Log(2);

        /// <summary>What measures so much today, measured at arc u: the same while gravity holds it, else less by the scale factor.</summary>
        public static double Then(double u, double size) => size <= Bound ? size : Grown(size, MatterLayout.Log10Expansion(u));

        /// <summary>The same where the scale factor (log10, below 0) is known.</summary>
        public static double Grown(double size, double expansion) => size + Loose(size) * expansion;

        /// <summary>E-folds a shell has opened since it left our line (below 0: it has not yet).</summary>
        public double Swing(double u, double size) => Growth(u) - Born(Then(u, size));

        /// <summary>Where the shell of a size stands at arc u (data units outward from our line; 0 until it is born).</summary>
        public float Rho(double u, double size) => (float)(Reach * (Math.Exp(Math.Max(Swing(u, size), 0)) - 1));

        /// <summary>The size of the shell that stands at rho at arc u; at 0 the size of our own place.</summary>
        public double SizeAt(double u, double rho) => SizeBorn(Growth(u) - Math.Log(1 + Math.Max(rho, 0) / Reach), MatterLayout.Log10Expansion(u));

        /// <summary>The size of the shell that left our line at a growth, where space has since grown by so much (log10, below 0).</summary>
        public double SizeBorn(double born, double expansion)
        {
            double lo = -12, hi = 60;
            for (int i = 0; i < 40; i++)
            {
                double mid = 0.5 * (lo + hi);
                if (born > Born(Grown(mid, expansion))) hi = mid; // the larger left before
                else lo = mid;
            }

            return 0.5 * (lo + hi);
        }

        /// <summary>The size of our own place at arc u.</summary>
        public double HomeAt(double u) => SizeAt(u, 0);

        /// <summary>The arc between two others at which the picture has opened so many e-folds.</summary>
        public double ArcAt(double growth, double early = 1, double late = 0.02)
        {
            // growth falls with the arc: regula falsi, halving the end that stays (Illinois)
            double a = late, b = early, fa = Growth(a) - growth, fb = Growth(b) - growth;
            if (fa <= 0) return a;
            if (fb >= 0) return b;
            for (int i = 0; i < 60 && b - a > 1e-10; i++)
            {
                double m = (a * fb - b * fa) / (fb - fa);
                if (!(m > a && m < b)) m = 0.5 * (a + b);
                double f = Growth(m) - growth;
                if (Math.Abs(f) < 1e-7) return m;
                if (f > 0)
                {
                    a = m;
                    fa = f;
                    fb *= 0.5;
                }
                else
                {
                    b = m;
                    fb = f;
                    fa *= 0.5;
                }
            }

            return 0.5 * (a + b);
        }

        /// <summary>The arc at which a shell stands so many e-folds after its birth.</summary>
        public float ArcAfter(double size, double swing)
        {
            double at = Born(size) + swing;
            // a shell no gravity holds is born where our line meets its smaller self of that time
            double loose = Loose(size);
            for (int i = 0; i < 12 && loose > 0; i++) at = 0.5 * (at + Born(size + loose * MatterLayout.Log10Expansion(ArcAt(at))) + swing);
            return (float)ArcAt(at);
        }

        /// <summary>How far along the path of the picture an arc lies: world units from its focus, toward the present.</summary>
        public double PathAt(double u)
        {
            double ya = DeepTime.YearsAgo(u);
            return (ClockPath(ya, u) - focusAt) * (1 - laidOut) + LensPath(ya) * laidOut;
        }

        /// <summary>How far a size is free of gravity's hold (0..1).</summary>
        static double Loose(double size)
        {
            double t = Math.Min(Math.Max((size - Bound) / (Free - Bound), 0), 1);
            return t * t * (3 - 2 * t);
        }

        // ------------------------------------------------------------------ the views

        /// <summary>The law of one view, by its name and how it lays time out.</summary>
        public static SpaceLaw For(string view, WarpState warp)
        {
            SpaceLaw law = new SpaceLaw();
            law.Frame(warp);
            law.Take(Of(view, warp));
            law.Tabulate(warp);
            return law;
        }

        /// <summary>The law on the way from one view to another, a share of the way along, as the picture then lays time out.</summary>
        public static SpaceLaw Between(string from, WarpState fromWarp, string to, WarpState toWarp, WarpState now)
        {
            SpaceLaw law = new SpaceLaw();
            law.Frame(now);
            law.Take(Parts.Mix(Of(from, fromWarp), Of(to, toWarp), Way(fromWarp, toWarp, now)));
            return law;
        }

        /// <summary>
        /// The clock's own law, or one of the three views of cosmic time. Those tell the same story once more over a shorter time: the
        /// whole of it from the first light, how the Sun's cloud fell together, how the Earth formed. Two moments say when our line has which size in
        /// them besides the Earth's own, evenly along the frame: these are the picture's choice, the sizes and the Earth's date are measured.
        /// </summary>
        static Parts Of(string view, WarpState warp) => view switch
        {
            "cosmos" => Along(warp, 0.22, 0.5, FirstLightYa, FirstLightSize, 3.6e9, 4.8),
            "stars" => Along(warp, 0.22, 0.5, 4.71e9, 14.6, 4.38e9, 2),
            "earth" => Along(warp, 0.20, 0.5, 4.63e9, 8.2, 3.6e9, PersonSize),
            _ => Clock
        };

        /// <summary>Everything we can see, as large as it was at first light.</summary>
        static readonly double FirstLightSize = MatterScale.UniverseSize + MatterLayout.Log10Expansion(DeepTime.ArcD(FirstLightYa));

        static readonly Parts Clock = Pinned(ClockReach, ClockRate, 0, ClockPath(FirstLightYa, DeepTime.ArcD(FirstLightYa)), FirstLightSize,
            ClockPath(EarthYa, DeepTime.ArcD(EarthYa)), ClockPath(PeopleYa, DeepTime.ArcD(PeopleYa)), PersonSize);

        static Parts Along(WarpState warp, double reach, double rate, double firstYa, double firstSize, double lastYa, double lastSize)
        {
            double c = Math.Max(warp.LogOffset, 1e-9), focus = Math.Log(Math.Max(warp.FocusYearsAgo, 0) + c);
            double At(double ya) => warp.KLin * (focus - Math.Log(ya + c));
            return Pinned(reach / Math.Max(warp.RhoScale, 1e-3f), 0, rate, At(firstYa), firstSize, At(EarthYa), At(lastYa), lastSize);
        }

        /// <summary>The law whose line has the first size, the Earth's and the last at three places of its path.</summary>
        static Parts Pinned(double reach, double clock, double lens, double first, double firstSize, double earth, double last, double lastSize)
        {
            // born(x) = earth + larger L(x) + smaller (x - L(x)), at two sizes: two equations
            double x1 = firstSize - EarthSize, x2 = lastSize - EarthSize, l1 = Larger(x1), l2 = Larger(x2), s1 = x1 - l1, s2 = x2 - l2;
            double det = l1 * s2 - l2 * s1, rate = clock + lens;
            return new Parts
            {
                Clock = clock, Lens = lens, LnReach = Math.Log(reach), Earth = rate * earth,
                Larger = rate * ((first - earth) * s2 - (last - earth) * s1) / det, Smaller = rate * ((last - earth) * l1 - (first - earth) * l2) / det
            };
        }

        void Take(in Parts p)
        {
            parts = p;
            Reach = Math.Exp(p.LnReach);
        }

        void Frame(in WarpState warp)
        {
            lensC = Math.Max(warp.LogOffset, 1e-9);
            lensFocus = Math.Log(Math.Max(warp.FocusYearsAgo, 0) + lensC);
            lensK = warp.KLin;
        }

        // ------------------------------------------------------------------ now

        /// <summary>The law as this frame draws it.</summary>
        public static SpaceLaw Now { get; } = For("", WarpState.Polar);

        /// <summary>The law of the view the picture is on its way to.</summary>
        public static SpaceLaw Ahead { get; } = For("", WarpState.Polar);

        /// <summary>Grows whenever <see cref="Now"/> changes.</summary>
        public static int Version { get; private set; } = 1;

        static readonly int SpaceId = Shader.PropertyToID("_WhySpace"), HomeId = Shader.PropertyToID("_WhySpaceHome"), SizeId = Shader.PropertyToID("_WhySpaceSize"),
            AgeId = Shader.PropertyToID("_WhySpaceAge"), RangeId = Shader.PropertyToID("_WhySpaceRange"), ArcId = Shader.PropertyToID("_WhySpaceArc"),
            WarpId = Shader.PropertyToID("_WhyWarpA");

        // the table of times, over what the picture shows
        readonly float[] arcData = new float[Arcs];
        double tableFrom, tableStep;

        /// <summary>Where the focus of the lens lies on the clock's own path, and how far the lens has laid time out anew (GraphWarp's own numbers).</summary>
        static double focusAt, laidOut;

        /// <summary>The table of times: an arc, and the growth at a place between two of them.</summary>
        public float TableArc(int step) => arcData[step];

        public double TableGrowth(double step) => tableFrom + tableStep * step;

        /// <summary>The growth at the first and at the last arc the picture shows.</summary>
        public double TableFrom => tableFrom;

        public double TableTo => tableFrom + tableStep * (Arcs - 1);

        static ViewPreset headedFor;
        static WarpState aheadWarp, fromWarp, lastWarp;
        static Parts had;
        static int tickedAt = -1, warpVersion = -1;
        static bool mixing;

        /// <summary>Turns toward a view's law (from any layer's OnFocus; the same view twice changes nothing).</summary>
        public static void Head(ViewPreset preset)
        {
            if (preset == null) return;
            WarpState warp = GraphWarp.Target;
            if (preset == headedFor && Same(warp, aheadWarp)) return;
            headedFor = preset;
            aheadWarp = warp;
            Ahead.Frame(warp);
            Ahead.Take(Of(ViewNames.Like(preset), warp));

            // what is drawn now is where the mix starts from
            fromWarp = lastWarp;
            had = Now.parts;
            mixing = true;
        }

        /// <summary>Follows the view and hands the law to the shaders; the first layer to ask in a frame moves it on.</summary>
        public static void Tick()
        {
            if (Time.frameCount == tickedAt) return;
            tickedAt = Time.frameCount;
            if (GraphRoot.Instance != null) Head(GraphRoot.Instance.CurrentPreset);
            lastWarp = GraphWarp.Current;
            if (warpVersion == GraphWarp.Version && !mixing) return;
            warpVersion = GraphWarp.Version;
            Now.Frame(GraphWarp.Current);
            if (mixing)
            {
                double m = GraphWarp.Animating ? Way(fromWarp, aheadWarp, GraphWarp.Current) : 1;
                Now.Take(m >= 1 ? Ahead.parts : Parts.Mix(had, Ahead.parts, m));
                mixing = m < 1;
            }

            Version++;
            Now.Push(GraphWarp.Current);
        }

        /// <summary>
        /// How far (0..1) the law has turned into the next view's. Between the clock and a lens it keeps step with the path itself, which
        /// lays time out anew only once it has straightened (GraphWarp.Derive's remap); between two lenses it runs with the warp.
        /// </summary>
        static double Way(WarpState from, WarpState to, WarpState now)
        {
            double e = Part(from.Unroll, to.Unroll, now.Unroll);
            if (e < 0) e = Part(from.FocusArc, to.FocusArc, now.FocusArc);
            if (e < 0) e = Part(Math.Log(from.KLin), Math.Log(to.KLin), Math.Log(now.KLin));
            if (e < 0) e = Part(Math.Log(from.RhoScale), Math.Log(to.RhoScale), Math.Log(now.RhoScale));
            if (e < 0) return 1;
            WarpState lens = to.Unroll > from.Unroll ? to : from;
            if (Math.Abs(to.Unroll - from.Unroll) < 0.5f) return e;
            double c = Math.Max(lens.LogOffset, 1e-9), length = lens.KLin * (Math.Log(DeepTime.AgeU + c) - Math.Log(GraphWarp.BasePath.HandoffYearsAgo + c));
            double stretch = Math.Max(length / GraphWarp.BasePath.SigmaHandoff, 1e-3), unroll = to.Unroll > from.Unroll ? e : 1 - e;
            double remap = Math.Abs(stretch - 1) > 1e-4 ? (Math.Pow(stretch, unroll * unroll) - 1) / (stretch - 1) : unroll * unroll;
            return to.Unroll > from.Unroll ? remap : 1 - remap;
        }

        static double Part(double a, double b, double x) => Math.Abs(b - a) < 1e-4 ? -1 : Math.Min(Math.Max((x - a) / (b - a), 0), 1);

        static bool Same(in WarpState a, in WarpState b) => a.Unroll == b.Unroll && a.LogOffset == b.LogOffset && a.FocusYearsAgo == b.FocusYearsAgo && a.KLin == b.KLin &&
            a.RhoScale == b.RhoScale && a.FocusArc == b.FocusArc;

        /// <summary>The span of time a picture shows, as arcs, early to late: a lens its window with the soft ends, else all there is.</summary>
        static (double early, double late) Shown(in WarpState warp)
        {
            double early = DeepTime.ArcD(MatterLayout.AgeYears), late = MatterLayout.EndArc;
            if (warp.FadeAmount <= 0.999f) return (early, late);
            double reach = warp.FadeHalfLength + warp.FadeSoftness, c = Math.Max(warp.LogOffset, 1e-9), focus = Math.Log(Math.Max(warp.FocusYearsAgo, 0) + c);
            early = Math.Min(early, DeepTime.ArcD(Math.Exp(focus + reach / warp.KLin) - c));
            late = Math.Max(late, DeepTime.ArcD(Math.Max(Math.Exp(focus - reach / warp.KLin) - c, 1e-6)));
            return (early, Math.Min(late, early - 1e-6));
        }

        /// <summary>The table of arcs over what a picture shows, and the growth at its first and last.</summary>
        (double from, double to) Tabulate(in WarpState warp)
        {
            (double early, double late) = Shown(warp);
            double from = Growth(early), to = Growth(late), u = early;
            for (int i = 0; i < Arcs; i++)
            {
                u = i == 0 ? early : i == Arcs - 1 ? late : ArcAt(from + (to - from) * i / (Arcs - 1), u, late);
                arcData[i] = (float)u;
            }

            tableFrom = from;
            tableStep = Math.Max(to - from, 1e-6) / (Arcs - 1);
            return (from, to);
        }

        /// <summary>The law for the shaders, and a table of arcs at equal steps of growth over what the view shows, by which a shell's mesh finds its times.</summary>
        void Push(WarpState warp)
        {
            Shader.SetGlobalVector(SpaceId, new Vector4((float)Reach, (float)parts.Clock, (float)parts.Lens, (float)Rate));
            Shader.SetGlobalVector(HomeId, new Vector4((float)parts.Earth, (float)parts.Larger, (float)parts.Smaller, 0));
            Shader.SetGlobalVector(SizeId, new Vector4((float)EarthSize, (float)Eases, (float)Bound, (float)(1 / (Free - Bound))));
            Shader.SetGlobalVector(AgeId, new Vector4((float)MatterLayout.AgeYears, (float)MatterLayout.StretchPerYear, (float)(MatterLayout.Log10Today * Math.Log(10)), 0));

            (double from, double to) = Tabulate(warp);
            Vector4 path = Shader.GetGlobalVector(WarpId);
            focusAt = path.x;
            laidOut = Mathf.Clamp01(path.z);
            Shader.SetGlobalVector(RangeId, new Vector4((float)from, (float)to, (float)(1 / tableStep), 0));
            Shader.SetGlobalFloatArray(ArcId, arcData);
        }
    }
}
