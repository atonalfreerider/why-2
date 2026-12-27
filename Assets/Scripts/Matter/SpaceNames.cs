using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// The words on the blades of space. A blade whose size has a body in the view is named there, by the body; the few others that a view
    /// names stand at their tips with how wide they are. Where a tip lies outside the picture, the name comes back along its blade to where
    /// there is room. One line says how the blades are to be read, until the camera leaves the view's own pose. What a name stands for is
    /// said by the card at the pointer (<see cref="SpacePointer"/>).
    /// </summary>
    public sealed class SpaceNames
    {
        /// <summary>The blades a view names at their tips where no body of theirs stands in it.</summary>
        static readonly (string view, string[] blades)[] Told =
        {
            ("overview", Array.Empty<string>()),
            ("cosmos", Array.Empty<string>()),
            ("stars", Array.Empty<string>()),
            ("earth", Array.Empty<string>())
        };

        /// <summary>A name with how wide the thing is under it.</summary>
        public static string Lines(string name, string width) => name + "\n<size=78%><color=#C4A49E>" + width + "</color></size>";

        public const string HowToRead = "Each blade is a thousand times wider than the next.\nThe small bright spot on one is the whole of the next.";

        /// <summary>The same on a tall screen, where it stands among the blades: shorter lines, clear of the first body and of the edge.</summary>
        const string HowToReadNarrow = "Each blade is a thousand times\nwider than the next. The small\nbright spot on one is the\nwhole of the next.";

        /// <summary>Where that line ends (wide) or begins (upright): beside the greatest blade at a time, in pixels at 1080p.</summary>
        static readonly (bool tall, double ya, bool left, Vector2 off)[] Readings = { (false, 8.9e9, true, new Vector2(-96, 80)), (true, 8.8e9, true, new Vector2(14, 206)) };

        const float NamePx = 16, ReadingPx = 17;

        /// <summary>The gap between a tip and its name (px at 1080p).</summary>
        const float Gap = 12;

        /// <summary>Bodies fade in after the words are placed: every so many frames they are asked again whether one has come to lie under them.</summary>
        const int LookEvery = 6;

        static readonly Color Soft = new Color(0.86f, 0.80f, 0.79f);

        sealed class Entry
        {
            public LabelSpec Label;
            public SpaceShell Shell;
            public int Rank;
            public string View;
        }

        readonly ViewNames names = new ViewNames();
        readonly List<Entry> entries = new List<Entry>();
        readonly List<(LabelSpec label, bool tall)> readings = new List<(LabelSpec, bool)>();
        SpaceShell greatest;
        string view;
        int law = -1, camera = -1, shown = -1;
        float reached = -1;
        int looked;

        public void Prepare(GraphContext ctx, IReadOnlyList<SpaceShell> blades)
        {
            foreach ((string on, string[] named) in Told)
                foreach (string key in named)
                {
                    if (MatterBodiesLayer.HasBody(on, key)) continue;
                    for (int rank = 0; rank < blades.Count; rank++)
                    {
                        SpaceShell shell = blades[rank];
                        if (shell.Key != key) continue;
                        Entry entry = new Entry
                        {
                            Shell = shell, Rank = rank, View = on,
                            Label = new LabelSpec
                            {
                                Text = Lines(shell.Name, shell.Width), Data = new Vector3(0, GraphStyle.MatterY, 0), Priority = 58,
                                SizePx = NamePx, Color = ViewNames.Bright, Align = TextAlignmentOptions.Center, Ids = IdRange.Single(shell.Id), Hidden = true,
                                Tier = GlanceTier.Sizes
                            }
                        };
                        names.Watch(ctx, entry.Label);
                        entries.Add(entry);
                    }
                }

            greatest = blades[blades.Count - 1];
            foreach ((bool tall, double ya, bool left, Vector2 off) in Readings)
            {
                LabelSpec label = names.Own(ctx, new LabelSpec
                {
                    Text = tall ? HowToReadNarrow : HowToRead, Data = new Vector3(DeepTime.Arc(ya), GraphStyle.MatterY, 0), Priority = 62, SizePx = ReadingPx, Color = Soft,
                    Align = left ? TextAlignmentOptions.Right : TextAlignmentOptions.Left, PixelOffset = off, Ids = SpaceShells.Ids
                }, "cosmos");
                if (tall) names.Tall(label);
                else names.Wide(label);
                names.Bare(label);
                names.Still(label);
                readings.Add((label, tall));
            }
        }

        /// <summary>The blade a label names, or null.</summary>
        public SpaceShell Of(LabelSpec label)
        {
            if (label == null) return null;
            foreach (Entry e in entries)
                if (ReferenceEquals(e.Label, label)) return e.Shell;
            return null;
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
            foreach (Entry e in entries) now = unchecked(now * 31 + (Here(e, layer) ? 1 : 2));

            looked = (looked + 1) % LookEvery;
            if (law != SpaceLaw.Version || camera != rig.Version || shown != now || reached != ends || looked == 0)
            {
                law = SpaceLaw.Version;
                camera = rig.Version;
                shown = now;
                reached = ends;
                foreach (Entry e in entries)
                {
                    Vector3 at = e.Label.Data;
                    Vector2 offset = e.Label.PixelOffset;
                    bool hidden = !(Here(e, layer) && Stand(e, rig.Cam, ends));
                    moved |= hidden != e.Label.Hidden || (!hidden && (at != e.Label.Data || offset != e.Label.PixelOffset));
                    e.Label.Hidden = hidden;
                }

                foreach ((LabelSpec label, bool _) in readings) label.Data.z = SpaceLaw.Now.Rho(label.Data.x, greatest.Size);
            }

            if (moved) names.Moved(ctx);
        }

        bool Here(Entry e, ExpansionGridLayer layer) => e.View == view && names.There && layer.Open(e.Rank) > 0.999f && !GraphReveal.On;

        /// <summary>Sets a name past its blade's tip; where that is not in the picture, back along the blade to the first place that is. False where there is none.</summary>
        bool Stand(Entry e, Camera cam, float ends)
        {
            LabelSpec label = e.Label;
            SpaceLaw space = SpaceLaw.Now;
            double size = e.Shell.Size;
            BladeForm.Stretch(space, size, ends, out double from, out double full);
            float ui = Mathf.Max(LabelSystem.UiScale, 0.1f), half = 0.5f * label.Width * ui, high = 1.2f * label.SizePx * ui;
            bool tall = ScreenLayout.IsPortrait;
            float low = (tall ? 440 : 150) * ui, top = cam.pixelHeight - (tall ? 230 : 40) * ui;
            for (int step = 0; step < 48; step++)
            {
                double grown = full - 0.07 * step;
                if (grown < from + 0.6) break;
                float u = (float)space.ArcAt(grown), rho = space.Rho(u, size), before = (float)space.ArcAt(grown - 0.12);
                float out1 = 1 + BladeForm.Lip * Mathf.Clamp01((float)space.Swing(u, size) * 1.5f);
                Vector3 here = cam.WorldToScreenPoint(GraphWarp.ToWorld(u, GraphStyle.MatterY, rho * out1)),
                    was = cam.WorldToScreenPoint(GraphWarp.ToWorld(before, GraphStyle.MatterY, space.Rho(before, size) * out1));
                if (here.z <= 0 || was.z <= 0) continue;
                Vector2 way = ((Vector2)here - (Vector2)was).normalized;
                // past the tip in the blade's own direction; back on the blade, outside its rim
                if (step > 0)
                {
                    Vector3 outer = cam.WorldToScreenPoint(GraphWarp.ToWorld(u, GraphStyle.MatterY, rho * (out1 + 0.08f) + 0.01f));
                    Vector2 aside = new Vector2(-way.y, way.x);
                    way = Vector2.Dot(aside, (Vector2)outer - (Vector2)here) < 0 ? -aside : aside;
                }

                TextAlignmentOptions align = way.x > 0.4f ? TextAlignmentOptions.Left : way.x < -0.4f ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
                Vector2 offset = new Vector2(way.x * Gap, way.y * (Gap + (align == TextAlignmentOptions.Center ? NamePx : 0.3f * NamePx)));

                float x = here.x + offset.x * ui, y = here.y + offset.y * ui;
                float left = align == TextAlignmentOptions.Left ? x : align == TextAlignmentOptions.Right ? x - 2 * half : x - half;
                if (left < 8 * ui || left + 2 * half > cam.pixelWidth - 8 * ui || y - high < low || y + high > top) continue;
                // the title's corner and the buttons'
                if (y + high > cam.pixelHeight - (tall ? 260 : 100) * ui && (left < 560 * ui || left + 2 * half > cam.pixelWidth - 440 * ui)) continue;
                if (OnBody(cam, left, left + 2 * half, y, 0.6f * high)) continue;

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
                return true;
            }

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
