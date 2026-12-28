using System;
using UnityEngine;

namespace Why
{
    /// <summary>
    /// Parameters of the data-space -> world-space warp (see Docs/ARCHITECTURE.md).
    /// </summary>
    [Serializable]
    public struct WarpState
    {
        /// <summary>Focus arc: the point of the path that stays fixed while unrolling.</summary>
        public float FocusArc;

        /// <summary>0 = the base path (clock + straight human branch), 1 = the lens window is a straight timeline.</summary>
        public float Unroll;

        /// <summary>Lens log offset in years: small = logarithmic time, large = linear.</summary>
        public double LogOffset;

        /// <summary>Years ago at the center of the lens window.</summary>
        public double FocusYearsAgo;

        /// <summary>World units per ln unit of (yearsAgo + LogOffset) in the lens.</summary>
        public float KLin;

        public float RhoScale;
        public float YScale;

        /// <summary>Half length (world units) of the lens window; content beyond fades.</summary>
        public float FadeHalfLength;

        public float FadeSoftness;

        /// <summary>How strongly out-of-window content fades (usually = Unroll).</summary>
        public float FadeAmount;

        public static WarpState Polar => new WarpState
        {
            FocusArc = 0.5f,
            Unroll = 0,
            LogOffset = 1e3,
            FocusYearsAgo = 1e3,
            KLin = 1,
            RhoScale = 1,
            YScale = 1,
            FadeHalfLength = 1e4f,
            FadeSoftness = 1,
            FadeAmount = 0
        };

        /// <summary>
        /// A state that unrolls the window [yaNew, yaOld] into a straight timeline of the given length.
        /// </summary>
        public static WarpState Window(double yaOld, double yaNew, double logOffset, float length, float unroll = 1,
            float rhoScale = 1, float yScale = 1)
        {
            double lo = Math.Log(Math.Max(yaNew, 0) + logOffset);
            double hi = Math.Log(Math.Max(yaOld, 0) + logOffset);
            double center = 0.5 * (lo + hi);
            double yaF = Math.Exp(center) - logOffset;
            return new WarpState
            {
                FocusArc = DeepTime.Arc(Math.Max(yaF, 1e-9)),
                Unroll = unroll,
                LogOffset = logOffset,
                FocusYearsAgo = yaF,
                KLin = (float)(length / Math.Max(hi - lo, 1e-9)),
                RhoScale = rhoScale,
                YScale = yScale,
                FadeHalfLength = length * 0.5f,
                FadeSoftness = length * 0.25f,
                FadeAmount = unroll
            };
        }

        public static WarpState Lerp(WarpState a, WarpState b, float t)
        {
            // Lens parameters are irrelevant while nothing is unrolled; snap them so the unroll animation
            // straightens directly into the target window instead of sweeping through others.
            // The focus has no effect on the base path either, so the path unrolls around its final focus
            // instead of sliding along while it straightens.
            if (a.Unroll < 1e-3f)
            {
                a.LogOffset = b.LogOffset;
                a.FocusYearsAgo = b.FocusYearsAgo;
                a.KLin = b.KLin;
                a.FocusArc = b.FocusArc;
            }

            if (b.Unroll < 1e-3f)
            {
                b.LogOffset = a.LogOffset;
                b.FocusYearsAgo = a.FocusYearsAgo;
                b.KLin = a.KLin;
                b.FocusArc = a.FocusArc;
            }

            return new WarpState
            {
                FocusArc = Mathf.Lerp(a.FocusArc, b.FocusArc, t),
                Unroll = Mathf.Lerp(a.Unroll, b.Unroll, t),
                LogOffset = LogLerp(a.LogOffset, b.LogOffset, t),
                FocusYearsAgo = LogLerp(a.FocusYearsAgo + a.LogOffset, b.FocusYearsAgo + b.LogOffset, t) -
                                LogLerp(a.LogOffset, b.LogOffset, t),
                KLin = (float)LogLerp(a.KLin, b.KLin, t),
                RhoScale = (float)LogLerp(a.RhoScale, b.RhoScale, t),
                YScale = (float)LogLerp(a.YScale, b.YScale, t),
                FadeHalfLength = (float)LogLerp(a.FadeHalfLength, b.FadeHalfLength, t),
                FadeSoftness = (float)LogLerp(a.FadeSoftness, b.FadeSoftness, t),
                FadeAmount = Mathf.Lerp(a.FadeAmount, b.FadeAmount, t)
            };
        }

        static double LogLerp(double a, double b, float t)
        {
            a = Math.Max(a, 1e-12);
            b = Math.Max(b, 1e-12);
            return Math.Exp(Math.Log(a) + (Math.Log(b) - Math.Log(a)) * t);
        }
    }

    /// <summary>
    /// Owns the current warp, animates it, pushes it to the shaders, and mirrors the vertex shader's
    /// data -> world mapping on the CPU (labels, anchors, picking, camera framing).
    ///
    /// The base path is a circle from the Big Bang (6 o'clock) clockwise to 3 o'clock, where the human
    /// era leaves the circle on a straight tangent branch with near-linear time up to the present. The
    /// lens (Unroll) straightens the path around a focus and re-maps time to a window.
    /// </summary>
    public static class GraphWarp
    {
        static readonly int WarpA = Shader.PropertyToID("_WhyWarpA");
        static readonly int WarpB = Shader.PropertyToID("_WhyWarpB");
        static readonly int WarpC = Shader.PropertyToID("_WhyWarpC");
        static readonly int JId = Shader.PropertyToID("_WhyJ");
        static readonly int BaseAId = Shader.PropertyToID("_WhyBaseA");
        static readonly int BaseBId = Shader.PropertyToID("_WhyBaseB");
        static readonly int LnAge = Shader.PropertyToID("_WhyLnAge");

        static WarpState from = WarpState.Polar;
        static WarpState to = WarpState.Polar;
        static float t = 1, duration = 1;

        public static WarpState Current { get; private set; } = WarpState.Polar;
        public static WarpState Target => to;

        /// <summary>Incremented whenever the warp changes; consumers cache against it.</summary>
        public static int Version { get; private set; }

        public static bool Animating => t < 1;

        public static void Set(WarpState state)
        {
            from = to = Current = state;
            t = 1;
            Version++;
            Push();
        }

        public static void AnimateTo(WarpState target, float seconds)
        {
            if (seconds <= 0)
            {
                Set(target);
                return;
            }

            from = Current;
            to = target;
            duration = seconds;
            t = 0;
        }

        /// <summary>Advance the animation; call once per frame.</summary>
        public static void Tick(float dt)
        {
            if (t >= 1) return;
            t = Mathf.Min(1, t + dt / duration);
            float e = t * t * t * (t * (t * 6 - 15) + 10); // smootherstep
            Current = WarpState.Lerp(from, to, e);
            Version++;
            Push();
        }

        // ------------------------------------------------------------------ base path

        /// <summary>
        /// The unwarped path: a circle of radius R0 from the Big Bang (6 o'clock) clockwise to 3 o'clock,
        /// then a straight human branch tangent to the circle with near-linear time up to the present.
        /// </summary>
        public static class BasePath
        {
            /// <summary>Years ago at which the path leaves the circle (the dawn of civilizations, ~3000 BCE).</summary>
            public const double HandoffYearsAgo = 5000;

            /// <summary>Clockwise angle travelled on the circle from the Big Bang to the handoff (3 o'clock).</summary>
            public const float HandoffAngle = 1.5f * Mathf.PI;

            /// <summary>Length of the straight human branch (world units).</summary>
            public const float BranchLength = 8f;

            /// <summary>Log offset of the branch time axis: log-linear, so the explosion of the last centuries has room.</summary>
            public const double BranchLogOffset = 400;

            /// <summary>Clock arc of the handoff (3 o'clock).</summary>
            public static readonly float HandoffArc = DeepTime.Arc(HandoffYearsAgo);

            public static readonly float SigmaHandoff = GraphStyle.R0 * HandoffAngle;
            public static readonly float SigmaPerArc = SigmaHandoff / (1f - HandoffArc);
            static readonly double lnYaHC = Math.Log(HandoffYearsAgo + BranchLogOffset);
            static readonly double lnCH = Math.Log(BranchLogOffset);
            public static readonly float SigmaPerLn = (float)(BranchLength / (lnYaHC - lnCH));
            public static readonly float LnHandoffC = (float)lnYaHC;

            /// <summary>Arc length along the base path from the Big Bang (shader float math).</summary>
            public static float Sigma(float u, float ya)
            {
                if (u >= HandoffArc) return (1f - u) * SigmaPerArc;
                return SigmaHandoff + SigmaPerLn * (LnHandoffC - Mathf.Log(ya + (float)BranchLogOffset));
            }

            /// <summary>Position, tangent (toward the present) and outward normal of the unwarped path (xz).</summary>
            public static void Frame(float sigma, out Vector2 p, out Vector2 t, out Vector2 n)
            {
                if (sigma <= SigmaHandoff)
                {
                    float theta = 2f * Mathf.PI - sigma / GraphStyle.R0;
                    n = new Vector2(Mathf.Sin(theta), -Mathf.Cos(theta));
                    t = new Vector2(-Mathf.Cos(theta), -Mathf.Sin(theta));
                    p = GraphStyle.R0 * n;
                    return;
                }

                // at 3 o'clock: outward is +x, toward the present is -z
                n = new Vector2(1, 0);
                t = new Vector2(0, -1);
                p = new Vector2(GraphStyle.R0, 0) + t * (sigma - SigmaHandoff);
            }
        }

        /// <summary>Warp quantities derived from a state (what the shader receives).</summary>
        struct Derived
        {
            public float SigmaF, SH, BendRadius, LensC, LensLnYaF;

            /// <summary>Blend from base time to lens time (0..1): trails Unroll, see Derive.</summary>
            public float Remap;

            public Vector2 PJ, TJ, PF, TF, NF;
        }

        static Derived Derive(WarpState s)
        {
            Derived d;
            float unroll = Mathf.Clamp01(s.Unroll);
            d.LensC = (float)Math.Max(s.LogOffset, 1e-9);
            d.LensLnYaF = (float)Math.Log(Math.Max(s.FocusYearsAgo, 0) + Math.Max(s.LogOffset, 1e-9));
            float uF = Mathf.Max(s.FocusArc, 1e-4f);
            d.SigmaF = BasePath.Sigma(uF, ShaderYearsAgo(uF));
            BasePath.Frame(d.SigmaF, out d.PF, out d.TF, out d.NF);

            // The circle part (Big Bang -> junction) is SigmaHandoff long on the base path and `stretch` times
            // that in the lens (5x for cosmos: it maps the last 4.5 billion years to ~40 units; 177x for smv).
            // Blending those lengths linearly while the radius only grew as R0 / (1 - unroll) wound the path
            // into extra turns (1.2 for cosmos, 33 for smv) before it snapped straight at the end. Instead the
            // time remap trails the straightening and grows the circle part geometrically, as
            // stretch^(unroll^2), and the radius keeps its whole turn at (1 - unroll) x the clock's 270 degrees:
            // the path only ever opens, and no point doubles back. Fully unrolled the radius is R0 / 1e-3 as
            // before (the shader's sin() stays precise) and both end states are unchanged.
            float sLinH = s.KLin * (d.LensLnYaF - Mathf.Log((float)BasePath.HandoffYearsAgo + d.LensC));
            float sLinB = s.KLin * (d.LensLnYaF - Mathf.Log((float)DeepTime.AgeU + d.LensC));
            float stretch = Mathf.Max((sLinH - sLinB) / BasePath.SigmaHandoff, 1e-3f);
            float grow = Mathf.Pow(stretch, unroll * unroll); // circle part length / SigmaHandoff
            d.Remap = Mathf.Abs(stretch - 1f) > 1e-4f ? (grow - 1f) / (stretch - 1f) : unroll * unroll;
            d.SH = Mathf.Lerp(BasePath.SigmaHandoff - d.SigmaF, sLinH, d.Remap);
            d.BendRadius = GraphStyle.R0 * grow / Mathf.Max(1f - unroll, Mathf.Min(1e-3f * Mathf.Max(stretch, 1f), 1f));

            if (d.SigmaF <= BasePath.SigmaHandoff)
            {
                // the focus is on the circle: walk the (straightening) circle to the junction
                float phi = d.SH / d.BendRadius;
                float sh = Mathf.Sin(phi * 0.5f);
                d.PJ = d.PF + d.TF * (d.BendRadius * Mathf.Sin(phi)) - d.NF * (2f * d.BendRadius * sh * sh);
                d.TJ = d.TF * Mathf.Cos(phi) - d.NF * Mathf.Sin(phi);
            }
            else
            {
                // the focus is on the straight branch: the junction lies behind it on the same line
                d.PJ = d.PF + d.TF * d.SH;
                d.TJ = d.TF;
            }

            return d;
        }

        /// <summary>
        /// A warp worked out: what the shader receives, and what the mapping needs of it. Never changed once made, so a layer's
        /// worker thread reads a whole one while the main thread moves on to the next.
        /// </summary>
        sealed class Solved
        {
            public readonly WarpState State;
            public readonly Derived D;
            public readonly WarpMath.Map Map;

            public Solved(WarpState s)
            {
                State = s;
                D = Derive(s);
                Map = new WarpMath.Map
                {
                    SigmaF = D.SigmaF, SH = D.SH, BendRadius = D.BendRadius, LensC = D.LensC, LensLnYaF = D.LensLnYaF,
                    Remap = Mathf.Clamp01(D.Remap), PJ = D.PJ, TJ = D.TJ, KLin = s.KLin, RhoScale = s.RhoScale, YScale = s.YScale,
                    FadeHalfLength = s.FadeHalfLength, FadeSoftness = Mathf.Max(s.FadeSoftness, 1e-4f), FadeAmount = s.FadeAmount,
                    LnAge = (float)DeepTime.LnAgeU, HandoffArc = BasePath.HandoffArc, SigmaHandoff = BasePath.SigmaHandoff,
                    SigmaPerArc = BasePath.SigmaPerArc, SigmaPerLn = BasePath.SigmaPerLn, LnHandoffC = BasePath.LnHandoffC,
                    BranchLogOffset = (float)BasePath.BranchLogOffset
                };
            }
        }

        static volatile Solved solved = new Solved(WarpState.Polar);

        /// <summary>The warp worked out: the current one as it is kept, any other anew.</summary>
        static Solved Solve(in WarpState s)
        {
            Solved now = solved;
            return Same(s, now.State) ? now : new Solved(s);
        }

        static bool Same(in WarpState a, in WarpState b) =>
            a.FocusArc == b.FocusArc && a.Unroll == b.Unroll && a.LogOffset == b.LogOffset && a.FocusYearsAgo == b.FocusYearsAgo &&
            a.KLin == b.KLin && a.RhoScale == b.RhoScale && a.YScale == b.YScale && a.FadeHalfLength == b.FadeHalfLength &&
            a.FadeSoftness == b.FadeSoftness && a.FadeAmount == b.FadeAmount;

        public static void Push()
        {
            WarpState s = Current;
            solved = new Solved(s);
            Derived d = solved.D;
            Shader.SetGlobalVector(WarpA, new Vector4(d.SigmaF, GraphStyle.R0, d.Remap, s.YScale));
            Shader.SetGlobalVector(WarpB, new Vector4(d.LensC, d.LensLnYaF, s.KLin, s.RhoScale));
            Shader.SetGlobalVector(WarpC, new Vector4(s.FadeHalfLength, Mathf.Max(s.FadeSoftness, 1e-4f), s.FadeAmount, d.SH));
            Shader.SetGlobalVector(JId, new Vector4(d.PJ.x, d.PJ.y, d.TJ.x, d.TJ.y));
            Shader.SetGlobalVector(BaseAId, new Vector4(BasePath.HandoffArc, BasePath.SigmaPerArc, BasePath.SigmaHandoff, BasePath.SigmaPerLn));
            Shader.SetGlobalVector(BaseBId, new Vector4((float)BasePath.BranchLogOffset, BasePath.LnHandoffC, d.BendRadius,
                GraphStyle.HandoffFadeStartArc));
            Shader.SetGlobalFloat(LnAge, (float)DeepTime.LnAgeU);
        }

        /// <summary>Years ago for an arc, as the shader computes it (float precision).</summary>
        public static float ShaderYearsAgo(float u)
        {
            u = Mathf.Max(u, 1e-4f);
            float a = -1.4f - 2.39f * u;
            float g = Mathf.Pow(u, a) * Mathf.Log(u);
            return Mathf.Exp(g + (float)DeepTime.LnAgeU);
        }

        /// <summary>Lens time coordinate (world units from the focus, positive toward the present) - drives the focus fade.</summary>
        public static float UnrolledS(float u, WarpState s)
        {
            float c = (float)Math.Max(s.LogOffset, 1e-9);
            float lnYaF = (float)Math.Log(Math.Max(s.FocusYearsAgo, 0) + c);
            return s.KLin * (lnYaF - Mathf.Log(ShaderYearsAgo(u) + c));
        }

        /// <summary>Where a point stands in the world under the current warp: the exact mirror of WhyToWorld in WhyCommon.hlsl.</summary>
        public static Vector3 ToWorld(Vector3 data)
        {
            WarpMath.ToWorld(solved.Map, data, out Vector3 world);
            return world;
        }

        public static Vector3 ToWorld(float u, float y, float rho) => ToWorld(new Vector3(u, y, rho));

        /// <summary>The same under any warp (the current one costs no more than without it).</summary>
        public static Vector3 ToWorld(float u, float y, float rho, WarpState s)
        {
            WarpMath.ToWorld(Solve(s).Map, new Vector3(u, y, rho), out Vector3 world);
            return world;
        }

        /// <summary>Fade factor for out-of-focus time, mirroring the shader.</summary>
        public static float FocusFade(float u, WarpState s) => s.FadeAmount <= 0 ? 1 : WarpMath.FocusFade(Solve(s).Map, u);

        /// <summary>How a state lays the path out: where its focus lies on the base path, and how far its lens has taken over (the shader's _WhyWarpA.xz).</summary>
        public static void Laid(in WarpState s, out double focus, out double lens)
        {
            WarpMath.Map map = Solve(s).Map;
            focus = map.SigmaF;
            lens = map.Remap;
        }

        /// <summary>A place beside the path: so far along it (world units from the focus, toward the present), so far out from it, so high. The mirror of
        /// WhyOnPath in WhyCommon.hlsl.</summary>
        public static Vector3 OnPath(double along, double outward, float high) => OnPath(along, outward, high, Current);

        public static Vector3 OnPath(double along, double outward, float high, in WarpState s)
        {
            WarpMath.Map m = Solve(s).Map;
            Vector2 normal = new Vector2(-m.TJ.y, m.TJ.x), at;
            double ahead = along - m.SH;
            if (ahead >= 0) at = m.PJ + m.TJ * (float)ahead + normal * (float)outward;
            else
            {
                // (in doubles: a straight line is a circle of a very large radius)
                double phi = ahead / m.BendRadius, sin = Math.Sin(phi), half = Math.Sin(phi * 0.5), cos = Math.Cos(phi);
                at = m.PJ + m.TJ * (float)(m.BendRadius * sin + outward * sin) + normal * (float)(outward * cos - 2 * m.BendRadius * half * half);
            }

            return new Vector3(at.x, high, at.y);
        }

        /// <summary>Outward normal of the path (world xz) at the focus.</summary>
        public static Vector3 FocusNormal(WarpState s)
        {
            Derived d = Solve(s).D;
            return new Vector3(d.NF.x, 0, d.NF.y);
        }

        /// <summary>Tangent of the path (world xz) at the focus, pointing into the past.</summary>
        public static Vector3 FocusTangent(WarpState s)
        {
            Derived d = Solve(s).D;
            return new Vector3(-d.TF.x, 0, -d.TF.y);
        }

        /// <summary>Outward normal of the path (world xz) at an arc under a warp (camera framing, picking).</summary>
        public static Vector3 NormalAt(float u, WarpState s)
        {
            Vector3 a = ToWorld(u, 0, 0, s);
            Vector3 b = ToWorld(u, 0, 0.05f, s);
            Vector3 n = b - a;
            n.y = 0;
            return n.sqrMagnitude > 1e-12f ? n.normalized : FocusNormal(s);
        }

        /// <summary>The path at even steps of the arc (world xz) under the warp it was last asked for: <see cref="Inverse"/> searches it.</summary>
        static readonly Vector2[] path = new Vector2[801];

        static Solved pathOf, askedOf;
        static Vector3 askedAt;
        static float askedU, askedRho;

        /// <summary>
        /// Main thread: approximate inverse of the current warp: the arc and relevance under a world position (xz), found by
        /// searching along the path. Used for picking and the lens, by several layers for the same point: the last answer and
        /// the path's own places are kept while the warp stands.
        /// </summary>
        public static void Inverse(Vector3 world, out float u, out float rho)
        {
            Solved now = solved;
            if (askedOf == now && askedAt.Equals(world))
            {
                u = askedU;
                rho = askedRho;
                return;
            }

            int n = path.Length - 1;
            if (pathOf != now)
            {
                for (int i = 0; i <= n; i++) path[i] = OnPath(now, Mathf.Lerp(DeepTime.NowArc, 1f, i / (float)n));
                pathOf = now;
            }

            Vector2 q = new Vector2(world.x, world.z);
            float best = float.MaxValue;
            int at = 0;
            for (int i = 0; i <= n; i++)
            {
                float x = path[i].x - q.x, z = path[i].y - q.y, d = x * x + z * z;
                if (d >= best) continue;
                best = d;
                at = i;
            }

            // refine between its neighbours: the path is nearest where the line to the point stands square on it. (The distance
            // itself hardly changes there: as floats go, its least value tells the place only to a thousandth of the distance.)
            float near = Mathf.Lerp(DeepTime.NowArc, 1f, at / (float)n);
            float lo = Mathf.Max(DeepTime.NowArc, near - 1f / n), hi = Mathf.Min(1f, near + 1f / n);
            for (int it = 0; it < 18; it++)
            {
                float mid = 0.5f * (lo + hi);
                Vector2 away = q - OnPath(now, mid);
                Vector3 side = NormalAt(mid, now.State);
                if (away.x * side.z - away.y * side.x > 0) hi = mid; // the point lies further on, toward the present
                else lo = mid;
            }

            u = 0.5f * (lo + hi);
            Vector2 b = OnPath(now, u);
            Vector3 nrm = NormalAt(u, now.State);
            rho = Vector3.Dot(world - new Vector3(b.x, 0, b.y), nrm) / Mathf.Max(now.State.RhoScale, 1e-4f);
            askedOf = now;
            askedAt = world;
            askedU = u;
            askedRho = rho;
        }

        static Vector2 OnPath(Solved s, float u)
        {
            WarpMath.ToWorld(s.Map, new Vector3(u, 0, 0), out Vector3 p);
            return new Vector2(p.x, p.z);
        }
    }
}
