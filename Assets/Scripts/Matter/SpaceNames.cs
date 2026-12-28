using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// How the blades of space are to be read: one line beside the greatest of them, until the camera leaves the view's own pose. What a single blade
    /// stands for is said by the card at the pointer (<see cref="SpacePointer"/>), its name by the icon that floats over it (<see cref="MatterBodiesLayer"/>).
    /// </summary>
    public sealed class SpaceNames
    {
        /// <summary>A name with how wide the thing is under it.</summary>
        public static string Lines(string name, string width) => name + "\n<size=78%><color=#C4A49E>" + width + "</color></size>";

        const string HowToRead = "Each blade is a thousand times wider than the next.\nWhat is far runs with us at first, then falls behind.";

        /// <summary>The same on a tall screen: shorter lines.</summary>
        const string HowToReadNarrow = "Each blade is a thousand\ntimes wider than the next.\nWhat is far runs with us\nat first, then falls behind.";

        /// <summary>Where that line stands: beside the blade of which size, so many e-folds from its root, in pixels at 1080p.</summary>
        static readonly (bool tall, bool left, double size, float at, Vector2 off)[] Readings =
        {
            (false, true, SpaceLaw.GreatestSize, 2.2f, new Vector2(-30, 122)), (true, false, 3, 1.9f, new Vector2(0, 0))
        };

        const float ReadingPx = 17;

        static readonly Color Soft = new Color(0.86f, 0.80f, 0.79f);

        readonly ViewNames names = new ViewNames();
        readonly List<(LabelSpec label, double size, float at)> readings = new List<(LabelSpec, double, float)>();
        int law = -1;

        public void Prepare(GraphContext ctx)
        {
            foreach ((bool tall, bool left, double size, float at, Vector2 off) in Readings)
            {
                LabelSpec label = names.Own(ctx, new LabelSpec
                {
                    Text = tall ? HowToReadNarrow : HowToRead, Fixed = true, Priority = 62, SizePx = ReadingPx, Color = Soft,
                    Align = left ? TextAlignmentOptions.Right : TextAlignmentOptions.Left, PixelOffset = off, Ids = SpaceShells.Ids
                }, "cosmos");
                if (tall) names.Tall(label);
                else names.Wide(label);
                names.Bare(label);
                names.Still(label);
                readings.Add((label, size, at));
            }
        }

        public void ShadeWith(Func<string, Mesh, Material, MeshRenderer> add) => names.ShadeWith(add, "NamesOfShells", GraphMaterials.QueueMatter + 2, MatterBodies.NameShade);

        public void OnFocus(ViewPreset preset)
        {
            names.OnFocus(preset);
            law = -1;
        }

        /// <summary>The line keeps to its blade while that moves.</summary>
        public void Tick(GraphContext ctx, CameraRig rig)
        {
            names.Tick(ctx, rig);
            if (law == SpaceLaw.Version) return;
            law = SpaceLaw.Version;
            SpaceLaw space = SpaceLaw.Now;
            foreach ((LabelSpec label, double size, float at) in readings)
                label.Data = GraphWarp.OnPath(space.Along(size, at), space.Outward(at), GraphStyle.MatterY);
        }
    }
}
