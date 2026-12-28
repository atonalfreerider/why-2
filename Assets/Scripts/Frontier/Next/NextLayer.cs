using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using Why.Humans.Social;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// "What next": all that is known as one river of light out of the west, and at the year one turns to a curtain, past which it
    /// opens into a delta of what could happen. This part reads the book of forecasts, holds the stage, and gives names, picks,
    /// cards and the settings for frames; <see cref="NextGpu"/> writes what the shaders draw, <see cref="NextState"/> what is asked.
    /// </summary>
    public sealed class NextLayer : GraphLayer
    {
        public override int Order => 56;
        static readonly string[] needs = { FrontierLand.SharedKey, NextBook.ReadKey };

        public override string[] Needs => needs;

        public override IEnumerable<string> RequiredTexts => new[] { NextBook.Path };

        /// <summary>Names at the ends of the arms at the first glance; the river itself has one more.</summary>
        const int MostNames = 14, MostNamesUpright = 11;

        /// <summary>Grains of dust in the curtain; a phone gets a third.</summary>
        const int Dust = 1200;

        const int MostYears = 36;

        /// <summary>Pixels from an arm within which it is meant: nearly all of the light between two arms belongs to one of them.</summary>
        const float Touch = 26;

        static NextLayer now;

        /// <summary>The curtain, the edge between the known and the possible: a passage moves it.</summary>
        internal static Transform Edge => now != null && now.river != null ? now.river[1].transform : null;

        /// <summary>Names and whatever stands on them are placed again.</summary>
        internal static void Relay()
        {
            if (now != null) now.namedVersion = -1;
        }

        /// <summary>Where the name of a strand stands at the end of its road, if it has one there: where a name that flies has to go.</summary>
        internal static bool Spot(NextBook.Strand s, out Vector3 world, out Vector2 offset)
        {
            world = default;
            offset = default;
            if (now == null || s.Group != NextState.Group || now.places[s.Index].width <= 0) return false;
            world = now.names[s.Index].Data;
            offset = now.names[s.Index].PixelOffset;
            return true;
        }

        NextBook book;
        NextGpu gpu;
        NextStreams streams;
        Material plate, curtain;
        MeshRenderer flows;
        LabelSystem labels;
        readonly LabelSpec[] names = new LabelSpec[NextBook.MostStrands], years = new LabelSpec[MostYears], tags = new LabelSpec[NextStreams.MostCauses + NextStreams.MostSaid];
        LabelSpec title, measure, header, scale, beyond, same;
        readonly LabelSpec[] foretold = new LabelSpec[MostTold];

        /// <summary>Of so many that are asked about at once the cloud has a name of its own once one sees what came.</summary>
        const int MostTold = 3;
        /// <summary>An arm as the path and the card know it; and as the pointer does: there its name says what it does, too.</summary>
        readonly Dictionary<NextBook.Strand, Pick> picks = new Dictionary<NextBook.Strand, Pick>(), spots = new Dictionary<NextBook.Strand, Pick>();
        readonly List<LabelSpec> specs = new List<LabelSpec>();
        readonly List<(int strand, float weight)> ranked = new List<(int, float)>();
        readonly List<Row> column = new List<Row>();
        readonly Vector3[] ends = new Vector3[NextBook.MostStrands];
        readonly float[] heights = new float[NextBook.MostStrands];
        /// <summary>Where the names stand on the screen, and which of them step aside for the name at the pointer: one bit each.</summary>
        readonly Rect[] places = new Rect[NextBook.MostStrands];
        readonly bool[] covered = new bool[NextBook.MostStrands];
        Pick overBefore;
        int namedVersion = -1, cameraVersion = -1, stageVersion = -1, taggedVersion = -1;
        float namedYear = float.NaN, namedRan = -1, held, shownBefore, asideBefore;
        NextBook.Strand hoveredBefore;
        bool came, lay, told, home, footed, tagged;
        int toldCast = -1;
        NextBook.Strand framed;

        /// <summary>
        /// What was picked where one comes from and is not forecast itself (a company, a person): what it belongs to is shown in its
        /// place, and going back it is picked again. What the pick was before the last change, and when that was.
        /// </summary>
        Pick carried, current, before;

        NextBook.Strand carrier;
        int changedAt = -1;

        /// <summary>The curtain is under the pointer: it brightens (written by the bar).</summary>
        internal static bool Pointed;

        /// <summary>The tables of the picture, for whoever places words on it.</summary>
        internal static NextGpu Gpu { get; private set; }

        public override void Prepare(GraphContext ctx)
        {
            object read = ctx.Shared<object>(NextBook.ReadKey);
            if (read == null) return;
            book = NextBook.Load(read, ctx.Shared<FrontierLand>(FrontierLand.SharedKey));
            plates = NextGpu.Plates(part > 1);
            sheet = NextGpu.Veil(Dust / part);
            small = NextStreams.Facets(part > 1);
            ctx.Share(NextBook.SharedKey, book);
        }

        /// <summary>The meshes, worked out on the worker thread and let go once they are made.</summary>
        NextGpu.Form plates, sheet, small;

        /// <summary>A phone gets coarser plates and a third of the dust. (Asked here: the worker thread may not.)</summary>
        int part = 1;

        void Awake() => part = SystemInfo.deviceType == DeviceType.Handheld ? 3 : 1;

        public override void Upload(GraphContext ctx)
        {
            Gpu = null;
            Pointed = false;
            NextState.Reset(book);
            NextPictures.Clear();
            if (NextState.Group == null) return;
            labels = ctx.Labels;
            NextStage.Create(ctx.Root);
            Mesh cut = plates.Make();
            now = this;
            Gpu = gpu = new NextGpu(cut);
            plate = new Material(Shader.Find("Why/NxPlate")) { name = "Next plates", renderQueue = 2100 };
            plate.SetVector("_Counts", NextGpu.Counts(part > 1));
            curtain = new Material(Shader.Find("Why/NxCurtain")) { name = "Next curtain", renderQueue = 3270 };
            MeshRenderer solid = AddMesh("Plates", cut, plate), veil = AddMesh("Curtain", sheet.Make(), curtain);
            streams = new NextStreams();
            flows = AddMesh("Streams", small.Make(), plate);
            river = new[] { solid, veil, flows };
            foreach (MeshRenderer r in river) r.transform.SetParent(NextStage.Transform, false);
            plates = sheet = small = null;
            // whoever asks where an arm runs before the first frame gets a place
            gpu.Write(0, null);

            for (int i = 0; i < names.Length; i++)
            {
                int s = i;
                specs.Add(names[i] = new LabelSpec
                {
                    Text = " ", Fixed = true, Hidden = true, OnTop = true, SizePx = NameSize, Align = TextAlignmentOptions.Left, Candidates = false,
                    OnClick = () => FrontierState.Picked = picks[NextState.Group.Strands[s]]
                });
            }

            for (int i = 0; i < years.Length; i++)
                specs.Add(years[i] = new LabelSpec { Text = " ", Fixed = true, Hidden = true, OnTop = true, SizePx = YearSize, Align = TextAlignmentOptions.Center, Color = GraphStyle.TextDim, Candidates = false });
            for (int i = 0; i < tags.Length; i++)
                specs.Add(tags[i] = new LabelSpec { Text = " ", Fixed = true, Hidden = true, OnTop = true, SizePx = NameSize, Align = TextAlignmentOptions.Center, Candidates = false });
            specs.Add(title = new LabelSpec
            {
                Text = " ", Fixed = true, Hidden = true, OnTop = true, SizePx = 16, Align = TextAlignmentOptions.Center, Color = GraphStyle.Text, Priority = 180, Candidates = false,
                OnClick = NextState.Turn
            });
            specs.Add(measure = new LabelSpec { Text = " ", Fixed = true, Hidden = true, SizePx = 16, Candidates = false });
            LabelSpec Small(float px = YearSize)
            {
                LabelSpec l = new LabelSpec { Text = " ", Fixed = true, Hidden = true, OnTop = true, SizePx = px, Align = TextAlignmentOptions.Left, Color = GraphStyle.TextDim, Candidates = false, Priority = 150 };
                specs.Add(l);
                return l;
            }

            header = Small();
            scale = Small();
            beyond = Small();
            same = Small();
            for (int i = 0; i < MostTold; i++) foretold[i] = Small(NameSize);

            labels.Replace(this, specs);
            // looked up by name is everything once: where it is counted in two ways the first of them, those outside the row last
            List<Pick> sought = new List<Pick>(), last = new List<Pick>();
            HashSet<string> known = new HashSet<string>();
            NextState.PickOf = s => picks[s];

            // names that several rivers have say which one is meant, and so do names of a single word ("Sun: energy" is not the star)
            Dictionary<string, int> often = new Dictionary<string, int>();
            foreach (NextBook.Group g in book.Groups)
            {
                if (g.Ways[0] != g || g.aside) continue;
                foreach (NextBook.Strand s in g.Strands) often[s.name] = often.TryGetValue(s.name, out int n) ? n + 1 : 1;
            }

            foreach (NextBook.Group g in book.Groups)
            {
                foreach (NextBook.Strand s in g.Strands)
                {
                    NextBook.Strand strand = s;
                    Pick Of(string name, bool pointed = false) => new Pick
                    {
                        Kind = "arm", Id = strand.id, Name = name, Zone = strand.Zone, Data = strand,
                        Stand = () => NextStage.ToWorld(NextState.Group != strand.Group ? new Vector3(0, -50, 0) : pointed ? Nearest(strand) : Along(strand, Stand * NextState.Told)),
                        Reach = () => NextState.Group == strand.Group ? gpu.Thick(strand.Index, 0.6f * NextState.Told, NextState.Happened) : 0.1f
                    };
                    picks[s] = Of(s.Word);
                    bool meant = g.aside || s.name.IndexOf(' ') < 0 || often.TryGetValue(s.name, out int many) && many > 1;
                    if (g.Ways[0] == g) (g.aside ? last : sought).Add(Of(meant ? s.name + ": " + (g.of ?? g.Word.ToLowerInvariant()) : s.name));
                    FrontierPicks.Add(this, spots[s] = Of(s.Word, true), Touch, 0, float.PositiveInfinity, () => !NextState.Away && NextState.Of(strand) != null && NextState.Stop == null && NextState.Come > 0.8f && !NextState.Held, Mode.Next);
                }
            }

            foreach (Pick p in sought) known.Add(p.Name);
            foreach (Pick p in last)
            {
                if (known.Add(p.Name)) sought.Add(p);
            }

            FrontierSearchables.Register("forecast", () => sought);
            FrontierCards.Register("arm", p =>
            {
                if (!(p.Data is NextBook.Strand s)) return null;
                Card card = NextWords.Card(s);
                if (carried != null && carrier == s && !NextWords.IsPerson(carried))
                    card.Button(carried.Name.Length <= 18 ? $"What may become of {carried.Name}?" : "What may become of it?", Future);
                return card;
            });
            FrontierState.PickedChanged += Picked;
            FrontierMode.Changed += Turned;
            NextWords.Forget();
            FrontierMode.Words[(int)Mode.Next] = new ModeWords
            {
                Sentence = NextWords.Sentence, Questions = null, Key = NextWords.Key, Light = NextWords.Light, Find = Find,
                Years = () => NextState.Away ? NextPictures.Now.Years : (NextState.Group.Casts[0], Latest(NextState.Group)),
                Pace = () => NextState.Away ? NextPictures.Now.Pace : 0,
                Aside = () => NextState.Away && NextPictures.Now.OwnLine
            };

            FrontierShots.Setting("cast", v => Go(float.Parse(v, NumberStyles.Float, CultureInfo.InvariantCulture)));
            FrontierShots.Setting("group", v =>
            {
                NextBook.Group g = book.Groups.Find(x => x.id == v || x.Word == v);
                if (g != null) NextState.Choose(g);
                else Debug.LogError($"[Why] frontier shots: nobody knows a river '{v}'");
            });
            FrontierShots.Setting("arm", v =>
            {
                if (v == "none") FrontierState.Picked = null;
                else if (book.Of(v) is NextBook.Strand s) FrontierState.Picked = picks[s];
                else Debug.LogError($"[Why] frontier shots: nobody knows an arm '{v}'");
            });
            FrontierShots.Setting("happened", v =>
            {
                lay = v == "1";
                if (v == "2") NextState.Play();
                else if (!lay) NextState.Hide();
            });
            FrontierShots.Setting("example", v =>
            {
                // the button that shows one puts it away again
                NextBook.Example e = v == "none" ? NextState.Example : book.Examples.Find(x => x.id == v);
                if (e == null && v != "none") Debug.LogError($"[Why] frontier shots: nobody knows an example '{v}'");
                else if (e != null && (v == "none" || e != NextState.Example)) NextState.Show(e);
            });
            FrontierShots.Setting("shock", v =>
            {
                NextBook.Stop s = v == "none" ? NextState.Stop : book.Stops.Find(x => x.id == v);
                if (s == null && v != "none") Debug.LogError($"[Why] frontier shots: nobody knows a stop '{v}'");
                else if (s != null && (v == "none" || s != NextState.Stop)) NextState.Tell(s);
            });
        }

        /// <summary>The last year one can turn to: the newest forecast is told for today.</summary>
        static int Latest(NextBook.Group g)
        {
            int last = g.Casts[g.Casts.Length - 1], today = (int)FrontierState.Today;
            return last >= today - 2 && last < today ? today : last;
        }

        static void Go(float year)
        {
            if (NextState.Chosen != NextState.Group) NextState.Choose(NextState.Chosen, year);
            FrontierState.Year = year;
        }

        // ------------------------------------------------------------------ picks

        /// <summary>The strand of a pick made here or elsewhere: by its id, else a land's first strand, in this river if it has one.</summary>
        NextBook.Strand StrandOf(Pick p)
        {
            if (p == null) return null;
            if (p.Data is NextBook.Strand s) return s;
            NextBook.Strand found = p.Id == null ? null : NextState.Group.Strands.Find(x => x.id == p.Id || x.Key == p.Id);
            bool land = p.Kind == "zone" && p.Zone >= 0;
            if (found == null && land) found = NextState.Group.Strands.Find(x => x.Zone == p.Zone);
            found ??= book.Of(p.Id);
            for (int i = 0; found == null && land && i < book.Row.Count; i++) found = book.Row[i].Strands.Find(x => x.Zone == p.Zone);
            return found;
        }

        /// <summary>What stands here for something that is not forecast itself: the trade of a company, for a person what the richest own.</summary>
        NextBook.Strand Stands(Pick p) => p == null ? null : book.Trade(p.Id) ?? (NextWords.IsPerson(p) ? book.Wealthiest : null);

        void Picked(Pick p)
        {
            before = current;
            current = p;
            changedAt = Time.frameCount;
            if (p?.Kind == NextYear.Kind || p?.Kind == Why.Laws.StaysLayer.Kind || p?.Kind == Why.Laws.SaidLayer.Kind || Why.Laws.MonthsLayer.Its(p) || Why.Laws.WinsLayer.Its(p)) return; // a road of the next year, a head of who stays, a plate of what we said, a line of the six months, an idea of what holds: that tab tells of it
            if (FrontierMode.Now != Mode.Next)
            {
                // a forecast that was looked up by name on the map or on the chain
                if (!(p?.Data is NextBook.Strand)) return;
                FrontierMode.Now = Mode.Next;
                home = true;
                return;
            }

            NextBook.Strand s = StrandOf(p);
            if (s == null && p != null)
            {
                // a company or a person looked up by name while the forecasts are shown
                Take(p);
                return;
            }

            if (s != carrier) Leave();
            NextState.Pick(s);
            // a land, or an arm looked up by all of its name, or the one at the pointer: here it is this arm
            if (s != null && (!(p.Data is NextBook.Strand) || p == spots[s] || p.Name != s.Word)) FrontierState.Picked = picks[s];
        }

        /// <summary>Something that is not forecast itself comes along: what it belongs to is picked in its place, or it is said that there is none.</summary>
        void Take(Pick p)
        {
            carrier = Stands(p);
            carried = p;
            NextWords.Carry(p);
            NextState.Pick(carrier);
            FrontierState.Picked = carrier != null ? picks[carrier] : null;
        }

        void Leave()
        {
            carried = null;
            carrier = null;
            NextWords.Carry(null);
        }

        /// <summary>The futures of what came along are told in the tree of causes.</summary>
        static void Future()
        {
            FrontierState.Lens = Lens.Future;
            FrontierMode.Now = Mode.Why;
        }

        /// <summary>The same actor stays picked from one way of seeing to the next, where it is known in both.</summary>
        void Turned(Mode mode)
        {
            NextState.Seen(mode == Mode.Next);
            NextStage.Turned(mode == Mode.Next);
            if (mode == Mode.Next)
            {
                // what stands only in the way of seeing one leaves was let go a moment ago
                Pick p = FrontierState.Picked ?? (changedAt == Time.frameCount ? before : null);
                NextBook.Strand s = StrandOf(p);
                Leave();
                if (s != null) FrontierState.Picked = picks[s];
                else if (p != null && (Stands(p) != null || p.Kind == "company"))
                {
                    Take(p);
                    return;
                }
                else if (FrontierState.Picked != null) FrontierState.Picked = null;
                NextState.Pick(s);
                return;
            }

            NextBook.Strand was = NextState.Picked;
            Pick back = carried != null && (was == carrier || was == null) ? FrontierPicks.Twin(carried, mode) ?? (carried.Stand == null ? carried : null) : null;
            Leave();
            NextState.Pick(null);
            if (framed != null) FrontierMode.Forget(Mode.Next);
            framed = null;
            if (back != null) FrontierState.Picked = back;
            else if (was != null && was.Zone >= 0 && FrontierState.Picked == null) FrontierState.Picked = FrontierPlaces.Land(was.Zone);
        }

        (Vector3 at, float distance)? Find(Pick p)
        {
            if (StrandOf(p) == null) return null;
            CameraPose all = NextStage.Opening();
            return (all.Target, all.Distance);
        }

        /// <summary>
        /// The panel asks for a card when something else is picked, or when the lands change their year: once more is known of the
        /// same arm, or in the years the lands do not reach, it is picked afresh.
        /// </summary>
        void Again()
        {
            bool now = NextState.Happened && !NextState.Running && !NextState.Open;
            int cast = FrontierState.Year < FrontierState.First ? NextState.Cast : -1;
            if (now == told && cast == toldCast) return;
            told = now;
            toldCast = cast;
            if (NextState.Picked == null || !(FrontierState.Picked is Pick p) || !(p.Data is NextBook.Strand s)) return;
            FrontierState.Picked = new Pick { Kind = p.Kind, Id = p.Id, Name = p.Name, Zone = p.Zone, Data = s, Stand = p.Stand, Reach = p.Reach };
        }

        /// <summary>
        /// On a phone the card takes the lower half: the picture goes up or down until the arm asked about stands in what is left,
        /// and back once nothing is asked. (Upright only: the card's own way of doing it steps back over the ground, and this
        /// stage stands.)
        /// </summary>
        void Frame(CameraRig rig)
        {
            NextBook.Strand want = NextStage.Upright && NextState.Picked != null ? NextState.Picked : null;
            if (want == framed || want != null && want.Group != NextState.Group || NextState.Held) return;
            framed = want;
            CameraPose pose = NextStage.Opening();
            if (want != null)
            {
                // what is asked about has the whole stage: all of it goes into the part of the screen the card leaves
                pose.Distance *= FartherUpright;
                Vector3 seen = Quaternion.Inverse(Quaternion.Euler(pose.Pitch, pose.Yaw, 0)) * (NextStage.ToWorld(new Vector3(0, NextStage.River, 0)) - pose.Target) + Vector3.forward * pose.Distance;
                float to = OverCard * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f);
                pose.Target += Vector3.up * ((seen.y - to * seen.z) / Mathf.Cos(pose.Pitch * Mathf.Deg2Rad));
            }

            rig.FlyTo(pose, 0.75f);
        }

        /// <summary>The place of a picked arm its ring stands at, a share of the way ahead.</summary>
        const float Stand = 0.72f;

        /// <summary>On a phone the stage steps back so far when a card stands under it, and its middle goes so high, of half the screen.</summary>
        const float FartherUpright = 1.30f, OverCard = 0.25f;

        const int Samples = 14;
        readonly Vector2[] seen = new Vector2[NextBook.MostStrands * Samples];
        int seenFrame = -1;
        Vector2 pointer;

        /// <summary>The place of an arm nearest the pointer, so that all of it can be pointed at.</summary>
        Vector3 Nearest(NextBook.Strand s)
        {
            float ahead = NextState.Told;
            CameraRig rig = GraphRoot.Instance.Rig;
            if (rig.Cam == null || UnityEngine.InputSystem.Mouse.current == null) return Along(s, Stand * ahead);
            if (seenFrame != Time.frameCount)
            {
                seenFrame = Time.frameCount;
                pointer = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
                foreach (NextBook.Strand k in s.Group.Strands)
                {
                    for (int i = 0; i < Samples; i++) seen[k.Index * Samples + i] = rig.Cam.WorldToScreenPoint(NextStage.ToWorld(Along(k, At(i) * ahead)));
                }
            }

            int best = 0;
            float least = float.MaxValue;
            for (int i = 0; i < Samples; i++)
            {
                float d = (seen[s.Index * Samples + i] - pointer).sqrMagnitude;
                if (d >= least) continue;
                least = d;
                best = i;
            }

            // between two of the places, where the pointer is
            int next = best > 0 && (best == Samples - 1 || (seen[s.Index * Samples + best - 1] - pointer).sqrMagnitude < (seen[s.Index * Samples + best + 1] - pointer).sqrMagnitude) ? best - 1 : best + 1;
            Vector2 a = seen[s.Index * Samples + best], b = seen[s.Index * Samples + next] - a;
            float t = Mathf.Clamp01(Vector2.Dot(pointer - a, b) / Mathf.Max(1e-3f, b.sqrMagnitude));
            return Along(s, Mathf.Lerp(At(best), At(next), t) * ahead);
        }

        static float At(int sample) => 0.10f + 0.90f * sample / (Samples - 1);

        /// <summary>Where an arm runs so many years from the curtain: where reality ran, else the middle of its cloud.</summary>
        Vector3 Along(NextBook.Strand s, float h)
        {
            NextBook.Cast c = NextState.Of(s);
            return NextState.Happened && c != null && h <= NextState.Ran * NextState.Reach + 0.01f && h <= s.Last - NextState.Turned + 0.01f ? gpu.Real(s.Index, h) : gpu.Middle(s.Index, h);
        }

        /// <summary>Where an arm ends that has a name: at the year that is told, or where what came ends before it.</summary>
        static float End(NextBook.Strand s)
        {
            int after = NextState.Happened && !NextState.Running && !NextState.Open ? NextState.Measured(s, NextState.Of(s), NextState.After) : 0;
            return after > 0 ? after : NextState.Told;
        }

        Renderer[] tufts;
        bool tuftsHidden;

        /// <summary>The clock keeps the lifelines of its popular people lit where its present ends: the middle of this stage. They wait while it is shown.</summary>
        void Tufts(bool hide)
        {
            if (hide == tuftsHidden) return;
            tuftsHidden = hide;
            if (tufts == null)
            {
                PopularCloudsLayer popular = FindAnyObjectByType<PopularCloudsLayer>();
                tufts = popular != null ? popular.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();
            }

            foreach (Renderer r in tufts)
            {
                if (r != null) r.forceRenderingOff = hide;
            }
        }

        // ------------------------------------------------------------------ a frame

        MeshRenderer[] river;
        bool waits;

        /// <summary>While another picture is shown the river, its words and its names are not there.</summary>
        bool Waits()
        {
            // plates of a passage stand in for the river and its streams; the curtain stays with them
            bool stands = Passage.HidesRiver, away = NextState.Away && !Passage.Retracting && !Passage.Carries;
            river[0].forceRenderingOff = river[2].forceRenderingOff = stands || away || NextState.Away && !Passage.Retracting;
            river[1].forceRenderingOff = NextState.Away && !Passage.Retracting && !Passage.Carries;
            bool wait = NextState.Away && !Passage.Retracting;
            if (waits == wait) return waits;
            waits = wait;
            if (!waits) namedVersion = -1;
            else
            {
                foreach (LabelSpec l in specs) l.Hidden = true;
                labels.MarkDirty();
                came = false;
                // the river comes back to its own first view: an arm asked about again is brought over its card again
                framed = null;
            }

            return waits;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (gpu == null || !NextStage.Ready) return;
            Passage.Watch();
            NextStage.Tick(rig);
            Tufts(NextStage.Shown > 0.5f);
            if (Waits()) return;
            if (NextStage.Shown <= 0.002f)
            {
                if (!came) return;
                came = false;
                NextState.Settle();
                foreach (LabelSpec l in specs) l.Hidden = true;
                labels.MarkDirty();
                return;
            }

            came = true;
            float dt = GraphTime.Delta;
            NextState.Tick(dt);
            if (lay && NextState.Chosen == NextState.Group && Mathf.Abs(NextState.Turned - Mathf.Clamp(FrontierState.Year, NextState.Group.Casts[0], NextState.LastCast)) < 0.01f)
            {
                lay = false;
                NextState.Lay();
            }

            if (home) rig.FlyTo(NextStage.Opening(), 2.2f);
            home = false;
            Again();
            NextBook.Strand hovered = FrontierPicks.Hovered?.Data as NextBook.Strand ?? Named(labels.Hovered);
            gpu.Write(Passage.Jumps ? 9 : dt, hovered);
            Frame(rig);
            streams.Write(gpu, dt);
            if (flows.enabled != streams.Any) flows.enabled = streams.Any;
            held = Mathf.MoveTowards(held, NextState.Held ? 1 : Pointed ? 0.6f : 0, dt * 4);
            curtain.SetFloat("_Held", held);
            curtain.SetVector("_High", new Vector4(0.10f * NextStage.Height, 0.90f * NextStage.Height, NextStage.Upright ? 0.8f : 1.05f, 0));
            // the strand whose roads are open has its name lit, as under the pointer
            Name(rig, hovered ?? gpu.Open);
        }

        /// <summary>The arm whose name is under the pointer.</summary>
        NextBook.Strand Named(LabelSpec over)
        {
            for (int s = 0; over != null && s < NextState.Group.Strands.Count; s++)
            {
                if (names[s] == over && !over.Hidden) return NextState.Group.Strands[s];
            }

            return null;
        }

        /// <summary>Names at the ends of the arms, the heaviest first; what left its cloud speaks up. Years along the foot.</summary>
        void Name(CameraRig rig, NextBook.Strand hovered)
        {
            NextBook.Group g = NextState.Group;
            // the names are the last to come and the first to go; beside the clock there are none
            float shown = FrontierMode.Now == Mode.Next && FrontierRoot.Here ? Mathf.Min(NextStage.Shown, NextState.Come) * (1 - NextState.Gone) : 0;
            bool moves = !gpu.Settled;
            bool changed = Under() || moves || moved || Passage.HidesNames || NextState.Version != namedVersion || rig.Version != cameraVersion || NextStage.Version != stageVersion || namedYear != NextState.Turned || namedRan != NextState.Ran * NextState.Solid ||
                           hovered != hoveredBefore || Mathf.Abs(shown - shownBefore) > 1e-3f || taggedVersion != streams.Version || tagged != streams.Named || asideBefore != NextState.Aside || footed != NextStage.Footed;
            if (!changed) return;
            moved = moves;
            overBefore = null;
            namedVersion = NextState.Version;
            cameraVersion = rig.Version;
            stageVersion = NextStage.Version;
            namedYear = NextState.Turned;
            namedRan = NextState.Ran * NextState.Solid;
            hoveredBefore = hovered;
            shownBefore = shown;
            taggedVersion = streams.Version;
            tagged = streams.Named;
            asideBefore = NextState.Aside;
            footed = NextStage.Footed;
            // names and years never lie over the lands, nor over a picture too small to be read
            bool clear = shown > 0.93f && NextStage.Alone && NextStage.Distance < Farthest * NextStage.Far, there = clear && NextState.Stop == null;
            Tags(rig.Cam, clear && tagged);
            Arms(rig, g, there, hovered);
            Years(rig.Cam, g, there);
            Title(rig.Cam, g, NextState.Stop != null ? clear && NextState.Aside >= 1 : there && NextState.Picked == null && NextState.Aside <= 0);
            // while plates fly their names fly with them; the places are worked out all the same
            if (Passage.HidesNames)
            {
                foreach (LabelSpec l in specs) l.Hidden = true;
            }

            labels.MarkDirty();
        }

        /// <summary>So many times as far away as at first the delta is about 300 pixels wide: names would only lie on each other.</summary>
        const float Farthest = 1.6f;

        /// <summary>
        /// The interface writes the name of an arm beside the pointer: here with what it does. The one at its end steps aside for it, and so do names that would lie under it.
        /// </summary>
        bool Under()
        {
            Pick over = FrontierPicks.Hovered;
            bool changed = false;
            if (!(over?.Data is NextBook.Strand s) || s == NextState.Picked || PointerInput.Pressed)
            {
                overBefore = null;
                // the one that is picked has its card: by the same name the interface knows it for that
                if (over?.Data is NextBook.Strand known) over.Name = known.Word;
                for (int i = 0; i < covered.Length; i++)
                {
                    changed |= covered[i];
                    covered[i] = false;
                }

                return changed;
            }

            if (over != overBefore)
            {
                overBefore = over;
                string does = NextWords.Does(s, out bool _);
                over.Name = does.Length > 0 ? s.Word + "  " + does : s.Word;
                labels.SetText(measure, over.Name);
            }

            float unit = UiFactory.CanvasScale;
            Vector2 at = PointerInput.Position + new Vector2(8, -13) * unit;
            Rect r = new Rect(at, new Vector2(measure.Width + 26, 34) * unit);
            for (int i = 0; i < covered.Length; i++)
            {
                bool now = i < NextState.Group.Strands.Count && (places[i].Overlaps(r) || s.Group == NextState.Group && i == s.Index);
                changed |= now != covered[i];
                covered[i] = now;
            }

            return changed;
        }

        /// <summary>What the river is, in the free sky over it, between the screen's edge and the curtain.</summary>
        void Title(Camera cam, NextBook.Group g, bool there)
        {
            title.Hidden = true;
            if (!there) return;
            int now = 2 * NextState.Version + (NextStage.Upright ? 1 : 0);
            if (now != titled) titleWords = NextWords.Title(g, NextStage.Upright);
            titled = now;
            if (titleWords.Length == 0) return;
            labels.SetText(title, titleWords);
            Size(title, 16);
            if (NextState.Stop != null)
            {
                title.Data = NextStage.ToWorld(streams.Between(NextStage.Upright ? 0.86f : 0.80f));
                // its end stays clear of the curtain
                float end = cam.WorldToScreenPoint(title.Data).x / LabelSystem.UiScale + 0.5f * title.Width;
                float cut = cam.WorldToScreenPoint(NextStage.ToWorld(new Vector3(gpu.Hangs, 0.5f * NextStage.Height, NextStage.Bed(gpu.Hangs).y))).x / LabelSystem.UiScale;
                title.PixelOffset = new Vector2(Mathf.Min(0, cut - 18 - end), 0);
                title.Hidden = false;
                return;
            }

            float unit = LabelSystem.UiScale, wide = title.Width * unit, z = NextStage.Bed(gpu.Curtain).y;
            float right = cam.WorldToScreenPoint(NextStage.ToWorld(new Vector3(gpu.Curtain, NextStage.River, z))).x - 30 * unit, left = 24 * unit;
            if (right - left < wide) return;
            float x = Mathf.Lerp(gpu.Curtain, -NextStage.HalfWidth, 0.38f), high = float.MinValue;
            Vector3 at = NextStage.ToWorld(new Vector3(x, NextStage.River, NextStage.Bed(x).y)), seen = cam.WorldToScreenPoint(at);
            if (seen.z <= 0) return;
            float middle = Mathf.Clamp(seen.x, left + 0.5f * wide, right - 0.5f * wide), per = NextStage.PixelsAtOne / seen.z;
            // over the highest place of the water under its letters
            for (int i = -2; i <= 2; i++)
            {
                float u = x + (middle - seen.x + 0.25f * i * wide) / per;
                Vector2 bed = NextStage.Bed(u);
                high = Mathf.Max(high, cam.WorldToScreenPoint(NextStage.ToWorld(new Vector3(u, NextStage.River + bed.x + gpu.River(g, u), bed.y))).y);
            }

            title.Data = at;
            title.PixelOffset = new Vector2(middle - seen.x, high - seen.y) / unit + new Vector2(0, 14 + 0.56f * title.SizePx * title.Lines);
            title.Hidden = false;
        }

        /// <summary>One of the words right of the year that is told: whose arm it names (-1: none), where on the screen it wants to stand, how high it stands, how wide it is in em.</summary>
        struct Row
        {
            public LabelSpec Label;
            public int Strand;
            public Vector2 At;
            public float Y, Wide;
        }

        /// <summary>Words at an arm as they were last put together: they stay while only the picture moves.</summary>
        struct Phrase
        {
            public long Key;
            public string Text;
            public bool Left;
            public float Wide;
        }

        /// <summary>For every arm the four ways its name can be written, and what had been foretold of it.</summary>
        readonly Phrase[] phrases = new Phrase[NextBook.MostStrands * 5];

        ref Phrase Say(NextBook.Strand k, int form, bool pointed, bool alone, bool close)
        {
            ref Phrase w = ref phrases[5 * k.Index + form];
            long key = 8L * NextState.Version + (pointed ? 4 : 0) + (alone ? 2 : 0) + (close ? 1 : 0);
            if (w.Text != null && w.Key == key) return ref w;
            w.Key = key;
            w.Text = form < 4 ? NextWords.Ends(k, form, pointed, alone, close, out w.Left) : NextWords.Foretold(k, false);
            w.Wide = Em(w.Text);
            return ref w;
        }

        static readonly Dictionary<int, string> digits = new Dictionary<int, string>();

        /// <summary>A year as it is written.</summary>
        static string Digits(int year)
        {
            if (!digits.TryGetValue(year, out string text)) digits[year] = text = year.ToString(CultureInfo.InvariantCulture);
            return text;
        }

        int headed = int.MinValue, titled = -1;
        string titleWords = "";

        /// <summary>
        /// The names, right of the year that is told, each at the height of its own arm: before reality has run what is foretold stands
        /// behind it, afterwards what came. What is asked about alone has its name where what came of it ends; then what had been foretold
        /// stands at the end of its cloud, so that the gap can be read, and the thread that runs straight on says what it means.
        /// </summary>
        void Arms(CameraRig rig, NextBook.Group g, bool there, NextBook.Strand hovered)
        {
            foreach (LabelSpec l in names) l.Hidden = true;
            for (int s = 0; s < places.Length; s++) places[s] = default;
            header.Hidden = same.Hidden = true;
            foreach (LabelSpec l in foretold) l.Hidden = true;
            ranked.Clear();
            column.Clear();
            if (!there) return;
            int cast = NextState.Cast;
            bool ran = NextState.Happened && !NextState.Running && !NextState.Open && NextState.After > 0, alone = NextState.Picked != null || NextState.Example != null;
            Camera cam = rig.Cam;
            float unit = LabelSystem.UiScale;
            for (int s = 0; s < g.Strands.Count; s++)
            {
                NextBook.Strand k = g.Strands[s];
                NextBook.Cast c = k.At[cast];
                ends[s] = new Vector3(-1e5f, -1e5f, 0);
                if (c == null) continue;
                float h = End(k);
                Vector3 at = Along(k, h);
                // past the last single grains; once those have gone out right at the arm's end
                if (!alone) at.x = Mathf.Lerp(NextStage.East, NextStage.Gate + 0.10f, NextState.Open ? 0 : NextState.Solid);
                else at.x = NextState.Example == null && !(NextState.Happened && !NextState.Open) ? NextStage.East : at.x + 0.10f;
                stands[s] = NextStage.ToWorld(at);
                heights[s] = at.y;
                ends[s] = cam.WorldToScreenPoint(stands[s]);
                ends[s].z = gpu.Thick(s, h, ran) * NextStage.PixelsAtOne / Mathf.Max(0.1f, ends[s].z);
                if (alone && !NextState.Asks(k)) continue;
                // how much it is, and how much it changes where one can say so
                int told = Mathf.Min(NextState.Told, c.Ahead);
                float moves = c.Untold(told) || NextWords.Vague(k, c, told) ? 0 : Mathf.Min(2, Mathf.Abs(c.Mid[told]));
                float weight = 0.55f * Mathf.Sqrt(c.Amount[told] / g.Most) + 0.22f * moves + 0.06f * (1 - k.Rank / (float)g.Strands.Count);
                int after = ran ? NextState.Measured(k, c, NextState.After) : 0;
                // nobody measured what became of it, or a phone leaves it out
                if (ran && !alone && (after == 0 || gpu.LeftOut(s)) && k != hovered) continue;
                if (after > 0 && c.Missed(after)) weight += 1 + 0.4f * Mathf.Min(3, Mathf.Abs(c.Real[after] - c.Mid[after])) + (gpu.Surprised(s) ? 3 : 0);
                if (k == NextState.Picked || k == gpu.Open || Passage.Named(k)) weight += 9;
                ranked.Add((s, weight));
            }

            Spread((NextStage.Upright ? MostNamesUpright : MostNames) + Passage.MoreNames);
            if (!alone) gpu.Roads(ranked); // of the lands only these have a road ahead
            // a card at the right has that part of the screen; one column, right of the last arm; what is asked about alone has its name at its end
            float right = cam.pixelWidth - (FrontierState.Picked != null && !NextStage.Upright ? CardWide * unit : 0), line = 0, step = 1.1f * Line;
            foreach ((int s, float _) in ranked) line = Mathf.Max(line, alone ? 0 : ends[s].x);
            int asked = 0;
            foreach ((int s, float _) in ranked)
            {
                NextBook.Strand k = g.Strands[s];
                LabelSpec l = names[s];
                l.Data = stands[s];
                Vector2 at = new Vector2(Mathf.Max(line, ends[s].x), ends[s].y);
                // what had been foretold of the thing a test asks about, and of what left its cloud
                Vector3 cloud = NextStage.ToWorld(gpu.Middle(s, NextState.Told) + new Vector3(0.10f, 0, 0));
                Vector2 seen = cam.WorldToScreenPoint(cloud);
                bool tells = alone && ran && (NextState.Example == null || k == NextState.Example.Strands[0] || k.At[cast].Missed(NextState.Measured(k, k.At[cast], NextState.After))), close = Mathf.Abs(seen.y - ends[s].y) < step;
                // where the screen ends before its words do they take two lines, then they grow fewer: last its name alone
                bool pointed = k == NextState.Picked || k == hovered;
                int way = 0;
                for (int form = 0; form < 4; form++)
                {
                    // its name alone only where that is really narrower
                    float width = Say(k, form, pointed, alone, tells && close).Wide;
                    if (form == 3 && width > 0.94f * phrases[5 * s + way].Wide) break;
                    way = form;
                    if (Fits(width, at.x, right, NameSize)) break;
                }

                Phrase put = phrases[5 * s + way];
                bool left = put.Left;
                // come from the Tree, a strand keeps the name of its crown beside its own
                string said = put.Text, with = Passage.With(k);
                if (with != null)
                {
                    // the crown's name first: it is the word that flew here
                    said = with + " · " + said;
                    put.Wide = Em(said);
                }

                labels.SetText(l, said);
                Size(l, NameSize);
                l.Color = left && (alone || gpu.Surprised(s)) || pointed ? Color.white : ran ? new Color(0.68f, 0.70f, 0.75f) : GraphStyle.Text;
                l.Priority = 200 + (left ? 40 : 0) + (pointed ? 80 : 0) - 0.01f * s;
                column.Add(new Row { Label = l, Strand = s, At = at, Y = at.y, Wide = put.Wide });
                if (!tells || close || asked >= MostTold) continue;
                put = Say(k, 4, false, alone, false);
                if (put.Text.Length == 0) continue;
                l = foretold[asked++];
                l.Data = cloud;
                labels.SetText(l, put.Text);
                Size(l, NameSize);
                column.Add(new Row { Label = l, Strand = -1, At = seen, Y = seen.y, Wide = put.Wide });
            }

            if (alone && ranked.Count == 1)
            {
                int s = ranked[0].strand;
                Vector3 at = gpu.Arm(s, NextState.Told, 0);
                at.x = NextState.Example == null && !ran ? NextStage.East : at.x + 0.10f;
                Vector2 seen = cam.WorldToScreenPoint(NextStage.ToWorld(at));
                float width = Em("no change");
                bool free = Fits(width, seen.x, right, YearSize);
                foreach (Row r in column) free &= Mathf.Abs(r.Y - seen.y) > 0.5f * (High(r.Label) + step);
                if (free)
                {
                    same.Data = NextStage.ToWorld(at);
                    labels.SetText(same, "no change");
                    Size(same, YearSize);
                    column.Add(new Row { Label = same, Strand = -1, At = seen, Y = seen.y, Wide = width });
                }
            }

            Column(cam, alone, right, line);
            if (alone || column.Count < 2) return;
            // over the column the year it tells of
            LabelSpec top = column[column.Count - 1].Label;
            int by = NextState.From + (ran ? NextState.After : NextState.Told);
            if (by != headed) labels.SetText(header, "by " + Digits(headed = by));
            Size(header, YearSize);
            header.Data = top.Data;
            header.PixelOffset = top.PixelOffset + new Vector2(0, (0.5f * High(top) + 2 * labels.Padding) / unit + 0.6f * YearSize * Zoom + 2);
            header.Hidden = false;
        }

        /// <summary>Whether words that begin a little right of a place end before the screen does, or before the card.</summary>
        static bool Fits(float em, float x, float right, float px) => em * px * Zoom <= (right - x) / LabelSystem.UiScale - Margin;

        /// <summary>Pixels one of the names is high, with the room round it.</summary>
        float High(LabelSpec l) => (1.15f * l.SizePx * l.Lines + 1) * LabelSystem.UiScale + 2 * labels.Padding;

        /// <summary>The words of the column move up and down until each is clear of the next, then they are placed.</summary>
        void Column(Camera cam, bool alone, float right, float line)
        {
            float unit = LabelSystem.UiScale;
            column.Sort((a, b) => a.Y.CompareTo(b.Y));
            // the highest stays under the search and leaves room for the year over it
            float ceiling = cam.pixelHeight - (NextStage.Upright ? 0 : 66 + (alone ? 0 : 1.7f * YearSize)) * unit;
            void Move(int i, float by)
            {
                Row r = column[i];
                r.Y += by;
                column[i] = r;
            }

            for (int pass = 0; pass < 40; pass++)
            {
                int last = column.Count - 1;
                if (last >= 0) Move(last, Mathf.Min(0, ceiling - 0.5f * High(column[last].Label) - column[last].Y));
                for (int i = 0; i < last; i++)
                {
                    float gap = 0.5f * (High(column[i].Label) + High(column[i + 1].Label)) - (column[i + 1].Y - column[i].Y);
                    if (gap <= 0) continue;
                    Move(i, -0.5f * gap);
                    Move(i + 1, 0.5f * gap);
                }
            }

            foreach (Row r in column)
            {
                LabelSpec l = r.Label;
                float edge = Mathf.Max(line, r.At.x), high = High(l);
                // right of its own arm and of any other that ends beside it
                for (int s = 0; alone && s < NextState.Group.Strands.Count; s++)
                {
                    if (NextState.Asks(NextState.Group.Strands[s]) && Mathf.Abs(ends[s].y - r.Y) < ends[s].z + 0.5f * high) edge = Mathf.Max(edge, ends[s].x);
                }

                float over = Mathf.Max(0, edge - right + (r.Wide * l.SizePx + Margin) * unit), x = r.Strand >= 0 ? ends[r.Strand].x : r.At.x;
                l.PixelOffset = new Vector2(12 + (edge - x - over) / unit, (r.Y - r.At.y) / unit);
                // seen from the side the lowest arms run down behind the row of rivers: no name follows them there
                l.Hidden = r.Y < (NextStage.Upright ? FootUpright : Foot) * unit;
                if (r.Strand < 0) continue;
                places[r.Strand] = new Rect(x + l.PixelOffset.x * unit, r.Y - 0.5f * high, l.Width * unit, high);
                l.Hidden |= covered[r.Strand];
            }
        }

        /// <summary>How much of the screen a card takes at its right, in pixels.</summary>
        const float CardWide = 392;

        readonly Vector3[] stands = new Vector3[NextBook.MostStrands];
        bool moved;

        /// <summary>From an arm's end to its name, and from the name to the screen's edge.</summary>
        const float Margin = 12 + 6;

        /// <summary>How wide words are, in em, the longest of their lines: what the labels reckon with is a tenth off where many are wide or narrow.</summary>
        internal static float Em(string text)
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            float wide = 0, most = 0, size = 1, bold = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<')
                {
                    int end = text.IndexOf('>', i);
                    if (end < 0) break;
                    if (string.CompareOrdinal(text, i, "<size=112%", 0, 10) == 0) size = 1.12f;
                    else if (string.CompareOrdinal(text, i, "</size", 0, 6) == 0) size = 1;
                    else if (string.CompareOrdinal(text, i, "<b>", 0, 3) == 0) bold = font != null ? 0.01f * font.boldSpacing : 0.07f;
                    else if (string.CompareOrdinal(text, i, "</b", 0, 3) == 0) bold = 0;
                    i = end;
                }
                else if (c == '\n')
                {
                    most = Mathf.Max(most, wide);
                    wide = 0;
                }
                else wide += size * (bold + (font != null && font.characterLookupTable.TryGetValue(c, out TMP_Character known) ? known.glyph.metrics.horizontalAdvance / font.faceInfo.pointSize : 0.55f));
            }

            return Mathf.Max(most, wide);
        }

        /// <summary>How high the row of rivers and the white button reach.</summary>
        const float Foot = 98, FootUpright = 150;

        /// <summary>A name this near to another, of the stage's height, says less than one where nothing is named yet.</summary>
        const float Near = 0.05f;

        /// <summary>So many of the names: the heaviest first, but all over the delta.</summary>
        void Spread(int most)
        {
            for (int n = 0; n < most && n < ranked.Count; n++)
            {
                int best = n;
                float top = float.MinValue;
                for (int i = n; i < ranked.Count; i++)
                {
                    float w = ranked[i].weight;
                    for (int k = 0; k < n; k++)
                    {
                        float d = (heights[ranked[i].strand] - heights[ranked[k].strand]) / (Near * NextStage.Height);
                        w -= 0.6f * Mathf.Exp(-d * d);
                    }

                    if (w <= top) continue;
                    top = w;
                    best = i;
                }

                (ranked[n], ranked[best]) = (ranked[best], ranked[n]);
            }

            if (ranked.Count > most) ranked.RemoveRange(most, ranked.Count - most);
        }

        internal const float NameSize = 15;
        const float YearSize = 14;

        /// <summary>On a phone the names are so much larger beside the picture.</summary>
        internal static float Zoom => NextStage.Upright ? 1.25f : 1;

        static void Size(LabelSpec l, float px)
        {
            px *= Zoom;
            if (l.SizePx == px) return;
            l.SizePx = px;
            l.Width = l.WidthEm * px;
        }

        /// <summary>Pixels from one name to the next: nearer, and one of them would have to go.</summary>
        float Line => 1.15f * NameSize * Zoom * LabelSystem.UiScale + 2 * labels.Padding + 1;

        /// <summary>The names of the small streams.</summary>
        void Tags(Camera cam, bool there)
        {
            for (int i = 0; i < tags.Length; i++)
            {
                LabelSpec l = tags[i];
                l.Hidden = !there || i >= streams.Tags.Count;
                if (l.Hidden) continue;
                NextStreams.Tag t = streams.Tags[i];
                labels.SetText(l, t.Text);
                l.Data = NextStage.ToWorld(t.At);
                l.PixelOffset = t.Off;
                l.Align = t.Side > 0 ? TextAlignmentOptions.Left : t.Side < 0 ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
                l.Color = t.Bright ? GraphStyle.Text : GraphStyle.TextDim;
                Size(l, NextState.Stop == null ? NameSize : NextStage.Upright ? 17 : 19);
                l.Priority = 300 - i;
                if (t.Side >= 0) continue;
                // where the words at the top left have its place, or the screen ends, it stands over the beginning of its stream
                float unit = LabelSystem.UiScale;
                Vector2 at = cam.WorldToScreenPoint(l.Data);
                Rect place = new Rect(at.x + (t.Off.x - l.Width) * unit, at.y - 9 * unit, l.Width * unit, 18 * unit);
                if (place.x > 12 * unit && !labels.UnderHud(place)) continue;
                l.PixelOffset = new Vector2(6, 17);
                l.Align = TextAlignmentOptions.Left;
            }

            // names of falls stand side by side at different heights: each at least a line under the one before it
            float line = Line, last = float.MaxValue;
            for (int i = 0; i < tags.Length && there && NextState.Stop == null; i++)
            {
                if (tags[i].Hidden || streams.Tags[i].Bright) continue;
                float y = cam.WorldToScreenPoint(tags[i].Data).y + tags[i].PixelOffset.y * LabelSystem.UiScale;
                if (y > last - line) tags[i].PixelOffset += new Vector2(0, (last - line - y) / LabelSystem.UiScale);
                last = Mathf.Min(y, last - line);
            }
        }

        static int Round(int year) => year % 100 == 0 ? 3 : year % 50 == 0 ? 2 : year % 20 == 0 ? 1 : 0;

        /// <summary>The years along the foot, under the marks where the light can stand: the past, the year that is told, and after it that nobody tested farther.</summary>
        void Years(Camera cam, NextBook.Group g, bool there)
        {
            scale.Hidden = beyond.Hidden = true;
            int n = 0, told = NextState.Told, end = NextState.From + told;
            float foot = NextStage.Upright ? 0.14f : 0.20f, room = 0.62f * NextStage.Distance / 11.2f, beside = NextStage.Footed ? 3.2f * room : 0.28f;
            void Put(int year, float x, bool bright, float priority)
            {
                if (n >= years.Length) return;
                LabelSpec l = years[n++];
                labels.SetText(l, Digits(year));
                Size(l, YearSize);
                l.Data = NextStage.ToWorld(new Vector3(x, foot, NextStage.Bed(x).y));
                l.Color = bright ? GraphStyle.Text : GraphStyle.TextDim;
                l.Priority = priority;
                l.Hidden = false;
            }

            // what falls from an arm, and its name, takes the place of a year; so does an arm that dips to the foot
            bool Taken(float x)
            {
                foreach (NextStreams.Tag t in streams.Tags)
                {
                    if (!t.Bright && Mathf.Abs(t.At.x - x) < 0.95f && t.At.y < 0.22f * NextStage.Height) return true;
                }

                Vector3 at = cam.WorldToScreenPoint(NextStage.ToWorld(new Vector3(x, foot, NextStage.Bed(x).y)));
                float unit = LabelSystem.UiScale, per = gpu.PerYear;
                for (int s = 0, low3 = 0; s < g.Strands.Count && low3 < 3; s++)
                {
                    if (NextState.Of(g.Strands[s]) == null) continue;
                    low3++;
                    // the place of the arm that is seen over the year: it stands nearer or further than the foot
                    float h = (x - gpu.Curtain) / per;
                    Vector3 low = default;
                    for (int i = 0; i < 3; i++)
                    {
                        low = cam.WorldToScreenPoint(NextStage.ToWorld(Along(g.Strands[s], Mathf.Clamp(h, 0, told)) - new Vector3(0, gpu.Thick(s, h, NextState.Happened), 0)));
                        h += (at.x - low.x) * Mathf.Max(0.1f, low.z) / (NextStage.PixelsAtOne * per);
                    }

                    if (low.y < at.y + 13 * unit) return true;
                }

                return false;
            }

            if (there)
            {
                // the year reality has reached
                float ran = NextState.Ran * NextState.Reach, gate = NextStage.Gate;
                bool running = NextState.Happened && !NextState.Open && ran > 0.05f * told, still = Mathf.Abs(NextState.Turned - NextState.From) < 0.05f;
                float reached = running ? gpu.X(NextState.Turned + ran) : -99;
                if (running) Put(Mathf.RoundToInt(NextState.Turned + ran), reached, true, 120);
                if (gate - reached > 0.62f)
                {
                    Put(end, gate, !running, 118);
                    if (NextState.Example == null && !NextStage.Upright)
                    {
                        labels.SetText(beyond, "too far to test");
                        Size(beyond, YearSize);
                        beyond.Data = NextStage.ToWorld(new Vector3(gate, foot, NextStage.Bed(gate).y));
                        beyond.PixelOffset = new Vector2(26, 0);
                        beyond.Hidden = Taken(NextStage.East);
                    }
                }

                // every fifth year ahead, or every tenth where they would stand too close
                int by = 5 * gpu.PerYear > 1.3f * room ? 5 : 10;
                for (int y = (NextState.From / by + 1) * by; still && y < end; y += by)
                {
                    float x = gpu.X(y);
                    if (x - gpu.Curtain > beside && gate - x > 0.62f && Mathf.Abs(x - reached) > 0.62f && !Taken(x)) Put(y, x, false, 60);
                }

                // the past is drawn together: going back, the roundest year among those that have room for their figures
                float last = gpu.Curtain - beside + room;
                for (int y = Mathf.FloorToInt(NextState.Turned / 10) * 10; y >= g.First;)
                {
                    int best = 0;
                    for (int k = y; k >= g.First; k -= 10)
                    {
                        float gap = last - gpu.X(k);
                        if (gap < room) continue;
                        if (gap > 1.9f * room && best > 0) break;
                        if (best == 0 || Round(k) > Round(best)) best = k;
                    }

                    if (best == 0 || gpu.X(best) < -1.25f * NextStage.HalfWidth) break;
                    last = gpu.X(best);
                    Put(best, last, false, 60);
                    y = best - 10;
                }

                if (gpu.Measures && NextState.Aside <= 0)
                {
                    labels.SetText(scale, gpu.MeasureWord);
                    Size(scale, YearSize);
                    // the lowest road comes down beside the middle of the measure: the word stands at its foot
                    scale.Data = NextStage.ToWorld(gpu.Measure);
                    scale.PixelOffset = new Vector2(9, 0);
                    scale.Hidden = false;
                }
            }

            for (int i = n; i < years.Length; i++) years[i].Hidden = true;
        }

        void OnDestroy()
        {
            Gpu = null;
            NextState.PickOf = null;
            NextWords.Carry(null);
            NextStage.Clear();
        }
    }
}
