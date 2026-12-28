using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// Draws what pushes the field (<see cref="ChainShift"/>): light that falls, ground that breaks, steel that comes in from the side.
    /// One mesh of grains, drawn once for each push that is on or fades and once for what is still to come, and not at all while the
    /// field only breathes; what becomes of the leaves and of the ground that are there anyway stands in tables that their own shaders
    /// read (ChShift.hlsl).
    /// </summary>
    public sealed class ChainShiftLayer : GraphLayer
    {
        public override int Order => 77;

        const int Grains = 6400;

        /// <summary>Those it lifts and those it sinks who are called by name, at most, and where it does not stay; and round so many names the light keeps away.</summary>
        const int Told = 3, ToldPassing = 2, Named = 7;

        /// <summary>
        /// Where a name can stand: over its crown, to the right of it, to the left, under it, higher; and on a tall screen, where crowns stand
        /// close, over it but leaning to the left or the right, further up, or up past a neighbour.
        /// </summary>
        const int Sides = 10, SidesWide = 5;

        /// <summary>A crown smaller than this, in units of the interface squared, matters little if a name hides it.</summary>
        const float Speck = 100;

        static bool Small => SystemInfo.deviceType == DeviceType.Handheld;

        /// <summary>From how high light falls, over the ring; and half the breadth of the ground, as in ChainWoodLayer.</summary>
        internal static float Top => ChainRoot.Upright ? 10.45f : 8.15f;

        internal static float Broad => ChainRoot.Upright ? 3.2f : 6.6f;

        /// <summary>Which part of the screen's breadth a list covers at its right edge, set by the panel; 0: none.</summary>
        internal static float Covered;

        static Camera eye;

        /// <summary>How far out to its side a state's hand comes in: over the edge of the screen, or from behind a list that stands there.</summary>
        internal static float Edge(float side)
        {
            float far = ChainRoot.Upright ? 5.4f : 9.7f;
            if (eye == null) return far;
            Ray ray = eye.ViewportPointToRay(new Vector3(side < 0 ? 0 : 1 - Covered, 0.55f));
            Vector3 from = ChainRoot.ToChain(ray.origin), way = ChainRoot.Transform.InverseTransformDirection(ray.direction);
            if (Mathf.Abs(way.z) < 1e-3f) return far;
            float reach = side * (from.x - way.x * from.z / way.z) + (side > 0 && Covered > 0 ? -0.1f : 0.4f);
            return Mathf.Clamp(reach, 0.5f * far, 2 * far);
        }

        static readonly int WhenId = Shader.PropertyToID("_ShWhen"), BreakId = Shader.PropertyToID("_ShBreak"), AllId = Shader.PropertyToID("_ShAll"), LeafId = Shader.PropertyToID("_ShLeaf"),
            PushId = Shader.PropertyToID("_Push"), ThingId = Shader.PropertyToID("_ShThing"), NameId = Shader.PropertyToID("_ShName"), LimbId = Shader.PropertyToID("_ShLimb"), FromId = Shader.PropertyToID("_ShFrom"),
            BesideId = Shader.PropertyToID("_ShBeside"), LastsId = Shader.PropertyToID("_ShLasts"), EndsId = Shader.PropertyToID("_ShEnds"), SwiftId = Shader.PropertyToID("_ShSwift"), PlaceId = Shader.PropertyToID("_ShPlace"), BudId = Shader.PropertyToID("_ShBud"), BudOfId = Shader.PropertyToID("_ShBudOf"), BudAtId = Shader.PropertyToID("_ShBudAt"), BudsId = Shader.PropertyToID("_ShBuds");

        readonly Vector4[] when = new Vector4[ChainShift.Slots], breaks = new Vector4[ChainShift.Slots];

        /// <summary>All pushes one behind the other: a table of a material alone does not reach the shader once materials are drawn in batches.</summary>
        readonly Vector4[] things = new Vector4[ChainShift.Slots * ChainShift.Things], places = new Vector4[ChainShift.Slots * ChainShift.Things], limbs = new Vector4[ChainShift.Slots * ChainShift.Limbs];

        readonly Vector4[] bud = new Vector4[ChainShift.MostBuds], budOf = new Vector4[ChainShift.MostBuds], budAt = new Vector4[ChainShift.MostBuds];

        /// <summary>The pushes, and as the last what is still to come.</summary>
        readonly MeshRenderer[] drawn = new MeshRenderer[ChainShift.Slots + 1];
        readonly Vector4[] named = new Vector4[Named], beside = new Vector4[Named];
        readonly List<(LabelSpec spec, Vector2 offset)> stand = new List<(LabelSpec, Vector2)>();
        readonly List<int[]> sides = new List<int[]>();
        readonly List<(ChainNet.Node node, Rect box)> crowns = new List<(ChainNet.Node, Rect)>();
        readonly List<Rect> taken = new List<Rect>();
        readonly List<(ChainNet.Node node, Rect oval)> rings = new List<(ChainNet.Node, Rect)>();
        readonly float[] costs = new float[Sides];
        ChainHairs hairs;
        Vector3 seenFrom;
        float gone, looked;
        readonly List<LabelSpec> labels = new List<LabelSpec>();
        readonly List<ChainNet.Node> of = new List<ChainNet.Node>(), whom = new List<ChainNet.Node>();
        static readonly List<(int node, string line)> nobody = new List<(int, string)>();
        ChainField.Push called;
        Pushing why;
        ChainNet net;
        Vector4[] a, b, leaves;
        int[] index;
        Mesh mesh;
        Texture2D table;

        public override void Prepare(GraphContext ctx)
        {
            net = ctx.Shared<ChainNet>(ChainNet.SharedKey);
            int grains = Small ? Grains / 3 : Grains;
            System.Random chance = new System.Random(77);
            float U() => (float)chance.NextDouble();
            a = new Vector4[4 * grains];
            b = new Vector4[4 * grains];
            index = new int[6 * grains];
            for (int i = 0; i < grains; i++)
            {
                // the part before it runs evenly through all: each thing gets its share whatever the number of grains
                float part = Mathf.Repeat((i + 0.5f) * 0.6180340f, 1);
                Vector4 one = new Vector4(0, part, U(), U()), two = new Vector4(U(), U(), U(), U());
                for (int k = 0; k < 4; k++)
                {
                    one.x = 4 * i + k;
                    a[4 * i + k] = one;
                    b[4 * i + k] = two;
                }

                int v = 4 * i, t = 6 * i;
                (index[t], index[t + 1], index[t + 2], index[t + 3], index[t + 4], index[t + 5]) = (v, v + 1, v + 2, v + 1, v + 3, v + 2);
            }
        }

        public override void Upload(GraphContext ctx)
        {
            ChainShift.Reset(null);
            Shader.SetGlobalVector(AllId, Vector4.zero);
            if (net == null || ChainField.Now == null || ChainForm.Now == null || ChainGpu.Now == null) return;
            transform.SetParent(ChainRoot.Transform, false);
            mesh = new Mesh { name = "Chain pushes", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(new Vector3[a.Length]);
            mesh.SetUVs(0, a);
            mesh.SetUVs(1, b);
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            mesh.UploadMeshData(true);
            (a, b, index) = (null, null, null);
            for (int s = 0; s < drawn.Length; s++)
            {
                Material paint = new Material(Shader.Find("Why/ChShift")) { name = "Chain push " + s, renderQueue = 3262 };
                paint.SetFloat(PushId, s);
                drawn[s] = AddMesh("Push" + s, mesh, paint);
                drawn[s].enabled = false;
            }

            int n = net.Nodes.Count;
            leaves = new Vector4[n * ChainShift.Slots];
            table = new Texture2D(n, ChainShift.Slots, TextureFormat.RGBAFloat, false, true) { name = "Chain pushed leaves", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            table.SetPixelData(leaves, 0);
            table.Apply(false, false);
            Shader.SetGlobalTexture(LeafId, table);
            hairs = new ChainHairs((lines, paint) => AddMesh("Hairlines", lines, paint));
            ChainShift.Reset(net);
            Words();
        }

        /// <summary>
        /// For the shot list: <c>push=hormuz</c> or a name with _ for each space is held (<c>none</c> ends it), <c>weather=</c> goes by, <c>pushtime=.3</c>
        /// stands still at so much of ten seconds (above 1: at that second), <c>step=1980</c> goes on to a year as a click on it does, <c>weather=auto</c> lets it come by itself.
        /// </summary>
        static void Words()
        {
            void On(string v, Pushing how)
            {
                ChainShift.Frozen = -1;
                ChainShift.Soon = v == "auto";
                if (v == "none" || v == "auto")
                {
                    ChainShift.Drop();
                    ChainShift.Hush();
                    ChainScene.End(Scene.Push);
                    return;
                }

                ChainField.Push push = null;
                string name = v.Replace('_', ' ');
                if (v == ChainShift.Year.id) push = ChainShift.Year;
                foreach (ChainField.Push p in ChainField.Now.UnderWay) push = p.id == v || p.name == name ? p : push;
                foreach (ChainField.Push p in ChainField.Now.Pushes) push ??= p.name.Replace(",", "") == name.Replace(",", "") ? p : null;
                if (push == null)
                {
                    Debug.LogError($"[Why] nobody knows the push '{v}'");
                    return;
                }

                ChainShift.Hush();
                ChainScene.End(Scene.Push);
                if (how == Pushing.Held) ChainShift.Hold(push);
                else ChainShift.Show(push, how);
            }

            FrontierShots.Setting("push", v => On(v, Pushing.Held));
            FrontierShots.Setting("weather", v => On(v, Pushing.Weather));
            FrontierShots.Setting("pushtime", v =>
            {
                float at = v == "none" ? -1 : float.Parse(v, CultureInfo.InvariantCulture);
                ChainShift.Frozen = at > 1 ? at : at * ChainShift.Passes;
            });
            FrontierShots.Setting("step", v =>
            {
                ChainShift.Asked = true;
                FrontierState.Year = float.Parse(v, CultureInfo.InvariantCulture);
            });
        }

        /// <summary>
        /// While a push is on, only those are called whom it lifts, white, and whom it sinks, grey. A click on a name picks it.
        /// </summary>
        void Names(GraphContext ctx, Camera cam)
        {
            ChainField.Push push = ChainRoot.Shown > 0.85f && !ChainRoot.Aside ? ChainShift.Now : null;
            bool changed = false;
            gone -= GraphTime.Delta;
            looked += GraphTime.Delta;
            if ((push != called || ChainShift.Why != why) && labels.Count > 0)
            {
                // the names there are go before others come
                gone = 0.17f;
                called = null;
                labels.Clear();
                of.Clear();
                ctx.Labels.Replace(this, labels);
                changed = true;
            }
            else if ((push != called || ChainShift.Why != why) && gone <= 0)
            {
                called = push;
                why = ChainShift.Why;
                sides.Clear();
                if (push == null) ChainLentNames.GiveBack(this);
                else
                {
                    ChainLentNames.Take(this, nobody);
                    int most = why == Pushing.Weather || why == Pushing.Step ? ToldPassing : Told;
                    for (int side = 0; side < 2; side++)
                    {
                        ChainShift.Named(push, side == 0, whom);
                        if (whom.Count > most) whom.RemoveRange(most, whom.Count - most);
                        // where no leaf hangs there is nothing to put a name to
                        whom.RemoveAll(n => !ChainShift.ToCome(n) && ChainForm.Now.Leaves(n).x < 0.5f);
                        // the place that it is about shows where the ground breaks
                        whom.AddRange(Array.FindAll(side == 0 ? push.Up : push.Down, n => n.Here && ChainShift.Itself(push, n)));
                        for (int k = 0; k < whom.Count; k++)
                        {
                            ChainNet.Node n = whom[k];
                            if (of.Contains(n)) continue;
                            of.Add(n);
                            string name = ChainShift.NameOf(n, whom);
                            labels.Add(new LabelSpec
                            {
                                Text = side == 0 ? "<b>" + name + "</b>" : name, Fixed = true, OnTop = true, SizePx = 14, Align = TMPro.TextAlignmentOptions.Center,
                                Color = side == 0 ? Color.white : Color.Lerp(GraphStyle.TextDim, GraphStyle.Text, 0.75f), Priority = 200 - 10 * k - (side == 0 ? 0 : 5), Undimmed = true,
                                PixelOffset = new Vector2(0, 12), Fallbacks = new Vector2[Sides - 1], OnClick = n.Here ? () => FrontierState.Picked = ChainLayer.PickOf(n) : (System.Action)null
                            });
                        }
                    }
                }

                foreach (LabelSpec _ in labels) sides.Add(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 });
                looked = 10;
                ctx.Labels.Replace(this, labels);
                changed = true;
            }

            hairs.Clear();
            if (labels.Count == 0 && !changed)
            {
                hairs.Show();
                return;
            }

            // how wide a name is, is known once the labels have taken it
            bool known = labels.Count > 0 && labels[labels.Count - 1].Width > 0;
            if (known && looked > 0.4f && (looked >= 10 || (cam.transform.position - seenFrom).sqrMagnitude > 1e-6f)) Look(cam);
            Array.Clear(named, 0, named.Length);
            stand.Clear();
            ctx.Labels.Places(stand);
            for (int k = 0; k < labels.Count; k++)
            {
                LabelSpec s = labels[k];
                (Vector3 at, float _, float tall) = ChainShift.Place(of[k]);
                Rect crown = Crown(cam, of[k]);
                at.y += tall;
                Vector3 world = ChainRoot.ToWorld(at);
                Vector2 first = Beside(s, crown, sides[k][0]), second = Beside(s, crown, sides[k][1]);
                if ((world - s.Data).sqrMagnitude > 1e-10f || (first - s.PixelOffset).sqrMagnitude > 4 || (second - s.Fallbacks[0]).sqrMagnitude > 4)
                {
                    s.Data = world;
                    s.PixelOffset = first;
                    for (int i = 1; i < Sides; i++) s.Fallbacks[i - 1] = Beside(s, crown, sides[k][i]);
                    changed = true;
                }

                foreach ((LabelSpec spec, Vector2 offset) in stand)
                {
                    if (spec != s) continue;
                    float unit = LabelSystem.UiScale;
                    if (k < named.Length) (named[k], beside[k]) = (new Vector4(at.x, at.y, at.z, 0.5f * s.Width * unit), offset);
                    // on a tall screen a name that does not stand right over its crown has a thin line to it
                    Vector2 letters = new Vector2(s.Width, 16) * unit;
                    if (ChainRoot.Upright && (offset - new Vector2(0, 12)).sqrMagnitude > 4)
                        hairs.Tie(at, new Rect(offset * unit - 0.5f * letters, letters), new Vector2(0, -0.5f * crown.height) * unit, 0.5f * unit * crown.size, 3 * unit, 1);
                }
            }

            hairs.Show();
            if (changed && labels.Count > 0) ctx.Labels.MarkDirty();
            Shader.SetGlobalVectorArray(NameId, named);
            Shader.SetGlobalVectorArray(BesideId, beside);
        }

        /// <summary>A crown on the screen, pixels of a screen 1080 high.</summary>
        static Rect Crown(Camera cam, ChainNet.Node n)
        {
            (Vector3 at, float reach, float tall) = ChainShift.Place(n);
            Vector3 middle = cam.WorldToScreenPoint(ChainRoot.ToWorld(at)) / LabelSystem.UiScale;
            float wide = Mathf.Abs(cam.WorldToScreenPoint(ChainRoot.ToWorld(at + new Vector3(reach, 0, 0))).x / LabelSystem.UiScale - middle.x), high = Mathf.Abs(cam.WorldToScreenPoint(ChainRoot.ToWorld(at + new Vector3(0, tall, 0))).y / LabelSystem.UiScale - middle.y);
            return new Rect(middle.x - wide, middle.y - high, 2 * wide, 2 * high);
        }

        /// <summary>How far from the top of its crown the middle of a name is on one of its sides.</summary>
        static Vector2 Beside(LabelSpec s, Rect crown, int side)
        {
            float wide = 0.5f * (crown.width + s.Width) + 7, high = 0.5f * crown.height, lean = 0.5f * (s.Width - crown.width);
            if (side >= SidesWide) return side == 5 ? new Vector2(-lean, 12) : side == 6 ? new Vector2(lean, 12) : side == 7 ? new Vector2(0, 48) : new Vector2((side == 8 ? -1 : 1) * (lean + 8), 34);
            return side == 0 ? new Vector2(0, 12) : side == 1 ? new Vector2(wide, -high) : side == 2 ? new Vector2(-wide, -high) : side == 3 ? new Vector2(0, -crown.height - 12) : new Vector2(0, 28);
        }

        /// <summary>Over its crown a name says best whose it is. Where others stand there it goes to the side where there is most room.</summary>
        void Look(Camera cam)
        {
            // so much room the names keep between them (LabelSystem)
            const float Round = 5;
            bool anew = looked >= 10;
            looked = 0;
            seenFrom = cam.transform.position;
            crowns.Clear();
            taken.Clear();
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (ChainShift.Stands(n) || of.Contains(n)) crowns.Add((n, Crown(cam, n)));
            }

            // on a tall screen the crowns stand so close that a name beside its own lies on the rings of the next: it says whose it is over
            // its crown or to the left of it
            bool tall = ChainRoot.Upright;
            rings.Clear();
            for (int i = 0; tall && i < net.Nodes.Count; i++)
            {
                if (ChainMoatLayer.Seen(i) is not MoatRings.Shape r) continue;
                Vector3 middle = cam.WorldToScreenPoint(ChainRoot.ToWorld(r.Middle)) / LabelSystem.UiScale;
                float wide = Mathf.Abs(cam.WorldToScreenPoint(ChainRoot.ToWorld(r.Middle + new Vector3(MoatRings.Outer(r), 0, 0))).x / LabelSystem.UiScale - middle.x), high = wide * Mathf.Max(0.3f, r.Rise);
                rings.Add((net.Nodes[i], new Rect(middle.x - wide, middle.y - high, 2 * wide, 2 * high)));
            }

            static float Shared(Rect a, Rect b) => Mathf.Max(0, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin)) * Mathf.Max(0, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));

            for (int k = 0; k < labels.Count; k++)
            {
                LabelSpec s = labels[k];
                Rect own = Crown(cam, of[k]);
                Rect At(int side, float round)
                {
                    Vector2 middle = new Vector2(own.center.x, own.yMax) + Beside(s, own, side), size = new Vector2(s.Width + 2 * round, 14 + 2 * round);
                    return new Rect(middle - 0.5f * size, size);
                }

                for (int i = 0; i < Sides; i++)
                {
                    if (!tall && i >= SidesWide)
                    {
                        costs[i] = float.MaxValue;
                        continue;
                    }

                    Rect box = At(i, 0);
                    // while the tree is turned a name stays on its side until another is clearly better
                    float cost = (i == 0 ? 0 : tall ? i >= SidesWide ? i < 7 ? 0.45f : i == 7 ? 0.35f : 0.4f : i == 2 ? 0.2f : i == 4 ? 0.3f : 0.6f : i < 3 ? 0.16f : 0.30f) - (!anew && i == sides[k][0] ? 0.25f : 0);
                    // on a tall screen any other crown under a name counts as much as rings do, and one that the name half hides much more: it would read as that one's
                    foreach ((ChainNet.Node node, Rect crown) in crowns)
                    {
                        if (node == of[k]) continue;
                        float shared = Shared(box, crown), area = crown.width * crown.height;
                        cost += (tall ? 3 : 1) * shared / (box.width * box.height) + (tall && area >= Speck && shared > 0.5f * area ? 2 : 0);
                    }
                    foreach ((ChainNet.Node node, Rect oval) in rings) cost += node == of[k] ? 0 : 3 * Shared(box, oval) / (box.width * box.height);
                    foreach (Rect other in taken) cost += Shared(At(i, Round), other) > 0 ? 3 : 0;
                    costs[i] = cost;
                }

                Array.Sort(sides[k], (a, b) => costs[a] != costs[b] ? costs[a].CompareTo(costs[b]) : a.CompareTo(b));
                taken.Add(At(sides[k][0], Round));
            }
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (table == null) return;
            eye = rig.Cam;
            ChainShift.Tick(GraphTime.Delta);
            Names(ctx, rig.Cam);
            bool any = false, fresh = false;
            for (int s = 0; s < ChainShift.Slots; s++)
            {
                ChainShift.Blow blow = ChainShift.Blows[s];
                bool on = blow.Time >= 0 && ChainRoot.Shown > 0.002f;
                any |= on;
                // what came with it is gone long before the last of its leaves is back
                // what moved another land breaks no ground under a past tree, which is America's
                bool abroad = !net.Today && blow.Push != null && ChainShiftWords.Abroad(blow.Push);
                bool seen = on && !abroad && blow.Kind != 3 && blow.Over < 2.6f && blow.Force > 0;
                if (drawn[s].enabled != seen) drawn[s].enabled = seen;
                when[s] = new Vector4(on ? blow.Time : -1, blow.Over, blow.Force, blow.Kind);
                breaks[s] = abroad ? Vector4.zero : blow.Kind == 1 ? Break(blow) : new Vector4(blow.Kind == 2 ? blow.Side : 0, blow.High, blow.Out, 0);
                swift[s] = blow.Swift;
                lasts[s] = blow.Lasts;
                ends[s] = blow.Ended;
                if (!blow.Fresh) continue;
                blow.Fresh = false;
                fresh = true;
                Write(s, blow);
            }

            if (fresh)
            {
                table.SetPixelData(leaves, 0);
                table.Apply(false, false);
                Shader.SetGlobalVectorArray(ThingId, things);
                Shader.SetGlobalVectorArray(PlaceId, places);
                Shader.SetGlobalVectorArray(LimbId, limbs);
                Shader.SetGlobalVector(FromId, new Vector4(Top, Broad, 0, 0));
            }

            Buds();
            Shader.SetGlobalVector(AllId, new Vector4(any ? 1 : 0, LabelSystem.UiScale, ChainShift.Days, 0));
            if (!any) return;
            Shader.SetGlobalVectorArray(WhenId, when);
            Shader.SetGlobalVectorArray(BreakId, breaks);
            Shader.SetGlobalVector(LastsId, lasts);
            Shader.SetGlobalVector(EndsId, ends);
            Shader.SetGlobalVector(SwiftId, swift);
        }

        Vector4 lasts, ends, swift;

        void Buds()
        {
            int last = ChainShift.Slots, many = ChainShift.Buds.Count;
            bool seen = many > 0 && ChainRoot.Shown > 0.002f;
            if (drawn[last].enabled != seen) drawn[last].enabled = seen;
            if (!seen) return;
            float all = 0, before = 0;
            foreach (ChainShift.Bud b in ChainShift.Buds) all += Leaves(b);
            // so many that each can be seen for itself: a few do not take all the grains there are
            all = Mathf.Max(all, Grains);
            for (int k = 0; k < bud.Length; k++)
            {
                if (k >= many)
                {
                    (bud[k], budAt[k]) = (Vector4.zero, new Vector4(-1, 0, 0, 0));
                    continue;
                }

                ChainShift.Bud b = ChainShift.Buds[k];
                before += Leaves(b) / all;
                (bud[k], budOf[k], budAt[k]) = (b.Place, b.Of, new Vector4(b.Time, b.Kind, before, b.Side));
            }

            Shader.SetGlobalVectorArray(BudId, bud);
            Shader.SetGlobalVectorArray(BudOfId, budOf);
            Shader.SetGlobalVectorArray(BudAtId, budAt);
            Shader.SetGlobalVector(BudsId, new Vector4(ChainShift.BudsLeft, 0, 0, 0));
        }

        static float Leaves(ChainShift.Bud b) => 34 + 3000 * b.Place.w * b.Place.w;

        /// <summary>By how much brighter than at rest a lifted crown shines as long as it is lifted.</summary>
        const float Shines = 0.34f;

        /// <summary>How the ground goes: a blow at first, then a swell that lasts as long as the push, and it lies down again.</summary>
        static Vector4 Break(ChainShift.Blow b)
        {
            float much = 0.29f * b.Force * (0.55f + 0.95f * Mathf.Exp(-b.Time / 1.6f)) * Mathf.SmoothStep(0, 1, b.Time / 0.35f) * (b.Over < 0 ? 1 : Mathf.Exp(-b.Over * b.Swift / 0.6f));
            return new Vector4(b.Breaks, much, ChainRoot.Upright ? 1.5f : 2.2f, 3.6f * b.Time);
        }

        void Write(int s, ChainShift.Blow b)
        {
            int n = net.Nodes.Count;
            for (int i = 0; i < n; i++)
            {
                float lifts = Mathf.Max(0, b.Strong[i]);
                leaves[s * n + i] = new Vector4(b.Leaves[i], b.Comes[i], b.Push == ChainShift.Outcome ? 0 : lifts, b.Push == ChainShift.Year ? 0 : Shines * lifts);
            }

            b.Reached.CopyTo(things, s * ChainShift.Things);
            b.Places.CopyTo(places, s * ChainShift.Things);
            b.Through.CopyTo(limbs, s * ChainShift.Limbs);
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (table != null) Destroy(table);
            Shader.SetGlobalVector(AllId, Vector4.zero);
        }
    }
}
