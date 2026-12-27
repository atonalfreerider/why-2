using System;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// A coarse picture of what shines on the screen just now, plates, twigs, rings and wood, so that a name finds dark ground without
    /// asking the screen. All in its pixels, from the lower left corner.
    /// </summary>
    sealed class MoatGround
    {
        /// <summary>How broad one of its cells is, px of a screen 1080 high.</summary>
        const float Rough = 8;

        /// <summary>Of the places stored along a limb every so many-th is enough.</summary>
        const int Skip = 2;

        /// <summary>So many places of a ring stand for all of it.</summary>
        const int Round = 32;

        float[] light = Array.Empty<float>();
        double[] sums = Array.Empty<double>();
        int across, up;
        float cell = 1, halfWide, halfHigh;
        Matrix4x4 to;

        /// <summary>Where a place of the stage is seen, and how many pixels a unit has there; 0: behind the eye.</summary>
        Vector3 On(in Vector3 p)
        {
            float w = to.m30 * p.x + to.m31 * p.y + to.m32 * p.z + to.m33;
            if (w <= 0.05f) return Vector3.zero;
            return new Vector3((1 + (to.m00 * p.x + to.m01 * p.y + to.m02 * p.z + to.m03) / w) * halfWide, (1 + (to.m10 * p.x + to.m11 * p.y + to.m12 * p.z + to.m13) / w) * halfHigh, ChainRoot.PixelsAtOne / w);
        }

        /// <summary>What has stepped back into the dark may lie behind a name: it loses its bright points first.</summary>
        static float Shine(float glow)
        {
            float full = Mathf.Clamp(1.9f * (glow - 0.07f), 0.15f, 1);
            return full * full;
        }

        void Fill(float x0, float y0, float x1, float y1, float much)
        {
            if (x1 < 0 || y1 < 0) return;
            int i0 = Mathf.Max(0, (int)(x0 / cell)), i1 = Mathf.Min(across - 1, (int)(x1 / cell)), j0 = Mathf.Max(0, (int)(y0 / cell)), j1 = Mathf.Min(up - 1, (int)(y1 / cell));
            for (int j = j0; j <= j1; j++)
            {
                for (int i = j * across + i0; i <= j * across + i1; i++) light[i] = Mathf.Max(light[i], much);
            }
        }

        public void Paint(Camera cam, ChainNet net, float scale)
        {
            cell = Rough * Mathf.Max(0.5f, scale);
            across = Mathf.CeilToInt(cam.pixelWidth / cell);
            up = Mathf.CeilToInt(cam.pixelHeight / cell);
            if (light.Length != across * up)
            {
                light = new float[across * up];
                sums = new double[(across + 1) * (up + 1)];
            }

            Array.Clear(light, 0, light.Length);
            (halfWide, halfHigh) = (0.5f * cam.pixelWidth, 0.5f * cam.pixelHeight);
            to = cam.projectionMatrix * cam.worldToCameraMatrix * ChainRoot.Transform.localToWorldMatrix;
            ChainGpu g = ChainGpu.Now;
            float steep = Mathf.Sin(ChainRoot.Pitch * Mathf.Deg2Rad), level = Mathf.Cos(ChainRoot.Pitch * Mathf.Deg2Rad);
            for (int i = 0; i < net.Nodes.Count; i++)
            {
                if (!net.Nodes[i].Here || g.Reach[i] <= 1e-4f) continue;
                Vector3 s = On(g.At[i]), foot = On(g.Foot[i]);
                if (s.z <= 0) continue;
                // from above one sees more of its leaves, and a few stand out of it
                float much = Shine(ChainState.Glow[i]), wide = g.Reach[i] * s.z + 0.5f * cell, tall = (g.Tall[i] * level + 0.9f * g.Reach[i] * steep) * s.z + 0.5f * cell;
                for (float y = -tall; y < tall; y += cell)
                {
                    // flat above, round below
                    float v = Mathf.Min(1, (y + 0.5f * cell) / tall), open = wide * Mathf.Sqrt(Mathf.Max(0, 1 - (y > 0 ? v * v * v * v : v * v)));
                    Fill(s.x - open, s.y + y, s.x + open, s.y + y, much);
                }

                // the twigs open upward from where its wood meets, those of a root downward
                float high = s.y - foot.y, part = foot.z > 0 ? cell / Mathf.Max(cell, Mathf.Abs(high)) : 2;
                for (float t = 0; t <= 1; t += part)
                {
                    float x = Mathf.Lerp(foot.x, s.x, t), open = Mathf.Lerp(0.05f, 0.8f, t) * wide;
                    Fill(x - open, foot.y + t * high, x + open, foot.y + t * high, 0.5f * much);
                }

                if (ChainMoatLayer.Seen(i) is not MoatRings.Shape f) continue;
                // round its crown lie the rings of its moat
                for (int ring = 0; ring < MoatRings.Rings(f.Years); ring += 2)
                {
                    for (int k = 0; k < Round; k++)
                    {
                        Vector3 p = On(MoatRings.Place(f, ring, k * 2 * Mathf.PI / Round));
                        if (p.z > 0) Fill(p.x - 0.5f * cell, p.y - 0.5f * cell, p.x + 0.5f * cell, p.y + 0.5f * cell, much);
                    }
                }
            }

            foreach (ChainNet.Link l in net.Links)
            {
                float thick = l.Moment == net.Now ? ChainForm.Now.Thick(l) : 0;
                if (thick <= 0) continue;
                float much = Shine(ChainState.LinkGlow[l.Index]);
                for (int k = 0; k < ChainGpu.WaySteps; k += Skip)
                {
                    Vector3 s = On(g.Way(l.Index, k));
                    float own = thick * s.z, r = Mathf.Max(0.45f * cell, own);
                    // a thread is thinner than a cell: so much less light
                    if (s.z > 0) Fill(s.x - r, s.y - r, s.x + r, s.y + r, much * Mathf.Clamp(own / (0.4f * cell), 0.3f, 1));
                }
            }

            // the ring of those who own it all, over the tree
            for (int k = 0; k < 96; k++)
            {
                float turn = k * Mathf.PI / 48;
                Vector3 s = On(ChainForm.Now.Crown + ChainForm.Now.RingRadius * new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)));
                float r = Mathf.Max(cell, 0.06f * s.z);
                if (s.z > 0) Fill(s.x - r, s.y - r, s.x + r, s.y + r, 0.8f);
            }

            for (int j = 0; j < up; j++)
            {
                double row = 0;
                for (int i = 0; i < across; i++)
                {
                    row += light[j * across + i];
                    sums[(j + 1) * (across + 1) + i + 1] = sums[j * (across + 1) + i + 1] + row;
                }
            }
        }

        /// <summary>
        /// How much light lies under a part of the screen, 0 to 1 on average; and by how much its eighths have more than one still reads
        /// well on: a word half of which lies on leaves cannot be read, however dark the rest is.
        /// </summary>
        public float Under(in Rect r, float fair, out float more)
        {
            float sum = more = 0;
            for (int k = 0; k < 8; k++)
            {
                float x = r.x + 0.25f * (k & 3) * r.width, y = r.y + 0.5f * (k >> 2) * r.height, one = Mean(x, y, x + 0.25f * r.width, y + 0.5f * r.height);
                sum += one;
                more += Mathf.Max(0, one - fair);
            }

            more /= 8;
            return sum / 8;
        }

        float Mean(float x0, float y0, float x1, float y1)
        {
            int i0 = Mathf.Clamp(Mathf.FloorToInt(x0 / cell), 0, across - 1), i1 = Mathf.Clamp(Mathf.CeilToInt(x1 / cell), i0 + 1, across), j0 = Mathf.Clamp(Mathf.FloorToInt(y0 / cell), 0, up - 1), j1 = Mathf.Clamp(Mathf.CeilToInt(y1 / cell), j0 + 1, up);
            int wide = across + 1;
            return (float)((sums[j1 * wide + i1] - sums[j0 * wide + i1] - sums[j1 * wide + i0] + sums[j0 * wide + i0]) / ((i1 - i0) * (j1 - j0)));
        }

        /// <summary>How much light a line runs over.</summary>
        public float Along(Vector2 a, Vector2 b)
        {
            int steps = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / cell));
            float sum = 0;
            for (int k = 0; k < steps; k++)
            {
                Vector2 p = Vector2.Lerp(a, b, (k + 0.5f) / steps) / cell;
                sum += light[Mathf.Clamp((int)p.y, 0, up - 1) * across + Mathf.Clamp((int)p.x, 0, across - 1)];
            }

            return sum / steps;
        }
    }
}
