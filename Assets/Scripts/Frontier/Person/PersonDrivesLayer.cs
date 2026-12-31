using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// Pure anatomical curve math for the five primal Fear forces (pushing into the rear base of the skull onto
    /// the limbic brain), five primal Desire forces (emerging from the frontal cortex and extending outward forward),
    /// and the forward Company Hill trajectory contrast (concentric wage orbit vs steep entrepreneurial wealth climb).
    /// Separated from MonoBehaviour state so EditMode tests can verify every geometric invariant directly.
    /// </summary>
    public static class PersonDrivesMath
    {
        public const int ForceCount = 5;

        // John's exact original 5 Fears (IMG_0044: Cortisol / Adrenaline pushing into the rear skull base & limbic brain)
        public static readonly string[] FearNames =
        {
            "Starvation",
            "Isolation",
            "Murder",
            "Exposure",
            "Childless"
        };

        // John's exact original 5 Desires (IMG_0044: Dopamine / Oxytocin / Serotonin emerging from the frontal cortex)
        public static readonly string[] DesireNames =
        {
            "Food",
            "Collective",
            "Law",
            "Shelter",
            "Sex"
        };

        public static readonly Color[] FearColors =
        {
            new Color(1.00f, 0.38f, 0.16f), // Starvation — fiery ember-orange
            new Color(0.98f, 0.18f, 0.36f), // Isolation — crimson-rose (Dunbar exclusion)
            new Color(1.00f, 0.18f, 0.12f), // Murder — intense scarlet
            new Color(0.94f, 0.26f, 0.20f), // Exposure — deep vermilion
            new Color(0.88f, 0.30f, 0.16f)  // Childless — warm rust-crimson
        };

        public static readonly Color[] DesireColors =
        {
            new Color(0.24f, 0.88f, 1.00f), // Food — bright electric cyan
            new Color(0.32f, 0.94f, 0.82f), // Collective — luminous aqua-mint
            new Color(0.54f, 0.84f, 1.00f), // Law — crisp sky-blue
            new Color(0.96f, 0.84f, 0.44f), // Shelter — warm champagne-gold
            new Color(1.00f, 0.72f, 0.34f)  // Sex — radiant amber-gold
        };

        /// <summary>Limbic brain target inside the rear-lower cranial vault, upward and forward from the rear base of the skull (Nape).</summary>
        public static Vector3 LimbicTarget(Vector3 mindCenter, Quaternion headTurn, float scale)
        {
            return mindCenter + headTurn * (new Vector3(0f, -0.022f, -0.044f) * scale);
        }

        /// <summary>Frontal cortex origin inside the anterior prefrontal vault, directly behind the Brow.</summary>
        public static Vector3 FrontalOrigin(Vector3 mindCenter, Quaternion headTurn, float scale)
        {
            return mindCenter + headTurn * (new Vector3(0f, 0.012f, 0.056f) * scale);
        }

        /// <summary>
        /// Cubic Bezier (p0, p1, p2, p3) for one of the 5 Fear forces (index 0..4).
        /// Starts fanned behind the actor (-z), curves cleanly into the rear base of the skull (occipital-neck junction / Nape),
        /// and pushes upward &amp; forward directly onto the limbic brain core.
        /// </summary>
        public static void FearCurve(
            int index,
            int strand,
            Vector3 nape,
            Vector3 limbic,
            Quaternion headTurn,
            out Vector3 p0,
            out Vector3 p1,
            out Vector3 p2,
            out Vector3 p3)
        {
            float v = (2f - index) / 2f; // +1 (top) .. -1 (bottom)
            float arch = 1f - Mathf.Abs(v);
            float yFan = v * 0.46f - 0.04f;
            float xFan = (index % 2 == 0 ? 1f : -1f) * (0.03f + 0.03f * arch);
            float braid = (strand - 1) * 0.010f;

            Vector3 right = headTurn * Vector3.right;
            Vector3 up = headTurn * Vector3.up;
            Vector3 fwd = headTurn * Vector3.forward;

            // Exact rear base of the skull (occipital base right where skull meets top of neck).
            Vector3 skullBase = nape + up * (-0.050f) - fwd * 0.012f;

            p0 = skullBase + right * (xFan + braid * 1.4f) + up * (yFan + braid * 0.7f) - fwd * (0.86f + 0.08f * arch);
            p1 = skullBase + right * (xFan * 0.48f + braid) + up * (yFan * 0.50f - 0.04f + braid * 0.5f) - fwd * 0.36f;
            p2 = skullBase + right * (xFan * 0.10f + braid * 0.20f) + up * (v * 0.025f - 0.008f) + fwd * 0.015f;
            p3 = limbic + right * (braid * 0.16f) + up * (v * 0.024f) + fwd * 0.02f;
        }

        /// <summary>
        /// Cubic Bezier (p0, p1, p2, p3) for one of the 5 Desire forces (index 0..4).
        /// Originates inside the frontal cortex, emerges directly through the forehead / Brow, and extends outward forward (+z).
        /// </summary>
        public static void DesireCurve(
            int index,
            int strand,
            Vector3 frontal,
            Vector3 brow,
            Quaternion headTurn,
            out Vector3 p0,
            out Vector3 p1,
            out Vector3 p2,
            out Vector3 p3)
        {
            float v = (2f - index) / 2f; // +1 (top) .. -1 (bottom)
            float arch = 1f - Mathf.Abs(v);
            float yFan = v * 0.46f + 0.08f;
            float xFan = (index % 2 == 0 ? -1f : 1f) * (0.03f + 0.03f * arch);
            float braid = (strand - 1) * 0.010f;

            Vector3 right = headTurn * Vector3.right;
            Vector3 up = headTurn * Vector3.up;
            Vector3 fwd = headTurn * Vector3.forward;

            Vector3 cortexOut = brow + up * 0.025f;

            p0 = frontal + right * (braid * 0.16f) + up * (v * 0.024f);
            p1 = cortexOut + right * (xFan * 0.14f + braid * 0.24f) + up * (v * 0.055f + 0.01f) + fwd * 0.045f;
            p2 = cortexOut + right * (xFan * 0.56f + braid) + up * (yFan * 0.62f + braid * 0.5f) + fwd * 0.44f;
            p3 = cortexOut + right * (xFan + braid * 1.4f) + up * (yFan + braid * 0.7f) + fwd * (0.90f + 0.08f * arch);
        }

        /// <summary>
        /// Cubic Bezier segment for one quarter-arc of a horizontal concentric circle around a Company Hill
        /// (used both for the sculpted Company Hill contours and the flat concentric Wage Path orbiting the hill).
        /// </summary>
        public static void ConcentricArc(Vector3 center, float radius, float yOffset, int quarter, out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3)
        {
            const float kappa = 0.55228475f;
            float a0 = quarter * Mathf.PI * 0.5f;
            float a1 = a0 + Mathf.PI * 0.5f;
            Vector3 r0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
            Vector3 r1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            Vector3 t0 = new Vector3(-Mathf.Sin(a0), 0f, Mathf.Cos(a0));
            Vector3 t1 = new Vector3(-Mathf.Sin(a1), 0f, Mathf.Cos(a1));
            Vector3 c = center + Vector3.up * yOffset;
            p0 = c + r0 * radius;
            p3 = c + r1 * radius;
            p1 = p0 + t0 * (radius * kappa);
            p2 = p3 - t1 * (radius * kappa);
        }

        /// <summary>
        /// Steep, exaggerated entrepreneurial wealth-climb trajectory launching from the actor's brow/horizon,
        /// breaking out of the concentric company-hill wage orbit, and ascending sharply above the company peak.
        /// </summary>
        public static void WealthClimbCurve(Vector3 origin, Vector3 hillCenter, float hillHeight, out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3)
        {
            p0 = origin + new Vector3(0f, -0.02f, 0.25f);
            p1 = new Vector3(hillCenter.x + 0.12f, hillCenter.y + hillHeight * 0.35f, Mathf.Lerp(origin.z, hillCenter.z, 0.65f));
            p2 = new Vector3(hillCenter.x + 0.18f, hillCenter.y + hillHeight * 1.45f, hillCenter.z + 0.35f);
            p3 = new Vector3(hillCenter.x + 0.08f, hillCenter.y + hillHeight * 2.55f, hillCenter.z + 1.35f);
        }

        /// <summary>Evaluates a cubic Bezier at parameter t in [0, 1].</summary>
        public static Vector3 Eval(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1f - t;
            return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
        }
    }

    /// <summary>
    /// Renders the clean anatomical 5-Fear and 5-Desire rivers on the Person stage (matching John's original IMG_0044 diagram):
    /// - 5 crimson/amber Fear forces (Starvation, Isolation, Murder, Exposure, Childless) funneling into the rear base of the skull (Nape) onto the glowing limbic brain.
    /// - 5 cyan/gold Desire forces (Food, Collective, Law, Shelter, Sex) emerging from the glowing frontal cortex (Brow) and extending outward forward.
    /// - Optional Company Hill + Concentric Wage Orbit vs Steep Entrepreneurial Wealth-Climb trajectory ahead of the actor (<see cref="PathsAlpha"/>).
    /// Also provides <see cref="CleanMode"/> (off by default) to strip peripheral stage clutter.
    /// </summary>
    public sealed class PersonDrivesLayer : GraphLayer
    {
        // Runs after PersonCast (84) and PersonRiverLayer (85), and right BEFORE PersonThreads (87) uploads its ribbon table.
        public override int Order => 86;

        public static PersonDrivesLayer Now { get; private set; }

        public static bool CleanMode { get; private set; }
        public static float FearAlpha { get; private set; }
        public static float DesireAlpha { get; private set; }
        public static float PathsAlpha { get; private set; }

        public static float FocusZ { get; private set; }
        public static float FocusDist { get; private set; } = 4.65f;
        public static float FocusYaw { get; private set; } = -98f;
        public static float FocusPitch { get; private set; } = 9f;

        static float fearTarget, desireTarget, pathsTarget;
        static float fearSpeed = 1f, desireSpeed = 1f, pathsSpeed = 1f;
        static float targetZ, targetDist = 4.65f, targetYaw = -98f, targetPitch = 9f;

        LabelSystem labels;
        readonly List<LabelSpec> specs = new List<LabelSpec>();
        readonly List<float> sizes = new List<float>();
        readonly LabelSpec[] fearLabels = new LabelSpec[PersonDrivesMath.ForceCount];
        readonly LabelSpec[] desireLabels = new LabelSpec[PersonDrivesMath.ForceCount];
        LabelSpec fearHeader, desireHeader, limbicTag, frontalTag;
        LabelSpec hillTag, wageTag, climbTag;
        float larger = 1f;
        bool open;

        static readonly Color FearTextColor = new Color(1.00f, 0.80f, 0.72f);
        static readonly Color DesireTextColor = new Color(0.80f, 0.96f, 1.00f);
        static readonly Color FearHeaderColor = new Color(1.00f, 0.44f, 0.28f);
        static readonly Color DesireHeaderColor = new Color(0.42f, 0.92f, 1.00f);

        public static void ResetState()
        {
            CleanMode = false;
            FearAlpha = DesireAlpha = PathsAlpha = 0f;
            fearTarget = desireTarget = pathsTarget = 0f;
            fearSpeed = desireSpeed = pathsSpeed = 1f;
            FocusZ = targetZ = 0f;
            FocusDist = targetDist = 4.65f;
            FocusYaw = targetYaw = -98f;
            FocusPitch = targetPitch = 9f;
        }

        public static string CleanSentence()
        {
            if (PathsAlpha > 0.25f)
                return "Wage path orbits a company hill.\n<b><cspace=-0.04em><color=#FFFFFF>Entrepreneurial leverage climbs steeply upward.</color></cspace></b>";
            if (FrontierState.Lens == Lens.Future)
                return "Every choice shapes what comes next.\n<b><cspace=-0.04em><color=#FFFFFF>The probability field ahead of one life.</color></cspace></b>";
            if (FearAlpha > 0.15f && DesireAlpha < 0.15f)
                return "Five primal fears.\n<b><cspace=-0.04em><color=#FFFFFF>Pushing into the rear skull base and limbic brain.</color></cspace></b>";
            if (DesireAlpha > 0.15f && FearAlpha > 0.15f)
                return "Five fears push from behind.\n<b><cspace=-0.04em><color=#FFFFFF>Five desires extend from the frontal cortex.</color></cspace></b>";
            return "One individual actor.\n<b><cspace=-0.04em><color=#FFFFFF>Inside the living economic landscape.</color></cspace></b>";
        }

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            ResetState();
            specs.Clear();
            sizes.Clear();
            larger = 1f;
            open = false;
            if (PersonRoot.Stage == null) return;
            labels = ctx.Labels;

            fearHeader = AddLabel(15f, 9.5f, TextAlignmentOptions.Left, FearHeaderColor);
            desireHeader = AddLabel(15f, 9.5f, TextAlignmentOptions.Right, DesireHeaderColor);
            limbicTag = AddLabel(13f, 8.2f, TextAlignmentOptions.Right, new Color(1.00f, 0.56f, 0.40f));
            frontalTag = AddLabel(13f, 8.2f, TextAlignmentOptions.Left, new Color(0.58f, 0.96f, 1.00f));
            hillTag = AddLabel(13.5f, 8.6f, TextAlignmentOptions.Center, new Color(0.72f, 0.78f, 0.90f));
            wageTag = AddLabel(14f, 9.0f, TextAlignmentOptions.Left, new Color(0.52f, 0.78f, 1.00f));
            climbTag = AddLabel(14.5f, 9.4f, TextAlignmentOptions.Left, new Color(1.00f, 0.84f, 0.36f));

            for (int i = 0; i < PersonDrivesMath.ForceCount; i++)
            {
                fearLabels[i] = AddLabel(14f, 8.8f, TextAlignmentOptions.Left, FearTextColor);
                desireLabels[i] = AddLabel(14f, 8.8f, TextAlignmentOptions.Right, DesireTextColor);
            }

            labels.Replace(this, specs);

            FrontierShots.Setting("drivesclean", v => CleanMode = v != "0");
            FrontierShots.Setting("fear", v => FearAlpha = fearTarget = Mathf.Clamp01(Parse(v)));
            FrontierShots.Setting("desire", v => DesireAlpha = desireTarget = Mathf.Clamp01(Parse(v)));
            FrontierShots.Setting("paths", v => PathsAlpha = pathsTarget = Mathf.Clamp01(Parse(v)));
            FrontierShots.Setting("fearfly", v =>
            {
                string[] p = v.Split(',');
                fearTarget = Mathf.Clamp01(Parse(p[0]));
                fearSpeed = 1f / (p.Length > 1 ? Mathf.Max(0.1f, Parse(p[1])) : 2.2f);
            });
            FrontierShots.Setting("desirefly", v =>
            {
                string[] p = v.Split(',');
                desireTarget = Mathf.Clamp01(Parse(p[0]));
                desireSpeed = 1f / (p.Length > 1 ? Mathf.Max(0.1f, Parse(p[1])) : 2.2f);
            });
            FrontierShots.Setting("pathsfly", v =>
            {
                string[] p = v.Split(',');
                pathsTarget = Mathf.Clamp01(Parse(p[0]));
                pathsSpeed = 1f / (p.Length > 1 ? Mathf.Max(0.1f, Parse(p[1])) : 2.5f);
            });
            FrontierShots.Setting("drivesfocus", v =>
            {
                string[] p = v.Split(',');
                if (p.Length > 0) targetZ = Parse(p[0]);
                if (p.Length > 1) targetDist = Parse(p[1]);
                if (p.Length > 2) targetYaw = Parse(p[2]);
                if (p.Length > 3) targetPitch = Parse(p[3]);
            });

            Now = this;
        }

        static float Parse(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : 0f;

        LabelSpec AddLabel(float size, float priority, TextAlignmentOptions align, Color color)
        {
            LabelSpec s = new LabelSpec
            {
                Text = " ",
                Fixed = true,
                Hidden = true,
                OnTop = true,
                Candidates = false,
                SizePx = size,
                Priority = priority,
                Align = align,
                Color = color,
                Plate = new Color(0.010f, 0.014f, 0.022f, 0.78f)
            };
            specs.Add(s);
            sizes.Add(size);
            return s;
        }

        internal void LightHead(PersonCast cast, PersonCast.One o)
        {
            if (o?.Self == null || o.Up == null || o.There <= 0.01f) return;
            float fear = FearAlpha * o.There;
            float desire = DesireAlpha * o.There;
            if (fear <= 0.005f && desire <= 0.005f) return;

            Head head = o.Up.Head;
            Vector3[] middles = HeadShapes.Middles;
            float t = FlowClock.Wrapped;
            float fearPulse = 0.86f + 0.14f * Mathf.Sin(t * 3.1f);
            float desirePulse = 0.86f + 0.14f * Mathf.Sin(t * 2.6f + 1.2f);

            for (int i = 0; i < HeadShapes.Shards; i++)
            {
                Vector3 m = middles[i];
                if (fear > 0.01f && m.z < -0.05f && m.y < 0.42f)
                {
                    float w = Mathf.Clamp01((-m.z - 0.05f) / 0.80f) * Mathf.Clamp01((0.42f - m.y) / 0.90f);
                    head.Light(i, new Color(1.00f, 0.28f, 0.14f), fear * fearPulse * (0.52f + 0.48f * w));
                }
                else if (desire > 0.01f && m.z > 0.14f)
                {
                    float w = Mathf.Clamp01((m.z - 0.14f) / 0.78f);
                    head.Light(i, new Color(0.30f, 0.90f, 1.00f), desire * desirePulse * (0.50f + 0.50f * w));
                }
            }

            Quaternion turn = Quaternion.Euler(0f, o.Up.Yaw, 0f);
            Vector3 nape = o.Up.Nape;
            Vector3 brow = o.Up.Brow;
            Vector3 limbic = PersonDrivesMath.LimbicTarget(o.Head, turn, o.Up.Scale);
            Vector3 frontal = PersonDrivesMath.FrontalOrigin(o.Head, turn, o.Up.Scale);
            Vector3 skullBase = nape + (turn * Vector3.up) * (-0.050f) - (turn * Vector3.forward) * 0.012f;

            if (fear > 0.02f)
            {
                Vector3 impact = Vector3.Lerp(skullBase, limbic, 0.55f);
                cast.Light(PersonGlow.Shine, impact, 0.24f, new Color(1.00f, 0.28f, 0.14f), 0.36f * fear * fearPulse, -0.05f);
                cast.Light(PersonGlow.Shine, skullBase, 0.14f, new Color(1.00f, 0.42f, 0.18f), 0.26f * fear * fearPulse, -0.05f);
            }

            if (desire > 0.02f)
            {
                Vector3 emerge = Vector3.Lerp(frontal, brow, 0.58f);
                cast.Light(PersonGlow.Shine, emerge, 0.24f, new Color(0.30f, 0.90f, 1.00f), 0.36f * desire * desirePulse, -0.05f);
                cast.Light(PersonGlow.Shine, brow + (turn * Vector3.up) * 0.025f, 0.14f, new Color(0.68f, 0.96f, 1.00f), 0.24f * desire * desirePulse, -0.05f);
            }
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now == null) return;
            float dt = GraphTime.Delta;

            FearAlpha = Mathf.MoveTowards(FearAlpha, fearTarget, dt * fearSpeed);
            DesireAlpha = Mathf.MoveTowards(DesireAlpha, desireTarget, dt * desireSpeed);
            PathsAlpha = Mathf.MoveTowards(PathsAlpha, pathsTarget, dt * pathsSpeed);
            float ease = 1f - Mathf.Exp(-2.6f * dt);
            FocusZ = Mathf.Lerp(FocusZ, targetZ, ease);
            FocusDist = Mathf.Lerp(FocusDist, targetDist, ease);
            FocusYaw = Mathf.Lerp(FocusYaw, targetYaw, ease);
            FocusPitch = Mathf.Lerp(FocusPitch, targetPitch, ease);

            bool active = PersonRoot.Stage != null && PersonRoot.Stage.gameObject.activeSelf && !PersonRoot.Leaving
                && PersonCast.Now != null && PersonCast.Now.Two[0].Self != null && (FearAlpha > 0.005f || DesireAlpha > 0.005f || PathsAlpha > 0.005f);

            if (!active)
            {
                if (open)
                {
                    open = false;
                    foreach (LabelSpec s in specs) s.Hidden = true;
                    labels?.MarkDirty();
                }

                return;
            }

            open = true;
            if (larger != PersonRoot.Larger)
            {
                larger = PersonRoot.Larger;
                PersonRoot.Size(labels, specs, sizes);
            }

            PersonCast.One o = PersonCast.Now.Two[0];
            PersonThreads threads = PersonThreads.Now;
            Quaternion turn = Quaternion.Euler(0f, o.Up.Yaw, 0f);
            Vector3 nape = o.Up.Nape;
            Vector3 brow = o.Up.Brow;
            Vector3 limbic = PersonDrivesMath.LimbicTarget(o.Head, turn, o.Up.Scale);
            Vector3 frontal = PersonDrivesMath.FrontalOrigin(o.Head, turn, o.Up.Scale);

            float future = PersonRoot.Door(Lens.Future);
            float show = o.There * PersonRoot.Show.x;
            float riverDim = Mathf.Lerp(1f, 0.70f, Mathf.Max(future, PathsAlpha * 0.7f));
            bool dirty = false;

            // --- 5 FEAR FORCES: sleek fluid crimson-amber rivers curving into the rear base of the skull -> limbic brain ---
            if (threads != null && FearAlpha > 0.005f)
            {
                for (int i = 0; i < PersonDrivesMath.ForceCount; i++)
                {
                    float local = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((FearAlpha - i * 0.08f) / 0.62f));
                    if (local <= 0.005f) continue;
                    Color baseCol = PersonDrivesMath.FearColors[i];
                    float upto = Mathf.Lerp(0.05f, 1.12f, local);

                    for (int s = 0; s < 3; s++)
                    {
                        PersonDrivesMath.FearCurve(i, s, nape, limbic, turn, out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3);
                        bool core = s == 1;
                        Color c = core ? Color.Lerp(baseCol, Color.white, 0.22f) : baseCol;
                        float thick = core ? 0.0072f : 0.0145f;
                        float light = (core ? 2.45f : 0.85f) * show * riverDim * Mathf.SmoothStep(0f, 1f, local * 2f);
                        float seed = Mathf.Repeat(0.17f * i + 0.33f * s + 0.07f, 1f);
                        threads.Way(p0, p1, p2, p3, c, light, thick, seed, upto, 2f);
                    }
                }
            }

            // --- 5 DESIRE FORCES: sleek fluid cyan-gold rivers emerging from the frontal cortex -> extending outward forward ---
            if (threads != null && DesireAlpha > 0.005f)
            {
                for (int i = 0; i < PersonDrivesMath.ForceCount; i++)
                {
                    float local = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((DesireAlpha - i * 0.08f) / 0.62f));
                    if (local <= 0.005f) continue;
                    Color baseCol = PersonDrivesMath.DesireColors[i];
                    float upto = Mathf.Lerp(0.05f, 1.12f, local);

                    for (int s = 0; s < 3; s++)
                    {
                        PersonDrivesMath.DesireCurve(i, s, frontal, brow, turn, out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3);
                        bool core = s == 1;
                        Color c = core ? Color.Lerp(baseCol, Color.white, 0.22f) : baseCol;
                        float thick = core ? 0.0072f : 0.0145f;
                        float light = (core ? 2.45f : 0.85f) * show * riverDim * Mathf.SmoothStep(0f, 1f, local * 2f);
                        float seed = Mathf.Repeat(0.19f * i + 0.29f * s + 0.53f, 1f);
                        threads.Way(p0, p1, p2, p3, c, light, thick, seed, upto, 2f);
                    }
                }
            }

            // --- COMPANY HILL + CONCENTRIC WAGE ORBIT vs STEEP ENTREPRENEURIAL WEALTH-CLIMB PATH ---
            Vector3 hillCenter = o.Head + new Vector3(0.08f, -0.44f, 1.95f);
            float hillHeight = 0.72f;
            Vector3 climbAnchor = hillCenter + new Vector3(0.08f, hillHeight * 1.4f, 0.10f);

            if (threads != null && PathsAlpha > 0.005f)
            {
                float pVis = Mathf.SmoothStep(0f, 1f, PathsAlpha) * show;
                // 4 subtle translucent concentric contour rings forming a sculpted Company Hill ahead of the actor
                Color hillCol = new Color(0.36f, 0.48f, 0.72f);
                for (int ring = 0; ring < 4; ring++)
                {
                    float frac = ring / 3f;
                    float rad = Mathf.Lerp(0.76f, 0.16f, frac);
                    float y = hillHeight * Mathf.Pow(frac, 1.15f);
                    for (int q = 0; q < 4; q++)
                    {
                        PersonDrivesMath.ConcentricArc(hillCenter, rad, y, q, out Vector3 a0, out Vector3 a1, out Vector3 a2, out Vector3 a3);
                        threads.Way(a0, a1, a2, a3, hillCol, 0.85f * pVis, 0.007f, 0.11f * ring + 0.25f * q, 1.1f, 2f);
                    }
                }

                // Concentric Wage Path orbiting steadily around the flank of the Company Hill (flat contour loop)
                Color wageCol = new Color(0.38f, 0.74f, 1.00f);
                float wageR = 0.62f;
                float wageY = 0.20f;
                for (int q = 0; q < 4; q++)
                {
                    PersonDrivesMath.ConcentricArc(hillCenter, wageR, wageY, q, out Vector3 w0, out Vector3 w1, out Vector3 w2, out Vector3 w3);
                    threads.Way(w0, w1, w2, w3, wageCol, 2.85f * pVis, 0.011f, 0.25f * q, 1.1f, 2f);
                }
                // Connector from actor's brow into the concentric wage orbit
                Vector3 orbitEntry = hillCenter + new Vector3(0f, wageY, -wageR);
                threads.Way(brow + new Vector3(0f, -0.08f, 0.15f), Vector3.Lerp(brow, orbitEntry, 0.45f) + new Vector3(0f, -0.10f, 0f), orbitEntry + new Vector3(0f, 0f, -0.25f), orbitEntry, wageCol, 2.1f * pVis, 0.009f, 0.05f, 1.1f, 2f);

                // Steep, exaggerated Entrepreneurial Wealth-Climb trajectory shooting high above the company hill!
                PersonDrivesMath.WealthClimbCurve(brow, hillCenter, hillHeight, out Vector3 c0, out Vector3 c1, out Vector3 c2, out Vector3 c3);
                climbAnchor = PersonDrivesMath.Eval(c0, c1, c2, c3, 0.46f);
                Color climbCore = new Color(1.00f, 0.88f, 0.42f);
                Color climbHalo = new Color(1.00f, 0.62f, 0.16f);
                float uptoClimb = Mathf.Lerp(0.05f, 1.12f, Mathf.SmoothStep(0f, 1f, PathsAlpha));
                threads.Way(c0, c1, c2, c3, climbCore, 3.8f * pVis, 0.012f, 0.12f, uptoClimb, 2f);
                threads.Way(c0 + Vector3.up * 0.01f, c1 + Vector3.up * 0.015f, c2 + Vector3.up * 0.02f, c3 + Vector3.up * 0.02f, climbHalo, 1.6f * pVis, 0.024f, 0.44f, uptoClimb, 2f);
            }

            // --- Crisp, margin-safe labels anchored cleanly along the 5 Fear, 5 Desire, and Forward Path curves ---
            bool showDriveLabels = future < 0.25f && PathsAlpha < 0.25f && show > 0.4f;
            bool showFearLabels = FearAlpha > 0.35f && showDriveLabels;
            bool showDesireLabels = DesireAlpha > 0.35f && showDriveLabels;

            float width = PersonRoot.Width;
            float screenHigh = GraphRoot.Instance != null && GraphRoot.Instance.Rig != null && GraphRoot.Instance.Rig.Cam != null
                ? GraphRoot.Instance.Rig.Cam.pixelHeight / Mathf.Max(0.01f, LabelSystem.UiScale)
                : PersonRoot.High;
            float topPad = Mathf.Min(140f, screenHigh * 0.14f);
            float botPad = Mathf.Min(180f, screenHigh * 0.14f);
            float leftEdge = 24f;
            float rightEdge = width - 24f;
            float fearTopY = 1e5f, desireTopY = 1e5f;

            for (int i = 0; i < PersonDrivesMath.ForceCount; i++)
            {
                PersonDrivesMath.FearCurve(i, 1, nape, limbic, turn, out Vector3 fp0, out Vector3 fp1, out Vector3 fp2, out Vector3 fp3);
                Vector2 fSeen = PersonRoot.Seen(PersonDrivesMath.Eval(fp0, fp1, fp2, fp3, 0.30f));
                float fy = Mathf.Clamp(fSeen.y, topPad, screenHigh - botPad);
                if (i == 0) fearTopY = fy;
                float flocal = Mathf.Clamp01((FearAlpha - i * 0.08f) / 0.55f);
                dirty |= PutLabel(fearLabels[i], showFearLabels && flocal > 0.55f, PersonDrivesMath.FearNames[i], PersonRoot.Spot(leftEdge, fy), Vector2.zero);

                PersonDrivesMath.DesireCurve(i, 1, frontal, brow, turn, out Vector3 dp0, out Vector3 dp1, out Vector3 dp2, out Vector3 dp3);
                Vector2 dSeen = PersonRoot.Seen(PersonDrivesMath.Eval(dp0, dp1, dp2, dp3, 0.70f));
                float dy = Mathf.Clamp(dSeen.y, topPad, screenHigh - botPad);
                if (i == 0) desireTopY = dy;
                float dlocal = Mathf.Clamp01((DesireAlpha - i * 0.08f) / 0.55f);
                dirty |= PutLabel(desireLabels[i], showDesireLabels && dlocal > 0.55f, PersonDrivesMath.DesireNames[i], PersonRoot.Spot(rightEdge, dy), Vector2.zero);
            }

            dirty |= PutLabel(fearHeader, showFearLabels && fearTopY < 1e4f, "<b>5 FEAR FORCES</b>", PersonRoot.Spot(leftEdge, fearTopY - 68f), Vector2.zero);
            dirty |= PutLabel(desireHeader, showDesireLabels && desireTopY < 1e4f, "<b>5 DESIRE FORCES</b>", PersonRoot.Spot(rightEdge, desireTopY - 68f), Vector2.zero);
            dirty |= PutLabel(limbicTag, showFearLabels && !showDesireLabels, "Limbic brain", nape + new Vector3(0f, -0.24f, -0.02f), new Vector2(-4f, -4f));
            dirty |= PutLabel(frontalTag, showDesireLabels, "Frontal cortex", brow + new Vector3(0f, 0.24f, 0.02f), new Vector2(4f, 4f));

            bool showPathLabels = PathsAlpha > 0.45f && show > 0.4f;
            dirty |= PutLabel(hillTag, showPathLabels, "Company hill", hillCenter + Vector3.up * (hillHeight + 0.14f), Vector2.zero);
            Vector2 wageSeen = PersonRoot.Seen(hillCenter + new Vector3(0f, 0.02f, 0.10f));
            Vector2 climbSeen = PersonRoot.Seen(climbAnchor);
            dirty |= PutLabel(wageTag, showPathLabels, "Wage path\n<size=84%>concentric orbit</size>", PersonRoot.Spot(Mathf.Clamp(wageSeen.x - 40f, 220f, rightEdge - 190f), Mathf.Clamp(wageSeen.y + 84f, topPad, screenHigh - botPad)), Vector2.zero);
            dirty |= PutLabel(climbTag, showPathLabels, "Wealth climb\n<size=84%>entrepreneurial</size>", PersonRoot.Spot(Mathf.Clamp(climbSeen.x - 30f, 200f, rightEdge - 190f), Mathf.Clamp(climbSeen.y - 52f, topPad, screenHigh - botPad)), Vector2.zero);

            if (dirty) labels.MarkDirty();
        }

        bool PutLabel(LabelSpec s, bool on, string text, Vector3 stagePos, Vector2 pixelOffset)
        {
            bool changed = false;
            if (s.Hidden == on)
            {
                s.Hidden = !on;
                changed = true;
            }

            if (!on) return changed;
            if (s.Text != text)
            {
                labels.SetText(s, text);
                changed = true;
            }

            Vector3 world = PersonRoot.Stage.TransformPoint(stagePos);
            if ((s.Data - world).sqrMagnitude > 1e-12f || s.PixelOffset != pixelOffset)
            {
                s.Data = world;
                s.PixelOffset = pixelOffset;
                changed = true;
            }

            return changed;
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
            ResetState();
        }
    }
}
