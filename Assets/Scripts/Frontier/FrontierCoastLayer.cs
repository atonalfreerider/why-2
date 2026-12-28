using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The coast as a sign. While the sea rests a thin waterline lies round every land. The land one points at has its whole coast lit softly, the one that is
    /// picked keeps it lit under every lens, and from afar the others step back a little. One thin line holds a land against another year: today, round the picked land, its coast of
    /// 1980; in another year today's coast of the largest lands. Names that stand on the water have a line to their land.
    /// </summary>
    public sealed class FrontierCoastLayer : GraphLayer
    {
        /// <summary>After the power's layer, which traces the coasts, and the names'.</summary>
        public override int Order => 65;

        /// <summary>Light and half width (pixels at 1080p) of a coast that is pointed at, that is picked, of another year's and of a line to a name.</summary>
        const float PointedLight = 0.4f, PickedLight = 0.64f, Wide = 0.7f, ThenLight = 0.5f, LineLight = 0.45f;

        /// <summary>Light of the line round every land where the sea rests, as long as people are the question.</summary>
        const float Waterline = 0.2f;

        /// <summary>Light of the glow round a coast that is picked.</summary>
        const float Glow = 0.15f;

        /// <summary>What light the others keep while one land is picked and all are in sight.</summary>
        const float Others = 0.55f;

        /// <summary>So many of the largest lands of today show their coast of today in another year.</summary>
        const int Largest = 5;

        /// <summary>A coast that has grown or shrunk by less in its length would only double the land's own line.</summary>
        const float Apart = 0.06f;

        /// <summary>From nearer than this one sees no whole land, and nothing to hold it against.</summary>
        const float ThenFrom = 2.2f, ThenWhole = 3.4f;

        const int Lines = 24, Tiles = 32;

        static readonly int SetId = Shader.PropertyToID("_Set"), ZTestId = Shader.PropertyToID("_ZTest"), RimId = Shader.PropertyToID("_FrRim"), LeadId = Shader.PropertyToID("_FrLead"), LeadLightId = Shader.PropertyToID("_FrLeadLight");

        FrontierLand land;
        Shoreline shore;
        FrontierLandNames names;
        readonly Vector4[] rim = new Vector4[2 * Tiles], lead = new Vector4[Lines];
        readonly float[] leadLight = new float[Lines], dim = new float[Tiles], mix = new float[PowerShares.Count + 1];
        MeshRenderer coasts, thens, leads;
        LabelSpec year;
        readonly float[] stood = new float[Tiles], sizes = new float[Tiles];
        int said = -1, yearTile = -1, chosenVersion = -1, placedVersion = -1;
        Vector2 stand;
        bool free;

        public override void Prepare(GraphContext ctx)
        {
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            if (land != null) shore = ctx.Shared<Shoreline>(Shoreline.SharedKey) ?? Shoreline.Trace(land);
        }

        public override void Upload(GraphContext ctx)
        {
            if (shore == null || !FrontierRoot.Ready) return;
            List<Vector4> at = new List<Vector4>(2 * shore.Points.Count);
            List<Vector2> way = new List<Vector2>(2 * shore.Points.Count);
            List<int> ix = new List<int>(6 * shore.Points.Count);
            foreach (Shoreline.Loop l in shore.Loops)
            {
                int first = at.Count;
                for (int i = 0; i < l.Count; i++)
                {
                    // the land lies to the left of the way its outline runs
                    Vector2 p = shore.Points[l.Start + i], along = (shore.At(l, i + 1) - shore.At(l, i - 1)).normalized, outward = new Vector2(along.y, -along.x);
                    int a = first + 2 * i, b = first + 2 * ((i + 1) % l.Count);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        at.Add(new Vector4(p.x, p.y, l.Tile, side));
                        way.Add(outward);
                    }

                    ix.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
                }
            }

            Mesh m = new Mesh { name = "FrontierCoasts", indexFormat = IndexFormat.UInt32 };
            m.SetVertexBufferParams(at.Count, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2, 1));
            Fill(m, at, way, ix);
            coasts = Add("Coasts", m, 0);
            thens = Add("CoastsThen", m, 1);
            at.Clear();
            way.Clear();
            ix.Clear();
            for (int i = 0; i < Lines; i++)
            {
                for (int k = 0; k < 4; k++)
                {
                    at.Add(new Vector4(i, k / 2, 0, k % 2 * 2 - 1));
                    way.Add(Vector2.zero);
                }

                ix.AddRange(new[] { 4 * i, 4 * i + 1, 4 * i + 3, 4 * i, 4 * i + 3, 4 * i + 2 });
            }

            m = new Mesh { name = "FrontierLeads", indexFormat = IndexFormat.UInt32 };
            m.SetVertexBufferParams(at.Count, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2, 1));
            Fill(m, at, way, ix);
            leads = Add("Leads", m, 2);
            for (int z = 0; z < Tiles; z++) dim[z] = 1;
            year = new LabelSpec { Text = "1980", Role = LabelRole.Value, SizePx = 14, Priority = 20, Align = TMPro.TextAlignmentOptions.Center, Color = Color.Lerp(GraphStyle.Text, FrontierLaw.State, 0.5f) };
            FrontierLabels.Add(this, year, 0, 0, 0, 0, 0, ThenWhole, 40, () => yearTile >= 0 && free);
            FrontierLabels.Publish(this);
        }

        static void Fill(Mesh m, List<Vector4> at, List<Vector2> way, List<int> ix)
        {
            m.SetVertexBufferData(at, 0, 0, at.Count);
            m.SetVertexBufferData(way, 0, 0, way.Count, 1);
            m.SetIndices(ix, MeshTopology.Triangles, 0, false);
            m.bounds = new Bounds(new Vector3(0.4f, 0, 0.1f), new Vector3(18, 6, 10));
            m.UploadMeshData(true);
        }

        MeshRenderer Add(string name, Mesh mesh, int set)
        {
            Material material = new Material(Shader.Find("Why/FrCoast")) { name = "Frontier" + name };
            material.SetFloat(SetId, set);
            MeshRenderer r = AddMesh(name, mesh, material);
            r.transform.SetParent(FrontierRoot.Transform, false);
            r.enabled = false;
            return r;
        }

        static int LandOf(Pick p) => p != null && p.Kind == "zone" ? p.Zone : -1;

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (coasts == null) return;
            if (FrontierRoot.Presence <= 0)
            {
                coasts.enabled = thens.enabled = leads.enabled = false;
                yearTile = -1;
                return;
            }

            float d = FrontierRoot.Distance, dt = GraphTime.Delta, now = FrontierRoot.Year, far = Mathf.InverseLerp(ThenFrom, ThenWhole, d) * (1 - FrontierRoot.True);
            int picked = LandOf(FrontierState.Picked), pointed = LandOf(FrontierPicks.Hovered);
            bool world = FrontierWorldLands.Shown(0, out _), away = Mathf.Abs(now - FrontierState.Today) > 1.5f, later = now > FrontierState.Today + 0.5f;
            // a coast that nobody knows yet is no line: there the field says how far it may lie from today's
            float sure = later && !world && FrontierRoot.Measure != Measure.People ? 0 : 1, then = away || world ? FrontierState.Today : land.FirstYear;
            for (int m = 0; m < mix.Length; m++) mix[m] = FrontierRoot.Shown((Measure)m);
            float fifth = Stood(then), rests = FrontierState.Lens == Lens.People ? Waterline * (1 - Mathf.Clamp01(3 * FrontierRoot.Sea)) * FrontierRoot.Presence * Mathf.InverseLerp(ThenFrom, ThenWhole, d) : 0;
            bool any = false, anyThen = false;
            for (int t = 0; t < land.Tiles.Count; t++)
            {
                int z = land.Tiles[t].Zone;
                float known = later && !world ? 1 - 0.75f * FrontierFieldLayer.Open : 1, light = Mathf.Max(rests * sure, (z == picked ? PickedLight : z == pointed ? PointedLight : 0) * Mathf.Lerp(0.4f, 1, far)) * known;
                rim[t] = new Vector4(Mathf.MoveTowards(rim[t].x, light, 4 * dt), Wide, land.Grow(t), Mathf.MoveTowards(rim[t].w, z == picked ? Glow * far * known : 0, 1.2f * dt));
                any |= rim[t].x > 0.002f;

                // the size it had, or has today, round the place where it lies now
                Vector4 old = rim[Tiles + t];
                bool holds = sure > 0 && far > 0 && (z == picked || picked < 0 && (away || world) && sizes[z] >= fifth);
                light = holds && Mathf.Abs(stood[t] / land.Grow(t) - 1) > Apart ? ThenLight * far * (z == picked ? 1 : 0.62f) : 0;
                rim[Tiles + t] = new Vector4(Mathf.MoveTowards(old.x, light, 2 * dt), 0.5f, stood[t], 0);
                anyThen |= rim[Tiles + t].x > 0.002f;
            }

            coasts.enabled = any;
            thens.enabled = anyThen;
            // where the picked land has outgrown its old coast that lies under its mountains: it is seen through them
            bool inside = picked >= 0 && sizes[picked] < Now(picked);
            if (anyThen) thens.sharedMaterial.SetFloat(ZTestId, (float)(inside ? CompareFunction.Always : CompareFunction.LessEqual));
            if (any || anyThen) Shader.SetGlobalVectorArray(RimId, rim);
            Dim(picked, dt);
            Names(rig);
            Year(ctx.Labels, then, picked, anyThen, inside);
        }

        /// <summary>How large a land is as it is drawn.</summary>
        float Now(int zone)
        {
            float size = 0;
            foreach (int t in land.Zones[zone].Tiles) size += (float)land.Tiles[t].area * land.Grow(t) * land.Grow(t);
            return size;
        }

        /// <summary>How large each land is in a year by what the lands are as large as now; the size of the fifth largest.</summary>
        float Stood(float year)
        {
            for (int z = 0; z < land.Zones.Count; z++) sizes[z] = 0;
            for (int t = 0; t < land.Tiles.Count; t++)
            {
                land.Stood(t, year, mix, out _, out stood[t]);
                sizes[land.Tiles[t].Zone] += (float)land.Tiles[t].area * stood[t] * stood[t];
            }

            float most = float.PositiveInfinity;
            for (int k = 0; k < Largest; k++)
            {
                float next = 0;
                for (int z = 0; z < land.Zones.Count; z++) if (sizes[z] < most && sizes[z] > next) next = sizes[z];
                most = next;
            }

            return most;
        }

        /// <summary>From afar the picked land is found at once: the others give up some of their light.</summary>
        void Dim(int picked, float dt)
        {
            bool asked = picked >= 0 && FrontierState.Lens == Lens.Power;
            float afar = 1 - FrontierRoot.Between;
            for (int z = 0; z < land.Zones.Count; z++)
            {
                dim[z] = Mathf.MoveTowards(dim[z], asked && z != picked ? Mathf.Lerp(1, Others, afar) : 1, 2 * dt);
                FrontierGroundLayer.Dim(this, z, dim[z]);
            }
        }

        /// <summary>The lines from the names on the water to their lands.</summary>
        void Names(CameraRig rig)
        {
            names = FrontierNamesLayer.Naming;
            int n = 0;
            if (names != null)
            {
                foreach (FrontierLandNames.Word w in names.Words)
                {
                    if (n >= Lines) break;
                    if (w.Label == null || w.Label.Hidden || w.Seen <= 0 || !names.Line(rig, w, out Vector2 from, out Vector2 to)) continue;
                    lead[n] = new Vector4(from.x, from.y, to.x, to.y);
                    leadLight[n++] = LineLight * w.Label.Color.a;
                }
            }

            leads.enabled = n > 0;
            if (n == 0) return;
            for (int i = n; i < Lines; i++) leadLight[i] = 0;
            Shader.SetGlobalVectorArray(LeadId, lead);
            Shader.SetGlobalFloatArray(LeadLightId, leadLight);
        }

        /// <summary>Says once of which year the thin line is: on the coast that has moved furthest. Where several have a line the word names its land too.</summary>
        void Year(LabelSystem labels, float then, int picked, bool any, bool inside)
        {
            int tile = -1;
            if (any)
            {
                for (int t = 0; t < land.Tiles.Count; t++)
                {
                    if (rim[Tiles + t].x < 0.1f || picked >= 0 && land.Tiles[t].Zone != picked) continue;
                    if (tile < 0 || Reach(t) > Reach(tile)) tile = t;
                }
            }

            bool now = then >= FrontierState.Today;
            int by = tile < 0 ? said : (now ? 0 : (int)then) + (picked >= 0 ? 0 : 10_000 * (land.Tiles[tile].Zone + 1));
            if (by != said)
            {
                said = by;
                string when = now ? "today" : ((int)then).ToString(System.Globalization.CultureInfo.InvariantCulture);
                labels.SetText(year, picked >= 0 ? when : land.Called(land.Tiles[tile].Zone) + (now ? " " : " in ") + when);
            }

            // while the lands move the word goes with its coast, and looks for a better place on it now and then
            if (tile >= 0 && (tile != yearTile || chosenVersion != FrontierRoot.Version && Time.frameCount % 8 == 0))
            {
                chosenVersion = FrontierRoot.Version;
                placedVersion = -1;
                free = Stand(tile, inside);
            }

            if (tile >= 0 && placedVersion != FrontierRoot.Version)
            {
                placedVersion = FrontierRoot.Version;
                float g = rim[Tiles + tile].z / land.Grow(tile);
                FrontierLabels.Move(this, year, tile, stand.x * g, stand.y * g, 0);
            }

            yearTile = tile;
        }

        float Reach(int tile) => land.Tiles[tile].half * Mathf.Max(rim[Tiles + tile].z, land.Grow(tile)) * Mathf.Abs(Mathf.Log(rim[Tiles + tile].z / land.Grow(tile)));

        /// <summary>Finds a place for the word beside the south side of the thin line: outside of it on open water, or inside where the land has outgrown it. False where there is none.</summary>
        bool Stand(int tile, bool inside)
        {
            float then = rim[Tiles + tile].z, one = LabelSystem.UiScale * FrontierRoot.Distance / FrontierRoot.PixelsAtOne, half = 4.2f * (year.Text?.Length ?? 0) * one, down = 13 * one;
            Vector2 centre = land.Centre(tile);
            float most = float.NegativeInfinity;
            foreach (Shoreline.Loop l in shore.Loops)
            {
                if (l.Tile != tile || l.Length < land.Tiles[tile].half) continue;
                for (int i = 0; i < l.Count; i += 4)
                {
                    Vector2 p = shore.Points[l.Start + i];
                    float score = -p.y + 0.35f * Mathf.Abs(p.x);
                    if (score <= most || !inside && !Open(centre + p * then - new Vector2(0, down), half)) continue;
                    most = score;
                    stand = p;
                }
            }

            year.PixelOffset = new Vector2(0, inside ? 11 : -11);
            return most > float.NegativeInfinity;
        }

        bool Open(Vector2 at, float half)
        {
            for (int k = -1; k <= 1; k++) if (land.TileAt(at + new Vector2(k * half, 0), out _, out _) >= 0) return false;
            return true;
        }
    }
}
