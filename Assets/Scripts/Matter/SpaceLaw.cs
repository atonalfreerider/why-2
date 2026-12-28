using System;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// The way of the blades: where in the red tier the space of a given size runs.
    ///
    /// Our own line is always our own matter. As time goes on the picture closes in on it, evenly along the path: from everything there is, at the
    /// Big Bang, down to the Earth in the moment it forms, and on to a country, a village, one person (<see cref="HomeAt"/>). Where the line has the
    /// size of a blade, that blade leaves it (<see cref="Start"/>). It runs with the line at first, close outside it; then its way turns over, and it
    /// bends outward and back, ever faster: what is far falls behind, for its light left long ago. With s from 0 to <see cref="Ends"/>, in e-folds:
    /// <code>along(s) = start + a (1 - exp(-s / c)) - b s        outward(s) = depth (exp(s) - 1)</code>
    /// b brings the tip back by a share of the way the blade had come since the beginning, so none ever reaches back before the Big Bang; and as the
    /// distance only grows and the starts lie in order, no two blades ever cross. So every place beside our line lies on the blade of one size
    /// (<see cref="SizeAt"/>), and that size is how much space it stands for: half of it is how far away things are there.
    ///
    /// The views of cosmic time tell the same story on a line that is laid out straight, in lengths of their own. On the way from one view to another
    /// the one way turns into the other in step with the path itself, and no part of the picture is ever without blades.
    ///
    /// WhySpace.hlsl is the same law for the shaders; <see cref="ExpansionGridLayer"/> compares the two on the graphics card.
    /// Main thread, but for an instance of one's own (<see cref="For"/>).
    /// </summary>
    public sealed class SpaceLaw
    {
        /// <summary>log10 of the metres across: all we can see (the greatest blade's mark), the Earth, and one of us, where our line leaves the clock.</summary>
        public const double GreatestSize = 27, EarthSize = 7.105, PersonSize = 0.2;

        /// <summary>The Earth forms. People begin: our line has come down to the size of one of us.</summary>
        public const double EarthYa = 4.54e9, PeopleYa = 2.8e6;

        /// <summary>Steps of the table of times: arcs at equal steps of the path (WHY_SPACE_ARCS).</summary>
        public const int Arcs = 129;

        /// <summary>
        /// The way of one view, in lengths of its own path (world units, e-folds): how far before the Earth forms our line has a size ten times larger, and how far
        /// after it one ten times smaller; how far before it the picture begins, to which the tips come back; and the lengths of the law. Two ways mix by
        /// their lengths, so that on the way from one view to another, however far the path is stretched, as many blades stand in the picture.
        /// </summary>
        struct Way
        {
            public double Larger, Smaller, Before;
            public double Runs, Turns, Depth, Long, Back;

            /// <summary>The sail that hangs on the way: how far its foot lies ahead of its rim (a share of how deep it hangs; below 0: behind) where the picture begins
            /// and where our line has the Earth's size, and how much deeper it hangs by how far out it is. So it is seen broad from where each view's camera stands.</summary>
            public double Leans, LeansLate, Hangs;

            public static Way Mix(in Way a, in Way b, double m)
            {
                double n = 1 - m;
                return new Way
                {
                    Larger = a.Larger * n + b.Larger * m, Smaller = a.Smaller * n + b.Smaller * m, Before = a.Before * n + b.Before * m, Runs = a.Runs * n + b.Runs * m,
                    Turns = a.Turns * n + b.Turns * m, Depth = a.Depth * n + b.Depth * m, Long = a.Long * n + b.Long * m, Back = a.Back * n + b.Back * m,
                    Leans = a.Leans * n + b.Leans * m, LeansLate = a.LeansLate * n + b.LeansLate * m, Hangs = a.Hangs * n + b.Hangs * m
                };
            }
        }

        Way way;

        // the path of the picture: the focus on the clock's own path, how far the lens has laid time out anew, and that lens
        double focusAt, laidOut, lensC = 1, lensFocus, lensK;

        // on that path: where our line has the Earth's size, where the picture begins; and 1 - exp(-ends / c)
        double earth, first, turned;

        SpaceLaw()
        {
        }

        // ------------------------------------------------------------------ the law

        /// <summary>How far outward a blade is after one e-fold less one (world units): its depth in the law.</summary>
        public double Depth => way.Depth;

        /// <summary>E-folds from the root of a blade to its tip.</summary>
        public double Ends => way.Long;

        /// <summary>E-folds a blade goes in while our line goes on by one unit, as long as it runs with us.</summary>
        public double Keeps => way.Turns / way.Runs;

        /// <summary>How much deeper a sail hangs by how far out it is.</summary>
        public double Hangs => way.Hangs;

        /// <summary>How far the foot of the sail of a size lies ahead of its rim (a share of how deep it hangs there; below 0: behind it).</summary>
        public double Leans(double size) => way.Leans + (way.LeansLate - way.Leans) * Math.Min(Math.Max((Start(size) - first) / (earth - first), 0), 1);

        /// <summary>Where along the path the picture begins: no blade reaches back before it.</summary>
        public double First => first;

        /// <summary>Where along the path our own line has a size: there the blade of that size leaves it (world units from the focus, toward the present).</summary>
        public double Start(double size)
        {
            double d = size - EarthSize;
            return earth - d * (d > 0 ? way.Larger : way.Smaller);
        }

        /// <summary>How far along the path a blade is after so many e-folds.</summary>
        public double Along(double size, double s)
        {
            double start = Start(size);
            return start + way.Runs * (1 - Math.Exp(-s / way.Turns)) - (way.Back * (start - first) + way.Runs * turned) / way.Long * s;
        }

        /// <summary>How far outward every blade is after so many e-folds (world units).</summary>
        public double Outward(double s) => way.Depth * (Math.Exp(s) - 1);

        /// <summary>After how many e-folds a blade is so far outward.</summary>
        public double After(double outward) => Math.Log(1 + Math.Max(outward, 0) / way.Depth);

        /// <summary>The size of the blade that runs through a place beside our line; on it our own size there.</summary>
        public double SizeAt(double along, double outward)
        {
            // the way of a blade is the same for all but for its start, which it holds on to by a share that shrinks toward its tip
            double s = After(outward), back = way.Back * s / way.Long;
            double start = (along - way.Runs * (1 - Math.Exp(-s / way.Turns)) + way.Runs * turned / way.Long * s - back * first) / Math.Max(1 - back, 1e-3);
            double d = start - earth;
            return EarthSize - d / (d < 0 ? way.Larger : way.Smaller);
        }

        /// <summary>The size of our own place at arc u.</summary>
        public double HomeAt(double u) => SizeAt(PathAt(u), 0);

        static double ClockPath(double ya, double u) => u >= GraphWarp.BasePath.HandoffArc
            ? (1 - u) * GraphWarp.BasePath.SigmaPerArc
            : GraphWarp.BasePath.SigmaHandoff + GraphWarp.BasePath.SigmaPerLn * (GraphWarp.BasePath.LnHandoffC - Math.Log(ya + GraphWarp.BasePath.BranchLogOffset));

        /// <summary>How far along the clock the Earth forms: world units from the Big Bang.</summary>
        public static double EarthOnClock => ClockPath(EarthYa, DeepTime.ArcD(EarthYa));

        /// <summary>While the graph grows (Genesis): how far its edge has to have come from the Big Bang for a blade to reach so many e-folds.</summary>
        public double Comes(double size, double s) => focusAt + Start(size) + SpaceSight.Late * s;

        /// <summary>How far along the path of the picture an arc lies: world units from its focus, toward the present.</summary>
        public double PathAt(double u)
        {
            double ya = DeepTime.YearsAgo(u);
            return (ClockPath(ya, u) - focusAt) * (1 - laidOut) + lensK * (lensFocus - Math.Log(ya + lensC)) * laidOut;
        }

        /// <summary>The arc between two others at a place of the path.</summary>
        public double ArcAt(double along, double early = 1, double late = 0.02)
        {
            // the path falls with the arc: regula falsi, halving the end that stays (Illinois)
            double a = late, b = early, fa = PathAt(a) - along, fb = PathAt(b) - along;
            if (fa <= 0) return a;
            if (fb >= 0) return b;
            for (int i = 0; i < 60 && b - a > 1e-10; i++)
            {
                double m = (a * fb - b * fa) / (fb - fa);
                if (!(m > a && m < b)) m = 0.5 * (a + b);
                double f = PathAt(m) - along;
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

        // ------------------------------------------------------------------ the views

        /// <summary>The law of one view, by its name and how it lays time out, on a wide screen or a tall one.</summary>
        public static SpaceLaw For(string view, WarpState warp, bool tall)
        {
            SpaceLaw law = new SpaceLaw();
            law.Lay(warp);
            law.Take(law.Of(view, tall));
            law.Tabulate(warp);
            return law;
        }

        /// <summary>The law on the way from one view to another, as the picture then lays time out.</summary>
        public static SpaceLaw Between(string from, WarpState fromWarp, string to, WarpState toWarp, WarpState now, bool tall)
        {
            SpaceLaw law = new SpaceLaw();
            law.Lay(now);
            law.Take(Way.Mix(For(from, fromWarp, tall).way, For(to, toWarp, tall).way, Share(fromWarp, toWarp, now)));
            law.Tabulate(now);
            return law;
        }

        static readonly double Begins = DeepTime.ArcD(MatterLayout.AgeYears), Forms = DeepTime.ArcD(EarthYa);

        /// <summary>
        /// The clock's own way, and those of the three views of cosmic time: the whole story from the Big Bang on, how the Sun's cloud fell together, how
        /// the Earth formed. Two moments say when our line has which size in them besides the Earth's own; these are the picture's choice, the sizes and
        /// the Earth's date are measured. The camera of a tall screen stands elsewhere, and sees the sails broad only with their feet ahead.
        /// </summary>
        Way Of(string view, bool tall) => view switch
        {
            "cosmos" => With(MatterLayout.AgeYears, GreatestSize, 3.6e9, 4.8, new Way
            {
                Runs = 12, Turns = 1.1, Depth = 0.55, Long = 2.75, Back = 0.5, Leans = tall ? 0.6 : -1.2, LeansLate = tall ? 0.6 : -0.8, Hangs = 0.2
            }),
            "stars" => With(4.71e9, 18, 4.42e9, 2, new Way
            {
                Runs = 8, Turns = 1.1, Depth = 0.36, Long = 2.75, Back = 0.7, Leans = tall ? 0.7 : -0.2, LeansLate = tall ? 0.7 : -0.5, Hangs = 0.2
            }),
            "earth" => With(4.63e9, 11, 3.8e9, PersonSize, new Way
            {
                Runs = 7, Turns = 1.1, Depth = 0.32, Long = 2.75, Back = 0.7, Leans = tall ? 0.8 : -0.3, LeansLate = tall ? 0.8 : -0.5, Hangs = 0.2
            }),
            _ => With(MatterLayout.AgeYears, GreatestSize, PeopleYa, PersonSize, new Way
            {
                Runs = GraphStyle.R0 * 190 * Mathf.Deg2Rad, Turns = 1.1, Depth = 0.36, Long = 3.2, Back = 0.28, Leans = -0.5, LeansLate = -0.5, Hangs = 0.2
            })
        };

        /// <summary>Two moments (years ago) and the sizes our line has then, as lengths of the path this law lies on; at the first of them the picture begins.</summary>
        Way With(double earlyYa, double large, double lateYa, double small, Way w)
        {
            w.Before = earth - PathAt(DeepTime.ArcD(earlyYa));
            w.Larger = w.Before / (large - EarthSize);
            w.Smaller = (PathAt(DeepTime.ArcD(lateYa)) - earth) / (EarthSize - small);
            return w;
        }

        /// <summary>Lies down on a path laid out so.</summary>
        void Lay(in WarpState warp)
        {
            lensC = Math.Max(warp.LogOffset, 1e-9);
            lensFocus = Math.Log(Math.Max(warp.FocusYearsAgo, 0) + lensC);
            lensK = warp.KLin;
            GraphWarp.Laid(warp, out focusAt, out laidOut);
            earth = PathAt(Forms);
        }

        /// <summary>Takes over a way.</summary>
        void Take(in Way w)
        {
            way = w;
            first = earth - w.Before;
            turned = 1 - Math.Exp(-w.Long / w.Turns);
        }

        // ------------------------------------------------------------------ now

        /// <summary>The law as this frame draws it.</summary>
        public static SpaceLaw Now { get; } = For("", WarpState.Polar, false);

        /// <summary>The law of the view the picture is on its way to.</summary>
        public static SpaceLaw Ahead { get; } = For("", WarpState.Polar, false);

        /// <summary>Grows whenever <see cref="Now"/> changes.</summary>
        public static int Version { get; private set; } = 1;

        static readonly int SpaceId = Shader.PropertyToID("_WhySpace"), HomeId = Shader.PropertyToID("_WhySpaceHome"), TurnId = Shader.PropertyToID("_WhySpaceTurn"),
            RangeId = Shader.PropertyToID("_WhySpaceRange"), SailId = Shader.PropertyToID("_WhySpaceSail"), ArcId = Shader.PropertyToID("_WhySpaceArc");

        // the table of times, over what the picture shows
        readonly float[] arcData = new float[Arcs];
        double tableFrom, tableStep;

        /// <summary>The first and the last place of the path the picture shows.</summary>
        public double TableFrom => tableFrom;

        public double TableTo => tableFrom + tableStep * (Arcs - 1);

        /// <summary>The clock arc at a place of the path, from the table (near enough for a look).</summary>
        public float Near(double along)
        {
            double x = Math.Min(Math.Max((along - tableFrom) / tableStep, 0), Arcs - 1.0);
            int i = Math.Min((int)x, Arcs - 2);
            return Mathf.Lerp(arcData[i], arcData[i + 1], (float)(x - i));
        }

        static ViewPreset headedFor;
        static WarpState aheadWarp, fromWarp, lastWarp;
        static Way had;
        static int tickedAt = -1, warpVersion = -1;
        static bool mixing, headedTall;

        /// <summary>Turns toward a view's law (from any layer's OnFocus; the same view twice changes nothing).</summary>
        public static void Head(ViewPreset preset)
        {
            if (preset == null) return;
            WarpState warp = GraphWarp.Target;
            bool tall = ScreenLayout.IsPortrait;
            if (preset == headedFor && tall == headedTall && Same(warp, aheadWarp)) return;
            headedFor = preset;
            headedTall = tall;
            aheadWarp = warp;
            Ahead.Lay(warp);
            Ahead.Take(Ahead.Of(ViewNames.Like(preset), tall));
            Ahead.Tabulate(warp);

            // what is drawn now is where the mix starts from
            fromWarp = lastWarp;
            had = Now.way;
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
            double m = !mixing || !GraphWarp.Animating ? 1 : Share(fromWarp, aheadWarp, GraphWarp.Current);
            Now.Lay(GraphWarp.Current);
            Now.Take(m >= 1 ? Ahead.way : Way.Mix(had, Ahead.way, m));
            mixing = m < 1;
            Version++;
            Now.Push(GraphWarp.Current);
        }

        /// <summary>
        /// How far (0..1) the law has turned into the next view's. Between the clock and a lens it keeps step with the path itself, which
        /// lays time out anew only once it has straightened (GraphWarp.Derive's remap); between two lenses it runs with the warp.
        /// </summary>
        static double Share(in WarpState from, in WarpState to, in WarpState now)
        {
            if (Math.Abs(to.Unroll - from.Unroll) >= 0.5f)
            {
                GraphWarp.Laid(now, out _, out double lens);
                return to.Unroll > from.Unroll ? lens : 1 - lens;
            }

            double e = Part(from.Unroll, to.Unroll, now.Unroll);
            if (e < 0) e = Part(from.FocusArc, to.FocusArc, now.FocusArc);
            if (e < 0) e = Part(Math.Log(from.KLin), Math.Log(to.KLin), Math.Log(now.KLin));
            if (e < 0) e = Part(Math.Log(from.RhoScale), Math.Log(to.RhoScale), Math.Log(now.RhoScale));
            return e < 0 ? 1 : e;
        }

        static double Part(double a, double b, double x) => Math.Abs(b - a) < 1e-4 ? -1 : Math.Min(Math.Max((x - a) / (b - a), 0), 1);

        static bool Same(in WarpState a, in WarpState b) => a.Unroll == b.Unroll && a.LogOffset == b.LogOffset && a.FocusYearsAgo == b.FocusYearsAgo && a.KLin == b.KLin &&
            a.RhoScale == b.RhoScale && a.FocusArc == b.FocusArc;

        /// <summary>The span of time a picture shows, as arcs, early to late: a lens its window with the soft ends, else all there is, up to now.</summary>
        static (double early, double late) Shown(in WarpState warp)
        {
            double early = Begins, late = DeepTime.NowArc;
            if (warp.FadeAmount <= 0.999f) return (early, late);
            double reach = warp.FadeHalfLength + warp.FadeSoftness, c = Math.Max(warp.LogOffset, 1e-9), focus = Math.Log(Math.Max(warp.FocusYearsAgo, 0) + c);
            early = Math.Min(early, DeepTime.ArcD(Math.Exp(focus + reach / warp.KLin) - c));
            late = Math.Max(late, DeepTime.ArcD(Math.Max(Math.Exp(focus - reach / warp.KLin) - c, 1e-6)));
            return (early, Math.Min(late, early - 1e-6));
        }

        /// <summary>The table of arcs over what a picture shows.</summary>
        void Tabulate(in WarpState warp)
        {
            (double early, double late) = Shown(warp);
            double from = PathAt(early), to = PathAt(late), u = early;
            for (int i = 0; i < Arcs; i++)
            {
                u = i == 0 ? early : i == Arcs - 1 ? late : ArcAt(from + (to - from) * i / (Arcs - 1), u, late);
                arcData[i] = (float)u;
            }

            tableFrom = from;
            tableStep = Math.Max(to - from, 1e-6) / (Arcs - 1);
        }

        /// <summary>The law for the shaders, and the table by which they know the time at a place of the path.</summary>
        void Push(in WarpState warp)
        {
            Tabulate(warp);
            Shader.SetGlobalVector(SpaceId, new Vector4((float)way.Runs, (float)way.Turns, (float)way.Depth, (float)way.Long));
            Shader.SetGlobalVector(HomeId, new Vector4((float)earth, (float)-way.Larger, (float)-way.Smaller, (float)EarthSize));
            Shader.SetGlobalVector(TurnId, new Vector4((float)first, (float)way.Back, (float)turned, (float)TableTo));
            Shader.SetGlobalVector(RangeId, new Vector4((float)tableFrom, (float)TableTo, (float)(1 / tableStep), BladeForm.FadesFrom));
            Shader.SetGlobalVector(SailId, new Vector4((float)way.Leans, (float)(way.LeansLate - way.Leans), (float)(1 / (earth - first)), (float)way.Hangs));
            Shader.SetGlobalFloatArray(ArcId, arcData);
        }
    }
}
