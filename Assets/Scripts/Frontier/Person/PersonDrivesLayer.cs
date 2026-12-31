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
    /// the limbic brain) and five primal Desire forces (emerging from the frontal cortex and extending outward forward).
    /// Separated from MonoBehaviour state so EditMode tests can verify every geometric invariant directly.
    /// </summary>
    public static class PersonDrivesMath
    {
        public const int ForceCount = 5;

        public static readonly string[] FearNames =
        {
            "Scarcity",
            "Illness & cold",
            "Ostracism",
            "Physical harm",
            "No lineage"
        };

        public static readonly string[] DesireNames =
        {
            "Mastery",
            "Love & family",
            "Status & belonging",
            "Pleasure",
            "Shelter & wealth"
        };

        public static readonly Color[] FearColors =
        {
            new Color(1.00f, 0.38f, 0.16f), // Scarcity — fiery ember-orange
            new Color(0.96f, 0.24f, 0.18f), // Illness & cold — deep vermilion
            new Color(0.98f, 0.18f, 0.36f), // Ostracism — crimson-rose (Dunbar exclusion)
            new Color(1.00f, 0.22f, 0.12f), // Physical harm — scarlet
            new Color(0.90f, 0.30f, 0.16f)  // No lineage — warm rust-crimson
        };

        public static readonly Color[] DesireColors =
        {
            new Color(0.24f, 0.88f, 1.00f), // Mastery — bright electric cyan
            new Color(0.32f, 0.94f, 0.80f), // Love & family — luminous aqua-mint
            new Color(0.54f, 0.86f, 1.00f), // Status & belonging — sky ice-blue
            new Color(0.94f, 0.84f, 0.44f), // Pleasure — warm champagne-gold
            new Color(1.00f, 0.78f, 0.30f)  // Shelter & wealth — radiant gold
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

            // Start cleanly behind the skull (-fwd), gently curving down-and-in toward the rear skull base.
            p0 = skullBase + right * (xFan + braid * 1.4f) + up * (yFan + braid * 0.7f) - fwd * (0.86f + 0.08f * arch);
            p1 = skullBase + right * (xFan * 0.48f + braid) + up * (yFan * 0.50f - 0.04f + braid * 0.5f) - fwd * 0.36f;
            // Funnel tightly into the rear base of the skull (Nape / occipital base), angled upward toward the limbic brain.
            p2 = skullBase + right * (xFan * 0.10f + braid * 0.20f) + up * (v * 0.025f - 0.008f) + fwd * 0.015f;
            // Push upward and forward directly into the lower-rear limbic brain core!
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

            // Originate inside the anterior frontal cortex.
            p0 = frontal + right * (braid * 0.16f) + up * (v * 0.024f);
            // Emerge cleanly through the frontal cortex / forehead surface.
            p1 = cortexOut + right * (xFan * 0.14f + braid * 0.24f) + up * (v * 0.055f + 0.01f) + fwd * 0.045f;
            // Sweep gracefully outward and forward.
            p2 = cortexOut + right * (xFan * 0.56f + braid) + up * (yFan * 0.62f + braid * 0.5f) + fwd * 0.44f;
            // Extend outward forward into the horizon ahead of the actor.
            p3 = cortexOut + right * (xFan + braid * 1.4f) + up * (yFan + braid * 0.7f) + fwd * (0.90f + 0.08f * arch);
        }

        /// <summary>Evaluates a cubic Bezier at parameter t in [0, 1].</summary>
        public static Vector3 Eval(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1f - t;
            return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
        }
    }

    /// <summary>
    /// Renders the clean anatomical 5-Fear and 5-Desire rivers on the Person stage:
    /// - 5 crimson/amber Fear forces funneling into the rear base of the skull (Nape) and pushing onto the glowing limbic brain.
    /// - 5 cyan/gold Desire forces emerging from the glowing frontal cortex (Brow) and extending outward forward.
    /// Also provides <see cref="CleanMode"/> (off by default) to strip peripheral stage clutter when showcasing an individual actor's
    /// core causal drives and forward probability field.
    /// </summary>
    public sealed class PersonDrivesLayer : GraphLayer
    {
        // Runs after PersonCast (84) and PersonRiverLayer (85), and right BEFORE PersonThreads (87) uploads its ribbon table.
        public override int Order => 86;

        public static PersonDrivesLayer Now { get; private set; }

        /// <summary>When true, strips unnecessary graphics from the Person stage (moat rings, child head, roots, 100-strand neck river, output dots, agents, background tree).</summary>
        public static bool CleanMode { get; private set; }

        /// <summary>Current 0..1 visibility of the 5 Fear forces and 5 Desire forces.</summary>
        public static float FearAlpha { get; private set; }
        public static float DesireAlpha { get; private set; }

        /// <summary>Camera framing targets in CleanMode (Lens.People), smoothly interpolated so Fear/Desire/Whole profile shots frame cleanly on vertical and wide screens.</summary>
        public static float FocusZ { get; private set; }
        public static float FocusDist { get; private set; } = 4.65f;
        public static float FocusYaw { get; private set; } = -98f;
        public static float FocusPitch { get; private set; } = 9f;

        static float fearTarget, desireTarget;
        static float fearSpeed = 1f, desireSpeed = 1f;
        static float targetZ, targetDist = 4.65f, targetYaw = -98f, targetPitch = 9f;

        LabelSystem labels;
        readonly List<LabelSpec> specs = new List<LabelSpec>();
        readonly List<float> sizes = new List<float>();
        readonly LabelSpec[] fearLabels = new LabelSpec[PersonDrivesMath.ForceCount];
        readonly LabelSpec[] desireLabels = new LabelSpec[PersonDrivesMath.ForceCount];
        LabelSpec fearHeader, desireHeader, limbicTag, frontalTag;
        float larger = 1f;
        bool open;

        static readonly Color FearTextColor = new Color(1.00f, 0.80f, 0.72f);
        static readonly Color DesireTextColor = new Color(0.80f, 0.96f, 1.00f);
        static readonly Color FearHeaderColor = new Color(1.00f, 0.44f, 0.28f);
        static readonly Color DesireHeaderColor = new Color(0.42f, 0.92f, 1.00f);

        public static void ResetState()
        {
            CleanMode = false;
            FearAlpha = DesireAlpha = 0f;
            fearTarget = desireTarget = 0f;
            fearSpeed = desireSpeed = 1f;
            FocusZ = targetZ = 0f;
            FocusDist = targetDist = 4.65f;
            FocusYaw = targetYaw = -98f;
            FocusPitch = targetPitch = 9f;
        }

        public static string CleanSentence()
        {
            if (FrontierState.Lens == Lens.Future)
            {
                PersonSelf s = PersonState.Self;
                int made = PersonState.Net?.Out("made-once")?.Index ?? -1;
                if (s != null && made >= 0 && s.Does[made])
                    return "Scalable leverage changes the odds.\n<b><cspace=-0.04em><color=#FFFFFF>The probability field bends upward.</color></cspace></b>";
                return "Every choice shapes what comes next.\n<b><cspace=-0.04em><color=#FFFFFF>The probability field ahead of one life.</color></cspace></b>";
            }

            if (FearAlpha > 0.15f && DesireAlpha < 0.15f)
                return "Five primal fears.\n<b><cspace=-0.04em><color=#FFFFFF>Pushing into the rear skull base and limbic brain.</color></cspace></b>";
            if (DesireAlpha > 0.15f && FearAlpha > 0.15f)
                return "Five fears push from behind.\n<b><cspace=-0.04em><color=#FFFFFF>Five desires extend from the frontal cortex.</color></cspace></b>";
            return "One individual actor.\n<b><cspace=-0.04em><color=#FFFFFF>Inside the living economic topology.</color></cspace></b>";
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

            // Left-aligned on the left side of the frame (Fear) and Right-aligned on the right side (Desire) so ZERO labels ever clip off portrait edges!
            fearHeader = AddLabel(15f, 9.5f, TextAlignmentOptions.Left, FearHeaderColor);
            desireHeader = AddLabel(15f, 9.5f, TextAlignmentOptions.Right, DesireHeaderColor);
            limbicTag = AddLabel(13f, 8.2f, TextAlignmentOptions.Right, new Color(1.00f, 0.56f, 0.40f));
            frontalTag = AddLabel(13f, 8.2f, TextAlignmentOptions.Left, new Color(0.58f, 0.96f, 1.00f));

            for (int i = 0; i < PersonDrivesMath.ForceCount; i++)
            {
                fearLabels[i] = AddLabel(13.5f, 8.8f, TextAlignmentOptions.Left, FearTextColor);
                desireLabels[i] = AddLabel(13.5f, 8.8f, TextAlignmentOptions.Right, DesireTextColor);
            }

            labels.Replace(this, specs);

            FrontierShots.Setting("drivesclean", v => CleanMode = v != "0");
            FrontierShots.Setting("fear", v =>
            {
                float a = Mathf.Clamp01(Parse(v));
                FearAlpha = fearTarget = a;
            });
            FrontierShots.Setting("desire", v =>
            {
                float a = Mathf.Clamp01(Parse(v));
                DesireAlpha = desireTarget = a;
            });
            FrontierShots.Setting("fearfly", v =>
            {
                string[] p = v.Split(',');
                fearTarget = Mathf.Clamp01(Parse(p[0]));
                float sec = p.Length > 1 ? Mathf.Max(0.1f, Parse(p[1])) : 2.2f;
                fearSpeed = 1f / sec;
            });
            FrontierShots.Setting("desirefly", v =>
            {
                string[] p = v.Split(',');
                desireTarget = Mathf.Clamp01(Parse(p[0]));
                float sec = p.Length > 1 ? Mathf.Max(0.1f, Parse(p[1])) : 2.2f;
                desireSpeed = 1f / sec;
            });
            FrontierShots.Setting("drivesfocus", v =>
            {
                // drivesfocus=z[,dist[,yaw[,pitch]]]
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

        /// <summary>
        /// Called from <see cref="PersonCast.Tick"/> right before <see cref="PersonHead.Write"/> so the rear-lower limbic brain shards
        /// ignite in crimson-amber under Fear pressure and the frontal cortex shards ignite in electric cyan-gold under Desire pull.
        /// </summary>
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

            // Light exact crystalline brain shards by anatomical region on the mind ellipsoid:
            // rear-lower shards (z < -0.05, y < 0.42) = limbic brain; anterior shards (z > 0.14) = frontal cortex.
            for (int i = 0; i < HeadShapes.Shards; i++)
            {
                Vector3 m = middles[i];
                if (fear > 0.01f && m.z < -0.05f && m.y < 0.42f)
                {
                    float w = Mathf.Clamp01((-m.z - 0.05f) / 0.80f) * Mathf.Clamp01((0.42f - m.y) / 0.90f);
                    float intensity = fear * fearPulse * (0.52f + 0.48f * w);
                    head.Light(i, new Color(1.00f, 0.28f, 0.14f), intensity);
                }
                else if (desire > 0.01f && m.z > 0.14f)
                {
                    float w = Mathf.Clamp01((m.z - 0.14f) / 0.78f);
                    float intensity = desire * desirePulse * (0.50f + 0.50f * w);
                    head.Light(i, new Color(0.30f, 0.90f, 1.00f), intensity);
                }
            }

            Quaternion turn = Quaternion.Euler(0f, o.Up.Yaw, 0f);
            Vector3 nape = o.Up.Nape;
            Vector3 brow = o.Up.Brow;
            Vector3 limbic = PersonDrivesMath.LimbicTarget(o.Head, turn, o.Up.Scale);
            Vector3 frontal = PersonDrivesMath.FrontalOrigin(o.Head, turn, o.Up.Scale);
            Vector3 skullBase = nape + (turn * Vector3.up) * (-0.050f) - (turn * Vector3.forward) * 0.012f;

            // Subtle anatomical impact/emergence HDR glows right at the rear skull base -> limbic brain and frontal cortex -> brow.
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
            float ease = 1f - Mathf.Exp(-2.6f * dt);
            FocusZ = Mathf.Lerp(FocusZ, targetZ, ease);
            FocusDist = Mathf.Lerp(FocusDist, targetDist, ease);
            FocusYaw = Mathf.Lerp(FocusYaw, targetYaw, ease);
            FocusPitch = Mathf.Lerp(FocusPitch, targetPitch, ease);

            bool active = PersonRoot.Stage != null && PersonRoot.Stage.gameObject.activeSelf && !PersonRoot.Leaving
                && PersonCast.Now != null && PersonCast.Now.Two[0].Self != null && (FearAlpha > 0.005f || DesireAlpha > 0.005f);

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
            float riverDim = Mathf.Lerp(1f, 0.72f, future);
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

            // --- Crisp, margin-safe labels anchored right along each of the 5 Fear and 5 Desire rivers ---
            bool showFearLabels = FearAlpha > 0.35f && future < 0.25f && show > 0.4f;
            bool showDesireLabels = DesireAlpha > 0.35f && future < 0.25f && show > 0.4f;

            float width = PersonRoot.Width;
            float leftEdge = 24f;
            float rightEdge = width - 24f;
            float fearTopY = 1e5f, desireTopY = 1e5f;

            for (int i = 0; i < PersonDrivesMath.ForceCount; i++)
            {
                PersonDrivesMath.FearCurve(i, 1, nape, limbic, turn, out Vector3 fp0, out Vector3 fp1, out Vector3 fp2, out Vector3 fp3);
                Vector2 fSeen = PersonRoot.Seen(PersonDrivesMath.Eval(fp0, fp1, fp2, fp3, 0.30f));
                float fy = Mathf.Clamp(fSeen.y, 260f, PersonRoot.High - 360f);
                if (i == 0) fearTopY = fy;
                float flocal = Mathf.Clamp01((FearAlpha - i * 0.08f) / 0.55f);
                dirty |= PutLabel(fearLabels[i], showFearLabels && flocal > 0.55f, PersonDrivesMath.FearNames[i], PersonRoot.Spot(leftEdge, fy), Vector2.zero);

                PersonDrivesMath.DesireCurve(i, 1, frontal, brow, turn, out Vector3 dp0, out Vector3 dp1, out Vector3 dp2, out Vector3 dp3);
                Vector2 dSeen = PersonRoot.Seen(PersonDrivesMath.Eval(dp0, dp1, dp2, dp3, 0.70f));
                float dy = Mathf.Clamp(dSeen.y, 260f, PersonRoot.High - 360f);
                if (i == 0) desireTopY = dy;
                float dlocal = Mathf.Clamp01((DesireAlpha - i * 0.08f) / 0.55f);
                dirty |= PutLabel(desireLabels[i], showDesireLabels && dlocal > 0.55f, PersonDrivesMath.DesireNames[i], PersonRoot.Spot(rightEdge, dy), Vector2.zero);
            }

            dirty |= PutLabel(fearHeader, showFearLabels && fearTopY < 1e4f, "<b>5 FEAR FORCES</b>", PersonRoot.Spot(leftEdge, fearTopY - 72f), Vector2.zero);
            dirty |= PutLabel(desireHeader, showDesireLabels && desireTopY < 1e4f, "<b>5 DESIRE FORCES</b>", PersonRoot.Spot(rightEdge, desireTopY - 72f), Vector2.zero);
            dirty |= PutLabel(limbicTag, showFearLabels && !showDesireLabels, "Limbic brain", nape + new Vector3(0f, -0.24f, -0.02f), new Vector2(-4f, -4f));
            dirty |= PutLabel(frontalTag, showDesireLabels, "Frontal cortex", brow + new Vector3(0f, 0.24f, 0.02f), new Vector2(4f, 4f));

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
