using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The end of the Soviet Union, once, when the years run over it: the land it held comes apart in pieces that sink, while what is left
    /// of its power draws together into Russia and its neighbours. The pieces are grains, like all that is loose here.
    /// </summary>
    public sealed class FrontierBreakLayer : GraphLayer
    {
        public override int Order => 64;

        /// <summary>Grains over a land's whole square; about half of them fall on ground.</summary>
        static int Grains => SystemInfo.deviceType == DeviceType.Handheld ? 12000 : 42000;

        /// <summary>Seconds until the last piece is under water, and until its line has been read; and the year by which it is gone, however fast the years run.</summary>
        const float Falls = 2.4f, Read = 4.2f, Past = 1994;

        static readonly int OldId = Shader.PropertyToID("_FrOld"), SinceId = Shader.PropertyToID("_FrSince");

        FrontierLand land;
        int[] broken;
        readonly Vector4[] old = new Vector4[4];
        readonly float[] mix = new float[PowerShares.Count + 1];
        MeshRenderer view;
        Material material;
        LabelSpec line;
        bool falling;

        public override void Prepare(GraphContext ctx) => land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);

        public override void Upload(GraphContext ctx)
        {
            if (land == null || !FrontierRoot.Ready) return;
            // its own land first, then those it held
            string[] held = land.Shares.union.tiles;
            broken = new int[Mathf.Min(held.Length + 1, old.Length)];
            for (int i = 0; i < land.Tiles.Count; i++)
            {
                int k = Array.IndexOf(held, land.Tiles[i].id);
                if (land.Tiles[i].zone == land.Shares.union.land) broken[0] = i;
                else if (k >= 0 && k + 1 < broken.Length) broken[k + 1] = i;
            }

            int n = Grains * broken.Length;
            Vector3[] at = new Vector3[3 * n];
            int[] corners = new int[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                at[i] = new Vector3(i % 3, i / 3 % Grains, i / 3 / Grains);
                corners[i] = i;
            }

            Mesh mesh = new Mesh { name = "FrontierBreak", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(at);
            mesh.SetIndices(corners, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(new Vector3(0.4f, 0, 0.1f), new Vector3(18, 6, 10));
            mesh.UploadMeshData(true);
            material = new Material(Shader.Find("Why/FrBreak")) { name = "FrontierBreak" };
            view = AddMesh("Break", mesh, material);
            view.transform.SetParent(FrontierRoot.Transform, false);
            view.enabled = false;

            line = new LabelSpec { Text = "1991: the Soviet Union ends", Role = LabelRole.Name, SizePx = 17, Priority = 60, Align = TMPro.TextAlignmentOptions.Center, PixelOffset = new Vector2(0, 26) };
            FrontierLabels.Add(this, line, broken[0], 0, 0, 3.6f, 0, 0.8f, 40, () => FrontierRoot.SinceBreak < Read && FrontierState.Year < Past);
            FrontierLabels.Publish(this);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (view == null) return;
            float since = FrontierRoot.SinceBreak;
            bool now = since < Falls && FrontierRoot.Presence > 0.5f && FrontierRoot.True < 0.1f;
            if (now && !falling)
            {
                for (int m = 0; m < mix.Length; m++) mix[m] = FrontierRoot.Shown((Measure)m);
                for (int i = 0; i < broken.Length; i++)
                {
                    land.Stood(broken[i], land.Until - 0.001f, mix, out Vector2 at, out float grown);
                    old[i] = new Vector4(at.x, at.y, grown, broken[i]);
                }

                material.SetVectorArray(OldId, old);
            }

            falling = now;
            view.enabled = now;
            if (now) material.SetFloat(SinceId, since);
        }
    }
}
