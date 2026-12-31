using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.CauseGraph
{
    /// <summary>
    /// Draws the stones and the links: two meshes that never change and two tables that say where every body is and how much light lies on it and
    /// on every link. Also decides that light: at rest all stand alike; a body under the pointer lights its neighbours; a chosen one lights the whole way
    /// down to what it cannot do without and up to all that rests on it, and the rest steps back.
    /// </summary>
    public sealed class CgDraw
    {
        const int Rows = 3, LinkWide = 1024;

        /// <summary>Two stalks, for the body under the pointer and the chosen one: each from its moment on the clock up to its stone. Their four ends stand behind all bodies in the table.</summary>
        const int Ends = 4, Stalks = 2;

        static readonly int NodeId = Shader.PropertyToID("_CgNode"), LinkId = Shader.PropertyToID("_CgLink"), DepthId = Shader.PropertyToID("_CgDepth");

        readonly CgBook book;
        readonly int nodes, links;
        readonly Texture2D nodeTable, linkTable;
        readonly Vector4[] node, link;

        /// <summary>How much light each body and link has and how much of it shows, now and where that goes.</summary>
        readonly float[] light, dim, lightTo, dimTo, glow, show, glowTo, showTo;

        readonly Vector3[] colour;
        readonly float[] hollow;

        /// <summary>A body another part draws itself (a head, the neck of a stream): no stone is drawn for it. Its light still counts.</summary>
        public readonly bool[] Elsewhere;

        /// <summary>A link another part draws itself.</summary>
        public readonly bool[] LinkElsewhere;

        public readonly MeshRenderer Stones, Links, Branches;
        int seen = -1;
        bool settled;

        public static float FocusBloom = 1f;

        /// <summary>How much light lies on a body (0 none, 1 it is chosen) and how much of it shows (1 all, less while others are looked at).</summary>
        public float Light(int i) => light[i];
        public float Dim(int i) => dim[i];

        public static readonly Color[] Tier = { new Color(1f, 0.055f, 0.03f), new Color(0.05f, 0.80f, 0.12f), new Color(0.07f, 0.26f, 1f) };
        static readonly Vector3 Grey = new Vector3(0.42f, 0.45f, 0.52f), Gold = new Vector3(1f, 0.66f, 0.20f);

        public CgDraw(CgBook of, Func<string, Mesh, Material, MeshRenderer> add, Shader stone, Shader line, Shader branch)
        {
            book = of;
            (nodes, links) = (of.nodes.Length, of.links.Length);
            nodeTable = Table("Graph bodies", nodes + Ends, Rows);
            linkTable = Table("Graph links", LinkWide, 2 * ((links + Stalks + LinkWide - 1) / LinkWide));
            node = new Vector4[nodeTable.width * nodeTable.height];
            link = new Vector4[linkTable.width * linkTable.height];
            (light, dim, lightTo, dimTo) = (new float[nodes], Full(nodes), new float[nodes], Full(nodes));
            (glow, show, glowTo, showTo) = (new float[links + Stalks], new float[links + Stalks], new float[links + Stalks], new float[links + Stalks]);
            (colour, hollow, Elsewhere, LinkElsewhere) = (new Vector3[nodes], new float[nodes], new bool[nodes], new bool[links]);
            for (int i = 0; i < nodes; i++) Paint(i);

            // the limbs, from each body to its first support, are solid; all else is a thread
            var limbs = new List<(int, int, int)>();
            var threads = new List<(int, int, int)>();
            for (int k = 0; k < links; k++) (Limb(of.links[k]) ? limbs : threads).Add((of.links[k].A, of.links[k].B, k));
            for (int s = 0; s < Stalks; s++) threads.Add((nodes + 2 * s, nodes + 2 * s + 1, links + s));
            Stones = add("Stones", CgCuts.Stones(of), new Material(stone));
            Branches = add("Branches", CgCuts.Links(limbs), new Material(branch));
            Links = add("Links", CgCuts.Links(threads), new Material(line));
            // over the ghost of the clock, whose blades write depth before them (Transparent - 300 .. - 297)
            Links.sharedMaterial.renderQueue = 3050;
            Shader.SetGlobalTexture(NodeId, nodeTable);
            Shader.SetGlobalTexture(LinkId, linkTable);
        }

        static bool Limb(CgLink l) => l.Kind == CgLinkKind.Moves || l.Kind == CgLinkKind.Stands && l.Main;

        static float[] Full(int n)
        {
            var a = new float[n];
            Array.Fill(a, 1f);
            return a;
        }

        static Texture2D Table(string name, int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBAFloat, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };

        public void Drop()
        {
            foreach (MeshRenderer r in new[] { Stones, Links, Branches })
            {
                if (r == null) continue;
                UnityEngine.Object.Destroy(r.sharedMaterial);
                UnityEngine.Object.Destroy(r.GetComponent<MeshFilter>().sharedMesh);
            }

            UnityEngine.Object.Destroy(nodeTable);
            UnityEngine.Object.Destroy(linkTable);
        }

        /// <summary>The colour and the look of a body: hue says what it is made of; a fear is hollow; one who is named goes from grey to gold.</summary>
        void Paint(int i)
        {
            CgNode n = book.nodes[i];
            Color t = Tier[Mathf.Clamp(n.tier, 0, 2)];
            colour[i] = new Vector3(t.r, t.g, t.b);
            hollow[i] = n.Kind == CgKind.Open ? 1 : n.Kind == CgKind.Drive && n.side < 0 ? 0.85f : n.Kind == CgKind.Cause ? 0.25f : 0;
        }

        static float Mix(float[] three, float w)
        {
            int k = Mathf.Clamp((int)w, 0, 2);
            return Mathf.Lerp(three[k], three[Mathf.Min(k + 1, 2)], w - k);
        }

        // ------------------------------------------------------------------ what lights

        /// <summary>What is looked at has changed: where the light goes.</summary>
        void Aim()
        {
            seen = CgState.Version;
            settled = false;
            int chosen = CgState.Chosen, hot = CgState.Hot;
            for (int i = 0; i < nodes; i++) (lightTo[i], dimTo[i]) = (0, 1);
            for (int k = 0; k < links; k++) (glowTo[k], showTo[k]) = (0, AtRest(book.links[k]));

            if (chosen >= 0)
            {
                int[] up = book.RestsOn(chosen), down = book.StandsOn(chosen);
                bool without = CgState.Without;
                float fb = FocusBloom;
                for (int i = 0; i < nodes; i++)
                {
                    int far = up[i] >= 0 ? up[i] : down[i];
                    if (without) (lightTo[i], dimTo[i]) = (0, up[i] >= 0 ? 0.30f : 1);
                    else if (far < 0) (lightTo[i], dimTo[i]) = (0, fb > 1.1f ? 0.08f : 0.16f);
                    else (lightTo[i], dimTo[i]) = (far == 0 ? 1f * fb : far == 1 ? 0.55f * fb : 0.20f * fb, Mathf.Max(0.62f, 1 - 0.10f * far));
                }

                for (int k = 0; k < links; k++)
                {
                    CgLink l = book.links[k];
                    if (without)
                    {
                        if (l.Bears && up[l.A] >= 0) showTo[k] = 0;
                        continue;
                    }

                    // a link of the way: down below what is chosen, or up over it
                    bool under = l.Bears && down[l.B] >= 0 && down[l.A] >= 0, over = l.Bears && up[l.A] >= 0 && up[l.B] >= 0;
                    if (under || over)
                    {
                        int far = under ? down[l.B] : up[l.A];
                        (glowTo[k], showTo[k]) = far == 0 ? (1f * fb, Mathf.Min(1f, 0.92f * fb)) : far == 1 ? (0.45f * fb, 0.45f) : (0.12f * fb, 0.20f);
                    }
                    else showTo[k] *= fb > 1.1f ? 0.04f : 0.10f;
                }

                // what it pushes and what pushes it
                if (!without)
                {
                    foreach (int k in book.nodes[chosen].Beside)
                    {
                        CgLink l = book.links[k];
                        (glowTo[k], showTo[k]) = (0.7f, 0.7f);
                        int o = l.A == chosen ? l.B : l.A;
                        (lightTo[o], dimTo[o]) = (Mathf.Max(lightTo[o], 0.45f), 1);
                        // a ring lights its whole stream: who is buying stands two steps from it
                        if (book.nodes[chosen].Kind == CgKind.Proposal && book.nodes[o].Kind == CgKind.Good) LightBeside(o, 0.45f);
                    }
                }
            }

            if (hot >= 0 && hot != chosen)
            {
                if (chosen < 0) for (int i = 0; i < nodes; i++) dimTo[i] = 0.42f;
                Touch(book.nodes[hot].Below);
                Touch(book.nodes[hot].Above);
                // a good and a ring are tied to their drives beside, not below
                if (book.nodes[hot].Kind >= CgKind.Good)
                {
                    LightBeside(hot, 0.35f);
                    foreach (int k in book.nodes[hot].Beside)
                    {
                        CgLink l = book.links[k];
                        if (book.nodes[l.A].Kind == CgKind.Good && l.B == hot) LightBeside(l.A, 0.35f);
                    }
                }
                (lightTo[hot], dimTo[hot]) = (0.8f, 1);

                void Touch(int[] ties)
                {
                    foreach (int k in ties)
                    {
                        CgLink l = book.links[k];
                        (glowTo[k], showTo[k]) = (Mathf.Max(glowTo[k], 0.6f), Mathf.Max(showTo[k], 0.7f));
                        int o = l.A == hot ? l.B : l.A;
                        (lightTo[o], dimTo[o]) = (Mathf.Max(lightTo[o], 0.35f), 1);
                    }
                }
            }

            // the rules that reach a throat from below stay thin: broad lines out of the picture say nothing
            for (int k = 0; k < links; k++)
                if (book.links[k].Kind == CgLinkKind.Works && book.nodes[book.links[k].B].Kind == CgKind.Good)
                    (glowTo[k], showTo[k]) = (Mathf.Min(glowTo[k], 0.05f), Mathf.Min(showTo[k], 0.22f));

            // no stalk to the clock for a good or a ring: today's trade has no moment there that says anything
            (glowTo[links], showTo[links]) = (0.5f, hot >= 0 && hot != chosen && book.nodes[hot].Kind < CgKind.Good ? 0.8f : 0);
            (glowTo[links + 1], showTo[links + 1]) = (0.5f, chosen >= 0 && book.nodes[chosen].Kind < CgKind.Good ? 0.8f : 0);
        }

        /// <summary>Lights all that is tied to a body beside.</summary>
        void LightBeside(int node, float much)
        {
            foreach (int k in book.nodes[node].Beside)
            {
                CgLink l = book.links[k];
                int o = l.A == node ? l.B : l.A;
                (lightTo[o], dimTo[o]) = (Mathf.Max(lightTo[o], much), 1);
            }
        }

        /// <summary>How much of a link shows while nothing is looked at.</summary>
        float AtRest(CgLink l)
        {
            CgNode a = book.nodes[l.A], b = book.nodes[l.B];
            switch (l.Kind)
            {
                // the tree of first supports, and the rest of the web as a breath
                case CgLinkKind.Stands: return l.Main ? 0.55f : 0.055f;
                case CgLinkKind.Moves: return 0.55f;
                case CgLinkKind.Through: return b.Group >= 0 && CgState.Asked[b.Group] ? l.Main ? 0.34f : 0.02f : 0;
                case CgLinkKind.Acts: return 0;
                case CgLinkKind.Feeds:
                case CgLinkKind.Quiets: return a.Group >= 0 && CgState.Asked[a.Group] ? 0.22f : 0;
                default: return 0;
            }
        }

        // ------------------------------------------------------------------ every frame

        /// <summary>After <see cref="CgPlaces.Step"/>: light goes where it belongs and the tables are written if anything changed.</summary>
        public void Tick(float dt, Camera cam)
        {
            if (seen != CgState.Version) Aim();
            bool moving = false;
            if (!settled)
            {
                float k = 1 - Mathf.Exp(-7 * dt);
                moving |= Ease(light, lightTo, k);
                moving |= Ease(dim, dimTo, k);
                moving |= Ease(glow, glowTo, k);
                moving |= Ease(show, showTo, k);
                settled = !moving;
            }

            Bounds b = CgLayer.Around;
            float far = Vector3.Dot(b.center - cam.transform.position, cam.transform.forward);
            Shader.SetGlobalVector(DepthId, new Vector4(far, Mathf.Max(0.5f, 0.6f * b.extents.magnitude), 0.36f, 0));
            if (CgPlaces.Moved || moving) Write();
        }

        static bool Ease(float[] now, float[] to, float k)
        {
            bool any = false;
            for (int i = 0; i < now.Length; i++)
            {
                float d = to[i] - now[i];
                if (d == 0) continue;
                if (Mathf.Abs(d) < 0.003f) now[i] = to[i];
                else now[i] += d * k;
                any = true;
            }

            return any;
        }

        public void Write()
        {
            int w = nodeTable.width;
            float blend = CgState.Blend;
            for (int i = 0; i < nodes; i++)
            {
                CgNode n = book.nodes[i];
                Vector3 at = CgPlaces.At[i], c = colour[i];
                float r = CgPlaces.Radius[i], fallen = CgPlaces.Fallen[i];
                if (n.Kind == CgKind.Named)
                {
                    int k = Mathf.Clamp((int)CgState.WhenShown, 0, 2), m = Mathf.Min(k + 1, 2);
                    c = Vector3.Lerp(Grey, Gold, Mathf.Lerp(n.when[k].tone, n.when[m].tone, CgState.WhenShown - k));
                }

                // (a body that is drawn elsewhere keeps its place, for its links: its radius goes into the fourth of the third row)
                node[i] = new Vector4(at.x, at.y, at.z, Elsewhere[i] ? Mathf.Min(r, 1e-5f) : r);
                node[w + i] = new Vector4(c.x, c.y, c.z, light[i]);
                node[2 * w + i] = new Vector4(dim[i] * (1 - 0.85f * fallen), Mathf.Max(hollow[i], fallen), 0, r);
            }

            End(0, CgState.Hot);
            End(1, CgState.Chosen);
            float come = Mathf.SmoothStep(0, 1, blend / 0.3f);
            for (int k = 0; k < links + Stalks; k++)
            {
                int row = 2 * (k / LinkWide) * LinkWide + k % LinkWide;
                bool stalk = k >= links;
                CgLink l = stalk ? null : book.links[k];
                // a stalk says "over its moment": it belongs to the stair and is gone in the graph, where it would cross everything
                float shown = show[k] * come * (stalk ? Stalk(k == links ? CgState.Hot : CgState.Chosen) : LinkElsewhere[k] ? 0 : (1 - CgPlaces.Fallen[l.A]) * (1 - CgPlaces.Fallen[l.B]));
                // as thick as what rests on it
                float broad = stalk ? 1.1f : (l.Main ? 0.9f + 0.62f * Mathf.Log(1 + book.nodes[l.B].count, 2) : 1) + 1.1f * glow[k];
                bool against = !stalk && (l.Kind == CgLinkKind.Push || l.Kind == CgLinkKind.Acts || l.Kind == CgLinkKind.Quiets) && l.sign < 0;
                link[row] = new Vector4(shown, glow[k], broad, against ? 0.22f : 0);
                link[row + LinkWide] = new Vector4(stalk ? 0 : 1, 0, 0, 0);
            }

            nodeTable.SetPixelData(node, 0);
            nodeTable.Apply(false, false);
            linkTable.SetPixelData(link, 0);
            linkTable.Apply(false, false);

            // a law from before the Big Bang has its moment on the white star, which lies outside the stair's frame: its stalk would point at nothing
            float Stalk(int of) => of >= 0 && book.nodes[of].ago < 0 && blend > 0.25f ? 0 : 1 - Mathf.SmoothStep(0, 1, (blend - 0.5f) / 0.3f);

            void End(int stalk, int of)
            {
                int i = nodes + 2 * stalk;
                if (of < 0 || blend <= 0) return;
                Vector3 a = CgPlaces.Moment(of), b = CgPlaces.At[of], c = colour[of];
                node[i] = new Vector4(a.x, a.y, a.z, 0.02f);
                node[i + 1] = new Vector4(b.x, b.y, b.z, 0.02f);
                for (int e = i; e <= i + 1; e++) (node[w + e], node[2 * w + e]) = (new Vector4(c.x, c.y, c.z, 1), new Vector4(1, 0, 0, 0.02f));
            }
        }

        public void Show(bool on)
        {
            if (Stones.enabled != on) Stones.enabled = on;
            if (Links.enabled != on) Links.enabled = on;
            if (Branches.enabled != on) Branches.enabled = on;
        }
    }
}
