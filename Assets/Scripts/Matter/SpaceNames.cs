using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// The words on the blades of space. A view names a few blades, each at its tip with how wide it is, and in a few of the gaps between two named
    /// neighbours it says how many times wider the outer one is; the fins of those gaps count it (<see cref="Counting"/>). Where a tip lies outside
    /// the picture, the name comes back along its blade to where there is room. One line says how the blades are to be read, until the camera leaves
    /// the view's own pose. What a name stands for is said by the card at the pointer (<see cref="SpacePointer"/>).
    /// </summary>
    public sealed class SpaceNames
    {
        /// <summary>What one view says: the blades it names and, by the smaller blade of each, the gaps it measures; for a wide and a tall screen.</summary>
        static readonly (string view, string[] blades, string[] gaps, string[] tallBlades, string[] tallGaps)[] Told =
        {
            ("overview",
                new[] { "everything", "supercluster", "milky_way", "solar_system", "sun", "earth", "country", "village", "you" }, new[] { "supercluster", "village" },
                new[] { "supercluster", "milky_way", "solar_system", "country", "village" }, new[] { "village" }),
            ("cosmos",
                new[] { "everything", "supercluster", "milky_way", "stars", "cloud", "solar_system" }, new[] { "cloud", "stars", "milky_way" },
                new[] { "everything", "supercluster", "milky_way", "stars", "cloud" }, new[] { "stars", "milky_way" }),
            ("stars",
                new[] { "milky_way", "stars", "cloud", "solar_system" }, new[] { "stars", "cloud", "sun" },
                new[] { "stars", "cloud", "solar_system" }, new[] { "cloud", "sun" }),
            ("earth",
                new[] { "cloud", "solar_system", "country" }, new[] { "solar_system", "sun", "earth" },
                new[] { "solar_system", "country" }, new[] { "sun", "earth" })
        };

        /// <summary>In these views the Sun and the Earth stand as balls large enough to be looked at: each says its own name and width where it is,
        /// and its blade goes without one.</summary>
        static readonly string[] Balls = { "stars", "earth" };

        /// <summary>What a body is called in a view: a ball that stands for its blade has the width under its name.</summary>
        public static string Titled(string view, string item, string name, string width) =>
            (item == "sun" || item == "earth") && Array.IndexOf(Balls, view) >= 0 ? Lines(name, width) : name;

        static string Lines(string name, string width) => name + "\n<size=78%><color=#C4A49E>" + width + "</color></size>";

        const string HowToRead = "Each blade is a size of space,\nand each opens inside a larger one.";

        /// <summary>Where that line ends (wide) or begins (upright): beside the greatest blade at a time, in pixels at 1080p.</summary>
        static readonly (bool tall, double ya, bool left, Vector2 off)[] Readings = { (false, 8.9e9, true, new Vector2(-96, 80)), (true, 8.8e9, true, new Vector2(14, 206)) };

        const float NamePx = 16, WordsPx = 15, ReadingPx = 17;

        /// <summary>The gap between a tip and its name (px at 1080p).</summary>
        const float Gap = 12;

        /// <summary>The words of a gap stand so far past its fins (px at 1080p), and the layout is asked which words found room every so many frames.</summary>
        const float PastFins = 30;

        /// <summary>E-folds before the tips beyond which the fins of a gap do not go to find room.</summary>
        const float FinsFarthest = 1.3f;

        const int LookEvery = 6;

        /// <summary>How fast the fins of a gap begin to count once its words stand (per second).</summary>
        const float CountsSpeed = 2;

        static readonly Color Soft = new Color(0.86f, 0.80f, 0.79f), Measure = new Color(1f, 0.74f, 0.68f);

        sealed class Entry
        {
            public LabelSpec Label;
            public SpaceShell Shell;    // the blade named, or the smaller of a gap
            public SpaceGap Gap;
            public int Rank;
            public string View;
            public bool Tall, Placed;
        }

        readonly ViewNames names = new ViewNames();
        readonly List<Entry> entries = new List<Entry>();
        readonly List<(LabelSpec label, bool tall)> readings = new List<(LabelSpec, bool)>();
        SpaceShell greatest;
        string view;
        int law = -1, camera = -1, shown = -1;
        float reached = -1;
        int looked;
        readonly List<(LabelSpec spec, Vector2 offset)> placed = new List<(LabelSpec, Vector2)>(160);

        /// <summary>How far the fins of each gap count, by the rank of its smaller blade.</summary>
        public float[] Counting { get; } = new float[ExpansionGridLayer.Most];

        /// <summary>E-folds before the tips at which the fins of each gap stand: where they and their words are in the picture.</summary>
        public float[] FinsBack { get; } = new float[ExpansionGridLayer.Most];

        /// <summary>Where the fins that are counted stand on the screen: no name lies over one.</summary>
        readonly List<Vector2> fins = new List<Vector2>(64);

        static SpaceNames current;

        public void Prepare(GraphContext ctx, IReadOnlyList<SpaceShell> blades, IReadOnlyList<SpaceGap> gaps)
        {
            current = this;
            for (int i = 0; i < FinsBack.Length; i++) FinsBack[i] = BladeForm.FinsBack;
            int Rank(string key)
            {
                for (int i = 0; i < blades.Count; i++)
                    if (blades[i].Key == key) return i;
                return -1;
            }

            foreach ((string on, string[] wide, string[] measured, string[] tallWide, string[] tallMeasured) in Told)
            {
                foreach (bool tall in new[] { false, true })
                {
                    foreach (string key in tall ? tallWide : wide)
                    {
                        int rank = Rank(key);
                        if (rank < 0) continue;
                        SpaceShell shell = blades[rank];
                        Add(ctx, new Entry
                        {
                            Shell = shell, Rank = rank, View = on, Tall = tall,
                            Label = new LabelSpec
                            {
                                Text = Lines(shell.Name, shell.Width), Data = new Vector3(0, GraphStyle.MatterY, 0), Priority = 58,
                                SizePx = NamePx, Color = ViewNames.Bright, Align = TextAlignmentOptions.Center, Ids = IdRange.Single(shell.Id), Hidden = true
                            }
                        });
                    }

                    foreach (string key in tall ? tallMeasured : measured)
                    {
                        int rank = Rank(key);
                        if (rank < 0 || rank >= gaps.Count) continue;
                        Add(ctx, new Entry
                        {
                            Shell = gaps[rank].Smaller, Gap = gaps[rank], Rank = rank, View = on, Tall = tall,
                            Label = new LabelSpec
                            {
                                Text = gaps[rank].Words, Data = new Vector3(0, GraphStyle.MatterY, 0), Priority = 57, SizePx = WordsPx, Color = Measure,
                                Align = TextAlignmentOptions.Center, Ids = SpaceShells.Ids, Hidden = true
                            }
                        });
                    }
                }
            }

            greatest = blades[blades.Count - 1];
            foreach ((bool tall, double ya, bool left, Vector2 off) in Readings)
            {
                LabelSpec label = names.Own(ctx, new LabelSpec
                {
                    Text = HowToRead, Data = new Vector3(DeepTime.Arc(ya), GraphStyle.MatterY, 0), Priority = 62, SizePx = ReadingPx, Color = Soft,
                    Align = left ? TextAlignmentOptions.Right : TextAlignmentOptions.Left, PixelOffset = off, Ids = SpaceShells.Ids
                }, "cosmos");
                if (tall) names.Tall(label);
                else names.Wide(label);
                names.Bare(label);
                names.Still(label);
                readings.Add((label, tall));
            }
        }

        void Add(GraphContext ctx, Entry entry)
        {
            names.Watch(ctx, entry.Label);
            entries.Add(entry);
        }

        /// <summary>The blade a label names, or null.</summary>
        public SpaceShell Of(LabelSpec label)
        {
            if (label == null) return null;
            foreach (Entry e in entries)
                if (ReferenceEquals(e.Label, label)) return e.Gap == null ? e.Shell : null;
            return null;
        }

        /// <summary>True while the blade as large as an item of the red layer is named at its tip: its body then goes without a name of its own.</summary>
        public static bool AtTip(string item)
        {
            if (current == null) return false;
            foreach (Entry e in current.entries)
                if (e.Gap == null && !e.Label.Hidden && e.Placed && e.Shell.Item == item) return true;
            return false;
        }

        public void ShadeWith(Func<string, Mesh, Material, MeshRenderer> add) => names.ShadeWith(add, "NamesOfShells", GraphMaterials.QueueMatter + 2, MatterBodies.NameShade);

        public void OnFocus(ViewPreset preset)
        {
            names.OnFocus(preset);
            if (preset != null) view = ViewNames.Like(preset);
            law = -1;
        }

        /// <summary>The words keep to their blades while these and the camera move.</summary>
        public void Tick(GraphContext ctx, CameraRig rig, ExpansionGridLayer layer, float ends)
        {
            names.Tick(ctx, rig);
            bool moved = false;
            int now = 0;
            foreach (Entry e in entries)
            {
                bool here = e.View == view && e.Tall == ScreenLayout.IsPortrait && names.There && layer.Open(e.Rank) > 0.999f && !GraphReveal.On;
                now = unchecked(now * 31 + (here ? 1 : 2));
            }

            // bodies fade in after the words are placed: ask again now and then whether one has come to lie under them
            if (law != SpaceLaw.Version || camera != rig.Version || shown != now || reached != ends || looked == 0)
            {
                law = SpaceLaw.Version;
                camera = rig.Version;
                shown = now;
                reached = ends;
                fins.Clear();
                // the gaps first: their fins take their places, and the names keep off them
                for (int gaps = 1; gaps >= 0; gaps--)
                    foreach (Entry e in entries)
                    {
                        if ((e.Gap != null ? 1 : 0) != gaps) continue;
                        bool here = e.View == view && e.Tall == ScreenLayout.IsPortrait && names.There && layer.Open(e.Rank) > 0.999f && !GraphReveal.On;
                        Vector3 at = e.Label.Data;
                        Vector2 offset = e.Label.PixelOffset;
                        bool hidden = !(here && Stand(e, rig.Cam, ends));
                        moved |= hidden != e.Label.Hidden || (!hidden && (at != e.Label.Data || offset != e.Label.PixelOffset));
                        e.Label.Hidden = hidden;
                    }

                foreach ((LabelSpec label, bool _) in readings) label.Data.z = SpaceLaw.Now.Rho(label.Data.x, greatest.Size);
            }

            if (moved) names.Moved(ctx);
            looked = (looked + 1) % LookEvery;
            if (looked == 0)
            {
                placed.Clear();
                ctx.Labels.Places(placed);
                foreach (Entry e in entries)
                {
                    e.Placed = false;
                    foreach ((LabelSpec spec, Vector2 _) in placed)
                        if (ReferenceEquals(spec, e.Label)) e.Placed = true;
                }
            }

            for (int i = 0; i < Counting.Length; i++)
            {
                float to = 0;
                foreach (Entry e in entries)
                    if (e.Gap != null && e.Rank == i && !e.Label.Hidden && e.Placed) to = 1;
                Counting[i] = Mathf.MoveTowards(Counting[i], to, CountsSpeed * GraphTime.Delta);
            }
        }

        /// <summary>
        /// Sets a name past its blade's tip, or the words of a gap between the two tips; where that is not in the picture, back along the blade to the
        /// first place that is. False where there is none.
        /// </summary>
        bool Stand(Entry e, Camera cam, float ends)
        {
            LabelSpec label = e.Label;
            SpaceLaw space = SpaceLaw.Now;
            double size = e.Gap?.Middle ?? e.Shell.Size;
            BladeForm.Stretch(space, size, ends, out double from, out double full);
            float ui = Mathf.Max(LabelSystem.UiScale, 0.1f), half = 0.5f * label.Width * ui, high = 1.2f * label.SizePx * ui;
            bool tall = ScreenLayout.IsPortrait;
            float low = (tall ? 440 : 150) * ui, top = cam.pixelHeight - (tall ? 230 : 40) * ui;
            int found = fins.Count;
            for (int step = 0; step < 48; step++)
            {
                double grown = full - 0.07 * step;
                // the words of a gap stand just past its fins, wherever along the blades the fins have room
                float back = BladeForm.FinsBack + 0.07f * step;
                if (e.Gap != null)
                {
                    grown = Math.Min(space.Born(size) + ends - back, space.TableTo - 0.05);
                    fins.RemoveRange(found, fins.Count - found);
                    // nearer the root the blades lie too close for anything to be read between them
                    if (grown < from + 0.6 || back > FinsFarthest) break;
                    if (!Fins(e.Gap, cam, ends, back, low, top)) continue;
                }

                if (grown < from + 0.6) break;
                float u = (float)space.ArcAt(grown), rho = space.Rho(u, size), before = (float)space.ArcAt(grown - 0.12);
                float out1 = 1 + BladeForm.Lip * Mathf.Clamp01((float)space.Swing(u, size) * 1.5f);
                Vector3 here = cam.WorldToScreenPoint(GraphWarp.ToWorld(u, GraphStyle.MatterY, rho * out1)),
                    was = cam.WorldToScreenPoint(GraphWarp.ToWorld(before, GraphStyle.MatterY, space.Rho(before, size) * out1));
                if (here.z <= 0 || was.z <= 0) continue;
                Vector2 way = ((Vector2)here - (Vector2)was).normalized, offset = Vector2.zero;
                TextAlignmentOptions align = TextAlignmentOptions.Center;
                if (e.Gap != null)
                {
                    way = way.sqrMagnitude > 0 ? way : Vector2.right;
                    if (way.x > 0.4f) align = TextAlignmentOptions.Left;
                    else if (way.x < -0.4f) align = TextAlignmentOptions.Right;
                    offset = way * PastFins;
                }
                else
                {
                    // past the tip in the blade's own direction; back on the blade, outside its rim
                    if (step > 0)
                    {
                        Vector3 outer = cam.WorldToScreenPoint(GraphWarp.ToWorld(u, GraphStyle.MatterY, rho * (out1 + 0.08f) + 0.01f));
                        Vector2 aside = new Vector2(-way.y, way.x);
                        way = Vector2.Dot(aside, (Vector2)outer - (Vector2)here) < 0 ? -aside : aside;
                    }

                    if (way.x > 0.4f) align = TextAlignmentOptions.Left;
                    else if (way.x < -0.4f) align = TextAlignmentOptions.Right;
                    offset = new Vector2(way.x * Gap, way.y * (Gap + (align == TextAlignmentOptions.Center ? NamePx : 0.3f * NamePx)));
                }

                float x = here.x + offset.x * ui, y = here.y + offset.y * ui;
                float left = align == TextAlignmentOptions.Left ? x : align == TextAlignmentOptions.Right ? x - 2 * half : x - half;
                if (left < 8 * ui || left + 2 * half > cam.pixelWidth - 8 * ui || y - high < low || y + high > top) continue;
                // the title's corner and the buttons'
                if (y + high > cam.pixelHeight - (tall ? 260 : 100) * ui && (left < 560 * ui || left + 2 * half > cam.pixelWidth - 440 * ui)) continue;
                if (OnBody(cam, left, left + 2 * half, y, 0.6f * high) || e.Gap == null && OnFin(left, left + 2 * half, y, high, 14 * ui)) continue;

                label.Data = new Vector3(u, GraphStyle.MatterY, rho * out1);
                if (label.Align != align) label.TextVersion++; // a label on screen is set again only when its text is new
                label.Align = align;
                label.PixelOffset = offset;
                // where another name has the place: a line lower, a line higher, farther out
                Vector2 line = new Vector2(0, 2.1f * label.SizePx), farther = offset + way * (3 * Gap);
                label.Fallbacks ??= new Vector2[3];
                label.Fallbacks[0] = offset - line;
                label.Fallbacks[1] = offset + line;
                label.Fallbacks[2] = farther;
                if (e.Gap != null) FinsBack[e.Rank] = back;
                return true;
            }

            fins.RemoveRange(found, fins.Count - found);
            if (e.Gap != null) FinsBack[e.Rank] = BladeForm.FinsBack;
            return false;
        }

        /// <summary>Notes where the fins of a gap would stand so far before the tips; false where one of them could not be seen there.</summary>
        bool Fins(SpaceGap gap, Camera cam, float ends, float back, float low, float top)
        {
            SpaceLaw space = SpaceLaw.Now;
            float edge = 24 * Mathf.Max(LabelSystem.UiScale, 0.1f);
            for (int k = 0; k < gap.Fins; k++)
            {
                double size = gap.FinSize(k);
                float u = (float)space.ArcAt(Math.Min(space.Born(size) + ends - back, space.TableTo - 0.05));
                Vector3 at = cam.WorldToScreenPoint(GraphWarp.ToWorld(u, GraphStyle.MatterY, space.Rho(u, size)));
                if (at.z <= 0 || at.x < edge || at.x > cam.pixelWidth - edge || at.y < low || at.y > top || OnBody(cam, at.x, at.x, at.y, 0)) return false;
                fins.Add(at);
            }

            return true;
        }

        bool OnFin(float left, float right, float y, float half, float margin)
        {
            foreach (Vector2 fin in fins)
                if (fin.x > left - margin && fin.x < right + margin && Mathf.Abs(fin.y - y) < half + margin) return true;
            return false;
        }

        /// <summary>True where a word would lie over a body: nothing is read on the face of the Sun.</summary>
        static bool OnBody(Camera cam, float left, float right, float y, float half)
        {
            for (int i = 0; i < 9; i++)
                if (MatterBodiesLayer.Under(cam.ScreenPointToRay(new Vector3(Mathf.Lerp(left, right, 0.5f * (i % 3)), y + half * (i / 3 - 1))), out _, out _, out _)) return true;
            return false;
        }
    }
}
