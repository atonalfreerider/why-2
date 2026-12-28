using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// How the blades of space are to be read: one sentence on the black beyond their tips, or where a tall screen has no black left on the lowest wall, until the
    /// camera leaves the view's own pose. What a single blade
    /// stands for is said by the card at the pointer (<see cref="SpacePointer"/>), its name by the icon that floats over it (<see cref="MatterBodiesLayer"/>).
    /// </summary>
    public sealed class SpaceNames
    {
        /// <summary>A name with how wide the thing is under it.</summary>
        public static string Lines(string name, string width) => name + "\n<size=78%><color=#C4A49E>" + width + "</color></size>";

        const string Next = "Each blade is a thousand\ntimes wider than the next.";

        const string Lines3 = "Each blade is a thousand times wider than the next.\nThe two bright lines between them: ten times, a hundred times.";

        /// <summary>The sentence of a view on a wide screen or a tall one, the size of the blade near whose tip it stands, and on which side of that it is looked for first
        /// (degrees from the right, against the clock); or where on the walls its middle lies (shares of the screen from the lower left).</summary>
        static readonly (string view, bool tall, double size, float side, string words, Vector2 on)[] Readings =
        {
            ("overview", false, 6, 180, Next, default), ("overview", true, 3, 90, Next, default),
            ("cosmos", false, 9, 60, Lines3, default), ("cosmos", true, 0, 0, Next, new Vector2(0.72f, 0.30f)),
            ("stars", false, 3, 60, Lines3, default), ("stars", true, 0, 0, Next, new Vector2(0.72f, 0.36f)),
            ("earth", false, 3, 60, Lines3, default), ("earth", true, 0, 0, Next, new Vector2(0.72f, 0.36f))
        };

        /// <summary>What lies under it on a wall, as under the numbers there.</summary>
        static readonly Color Under = new Color(0.02f, 0.012f, 0.014f, 0.6f);

        const float ReadingPx = 17;

        static readonly Color Light = new Color(0.96f, 0.93f, 0.92f);

        /// <summary>The breadth of a letter and the height of a line of it, about, and how far it keeps from the blades (px at 1080p).</summary>
        const float Letter = 8.4f, Line = 20, Apart = 20;

        /// <summary>So far down from its rim a blade counts as what a sentence keeps off (world units): there two thirds of its light are gone.</summary>
        const float Deep = 6;

        /// <summary>What the title and the buttons take at the top of a wide screen and of a tall one, and how near the edge it may stand (canvas units).</summary>
        const float HeadWide = 116, HeadTall = 108, Edge = 28;

        readonly ViewNames names = new ViewNames();
        readonly List<(LabelSpec label, string view, bool tall)> readings = new List<(LabelSpec, string, bool)>();

        public void Prepare(GraphContext ctx)
        {
            foreach ((string view, bool tall, double _, float _, string words, Vector2 on) in Readings)
            {
                LabelSpec label = names.Own(ctx, new LabelSpec
                {
                    Text = words, Fixed = true, Priority = 62, SizePx = ReadingPx, Color = Light, Align = TextAlignmentOptions.Left, Ids = SpaceShells.Ids, Glance = FirstGlance.Rank(words),
                    Plate = on != default ? Under : default
                }, view);
                if (tall) names.Tall(label);
                else names.Wide(label);
                names.Bare(label);
                names.Still(label);
                readings.Add((label, view, tall));
            }
        }

        public void ShadeWith(Func<string, Mesh, Material, MeshRenderer> add) => names.ShadeWith(add, "NamesOfShells", GraphMaterials.QueueMatter + 2, MatterBodies.NameShade);

        /// <summary>Sets the sentence of a view on its place there.</summary>
        public void OnFocus(ViewPreset preset)
        {
            names.OnFocus(preset);
            string view = ViewNames.Like(preset);
            foreach ((LabelSpec label, string of, bool tall) in readings)
            {
                if (of != view || tall != ScreenLayout.IsPortrait) continue;
                WarpState warp = preset.Warp();
                CameraPose pose = preset.Pose();
                float wide = ScreenLayout.Width, high = ScreenLayout.Height, unit = 2 * pose.Distance * Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad) / high;
                Rect room = Room(view, SpaceLaw.For(view, warp), warp, pose, wide, high);
                if (room.width <= 0) room.x = -wide; // where nothing is free it stands beside the picture
                label.Data = pose.Target + Quaternion.Euler(pose.Pitch, pose.Yaw, 0) * new Vector3(room.xMin - 0.5f * wide, room.center.y - 0.5f * high) * unit;
                names.Moved(GraphRoot.Instance.Context);
            }
        }

        public void Tick(GraphContext ctx, CameraRig rig) => names.Tick(ctx, rig);

        /// <summary>The room its sentence has in a view (pixels from the bottom left): the free place nearest to the tip of its blade; empty where a view has none.</summary>
        public static Rect Room(string view, SpaceLaw law, in WarpState warp, in CameraPose pose, float wide, float high)
        {
            bool tall = ScreenLayout.IsPortrait;
            (string view, bool tall, double size, float side, string words, Vector2 on) reading = Array.Find(Readings, r => r.view == view && r.tall == tall);
            if (reading.words == null) return default;
            float px = LabelSystem.UiScale, unit = UiFactory.CanvasScale;
            string[] lines = reading.words.Split('\n');
            int longest = 0;
            foreach (string line in lines) longest = Mathf.Max(longest, line.Length);
            Vector2 half = new Vector2(longest * Letter, lines.Length * Line) * (0.5f * px);
            if (reading.on != default) return new Rect(Vector2.Scale(reading.on, new Vector2(wide, high)) - half, 2 * half);

            // every blade as the view's camera sees it: its rim, and as far down as it is bright
            List<(Vector2 a, Vector2 b)> fan = new List<(Vector2, Vector2)>();
            const int Pieces = 20;
            for (double size = 0; size <= SpaceLaw.GreatestSize; size += SpaceShells.Step)
            {
                Vector3 rim = default, foot = default;
                for (int i = 0; i <= Pieces; i++)
                {
                    double s = law.Ends * i / Pieces, along = law.Along(size, s), outward = law.Outward(s);
                    Vector3 r = SpaceChain.Project(GraphWarp.OnPath(along, outward, GraphStyle.MatterY, warp), pose, wide, high),
                        f = SpaceChain.Project(GraphWarp.OnPath(along, outward, GraphStyle.MatterY - Deep, warp), pose, wide, high);
                    if (i > 0 && r.z > 0 && rim.z > 0) fan.Add((rim, r));
                    if (i > 0 && f.z > 0 && foot.z > 0) fan.Add((foot, f));
                    if (r.z > 0 && f.z > 0) fan.Add((r, f));
                    rim = r;
                    foot = f;
                }
            }

            // and the rules beside them, with the strand that runs from there to the Big Bang
            List<Rect> rules = new List<Rect>();
            List<Vector2[]> strands = new List<Vector2[]>();
            Laws.RootsLayer.Keeps(ViewPresets.Get(view), warp, pose, rules, strands);
            foreach (Vector2[] strand in strands)
                for (int i = 1; i < strand.Length; i++) fan.Add((strand[i - 1], strand[i]));

            Vector2 tip = SpaceChain.Project(GraphWarp.OnPath(law.Along(reading.size, law.Ends), law.Outward(law.Ends), GraphStyle.MatterY, warp), pose, wide, high);
            Rect keep = Rect.MinMaxRect(Edge * unit + half.x, 0.3f * high, wide - Edge * unit - half.x, high - (tall ? HeadTall : HeadWide) * unit - half.y);
            tip = new Vector2(Mathf.Clamp(tip.x, 0, wide), Mathf.Clamp(tip.y, 0, high));
            for (float far = 0; far < 0.6f * Mathf.Max(wide, high); far += 10 * px)
                for (int k = 0; k <= 24; k++)
                {
                    float turn = (reading.side + (k % 2 == 0 ? k : -k - 1) * 7.5f) * Mathf.Deg2Rad;
                    Vector2 way = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)), at = tip + way * far + new Vector2(way.x * half.x, way.y * half.y);
                    if (keep.Contains(at) && Free(at)) return new Rect(at - half, 2 * half);
                }

            return default;

            bool Free(Vector2 at)
            {
                foreach ((Vector2 a, Vector2 b) in fan)
                    if (SpaceChain.Runs(a, b, at, half + Apart * px * Vector2.one)) return false;
                foreach (Rect r in rules)
                    if (r.Overlaps(new Rect(at - half, 2 * half))) return false;
                return true;
            }
        }
    }
}
