using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using Why.Laws;

namespace Why.Matter
{
    /// <summary>
    /// The powers of ten at the blades of space, as the numbers on an axis: at the tip of each how many metres things are across there, and in one gap what lies
    /// between two blades: ten times, ten times, ten times. When the camera has come to rest, a number whose place is taken, or not in the picture, slides inward
    /// along its rim to the first one that is free, off the names, the icons and the drawing of the rules; one that finds none is left out.
    /// </summary>
    public sealed class SpaceTens
    {
        /// <summary>The gaps (by the smaller of the two blades) in which the steps of ten may stand in a view, the best first.</summary>
        static readonly (string view, double[] gaps)[] Views =
        {
            ("overview", Array.Empty<double>()), ("cosmos", new double[] { 12, 9, 15, 6, 3 }), ("stars", new double[] { 0, 3, 6 }), ("earth", new double[] { 0, 3, 6 })
        };

        /// <summary>Where they may stand: so far out along the rims (shares of the whole length), the best first.</summary>
        static readonly float[] AtTips = { 0.97f, 0.9f, 0.84f, 0.78f, 0.72f, 0.66f, 0.6f, 0.54f, 0.48f }, InGaps = { 0.44f, 0.5f, 0.38f, 0.56f, 0.62f, 0.32f, 0.68f };

        const float TipPx = 13, StepPx = 12;

        /// <summary>What it keeps from the edges of the picture, from the title above and from the line of time below (canvas units).</summary>
        const float Edge = 20, Head = 104, Foot = 150;

        /// <summary>So long after the camera has come to rest the numbers look for their places (seconds): again and again, since the icons and their names are still on their
        /// way to theirs. A number slides by so much of the rim's length a second.</summary>
        static readonly float[] LookAt = { 0.25f, 0.8f, 1.5f, 2.5f, 4 };
        const float Slides = 0.9f;

        static readonly Color Tip = new Color(0.8f, 0.78f, 0.78f), Step = new Color(0.8f, 0.76f, 0.76f), Under = new Color(0.02f, 0.012f, 0.014f, 0.6f);

        sealed class Mark
        {
            public LabelSpec Label;
            public double Size;
            public float At = AtTips[0], To = AtTips[0];
            public bool Free;
        }

        readonly ViewNames names = new ViewNames();
        readonly List<Mark> tips = new List<Mark>(), steps = new List<Mark>();
        readonly List<Rect> taken = new List<Rect>();
        readonly List<Vector2[]> ways = new List<Vector2[]>();
        ViewPreset view;
        static readonly Predicate<LabelSpec> Ours = spec => spec.Mark;
        double[] gaps = Array.Empty<double>();
        double gap;
        int law = -1, seen = -1, looks;
        float rested;
        bool here;

        public void Prepare(GraphContext ctx)
        {
            for (double size = 0; size <= SpaceLaw.GreatestSize; size += SpaceShells.Step) tips.Add(Add(size, Power(size), TipPx, Tip, Under));
            for (int k = 0; k < SpaceShells.Step; k++) steps.Add(Add(k + 0.5, "\u00d710", StepPx, Step, default));

            Mark Add(double size, string text, float px, Color colour, Color plate)
            {
                LabelSpec label = new LabelSpec
                {
                    Text = text, Fixed = true, Priority = 44, SizePx = px, Color = colour, Align = TextAlignmentOptions.Center, Plate = plate, Mark = true, Hidden = true
                };
                ctx.Labels.Add(label);
                return new Mark { Label = label, Size = size };
            }
        }

        /// <summary>What stands at the tip of a blade: the unit only at the two ends of the scale.</summary>
        static string Power(double size) =>
            size < 0.5 ? "1 m" : "10" + SpaceLod.Raised(size.ToString("0", CultureInfo.InvariantCulture)) + (size > SpaceLaw.GreatestSize - 0.5 ? " m" : "");

        public void OnFocus(ViewPreset preset)
        {
            names.OnFocus(preset);
            view = ViewPresets.Get(ViewNames.Like(preset));
            int i = Array.FindIndex(Views, v => v.view == view.Id);
            here = i >= 0;
            gaps = here ? Views[i].gaps : Array.Empty<double>();
            looks = 0;
            rested = 0;
            foreach (Mark m in tips) m.Free = false;
            foreach (Mark m in steps) m.Free = false;
        }

        public void Tick(GraphContext ctx, CameraRig rig, SpaceSight sight)
        {
            names.Tick(ctx, rig);
            if (rig == null || rig.Cam == null) return;
            SpaceLaw now = SpaceLaw.Now;
            bool moved = law != SpaceLaw.Version;
            rested = rig.Version != seen || moved ? 0 : rested + GraphTime.Delta;
            if (rested == 0) looks = 0;
            law = SpaceLaw.Version;
            seen = rig.Version;
            if (here && looks < LookAt.Length && rested >= LookAt[looks])
            {
                looks++;
                moved = true;
                Look(ctx, rig, sight, now);
            }

            foreach (Mark m in tips)
            {
                if (m.At != m.To) moved = true;
                m.At = m.Label.Hidden ? m.To : Mathf.MoveTowards(m.At, m.To, Slides * GraphTime.Delta);
            }

            bool changed = moved;
            foreach (Mark m in tips) changed |= Set(m, m.Size);
            foreach (Mark m in steps) changed |= Set(m, gap + m.Size);
            if (changed) ctx.Labels.MarkDirty();

            bool Set(Mark m, double size)
            {
                if (moved) m.Label.Data = Place(now, size, m.At);
                bool hidden = !(here && names.There && m.Free), other = m.Label.Hidden != hidden;
                m.Label.Hidden = hidden;
                return other;
            }
        }

        /// <summary>For the self-check: which blades have no number, and those whose number has a place and does not stand there all the same.</summary>
        public string Missing(GraphContext ctx, out bool wrong)
        {
            List<(LabelSpec spec, Rect letters, float em)> shown = new List<(LabelSpec, Rect, float)>();
            ctx.Labels.Shown(shown);
            wrong = false;
            if (!here || looks < LookAt.Length) return null;
            List<string> without = new List<string>();
            foreach (Mark m in tips)
            {
                bool stands = shown.Exists(s => s.spec == m.Label);
                if (stands) continue;
                without.Add($"10^{m.Size:0}{(m.Free ? " (pushed out)" : "")}");
                wrong |= m.Free;
            }

            return without.Count == 0 ? "every blade" : "every blade but " + string.Join(", ", without);
        }

        static Vector3 Place(SpaceLaw law, double size, float share) =>
            GraphWarp.OnPath(law.Along(size, share * law.Ends), law.Outward(share * law.Ends), GraphStyle.MatterY);

        /// <summary>Finds each number its place, from the largest blade to the smallest, and then a gap with room for the three steps.</summary>
        void Look(GraphContext ctx, CameraRig rig, SpaceSight sight, SpaceLaw law)
        {
            // the small drawing of the rules with its equations, and the strand from it to the Big Bang
            taken.Clear();
            ways.Clear();
            RootsLayer.Keeps(view, GraphWarp.Current, rig.Pose, taken, ways);
            for (int i = tips.Count - 1; i >= 0; i--)
            {
                Mark m = tips[i];
                m.Free = false;
                for (int k = 0; k < AtTips.Length && !m.Free; k++)
                {
                    m.Free = Has(ctx, rig, sight, law, m, m.Size, AtTips[k], out Rect box);
                    if (!m.Free) continue;
                    taken.Add(box);
                    m.To = AtTips[k];
                }
            }

            foreach (Mark m in steps) m.Free = false;
            foreach (double from in gaps)
                foreach (float share in InGaps)
                {
                    bool room = true;
                    Rect last = default;
                    for (int k = 0; k < steps.Count && room; k++)
                    {
                        room = Has(ctx, rig, sight, law, steps[k], from + steps[k].Size, share, out Rect box) && !(k > 0 && box.Overlaps(last));
                        last = box;
                    }

                    if (!room) continue;
                    gap = from;
                    foreach (Mark m in steps)
                    {
                        m.At = m.To = share;
                        m.Free = true;
                    }

                    return;
                }
        }

        /// <summary>Whether a number has room at a place of its rim: the rim is drawn there, and the number stands in the picture, under no icon and on no name.</summary>
        bool Has(GraphContext ctx, CameraRig rig, SpaceSight sight, SpaceLaw law, Mark mark, double size, float share, out Rect box)
        {
            float unit = UiFactory.CanvasScale;
            Vector3 at = rig.Cam.WorldToScreenPoint(Place(law, size, share));
            Rect room = box = ctx.Labels.Room(mark.Label, at);
            if (at.z <= 0 || !sight.Runs(rig.Cam.transform.position, size, share * (float)law.Ends)) return false;
            if (room.xMin < Edge * unit || room.xMax > rig.Cam.pixelWidth - Edge * unit || room.yMin < Foot * unit || room.yMax > rig.Cam.pixelHeight - Head * unit) return false;
            if (taken.Exists(t => t.Overlaps(room)) || ways.Exists(w => On(w, room)) || !ctx.Labels.HasRoom(room, Ours)) return false;
            for (int k = 0; k < 5; k++)
            {
                Vector2 corner = k == 4 ? room.center : new Vector2(k % 2 == 0 ? room.xMin : room.xMax, k < 2 ? room.yMin : room.yMax);
                if (MatterBodiesLayer.Under(rig, corner, out SpaceShell _)) return false;
            }

            return true;
        }

        /// <summary>Whether a line on the screen runs through a room.</summary>
        static bool On(Vector2[] line, Rect room)
        {
            for (int i = 1; i < line.Length; i++)
                if (SpaceChain.Runs(line[i - 1], line[i], room.center, 0.5f * room.size)) return true;

            return false;
        }
    }
}
