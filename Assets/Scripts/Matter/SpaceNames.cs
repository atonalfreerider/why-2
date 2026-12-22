using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// The names on the rims of the shells of space. A name stands beside its rim, on its shell's own wall or outside on the dark, and goes along with the
    /// rim when one looks from elsewhere; the rim is lit where its name stands. One line says how the shells are to be read, until the camera leaves the
    /// view's own pose. What a name stands for is said by the card at the pointer (<see cref="SpacePointer"/>).
    /// </summary>
    public sealed class SpaceNames
    {
        /// <summary>The screens a name has room on.</summary>
        enum On
        {
            Every,
            Wide,
            Tall
        }

        /// <summary>Where a name stands at its rim: on the shell's own wall, outside on the dark, or after the rim's end.</summary>
        enum At
        {
            Wall,
            Outside,
            End
        }

        /// <summary>A name in one view: whose, where along its rim (years ago), and to which side of it.</summary>
        readonly struct Place
        {
            public readonly On On;
            public readonly string View, Shell;
            public readonly double Ya;
            public readonly At At;

            public Place(On on, string view, string shell, double ya, At at = At.Wall)
            {
                On = on;
                View = view;
                Shell = shell;
                Ya = ya;
                At = at;
            }
        }

        /// <summary>The shells that are named, where no body as large as they are stands and says it.</summary>
        static readonly Place[] Places =
        {
            new Place(On.Wide, "overview", "everything", 5.2e9, At.Outside),
            new Place(On.Every, "overview", "solar_system", 0.115e9),
            new Place(On.Wide, "overview", "country", 3.3e6),
            new Place(On.Tall, "overview", "country", 5.4e6),
            new Place(On.Every, "overview", "village", 2.5e4, At.End),
            new Place(On.Every, "overview", "you", 2.5e4, At.End),
            new Place(On.Wide, "cosmos", "everything", 9.6e9, At.Outside),
            new Place(On.Wide, "cosmos", "stars", 4.9e9),
            new Place(On.Wide, "cosmos", "solar_system", 4.06e9),
            new Place(On.Tall, "cosmos", "everything", 9.2e9, At.Outside),
            new Place(On.Tall, "cosmos", "stars", 5.6e9),
            new Place(On.Wide, "stars", "stars", 4.56e9),
            new Place(On.Wide, "stars", "light_year", 4.53e9),
            new Place(On.Wide, "stars", "solar_system", 4.464e9),
            new Place(On.Wide, "stars", "sun_to_earth", 4.436e9),
            new Place(On.Tall, "stars", "stars", 4.592e9),
            new Place(On.Tall, "stars", "solar_system", 4.494e9),
            new Place(On.Wide, "earth", "solar_system", 4.13e9),
            new Place(On.Wide, "earth", "country", 3.745e9),
            new Place(On.Tall, "earth", "solar_system", 4.21e9),
            new Place(On.Tall, "earth", "country", 3.765e9),
            new Place(On.Wide, "hominins", "village", 1.2e5),
            new Place(On.Wide, "hominins", "you", 4.5e4, At.Outside),
            new Place(On.Tall, "hominins", "village", 2.4e5),
            new Place(On.Tall, "hominins", "you", 1.6e5, At.Outside),
            new Place(On.Tall, "prehistory", "village", 8e4),
            new Place(On.Tall, "prehistory", "you", 6e4, At.Outside),
            new Place(On.Wide, "prehistory", "village", 4.6e4),
            new Place(On.Wide, "prehistory", "you", 1.6e4, At.Outside)
        };

        /// <summary>How the shells are to be read, said once, over the dark beside the greatest of them.</summary>
        const string HowToRead = "Every shell of space opens inside a larger one,\nfrom all we can see down to you.";

        /// <summary>Where that line ends (wide) or begins (upright): beside the greatest shell at a time, in pixels at 1080p.</summary>
        static readonly (On on, double ya, bool left, Vector2 off)[] Readings =
        {
            (On.Wide, 8.9e9, true, new Vector2(-96, 64)), (On.Tall, 8.8e9, true, new Vector2(14, 206))
        };

        const float SizePx = 15, ReadingPx = 17;

        /// <summary>The gap between a rim and its name, half the stretch of rim a name lights (px at 1080p), and how much brighter it is there.</summary>
        const float Gap = 11, StretchPx = 60, StretchLight = 1.3f;

        /// <summary>A rim as steep as this or steeper has its name beside it, on the side where it runs away from it, else over or under it.</summary>
        const float Beside = 0.15f;

        /// <summary>WHY_SPACE_NAMES of Why/SpaceShell.</summary>
        const int Most = 12;

        static readonly Color Soft = new Color(0.86f, 0.80f, 0.79f);

        /// <summary>The smallest shell ends among the streams of people: a name at a rim's end has the dark behind it.</summary>
        static readonly Color Behind = new Color(0.008f, 0.01f, 0.016f, 0.7f);
        static readonly int NamesId = Shader.PropertyToID("_WhySpaceNames"), CountId = Shader.PropertyToID("_WhySpaceNameCount");

        sealed class Entry
        {
            public LabelSpec Label;
            public SpaceShell Shell;
            public At At;
            public bool OnRim;
        }

        readonly ViewNames names = new ViewNames();
        readonly List<Entry> entries = new List<Entry>();
        readonly Vector4[] lit = new Vector4[Most];
        int law = -1, camera = -1, shown = -1;

        public void Prepare(GraphContext ctx, IReadOnlyList<SpaceShell> shells)
        {
            SpaceShell Find(string key)
            {
                foreach (SpaceShell s in shells)
                    if (s.Key == key) return s;
                return null;
            }

            foreach (Place place in Places)
            {
                SpaceShell shell = Find(place.Shell);
                if (shell == null) continue;
                Add(ctx, shell, place.On, place.View, place.At, new LabelSpec
                {
                    Text = shell.Name, Data = new Vector3(DeepTime.Arc(place.Ya), GraphStyle.MatterY, 0), Priority = 44, SizePx = SizePx, Color = ViewNames.Bright,
                    Align = TextAlignmentOptions.Left, Ids = IdRange.Single(shell.Id), Plate = place.At == At.End ? Behind : default
                });
            }

            SpaceShell all = Find("everything");
            if (all == null) return;
            foreach ((On on, double ya, bool left, Vector2 off) in Readings)
            {
                LabelSpec label = Add(ctx, all, on, "cosmos", At.Outside, new LabelSpec
                {
                    Text = HowToRead, Data = new Vector3(DeepTime.Arc(ya), GraphStyle.MatterY, 0), Priority = 62, SizePx = ReadingPx, Color = Soft,
                    Align = left ? TextAlignmentOptions.Right : TextAlignmentOptions.Left, PixelOffset = off, Ids = SpaceShells.Ids
                }, false);
                names.Still(label);
            }
        }

        LabelSpec Add(GraphContext ctx, SpaceShell shell, On on, string view, At at, LabelSpec label, bool onRim = true)
        {
            names.Own(ctx, label, view);
            if (at == At.Outside && view == "cosmos") names.Bare(label);
            if (on == On.Wide) names.Wide(label);
            else if (on == On.Tall) names.Tall(label);
            entries.Add(new Entry { Label = label, Shell = shell, At = at, OnRim = onRim });
            return label;
        }

        /// <summary>The shell a label names, or null.</summary>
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
            law = -1;
        }

        /// <summary>The names keep beside their rims, and light them, while the shells and the camera move.</summary>
        public void Tick(GraphContext ctx, CameraRig rig)
        {
            names.Tick(ctx, rig);
            int now = 0;
            foreach (Entry e in entries) now = unchecked(now * 31 + (e.Label.Hidden ? 1 : 2));
            if (law == SpaceLaw.Version && camera == rig.Version && shown == now) return;
            law = SpaceLaw.Version;
            camera = rig.Version;
            shown = now;
            bool moved = false;
            int count = 0;
            foreach (Entry e in entries) moved |= Stand(e, rig.Cam, ref count);
            Shader.SetGlobalVectorArray(NamesId, lit);
            Shader.SetGlobalFloat(CountId, count);
            if (moved) names.Moved(ctx);
        }

        /// <summary>Sets a name beside its rim as the camera sees it, and has the rim lit there. True if it has moved.</summary>
        bool Stand(Entry e, Camera cam, ref int count)
        {
            LabelSpec label = e.Label;
            SpaceLaw space = SpaceLaw.Now;
            float u = label.Data.x, rho = space.Rho(u, e.Shell.Size);
            bool moved = label.Data.z != rho;
            label.Data.z = rho;
            if (label.Hidden || !e.OnRim) return moved;

            // the rim a little before and after, and a little farther out
            double grown = space.Growth(u);
            float before = (float)space.ArcAt(grown - 0.02), after = (float)space.ArcAt(grown + 0.02);
            Vector3 a = cam.WorldToScreenPoint(GraphWarp.ToWorld(before, 0, space.Rho(before, e.Shell.Size))), b = cam.WorldToScreenPoint(GraphWarp.ToWorld(after, 0, space.Rho(after, e.Shell.Size))),
                here = cam.WorldToScreenPoint(GraphWarp.ToWorld(u, 0, rho)), far = cam.WorldToScreenPoint(GraphWarp.ToWorld(u, 0, rho * 1.03f + 0.01f));
            if (a.z <= 0 || b.z <= 0 || here.z <= 0 || far.z <= 0) return moved;
            Vector2 along = b - a;
            float length = along.magnitude, px = SpaceSight.Px(cam);
            if (length < 1e-3f) return moved;
            along /= length;
            Vector2 aside = e.At == At.End ? along : new Vector2(-along.y, along.x);
            if (e.At != At.End && Vector2.Dot(aside, far - here) < 0 != (e.At == At.Wall)) aside = -aside;

            float half = 0.5f * label.SizePx;
            bool steep = Mathf.Abs(aside.x) > Beside;
            TextAlignmentOptions align = !steep ? TextAlignmentOptions.Center : aside.x > 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
            Vector2 offset = new Vector2(steep ? aside.x * Gap : 0, aside.y * (Gap + half));
            if ((offset - label.PixelOffset).sqrMagnitude > 0.25f || align != label.Align)
            {
                if (align != label.Align) label.TextVersion++; // a label on screen is set again only when its text is new
                label.PixelOffset = offset;
                label.Align = align;
                moved = true;
            }

            if (count >= Most) return moved;
            double units = Math.Abs(space.PathAt(after) - space.PathAt(before));
            lit[count++] = new Vector4((float)e.Shell.Size, (float)space.PathAt(u), (float)(StretchPx * px * units / length), StretchLight);
            return moved;
        }
    }
}
