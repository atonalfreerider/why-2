using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The owners: above the last ground every gold light is one of the 3,428 people with more than a billion dollars, over the
    /// high cities of their land, at the height of their fortune. Round the light of a person stand their billions, one speck
    /// each, so most are a single spark and one shines alone far above. They come forward under the Money lens; at true height,
    /// when everything else lies flat, they stand on threads as high as what they own.
    /// </summary>
    public sealed class FrontierOwnersLayer : GraphLayer
    {
        public override int Order => 60;
        public override string[] Needs => FrontierLand.Alone;

        public override IEnumerable<string> RequiredTexts => new[] { FrontierSky.Path };

        /// <summary>Billions of dollars one speck stands for (on a phone three times as many).</summary>
        const float BillionsPerSpeck = 1;

        /// <summary>How bright the owners are under each lens, in the order of <see cref="Lens"/>, and how much of their billions shows round them.</summary>
        static readonly float[] Bright = { 0.8f, 1f, 0.22f, 0.08f, 0.12f }, Dust = { 0.8f, 1f, 0.2f, 0, 0 };

        /// <summary>From here on the whole world is in sight, and names are few.</summary>
        internal const float Far = 6f;

        /// <summary>So many of the richest are known by name; of the others only who is among the famous, or the first of a land.</summary>
        const int Greatest = 40;

        FrontierLand land;
        FrontierSky sky;
        FrontierSky.Points specks, glows;
        FrontierFlows needles;
        Material speckMaterial, glowMaterial, needleMaterial, threadMaterial;
        MeshRenderer speckRenderer, glowRenderer, needleRenderer, threadRenderer;
        MeshFilter threadFilter;
        FrontierSky.Lights lights;
        FrontierSky.Name[] names, counts;

        /// <summary>What the picked light is worth when it has no name.</summary>
        FrontierSky.Name spark;

        readonly FrontierSky.Tag sparkLabel = new FrontierSky.Tag();
        Pick hovered;

        /// <summary>How bright the lights are and will be, their billions round them, the thread of a pick, and how much of today is left in the year shown.</summary>
        float shown, goal, dust, thread, grey, today = 1;

        /// <summary>
        /// The lights without a name share two picks: one goes to the light nearest the pointer, the other stands by, for the one
        /// that is picked stays where it is.
        /// </summary>
        readonly Pick[] roam = { new Pick { Kind = "owner", Tile = 0 }, new Pick { Kind = "owner", Tile = 0 } };

        readonly int[] roams = { -1, -1 };
        Vector2 pointer, pressed;

        /// <summary>The light under the pointer and the one picked (named owners first, then the swarm), and the land whose lights are picked; -1: none.</summary>
        int over = -1, chosen = -1, chosenZone = -1;

        bool elsewhere;

        public override void Prepare(GraphContext ctx)
        {
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            string text = ctx.Text(FrontierSky.Path);
            if (land == null || text == null) return;
            sky = FrontierSky.Load(text, land);
            ctx.Share(FrontierSky.SharedKey, sky);

            float per = BillionsPerSpeck * (Application.isMobilePlatform ? 3 : 1);
            specks = new FrontierSky.Points(5);
            glows = new FrontierSky.Points(6);
            needles = new FrontierFlows();
            foreach (FrontierSky.Owner o in sky.Owners)
            {
                specks.Cluster(o.Tile, o.U, o.V, o.Steps, o.Index, Mathf.Max(1, Mathf.RoundToInt(o.Billions / per)), o.Radius, Heart(o.Billions), 1);
                glows.Glow(o.Tile, o.U, o.V, o.Steps, o.Index, o.Radius);
                float tall = Mathf.Sqrt(o.Billions / sky.Owners[0].Billions);
                needles.Thread(FlowEnd.Ground(o.Tile, o.U, o.V), FlowEnd.At(o.Tile, o.U, o.V, o.Steps), FrontierLaw.State, 1.1f + 0.5f * tall, 0.3f + 1.2f * tall, segments: 1);
            }

            for (int i = 0; i < sky.SwarmCount; i++)
            {
                sky.Swarm(i, out int tile, out float u, out float v, out float steps);
                float bn = (float)(FrontierLaw.Dollars(steps) / 1e9);
                specks.Cluster(tile, u, v, steps, sky.Owners.Count + i, Mathf.Max(1, Mathf.RoundToInt(bn / per)), FrontierSky.RadiusOf(bn), Heart(bn), 1);
            }
        }

        /// <summary>How bright a person is: every owner can be seen from afar, the richest stand out.</summary>
        static float Heart(float billions) => 0.75f + 1.3f * Mathf.Clamp01(Mathf.Log10(billions) / 2.9f);

        public override void Upload(GraphContext ctx)
        {
            if (sky == null || !FrontierRoot.Ready) return;
            transform.SetParent(FrontierRoot.Transform, false);
            lights = sky.OwnerLights = new FrontierSky.Lights("FrontierOwnerLights");
            speckMaterial = FrontierSky.Material("FrontierOwners", 0, FrontierLaw.Capital, lights);
            speckMaterial.SetFloat("_Glitter", 1);
            glowMaterial = FrontierSky.Material("FrontierOwnerGlow", 1, FrontierLaw.Capital, lights);
            needleMaterial = FrontierFlows.Material("FrontierNeedles", 1, 3240);
            threadMaterial = FrontierFlows.Material("FrontierOwnerThread", 1, 3240);
            speckRenderer = AddMesh("Owners", specks.ToMesh("FrontierOwners"), speckMaterial);
            glowRenderer = AddMesh("OwnerGlow", glows.ToMesh("FrontierOwnerGlow"), glowMaterial);
            needleRenderer = AddMesh("OwnerNeedles", needles.ToMesh("FrontierNeedles"), needleMaterial);
            threadRenderer = AddMesh("OwnerThread", new Mesh { name = "FrontierOwnerThread" }, threadMaterial);
            threadFilter = threadRenderer.GetComponent<MeshFilter>();
            threadRenderer.enabled = false;
            Debug.Log($"[Why] FrontierOwnersLayer: {sky.Owners.Count} owners by name, {sky.SwarmCount} without, {specks.Count} specks of $1bn");
            specks = glows = null;
            needles = null;

            AddNames();
            foreach (FrontierSky.Owner o in sky.Owners)
            {
                FrontierSky.Owner me = o;
                FrontierSky.Spots(o.Index == 0 ? 16 : 11, o.Radius, (px, from, to) => FrontierPicks.Add(this, me.Pick, px, 0, 12, () =>
                    me.Px >= from && me.Px < to && !me.Lost && (shown > 0.25f || Both(me.Index) && FrontierSky.Known) && (me.Px > 1.4f || FrontierRoot.True > 0.5f)));
            }

            for (int i = 0; i < roam.Length; i++)
            {
                int me = i;
                FrontierPicks.Add(this, roam[i], 11, 0, 12, () => roams[me] >= 0 && shown > 0.25f && FrontierRoot.True < 0.5f);
            }

            FrontierCards.Register("owner", Card);
            FrontierSearchables.Register("owner", All);
            FrontierState.PickedChanged += Picked;
            FrontierState.LensChanged += Turned;
            FrontierShots.Setting("owner", v => FrontierState.Picked = sky.Owners.Find(o => o.Name == v.Replace('_', ' '))?.Pick);
        }

        // ---------------------------------------------------------------- names

        void AddNames()
        {
            names = new FrontierSky.Name[sky.Owners.Count];
            foreach (FrontierSky.Owner o in sky.Owners)
            {
                FrontierSky.Owner me = o;
                bool lone = o.Index == 0;
                FrontierSky.Name n = names[o.Index] = o.Label = new FrontierSky.Name(new LabelSpec
                {
                    Text = $"{o.Name} {FrontierSky.Fortune}{FrontierLaw.Money(o.Billions * 1e9, 3)}</color>", Priority = lone ? 6 : 4, Rank = o.Billions, SizePx = lone ? 14 : 12.5f,
                    Color = FrontierSky.Rich, Plate = FrontierSky.Shade, OnClick = () => FrontierSky.Click(me.Pick)
                }, o.Tile, o.U, o.V, o.Steps, o.Radius) { Who = o.Who, Zone = o.Zone };
                FrontierLabels.Add(this, n.Spec, o.Tile, o.U, o.V, o.Steps, when: () => n.Shown);
            }

            // one line explains the lights: how many people they are. It stands beside the swarm, wherever that is dark
            counts = new FrontierSky.Name[sky.Lands.Length];
            foreach (FrontierSky.LandCount l in sky.Lands)
            {
                FrontierSky.LandCount me = l;
                FrontierSky.Name n = counts[l.Order] = new FrontierSky.Name(new LabelSpec
                {
                    Text = $"{l.Count:N0} billionaires", Priority = 5, Rank = l.Count, SizePx = 13, Color = FrontierSky.Rich, Plate = FrontierSky.Shade, OnClick = () => FrontierSky.Click(me.Pick)
                }, l.Tile, l.U, l.V, l.Steps, l.Spread, FrontierSky.Around) { Zone = l.Zone };
                FrontierLabels.Add(this, n.Spec, l.Tile, l.U, l.V, l.Steps, when: () => n.Shown);
            }

            FrontierLabels.Publish(this);
        }

        FrontierSky.Owner Of(Pick p) => p?.Data as FrontierSky.Owner ?? (p?.Data is FrontierSky.Star s && s.Owner >= 0 ? sky.Owners[s.Owner] : null);

        /// <summary>Whose names stand where, after the view has changed.</summary>
        void Choose()
        {
            foreach (FrontierSky.Name n in names) n.Hide();
            foreach (FrontierSky.Name n in counts) n.Hide();
            // (where the tour shows the whole graph the map names its lands, not who owns most)
            if (!FrontierSky.Here || GraphRoot.Instance.TourActive && GraphRoot.Instance.CurrentPreset?.Id == "overview") return;
            FrontierSky.Owner picked = Of(FrontierState.Picked);
            FrontierSky.DarkPlaces dark = sky.Dark;
            if (picked != null) dark.Place(names[picked.Index], 1, true);
            if (spark != null) dark.Place(spark, 1, true);
            bool money = FrontierState.Lens == Lens.Money, real = FrontierState.TrueHeight, far = FrontierRoot.Distance > Far, alone = chosen >= 0 || elsewhere;
            if (!FrontierSky.Known) return;
            if (FrontierState.Lens == Lens.Attention && !real)
            {
                // among the famous only those say what they own who are on both ladders
                int both = far || alone ? 0 : 2;
                for (int i = 0; i < names.Length && both > 0; i++)
                {
                    // the first of all owners is the clearest answer to whether they are the same people
                    if (sky.Owners[i].Star >= 0 && dark.Place(names[i], i == 0 ? 0.5f : 0.3f)) both--;
                }

                return;
            }

            if (goal < 0.25f || !money && !real && FrontierState.Lens != Lens.People) return;
            // he who stands above all others has his name whatever shines there; at true height it stands right at the needle's head
            if (picked != sky.Owners[0]) dark.Place(names[0], real ? 3 : 1, real, 2);
            if (alone && !real) return;   // who is picked is not talked over
            if (!real)
            {
                // the count of the land one looks at says what the sight is: it has a place even where it is not quite dark;
                // it has more places to go than the name of the richest there, who therefore chooses before it
                int first = far ? 0 : sky.Lands[land.Tiles[FrontierRoot.FocusTile].Zone].Order;
                FrontierSky.Owner best = sky.Lands[land.Tiles[FrontierRoot.FocusTile].Zone].First;
                if (!far && best != null && best.Index > 0 && best.Px > 0) dark.Place(names[best.Index], 0.35f, false, 2);
                dark.Place(counts[first], 0.35f);
                for (int i = 0; i < (!far ? 5 : ScreenLayout.IsPortrait ? 3 : 4) && money && FrontierRoot.Distance > 1.4f; i++)
                {
                    if (i != first) dark.Place(counts[i], 0.1f);
                }
            }

            // where the richest find no room, one far behind them does not speak for them
            // (from afar a tall screen has room for fewer: the lands' names stand there too)
            int left = real ? far ? 4 : 12 : money ? far ? ScreenLayout.IsPortrait ? 3 : 5 : 10 : far ? 0 : 4, tries = left + 8;
            for (int i = 1; i < names.Length && left > 0 && tries > 0; i++)
            {
                FrontierSky.Owner o = sky.Owners[i];
                // the richest of every land from afar, the richest of all nearer by, and close up everyone who is known by name
                bool first = sky.Lands[o.Zone].First == o;
                if (o == picked || names[i].Shown || o.Px <= 0 || !first && (far && !real || i >= Greatest && FrontierRoot.Distance > 1.4f)) continue;
                tries--;
                if (dark.Place(names[i], 0.14f)) left--;
            }
        }

        // ---------------------------------------------------------------- what is picked

        IEnumerable<Pick> All()
        {
            foreach (FrontierSky.Owner o in sky.Owners) yield return o.Pick;
        }

        void Turned(Lens to)
        {
            sky.Dark.Stale();
            for (int i = 0; i < sky.Owners.Count; i++) Light(i);
        }

        /// <summary>The light a pick stands for, -1 without one.</summary>
        int LightOf(Pick p)
        {
            if (p == null) return -1;
            int i = Array.IndexOf(roam, p);
            if (i >= 0) return roams[i] < 0 ? -1 : sky.Owners.Count + roams[i];
            return Of(p)?.Index ?? -1;
        }

        /// <summary>Under Attention only those who are watched as well keep their gold.</summary>
        bool Both(int i) => FrontierState.Lens == Lens.Attention && i < sky.Owners.Count && sky.Owners[i].Star >= 0;

        void Light(int i)
        {
            if (i < 0) return;
            bool all = !elsewhere && chosen < 0 && chosenZone < 0;
            bool here = chosenZone >= 0 && (i < sky.Owners.Count ? sky.Owners[i].Zone : sky.SwarmZone(i - sky.Owners.Count)) == chosenZone;
            lights.Want(i, all || here || i == chosen || i == over ? 1 : 0.35f, i == chosen ? 1 : i == over ? 0.7f : all && Both(i) ? 0.55f * today : 0);
        }

        void Picked(Pick pick)
        {
            FrontierSky.Chosen(pick);
            chosen = LightOf(pick);
            chosenZone = chosen < 0 && pick?.Data is FrontierSky.LandCount l ? l.Zone : -1;
            elsewhere = pick != null && pick.Kind == "famous";
            for (int i = 0; i < sky.Owners.Count + sky.SwarmCount; i++) Light(i);
            sky.Dark.Stale();
            thread = 0;
            Tag(pick);
            if (chosen < 0) return;
            FrontierSky.Owner o = Of(pick);
            int tile = o?.Tile ?? pick.Tile;
            float u = o?.U ?? pick.U, v = o?.V ?? pick.V, steps = o?.Steps ?? pick.Steps;
            FrontierFlows f = new FrontierFlows();
            f.Thread(FlowEnd.Ground(tile, u, v), FlowEnd.At(tile, u, v, steps), FrontierLaw.State, 1.6f, 0.9f, segments: 16, pulses: 0.25f);
            if (threadFilter.sharedMesh != null) Destroy(threadFilter.sharedMesh);
            threadFilter.sharedMesh = f.ToMesh("FrontierOwnerThread");
        }

        /// <summary>Says what the picked light is worth, if it has no name.</summary>
        void Tag(Pick p)
        {
            FrontierLabels.Clear(sparkLabel);
            spark = null;
            if (p == null || Array.IndexOf(roam, p) < 0) return;
            FrontierSky.Name n = spark = new FrontierSky.Name(new LabelSpec
            {
                Text = p.Name, Priority = 6, SizePx = 13, Color = FrontierSky.Rich, Plate = FrontierSky.Shade, OnClick = () => FrontierSky.Click(p)
            }, p.Tile, p.U, p.V, p.Steps, 0.004f);
            FrontierLabels.Add(sparkLabel, n.Spec, p.Tile, p.U, p.V, p.Steps, when: () => n.Shown);
            FrontierLabels.Publish(sparkLabel);
        }

        /// <summary>Every light can be touched: the spare pick goes to the nameless one nearest the pointer.</summary>
        void Roam()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !FrontierSky.Here || shown < 0.25f || FrontierRoot.True > 0.5f) return;
            Vector2 at = mouse.position.ReadValue() / LabelSystem.UiScale;
            if (at == pointer && !sky.Dark.Fresh) return;
            pointer = at;
            int k = FrontierState.Picked == roam[0] ? 1 : 0, best = -1;
            if (sky.Dark.Covered(at, 0, FrontierSky.Name.Nobody, shown))
            {
                roams[k] = -1;
                return;
            }

            float near = 14 * 14;
            Vector2[] sparks = sky.Dark.Sparks;
            for (int i = 0; i < sparks.Length; i++)
            {
                float d = (sparks[i] - at).sqrMagnitude;
                if (d < near) (near, best) = (d, i);
            }

            if (best < 0 || best == roams[k]) return;
            roams[k] = best;
            Pick p = roam[k];
            sky.Swarm(best, out p.Tile, out p.U, out p.V, out p.Steps);
            p.Zone = sky.SwarmZone(best);
            p.Data = sky.Lands[p.Zone];
            p.Name = $"≈{FrontierLaw.Money(FrontierLaw.Dollars(p.Steps), 2)}";
        }

        /// <summary>How many own more than this height.</summary>
        int Richer(float steps)
        {
            int n = 0;
            foreach (FrontierSky.Owner o in sky.Owners) n += o.Steps > steps ? 1 : 0;
            for (int i = 0; i < sky.SwarmCount; i++)
            {
                sky.Swarm(i, out _, out _, out _, out float s);
                n += s > steps ? 1 : 0;
            }

            return n;
        }

        Card Card(Pick pick)
        {
            const string Listed = "Forbes, March 2026, by citizenship. Lights without a name follow a curve that meets their land's count and total.";
            if (Array.IndexOf(roam, pick) >= 0 && pick.Data is FrontierSky.LandCount mine)
            {
                return new Card
                {
                    Title = pick.Name, Subtitle = land.Zones[mine.Zone].name, Accent = FrontierLaw.Capital,
                    Text = $"One of {mine.Count:N0} billionaires of this land. How many there are and what they own together is known; what this one owns is fitted.", Source = Listed
                }.Row("Richer than this", $"≈{10 * Mathf.RoundToInt(Richer(pick.Steps) / 10f):N0} people alive")
                 .Button("Go there", () => FrontierSky.GoTo(pick));
            }

            if (pick.Data is FrontierSky.LandCount l)
            {
                FrontierLand.ZoneFacts z = land.Zones[l.Zone];
                double all = z.mean * z.adults;
                return new Card
                {
                    Title = $"{l.Count:N0} billionaires", Subtitle = z.name, Accent = FrontierLaw.Capital,
                    Text = "Every gold light is one person at the height of their fortune. Most own just over a billion dollars.",
                    Source = Listed
                }.Row("Together they own", FrontierLaw.Money(l.Billions * 1e9, 3), all > 0 ? (float)(l.Billions * 1e9 / all) : float.NaN, FrontierLaw.Capital)
                 .Row("The richest", l.First != null ? $"{l.First.Name}, {FrontierLaw.Money(l.First.Billions * 1e9, 3)}" : "");
            }

            if (!(pick.Data is FrontierSky.Owner o)) return null;
            FrontierSky.Star s = o.Star >= 0 ? sky.Stars[o.Star] : null;
            FrontierLand.ZoneFacts home = land.Zones[o.Zone];
            Card card = new Card
            {
                Title = o.Name, Subtitle = home.name, Accent = FrontierLaw.Capital,
                Text = $"Owns as much as ≈{FrontierLaw.Short(o.Billions * 1e9 / Math.Max(1, home.median))} typical adults of the same land together.",
                Source = "Fortune: Forbes, March 2026" + (s != null ? "; followers summed over four networks, 2025." : ".")
            };
            card.Row("Fortune", FrontierLaw.In(FrontierLaw.Gilt, FrontierLaw.Money(o.Billions * 1e9, 3)), color: FrontierLaw.Capital).Row("From", o.From);
            if (!string.IsNullOrEmpty(o.Seat)) card.Row("Stands over", o.Seat);
            card.Row("Followers", s != null ? FrontierLaw.Short(s.Millions * 1e6, 3) : "not among the most followed", color: FrontierLaw.Watched(s != null ? s.Millions * 1e6 : 0, true));
            if (s != null) card.Row("Watched by", $"one person in ≈{FrontierLaw.Short(FrontierSky.Everyone / (s.Millions * 1e6))}", color: FrontierLaw.Watched(s.Millions * 1e6, true));
            return card.Button("Go there", () => FrontierSky.GoTo(pick));
        }

        /// <summary>Tells a click on a light, the owners' or the famous', by the rule of the pointer: let go where it was pressed, and no name in front.</summary>
        void Touch(LabelSystem labels)
        {
            FrontierSky.Follow();
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            if (mouse.leftButton.wasPressedThisFrame) pressed = mouse.position.ReadValue();
            if (!mouse.leftButton.wasReleasedThisFrame || !FrontierSky.Is(hovered)) return;
            if (labels.Hovered?.OnClick != null || (mouse.position.ReadValue() - pressed).magnitude > 6 * LabelSystem.UiScale) return;
            FrontierSky.Clicked(hovered);
        }

        // ---------------------------------------------------------------- every frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (speckMaterial == null) return;
            if (FrontierRoot.Presence <= 0)
            {
                speckRenderer.enabled = glowRenderer.enabled = needleRenderer.enabled = threadRenderer.enabled = false;
                return;
            }

            float real = FrontierRoot.True, step = 1.6f * GraphTime.Delta;
            // the people of another year are not known: these lights belong to today
            if (today != FrontierSky.Today)
            {
                today = FrontierSky.Today;
                for (int i = 0; i < sky.Owners.Count; i++) Light(i);
            }

            // gold is for what the question asks about: under power, attention and the future who owns most fades to grey, but for those who are watched as well
            grey = Mathf.MoveTowards(grey, FrontierState.Lens is Lens.People or Lens.Money ? 0 : 1 - real, step);
            float want = Mathf.Lerp(Bright[(int)FrontierState.Lens], 1, real) * today * FrontierSky.Near;
            if (goal != want) sky.Dark.Stale();
            goal = want;
            shown = Mathf.MoveTowards(shown, goal, step);
            dust = Mathf.MoveTowards(dust, Mathf.Lerp(Dust[(int)FrontierState.Lens], 1, real), step);
            // names look for a dark place in the light that is coming, so that they need not move when it has come
            sky.OwnerLight = goal;
            Roam();
            hovered = FrontierPicks.Hovered;
            Touch(ctx.Labels);
            int under = LightOf(hovered);
            if (under != over)
            {
                (under, over) = (over, under);
                Light(under);
                Light(over);
            }

            if (sky.Dark.Fresh) Choose();
            bool on = shown > 0.004f;
            speckRenderer.enabled = on;
            threadRenderer.enabled = chosen >= 0;
            glowRenderer.enabled = on && (dust > 0.01f || threadRenderer.enabled || FrontierState.Lens == Lens.Attention);
            needleRenderer.enabled = on && real > 0.01f;
            thread = Mathf.MoveTowards(thread, 1, 2.5f * GraphTime.Delta);
            if (!on) return;
            lights.Ease();
            speckMaterial.SetFloat(FrontierSky.AlphaId, shown);
            glowMaterial.SetFloat(FrontierSky.AlphaId, shown);
            speckMaterial.SetFloat(FrontierSky.DustId, dust);
            glowMaterial.SetFloat(FrontierSky.DustId, dust);
            speckMaterial.SetFloat(FrontierSky.GreyId, grey);
            glowMaterial.SetFloat(FrontierSky.GreyId, grey);
            FrontierFlows.SetAlpha(needleMaterial, shown * real);
            FrontierFlows.SetAlpha(threadMaterial, thread * (1 - real));
        }

        void OnDestroy()
        {
            FrontierState.PickedChanged -= Picked;
            FrontierState.LensChanged -= Turned;
            lights?.Dispose();
        }
    }

    /// <summary>
    /// What hangs in the air over the lands, as Tools/frontier/build_sky.py wrote it: the owners, the famous, and how many are
    /// watched by how many. Both ladders share one size: a speck is a billion dollars or a million followers.
    /// </summary>
    public sealed class FrontierSky
    {
        public const string SharedKey = "frontier.sky", Path = "Data/frontier/sky";

        /// <summary>World units: the radius of a light of one speck; its area grows with their number (build_sky.py).</summary>
        public const float SpeckRadius = 0.0023f;

        /// <summary>Places for a name that belongs to no single light, in px from a swarm or a point: in rings round it, to the right first.</summary>
        public static readonly Vector2[] Around = Rings(26, 24, 5);

        /// <summary>A whole field of places, for a sentence that needs no more than a dark spot near by.</summary>
        public static readonly Vector2[] Wide = Field(new Vector2(45, 25), 16, 10);

        /// <summary>Places for a sentence round its point of the open sea.</summary>
        public static readonly Vector2[] Open = Field(new Vector2(24, 18), 9, 6);

        /// <summary>Places for the word that names a group: with its middle under or over the group's, or a little to a side of that.</summary>
        public static readonly Vector2[] Under = Stack(12);

        /// <summary>Behind the names of the air, the colour of the night over the sea: whatever shines there steps back, the brighter the more (<see cref="DarkPlaces.Place"/>).</summary>
        public static readonly Color Shade = Color.Lerp(GraphStyle.Background, FrontierLaw.People, 0.035f).WithAlpha(0.55f);

        /// <summary>The inks of the names, none of them gold, which is for the wealth itself: an owner, what a group is famous for, and what is said beside the names.</summary>
        public static readonly Color Rich = GraphStyle.Text, Group = Color.Lerp(FrontierLaw.People, FrontierLaw.Attention, 0.45f), Aside = Color.Lerp(FrontierLaw.State, FrontierLaw.Attention, 0.3f);

        /// <summary>The number after a name, quieter than the name: what an owner owns, how many watch a star.</summary>
        public static readonly string Fortune = Ink(Color.Lerp(FrontierLaw.State, FrontierLaw.Attention, 0.15f)), Watchers = Fortune;

        static string Ink(Color c) => $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>";

        /// <summary>People alive, 2026 (UN World Population Prospects): what followers are held against.</summary>
        public const double Everyone = 8.3e9;

        public sealed class Owner
        {
            [JsonProperty("n")] public string Name;
            [JsonProperty("zone")] public string Land;
            [JsonProperty("bn")] public float Billions;
            [JsonProperty("from")] public string From;
            [JsonProperty("seat")] public string Seat;
            [JsonProperty("t")] public int Tile;
            [JsonProperty("u")] public float U;
            [JsonProperty("v")] public float V;

            /// <summary>The same person among the famous, or -1.</summary>
            [JsonProperty("star")] public int Star;

            [JsonIgnore] public int Index, Zone;

            /// <summary>Its height, its radius in world units and, as last seen, in px (0: out of sight).</summary>
            [JsonIgnore] public float Steps, Radius, Px;

            /// <summary>Of a person with two lights the height of the higher and the radius of the wider one.</summary>
            [JsonIgnore] public float Top, Wide;

            /// <summary>As last seen: within a much greater light, where only that one can be made out and pointed at.</summary>
            [JsonIgnore] public bool Lost;

            /// <summary>The person: the same number as the star's for who has both lights.</summary>
            [JsonIgnore] public int Who => Star >= 0 ? Star : -1 - Index;

            [JsonIgnore] public Name Label;
            [JsonIgnore] public Pick Pick;
        }

        public sealed class Star
        {
            [JsonProperty("n")] public string Name;
            [JsonProperty("z")] public string Land;
            [JsonProperty("zp")] public float LandSure;
            [JsonProperty("f")] public int Field;
            [JsonProperty("fp")] public float FieldSure;
            [JsonProperty("m")] public float Millions;
            [JsonProperty("b")] public int Born;
            [JsonProperty("e")] public int BornAssumed;
            [JsonProperty("g")] public int Group;
            [JsonProperty("t")] public int Tile;
            [JsonProperty("u")] public float U;
            [JsonProperty("v")] public float V;

            /// <summary>Where its name stands in the world's view: 0 right, 1 left, 2 above, 3 below; -1 without one there.</summary>
            [JsonProperty("s")] public int Side;

            /// <summary>The same person among the owners, or -1.</summary>
            [JsonProperty("o")] public int Owner;

            [JsonIgnore] public int Index, Zone;
            [JsonIgnore] public float Steps, Radius, Px, Top, Wide;
            [JsonIgnore] public bool Lost;
            [JsonIgnore] public Name Label;
            [JsonIgnore] public Pick Pick;

            /// <summary>Who follows them back, the most followed first.</summary>
            [JsonIgnore] public readonly List<int> Friends = new List<int>();
        }

        public sealed class LandCount
        {
            [JsonProperty("zone")] public string Land;
            [JsonProperty("count")] public int Count;
            [JsonProperty("bn")] public float Billions;

            /// <summary>Its place among the lands by their number of owners, 0 first.</summary>
            [JsonIgnore] public int Order;

            [JsonIgnore] public int Zone;
            [JsonIgnore] public Owner First;

            /// <summary>Where its count stands (<see cref="Settle"/>), and how far the lights there spread to the sides (world units).</summary>
            [JsonIgnore] public int Tile;

            [JsonIgnore] public float U, V, Steps, Spread;
            [JsonIgnore] public Pick Pick;
        }

        /// <summary>The stars of one field over one part of a land, which stand together: a loose constellation.</summary>
        public sealed class Constellation
        {
            public int Field;

            /// <summary>How far it spreads to the sides (world units).</summary>
            public float Spread;

            /// <summary>Its middle, to go to.</summary>
            public Pick Pick;
        }

        sealed class File
        {
            public List<string> fields;
            public List<LandCount> lands;
            public List<Owner> owners;
            public int[] swarm, ties;
            public List<Star> stars;
            public double[] ladder;
        }

        File file;
        int[] tileZone;

        /// <summary>Where the names of the air find room.</summary>
        public DarkPlaces Dark { get; private set; }

        /// <summary>How bright the stars, the owners and the lands are, or will be once they have eased there.</summary>
        public float StarLight, OwnerLight, LandLight = 1;

        /// <summary>Which of them stand out and which step back.</summary>
        public Lights StarLights, OwnerLights;

        /// <summary>Places of the lands: tile, u, v, steps, and how brightly people shine there, as the names see it, on the hills and on the plain of true height.</summary>
        readonly List<(Vector4 at, float light, float flat)> ground = new List<(Vector4, float, float)>();

        /// <summary>How many are among the owners and among the famous.</summary>
        public int Both { get; private set; }

        /// <summary>The richest first; those without a name are <see cref="Swarm"/>.</summary>
        public List<Owner> Owners => file.owners;

        /// <summary>The most followed first.</summary>
        public List<Star> Stars => file.stars;

        /// <summary>By zone index.</summary>
        public LandCount[] Lands { get; private set; }

        public IReadOnlyList<string> Fields => file.fields;

        public readonly List<Constellation> Constellations = new List<Constellation>();

        /// <summary>Accounts with a thousand, ten thousand ... ten million followers.</summary>
        public double[] Ladder => file.ladder;

        public int SwarmCount => file.swarm.Length / 4;

        public void Swarm(int i, out int tile, out float u, out float v, out float steps)
        {
            tile = file.swarm[4 * i];
            u = file.swarm[4 * i + 1] / 2000f;
            v = file.swarm[4 * i + 2] / 2000f;
            steps = file.swarm[4 * i + 3] / 2000f;
        }

        public int SwarmZone(int i) => tileZone[file.swarm[4 * i]];

        public static float RadiusOf(float specks) => SpeckRadius * Mathf.Sqrt(specks);

        /// <summary>
        /// A light answers the pointer as far as it is drawn. A spot has one size, so a light gets a spot for each size it may have
        /// on the screen: <paramref name="add"/> is told how far that one reaches and from which to which radius of the light it is there, in px.
        /// </summary>
        public static void Spots(float least, float radius, Action<float, float, float> add)
        {
            const float closest = 1300 / 0.9f;   // px a world unit has about as near as a light is looked at
            add(least, 0, least < radius * closest ? least : float.PositiveInfinity);
            for (float from = least; from < radius * closest; from *= 1.6f)
                add(1.35f * from, from, 1.6f * from < radius * closest ? 1.6f * from : float.PositiveInfinity);
        }

        /// <summary>1 while the land shows today's people, fading a few years away from it: nobody knows who is rich or famous then.</summary>
        public static float Today => In(FrontierRoot.Year);

        static float In(float year) => 1 - 0.94f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2, 8, Mathf.Abs(year - FrontierState.Today)));

        /// <summary>
        /// The camera looks at the lands. From the clock they are a door in the distance: the lights there are faint, and nobody
        /// is named.
        /// </summary>
        public static bool Here => Over(FrontierRoot.Focus) && FrontierRoot.Distance * Mathf.Clamp(ScreenLayout.Aspect * 9f / 16f, 0.25f, 1) < 22;

        /// <summary>A place of the lands or of the sea round them.</summary>
        static bool Over(Vector3 at) => Mathf.Abs(at.x - 0.4f) < 9 && Mathf.Abs(at.z - 0.1f) < 6;

        public static float Near => Here ? 1 : 0.3f;

        /// <summary>Whether these are the people of the year shown: names and numbers are only said then.</summary>
        public static bool Known => Today > 0.99f;

        /// <summary>The same of a year one could go to.</summary>
        public static bool KnownIn(float year) => In(year) > 0.99f;

        public static FrontierSky Load(string json, FrontierLand land)
        {
            Bodies.Clear();
            FrontierSky sky = new FrontierSky { file = JsonConvert.DeserializeObject<File>(json), tileZone = new int[land.Tiles.Count] };
            sky.Dark = new DarkPlaces(sky);
            for (int i = 0; i < land.Tiles.Count; i++) sky.tileZone[i] = land.Tiles[i].Zone;
            sky.Owners.Sort((a, b) => b.Billions.CompareTo(a.Billions));
            sky.Lands = new LandCount[land.Zones.Count];
            sky.file.lands.Sort((a, b) => b.Count.CompareTo(a.Count));
            for (int i = 0; i < sky.file.lands.Count; i++)
            {
                LandCount l = sky.file.lands[i];
                l.Order = i;
                l.Zone = land.ZoneOf(l.Land);
                sky.Lands[l.Zone] = l;
                sky.Settle(l);
                l.Pick = new Pick { Kind = "owner", Id = "owners-of-" + l.Zone, Name = $"{l.Count:N0} billionaires", Zone = l.Zone, Tile = l.Tile, U = l.U, V = l.V, Steps = l.Steps, Data = l };
            }

            for (int i = 0; i < sky.Owners.Count; i++)
            {
                Owner o = sky.Owners[i];
                o.Index = i;
                o.Zone = land.ZoneOf(o.Land);
                o.Steps = FrontierLaw.Money(o.Billions * 1e9);
                o.Radius = RadiusOf(o.Billions);
                (o.Top, o.Wide) = (o.Steps, o.Radius);
                o.Pick = new Pick { Kind = "owner", Id = IdOf(o.Name), Name = o.Name, Zone = o.Zone, Tile = o.Tile, U = o.U, V = o.V, Steps = o.Steps, Data = o };
                sky.Lands[o.Zone].First ??= o;
                if (o.Star < 0) continue;
                sky.Stars[o.Star].Owner = i;
                sky.Both++;
            }

            for (int i = 0; i < sky.Stars.Count; i++)
            {
                Star s = sky.Stars[i];
                s.Index = i;
                s.Zone = land.ZoneOf(s.Land);
                s.Steps = FrontierLaw.Followers(s.Millions * 1e6);
                s.Radius = RadiusOf(s.Millions);
                (s.Top, s.Wide) = (s.Steps, s.Radius);
                s.Pick = new Pick { Kind = "famous", Id = IdOf(s.Name), Name = s.Name, Zone = s.Zone, Tile = s.Tile, U = s.U, V = s.V, Steps = s.Steps, Data = s };
                if (s.Owner < 0) continue;
                Owner o = sky.Owners[s.Owner];
                (s.Top, s.Wide) = (o.Top, o.Wide) = (Mathf.Max(s.Steps, o.Steps), Mathf.Max(s.Radius, o.Radius));
            }

            int[] ties = sky.file.ties;
            for (int i = 0; i + 1 < ties.Length; i += 2)
            {
                sky.Stars[ties[i]].Friends.Add(ties[i + 1]);
                sky.Stars[ties[i + 1]].Friends.Add(ties[i]);
            }

            foreach (Star s in sky.Stars) s.Friends.Sort();
            foreach (FrontierLand.Tile t in land.Tiles)
            {
                sky.LookAt(land, t);
                for (int f = 0; f < sky.Fields.Count; f++) sky.Gather(t.Index, f);
            }

            return sky;
        }

        /// <summary>
        /// Large things that other layers hang in the same air, and how much of each shows now (0 to 1): a name that stands on one
        /// would be read as its name. As long as their layer adds none, all companies are taken to be there under People and Money.
        /// </summary>
        public static readonly Dictionary<Pick, Func<float>> Bodies = new Dictionary<Pick, Func<float>>();

        /// <summary>Whether a pick is one of the lights of the air.</summary>
        public static bool Is(Pick p) => p != null && p.Tile >= 0 && (p.Kind == "owner" || p.Kind == "famous");

        /// <summary>Whether a light's name stands beside it: the pointer need not say it again.</summary>
        public static bool Named(Pick p) => (p?.Data is Star s ? s.Label : p?.Data is Owner o ? o.Label : null)?.Shown ?? false;

        /// <summary>The stars of a field over a tile are a constellation when they are a handful and stand together.</summary>
        void Gather(int tile, int field)
        {
            const int Least = 5;
            const float Loose = 0.3f;
            int n = 0;
            Vector3 middle = Vector3.zero;
            Vector2 square = Vector2.zero;
            foreach (Star s in Stars)
            {
                if (s.Tile != tile || s.Field != field) continue;
                n++;
                middle += new Vector3(s.U, s.V, s.Steps);
                square += new Vector2(s.U * s.U, s.V * s.V);
            }

            if (n < Least) return;
            middle /= n;
            float wide = Mathf.Sqrt(Mathf.Max(0, square.x / n - middle.x * middle.x)), deep = Mathf.Sqrt(Mathf.Max(0, square.y / n - middle.y * middle.y));
            if (Mathf.Max(wide, deep) > Loose) return;
            Constellation c = new Constellation { Field = field, Spread = 1.6f * wide };
            c.Pick = new Pick { Kind = "field", Name = Fields[field], Zone = tileZone[tile], Tile = tile, U = middle.x, V = middle.y, Steps = middle.z, Data = c };
            Constellations.Add(c);
        }

        /// <summary>Who it is in every mode: the name in small letters, joined by hyphens ("mark-zuckerberg"), as the owners of the chain are called.</summary>
        static string IdOf(string name) => name.ToLowerInvariant().Replace(' ', '-').Replace(".", "");

        /// <summary>The count of a land stands in the middle of its lights, or, where the middle of a few far apart is empty, where most of them are together.</summary>
        void Settle(LandCount l)
        {
            const float Together = 0.25f;
            int[] on = new int[tileZone.Length];
            for (int i = 0; i < SwarmCount; i++)
            {
                int tile = file.swarm[4 * i];
                if (tileZone[tile] == l.Zone && ++on[tile] > on[l.Tile]) l.Tile = tile;
            }

            int all = Middle(l.Tile, Vector2.zero, float.PositiveInfinity, out Vector3 m, out l.Spread), most = 0;
            if (Middle(l.Tile, m, Together, out _, out _) < 0.06f * all)
            {
                Vector2 densest = m;
                for (int i = 0; i < SwarmCount; i++)
                {
                    Swarm(i, out int tile, out float u, out float v, out _);
                    int near = tile == l.Tile ? Middle(tile, new Vector2(u, v), Together, out _, out _) : 0;
                    if (near > most) (most, densest) = (near, new Vector2(u, v));
                }

                Middle(l.Tile, densest, Together, out m, out l.Spread);
            }

            (l.U, l.V, l.Steps) = (m.x, m.y, m.z);
        }

        /// <summary>The lights without a name round a place of a tile: how many they are, their middle (u, v, steps) and how far they spread to the sides.</summary>
        int Middle(int tile, Vector2 at, float radius, out Vector3 middle, out float spread)
        {
            int n = 0;
            float square = 0;
            middle = Vector3.zero;
            for (int i = 0; i < SwarmCount; i++)
            {
                Swarm(i, out int t, out float u, out float v, out float steps);
                if (t != tile || (new Vector2(u, v) - at).sqrMagnitude > radius * radius) continue;
                n++;
                square += u * u;
                middle += new Vector3(u, v, steps);
            }

            middle /= Mathf.Max(1, n);
            spread = 1.6f * Mathf.Sqrt(Mathf.Max(0, square / Mathf.Max(1, n) - middle.x * middle.x));
            return n;
        }

        /// <summary>Notes how bright a tile's land is: of every cell the highest place, for a narrow peak shines too.</summary>
        void LookAt(FrontierLand land, FrontierLand.Tile t)
        {
            int n = land.Size, cells = Mathf.Max(1, Mathf.RoundToInt(2 * t.half / DarkPlaces.Grid)), first = t.Index * n * n;
            for (int cell = 0; cell < cells * cells; cell++)
            {
                int row = cell / cells, column = cell % cells, top = -1;
                for (int y = row * n / cells; y < (row + 1) * n / cells; y++)
                {
                    for (int x = column * n / cells; x < (column + 1) * n / cells; x++)
                    {
                        int k = y * n + x;
                        if (land.Field[first + k].y > 0 && (top < 0 || land.Field[first + k].x > land.Field[first + top].x)) top = k;
                    }
                }

                if (top < 0) continue;
                float u = (2 * (top % n + 0.5f) / n - 1) * t.half, v = (2 * (top / n + 0.5f) / n - 1) * t.half, high = land.Steps(t.Zone, land.Field[first + top].x);
                float gold = Mathf.InverseLerp(2.5f, 3.1f, high), flat = 0.2f + 0.15f * gold;
                do
                {
                    // gold from the third step up, a million dollars, all the way down from the tip; at true height the tip is all there is
                    ground.Add((new Vector4(t.Index, u, v, high), Mathf.Lerp(0.05f, 0.6f, gold), flat));
                    (high, flat) = (high - 0.5f, 0);
                } while (high > 2.9f);
            }
        }

        static Vector2[] Rings(float first, float step, int rings)
        {
            float[] turns = { 0, 24, -24, 50, -50, 90, 180, 150, -150 };
            Vector2[] places = new Vector2[rings * turns.Length];
            for (int i = 0; i < places.Length; i++)
            {
                float a = turns[i % turns.Length] * Mathf.Deg2Rad;
                places[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (first + step * (i / turns.Length));
            }

            return places;
        }

        static Vector2[] Stack(int rows)
        {
            Vector2[] places = new Vector2[6 * rows];
            for (int i = 0; i < places.Length; i++) places[i] = new Vector2(30 * ((i % 3 + 1) % 3 - 1), (i / 3 % 2 == 0 ? -1 : 1) * (22 + 13 * (i / 6)));
            return places;
        }

        static Vector2[] Field(Vector2 step, int across, int down)
        {
            List<Vector2> places = new List<Vector2>();
            for (int y = -down; y <= down; y++)
            {
                for (int x = across; x >= -across; x--) places.Add(new Vector2(x, y) * step);
            }

            return places.ToArray();
        }

        // ---------------------------------------------------------------- drawing

        /// <summary>Goes to a light, or to a swarm of them.</summary>
        public static void GoTo(Pick p)
        {
            switch (p.Data)
            {
                // a light comes to a fifth of the picture's height; of a person with two lights the higher one is looked at
                case Owner o: Frame(p, o.Top, 12 * o.Wide); break;
                case Star s: Frame(p, s.Top, 12 * s.Wide); break;
                // of a land's owners, and of a constellation, one sees them all
                case LandCount l when l.Pick == p: Frame(p, p.Steps, 2.4f * l.Spread, 0.12f); break;
                case Constellation c: Frame(p, p.Steps, 2.4f * c.Spread, 0.12f); break;
                default: Frame(p, p.Steps, 0); break;
            }
        }

        /// <summary>
        /// Flies as near to a light as it can while the ground it stands over stays in the picture, and never nearer than
        /// <paramref name="room"/>. Close up the camera's aim comes down to the ground (CameraRig.Settle), so it aims at the ground
        /// behind the light: the light stands in the upper half, <paramref name="high"/> over the middle, the foot of its thread in
        /// the lower. Both are tangents: 0.41 is the edge of the picture.
        /// </summary>
        static void Frame(Pick p, float top, float room, float high = 0.24f)
        {
            // at true height almost all is flat: from low down and further off the few needles stand against the dark
            bool real = FrontierRoot.True > 0.5f;
            if (real) (room, high) = (0, 0.09f);
            float pitch = real ? 7 : 30, sin = Mathf.Sin(pitch * Mathf.Deg2Rad), cos = Mathf.Cos(pitch * Mathf.Deg2Rad), near = float.PositiveInfinity, distance = 2;
            FrontierLand land = FrontierRoot.Land;
            FrontierRoot.Pretend(p.Tile, distance);
            Vector2 at = land.Scaled(p.Tile, p.U, p.V);
            Vector3 foot = land.Point(p.Tile, at), light = land.PointAt(p.Tile, at, top), aim = foot;
            Vector3 ahead = FrontierRoot.Transform.InverseTransformDirection(Quaternion.Euler(0, GraphRoot.Instance.Rig.Pose.Yaw, 0) * Vector3.forward);
            const float Low = 0.24f;
            for (; high > 0.02f && float.IsInfinity(near); high *= 0.8f)
            {
                for (int i = 0; i <= (real ? 0 : 150); i++)
                {
                    float behind = 0.02f * i, d = 2, k = 1;
                    Vector3 to = foot + ahead * behind;
                    if (i > 0 && !Over(to)) break;
                    to.y = land.GroundAt(new Vector2(to.x, to.z));
                    for (int n = 0; n < 10; n++)
                    {
                        k = FrontierRoot.LiftAt(d) / land.Lift;
                        d = Mathf.Clamp((k * (light.y - to.y) * (cos + high * sin) - behind * (sin - high * cos)) / high, real ? 1.2f : 0.25f, 6);
                    }

                    float depth = d - behind * cos - k * (light.y - to.y) * sin, down = k * (foot.y - to.y);
                    if (depth < room || depth >= near || behind * sin - down * cos > Low * (d - behind * cos - down * sin)) continue;
                    (near, distance, aim) = (depth, d, new Vector3(to.x, to.y * k, to.z));
                }
            }

            FrontierState.FlyTo(FrontierRoot.ToWorld(aim), distance, 1.8f, pitch);
            FrontierRoot.Restore();
        }

        static bool stoops;
        static CameraPose above;

        /// <summary>
        /// The viewer asked for true heights: once everything has sunk, the camera comes down, for from above the few needles that are
        /// left are hardly seen. Asked for the steps of ten again, a camera that is still down there goes back to where it was.
        /// </summary>
        public static void Stoop(bool down)
        {
            CameraRig rig = GraphRoot.Instance.Rig;
            bool low = rig.Pose.Pitch < 15;
            stoops = down && !low;
            if (stoops) above = rig.Pose;
            if (down) return;
            if (low && above.Distance > 0) FrontierRoot.Return(rig, above, 1.8f);
            above = default;
        }

        /// <summary>The richest of the land one looks at, or of all when one sees them all.</summary>
        static Owner Highest()
        {
            FrontierSky sky = GraphRoot.Instance.Context.Shared<FrontierSky>(SharedKey);
            LandCount here = sky.Lands[FrontierRoot.Land.Tiles[FrontierRoot.FocusTile].Zone];
            return FrontierRoot.Distance < 4 && here?.First != null ? here.First : sky.Owners[0];
        }

        static Pick clicked, sent;
        static float clickedAt;
        static bool twice;

        /// <summary>A click on a name: the same as one on its light.</summary>
        public static void Click(Pick p)
        {
            FrontierState.Picked = p;
            Clicked(p);
        }

        /// <summary>A light was clicked: the first click picks it, a second one goes there.</summary>
        public static void Clicked(Pick p)
        {
            twice = p == clicked && Time.unscaledTime - clickedAt < 0.4f;
            (clicked, clickedAt) = (p, Time.unscaledTime);
        }

        /// <summary>Something was picked: should the camera set off with it, as from the search box, it is on its way to a light.</summary>
        public static void Chosen(Pick p) => sent = Is(p) && Here && !GraphRoot.Instance.Rig.Flying ? p : null;

        /// <summary>
        /// Goes to a light that was clicked twice, or searched for, a frame later. The pointer and the search box send the camera
        /// there too, but straight at the light, and close up that leaves it above the picture (<see cref="Frame"/>): this flight
        /// takes the place of that one.
        /// </summary>
        public static void Follow()
        {
            if (stoops && FrontierRoot.True > 0.97f)
            {
                stoops = false;
                CameraRig rig = GraphRoot.Instance.Rig;
                Owner first = Highest();
                CameraPose p = rig.Pose;
                bool stayed = !rig.Flying && Mathf.Abs(Mathf.DeltaAngle(p.Yaw, above.Yaw)) < 1 && Mathf.Abs(p.Pitch - above.Pitch) < 1 && Mathf.Abs(p.Distance / above.Distance - 1) < 0.03f;
                if (first != null && Here && stayed) GoTo(first.Pick);
            }

            if (twice) GoTo(clicked);
            else if (sent != null && GraphRoot.Instance.Rig.Flying) GoTo(sent);
            (twice, sent) = (false, null);
        }

        public static readonly int AlphaId = Shader.PropertyToID("_Alpha"), DustId = Shader.PropertyToID("_Dust"), GreyId = Shader.PropertyToID("_Grey");

        /// <summary>A material of FrStars.shader: 0 specks, 1 glows, 2 mist.</summary>
        public static Material Material(string name, int kind, Color color, Lights lights, bool followers = false)
        {
            Material m = new Material(Shader.Find("Why/FrStars")) { name = name, renderQueue = kind == 1 ? 3244 : 3246 };
            m.SetFloat("_Kind", kind);
            m.SetColor("_Color", color);
            m.SetVector("_Apart", new Vector4(SpeckRadius * Mathf.Sqrt(Mathf.PI), 4, 0, 0));
            m.SetFloat("_Follow", followers ? 1 : 0);
            if (lights != null) m.SetTexture("_Light", lights.Texture);
            return m;
        }

        /// <summary>
        /// Points of the air, three corners each: filled on a worker thread, made a mesh on the main one. Placed on the GPU, so
        /// they follow the lands through the years and zooms.
        /// </summary>
        public sealed class Points
        {
            readonly List<Vector4> at = new List<Vector4>(), how = new List<Vector4>(), place = new List<Vector4>();
            uint seed;

            public Points(uint seed) => this.seed = seed * 7919u + 13u;

            public int Count => at.Count / 3;

            public float Chance()
            {
                seed = seed * 1664525u + 1013904223u;
                return (seed >> 8) * (1f / 16777216f);
            }

            /// <summary>Laps a second round the heart; a speck glitters three times a lap.</summary>
            float Laps(float fast) => FlowClock.SeamlessRate((0.010f + 0.022f * Chance()) * fast);

            /// <summary>
            /// A light of so many specks: the first is its heart, the person; the others are thick round it, each going round it
            /// in a plane of its own. <paramref name="least"/> is how bright a speck stays where they run together.
            /// </summary>
            public void Cluster(int tile, float u, float v, float steps, int number, int specks, float radius, float heart, float least)
            {
                Vector4 a = new Vector4(tile, u, v, steps);
                Add(a, new Vector4(0, number, Chance(), Laps(1)), new Vector4(0, 0, 0, heart));
                for (int i = 1; i < specks; i++)
                {
                    float h = 2 * Chance() - 1, turn = 2 * Mathf.PI * Chance(), flat = Mathf.Sqrt(1 - h * h);
                    float r = radius * (0.12f + Mathf.Pow((i + Chance()) / specks, 0.62f) * (1 + 0.35f * Mathf.Pow(Chance(), 6)));
                    Add(a, new Vector4(0, number, Chance(), Laps(1.6f - r / Mathf.Max(radius, r))), new Vector4(r * flat * Mathf.Cos(turn), r * h, r * flat * Mathf.Sin(turn), least));
                }
            }

            public void Glow(int tile, float u, float v, float steps, int number, float radius) =>
                Add(new Vector4(tile, u, v, steps), new Vector4(0, number, Chance(), Laps(1)), new Vector4(radius, 0, 0, 0));

            public void Mote(int tile, float u, float v, float steps, float drift) =>
                Add(new Vector4(tile, u, v, steps), new Vector4(0, 0, Chance(), FlowClock.SeamlessRate(0.006f + 0.012f * Chance())), new Vector4(drift, 0, 0, 0));

            void Add(Vector4 a, Vector4 h, Vector4 p)
            {
                for (int k = 0; k < 3; k++)
                {
                    at.Add(a);
                    how.Add(new Vector4(k, h.y, h.z, h.w));
                    place.Add(p);
                }
            }

            public Mesh ToMesh(string name)
            {
                int n = at.Count;
                Mesh m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                m.SetVertexBufferParams(n,
                    new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4, 0),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4, 1),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4, 2));
                m.SetVertexBufferData(at, 0, 0, n, 0);
                m.SetVertexBufferData(how, 0, 0, n, 1);
                m.SetVertexBufferData(place, 0, 0, n, 2);
                int[] ix = new int[n];
                for (int i = 0; i < n; i++) ix[i] = i;
                m.SetIndices(ix, MeshTopology.Triangles, 0, false);
                m.bounds = new Bounds(new Vector3(0.4f, 0.6f, 0.1f), new Vector3(16, 6, 9));
                return m;
            }
        }

        /// <summary>Holds a label that comes and goes with a pick.</summary>
        public sealed class Tag { }

        /// <summary>A name in the air, and the light it belongs to.</summary>
        public sealed class Name
        {
            public LabelSpec Spec;
            public int Tile;
            public float U, V, Steps, Radius, Wide;

            /// <summary>Half its height, for a letter's size of 1.</summary>
            public readonly float Tall = 0.65f;

            /// <summary>Places round a swarm or a point of the sea, in px from it (a swarm's spread is the radius); null: right beside a light.</summary>
            public Vector2[] Round;

            /// <summary>Whether it stands with its middle on such a place, and not beside it.</summary>
            public bool Centred;

            /// <summary>How much dark it needs above it, in world units: a cliff hangs below the place that stands for it on the map.</summary>
            public float Room;

            /// <summary>Whose light it names, if it names one.</summary>
            public int Who = Nobody;

            public const int Nobody = int.MinValue;

            /// <summary>Whose land's people or counts it speaks of, or -1.</summary>
            public int Zone = -1;

            public bool Shown { get; private set; }

            /// <summary>Where it stands now, among its places, and whether it stood there before this choice: such a name stays more easily.</summary>
            internal int Place = -1;

            internal bool Before;

            /// <summary>Hidden until <see cref="DarkPlaces.Place"/> gives it a place again.</summary>
            public void Hide() => (Before, Shown) = (Shown, false);

            internal bool Show() => Shown = true;

            public Name(LabelSpec spec, int tile, float u, float v, float steps, float radius, Vector2[] round = null)
            {
                (Spec, Tile, U, V, Steps, Radius, Round) = (spec, tile, u, v, steps, radius, round);
                spec.Fallbacks = new Vector2[3];
                float em = 0.2f, line = 0, size = 1;
                for (int i = 0; i < spec.Text.Length; i++)
                {
                    char c = spec.Text[i];
                    if (c == '<')
                    {
                        int end = Mathf.Max(i, spec.Text.IndexOf('>', i));
                        if (string.CompareOrdinal(spec.Text, i, "<size=", 0, 6) == 0) size = 0.01f * int.Parse(spec.Text.Substring(i + 6, end - i - 7));   // in percent
                        i = end;
                    }
                    else if (c == '\n')
                    {
                        (em, line) = (0.2f, Mathf.Max(line, em));
                        Tall += 0.7f;
                    }
                    else em += size * (char.IsUpper(c) ? 0.64f : char.IsDigit(c) ? 0.55f : c == ' ' ? 0.28f : 0.5f);
                }

                Wide = Mathf.Max(line, em) * spec.SizePx;
            }
        }

        /// <summary>
        /// Gives the names of the air a dark place. The lights are thrown on a coarse map of the screen, and every name, the best
        /// known first, takes the place by its light where least shines. If none is dark enough it waits until the eye is closer,
        /// so that more names come the nearer one goes. Where another part has written something, or a panel lies, no name goes.
        /// All lengths in px of a screen 1080 high.
        /// </summary>
        public sealed class DarkPlaces
        {
            const int Cell = 8, Across = 340, Down = 150, Row = Across + 1;

            /// <summary>World units between the places of the lands that are thrown on the map.</summary>
            internal const float Grid = 0.1f;

            /// <summary>Seconds between two maps while the view moves, and between two looks at the words of the others while it rests; what the ruler takes of the left edge and the buttons of the lower one; room between names.</summary>
            const float Every = 0.2f, Rest = 0.6f, Ruler = 176, Buttons = 96, Apart = 15, Above = 6.5f;

            /// <summary>Half a line of text, for a letter's size of 1, and the room beside and over the words of other parts: what the label system keeps clear.</summary>
            const float HalfLine = 0.575f, Beyond = 14, Over = 7;

            /// <summary>A body fainter than this is no more in the way.</summary>
            const float Faint = 0.1f;

            /// <summary>The card of what is picked (FrontierCardPanel.cs): how far its near edge is from the right of the screen, and between which depths from the top a line from the light meets it.</summary>
            const float CardSide = 380, CardTop = 116, CardFoot = 374;

            static readonly Vector2[] Beside =
            {
                new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1),
                new Vector2(1, 0.8f), new Vector2(1, -0.8f), new Vector2(-1, 0.8f), new Vector2(-1, -0.8f)
            };

            /// <summary>World units: the radius of a company's body for the cube root of a billion dollars it is worth (build_companies.py).</summary>
            const float BodyRadius = 0.0057f;

            /// <summary>The bodies of the companies, which hang between the lights (<see cref="Bodies"/>), and how many of them showed at the last look.</summary>
            List<(Pick pick, float radius, Func<float> seen)> bodies;

            int showing;

            /// <summary>Where they begin among the <see cref="great"/> lights.</summary>
            int firstBody;

            /// <summary>What each place costs a name, and where it is: for the one that is looked for.</summary>
            static readonly float[] costs = new float[FrontierSky.Wide.Length];
            static readonly Vector2[] offsets = new Vector2[FrontierSky.Wide.Length];

            /// <summary>So many places of a tile's side are thrown to find where each land lies on the screen.</summary>
            const int Shore = 24;

            /// <summary>On a tall screen: which land's ground lies in each cell (its number and one; 0: none), and the places thrown for it.</summary>
            readonly byte[] ashore = new byte[Across * Down];

            Vector3[] shores;
            int shored = -1;
            bool upright;

            readonly FrontierSky sky;
            readonly float[] shine = new float[Row * (Down + 1)];

            /// <summary>The words other parts have on the screen, with the room they keep, and where they stood at the last map, as one number.</summary>
            readonly List<Rect> others = new List<Rect>(96);

            readonly List<(LabelSpec spec, Rect letters, float em)> standing = new List<(LabelSpec, Rect, float)>(128);
            int mark;
            float asked;
            LabelSystem labels;

            readonly List<Rect> taken = new List<Rect>(64);

            /// <summary>Whose names have a place, how high their light is and how high the name: of one with two lights the higher one's name stands higher.</summary>
            readonly List<(int who, float light, float name)> said = new List<(int, float, float)>(64);

            /// <summary>The lights one sees as discs, their place and radius in px and whose they are: no name may seem to be another's.</summary>
            readonly List<(Vector2 at, float wide, int who)> great = new List<(Vector2, float, int)>(80);

            /// <summary>The same for the pointer, and how bright they are: a light that steps back while another is picked still covers those in it.</summary>
            readonly List<(Vector2 at, float wide, int who, float bright)> discs = new List<(Vector2, float, int, float)>(80);

            /// <summary>Where the picked light is, and where the line from it meets its card.</summary>
            Vector2 tie, card;

            bool tied;
            Matrix4x4 clip;
            float wide, high, scale, since, slim = 1;
            bool stale = true, rests;

            public DarkPlaces(FrontierSky sky) => this.sky = sky;

            /// <summary>Where the lights without a name were last seen, in px from the lower left corner; far off when out of sight.</summary>
            public Vector2[] Sparks { get; private set; } = Array.Empty<Vector2>();

            /// <summary>The map is new this frame: names may choose again.</summary>
            public bool Fresh { get; private set; }

            /// <summary>Something else than the view has changed.</summary>
            public void Stale() => stale = true;

            /// <summary>Draws the map when the view has changed, or a body has come or gone, a few times a second at most. The names choose in the next frame.</summary>
            public void Look(Camera cam)
            {
                float stars = sky.StarLight, owners = sky.OwnerLight;
                Fresh = false;
                since += GraphTime.Delta;
                Matrix4x4 now = cam.projectionMatrix * cam.worldToCameraMatrix * FrontierRoot.Transform.localToWorldMatrix;
                int there = Showing();
                if (now != clip || there != showing) stale = true;
                asked += GraphTime.Delta;
                if (!stale && !rests && asked > Rest) stale = Others() != mark;
                // from the clock nothing is said here: one last choice takes the names away, then the map rests
                if (!stale || since < Every || rests && !Here) return;
                (clip, showing, since, stale, Fresh, rests) = (now, there, 0, false, true, !Here);
                if (rests) return;
                slim = Mathf.Lerp(1, 0.4f, FrontierRoot.True);   // at true height a light is a needle's head (FrStars.shader)
                scale = LabelSystem.UiScale;
                (wide, high) = (cam.pixelWidth / scale, cam.pixelHeight / scale);
                mark = Others();
                Pick pick = FrontierState.Picked;
                // what stands on the ground or on no land has no thread through the air
                tied = pick != null && pick.Tile >= 0 && !float.IsNaN(pick.Steps) && Project(pick.Tile, pick.U, pick.V, pick.Steps, out tie, out _);
                card = new Vector2(wide - CardSide, Mathf.Clamp(tie.y, high - CardFoot, high - CardTop));
                Array.Clear(shine, 0, shine.Length);
                upright = ScreenLayout.IsPortrait;
                if (upright) Lands();
                taken.Clear();
                said.Clear();
                great.Clear();
                discs.Clear();
                foreach (Star s in sky.Stars)
                {
                    float bright = sky.StarLights.Seen(s.Index, stars);
                    s.Px = Throw(s.Tile, s.U, s.V, s.Steps, s.Radius, bright * (s.Millions > 25 ? 1 : 0.5f), out Vector2 p);
                    s.Lost = Covered(p, s.Px, s.Index, bright);   // the greatest come first
                    if (s.Index < 40) Disc(p, s.Px, s.Index, bright);
                }

                foreach (Owner o in sky.Owners)
                {
                    float bright = sky.OwnerLights.Seen(o.Index, owners);
                    // the few needles are what true height is for: no name may stand on one
                    o.Px = Throw(o.Tile, o.U, o.V, o.Steps, o.Radius * slim, o.Index < 16 ? bright * (1 + 40 * FrontierRoot.True) : bright, out Vector2 p);
                    o.Lost = Covered(p, o.Px, o.Who, bright);
                    if (o.Index < 40) Disc(p, o.Px, o.Who, bright);
                }

                firstBody = great.Count;
                for (int i = 0; i < bodies.Count; i++)
                {
                    (Pick b, float radius, Func<float> seen) = bodies[i];
                    float bright = seen();
                    if (bright <= Faint || !(Throw(b.Tile, b.U, b.V, b.Steps, radius, bright, out Vector2 p) is float r) || r <= 6) continue;
                    great.Add((p, r, int.MaxValue - i));
                    discs.Add((p, r, int.MaxValue - i, 1));
                }

                if (owners > 0.05f)
                {
                    if (Sparks.Length == 0) Sparks = new Vector2[sky.SwarmCount];
                    for (int i = 0; i < Sparks.Length; i++)
                    {
                        sky.Swarm(i, out int tile, out float u, out float v, out float steps);
                        Throw(tile, u, v, steps, 0.004f, sky.OwnerLights.Seen(sky.Owners.Count + i, owners), out Sparks[i]);
                    }
                }

                foreach ((Vector4 at, float light, float flat) in sky.ground)
                {
                    float bright = sky.LandLight * Mathf.Lerp(light, flat, FrontierRoot.True);
                    if (bright > 0) Throw((int)at.x, at.y, at.z, at.w, 0.055f, bright, out _);
                }

                // sums from the corner: any box is then four reads
                for (int y = 1; y <= Down; y++)
                {
                    float row = 0;
                    for (int x = 1; x <= Across; x++)
                    {
                        row += shine[y * Row + x];
                        shine[y * Row + x] = shine[(y - 1) * Row + x] + row;
                    }
                }
            }

            /// <summary>Asks for the words of the other parts, where the label system last set them; the same number means they stand where they stood.</summary>
            int Others()
            {
                asked = 0;
                labels = GraphRoot.Instance.Labels;
                standing.Clear();
                others.Clear();
                labels.Shown(standing);
                int sum = 0;
                foreach ((LabelSpec spec, Rect r, float em) in standing)
                {
                    if (spec.Owner is FrontierOwnersLayer || spec.Owner is FrontierFameLayer || spec.Owner is Tag) continue;
                    float high = HalfLine * em / scale;
                    if (spec.Text != null)
                    {
                        foreach (char c in spec.Text) high += c == '\n' ? HalfLine * em / scale : 0;
                    }

                    others.Add(Rect.MinMaxRect(r.xMin / scale - Beyond, r.center.y / scale - high - Over, r.xMax / scale + Beyond, r.center.y / scale + high + Over));
                    sum += (int)(r.x / Cell) * 7919 + (int)(r.y / Cell) * 104729 + (int)(r.width / Cell);
                }

                return sum;
            }

            /// <summary>How many bodies are bright enough to be in the way of a name: when one comes or goes, the names choose again.</summary>
            int Showing()
            {
                if (bodies == null)
                {
                    bodies = new List<(Pick, float, Func<float>)>();
                    Func<float> all = () => FrontierState.Lens == Lens.People || FrontierState.Lens == Lens.Money ? 1 : 0;
                    if (FrontierSearchables.Lists.TryGetValue("company", out Func<IEnumerable<Pick>> companies))
                    {
                        foreach (Pick p in companies())
                        {
                            bodies.Add((p, BodyRadius * Mathf.Pow((float)(FrontierLaw.Dollars(p.Steps) / 1e9), 1 / 3f), Bodies.TryGetValue(p, out Func<float> own) ? own : all));
                        }
                    }
                }

                int n = 0;
                foreach ((_, _, Func<float> seen) in bodies) n += seen() > Faint ? 1 : 0;
                return n;
            }

            /// <summary>Lays the lands on the map of the screen.</summary>
            void Lands()
            {
                FrontierLand land = FrontierRoot.Land;
                shores ??= new Vector3[land.Tiles.Count * Shore * Shore];
                // the places move only when the lands themselves do
                if (shored != FrontierRoot.Version)
                {
                    shored = FrontierRoot.Version;
                    for (int i = 0; i < land.Tiles.Count; i++)
                    {
                        float half = land.Tiles[i].half * land.Grow(i);
                        for (int k = 0; k < Shore * Shore; k++)
                        {
                            Vector2 m = half * new Vector2((k % Shore + 0.5f) / Shore * 2 - 1, (k / Shore + 0.5f) / Shore * 2 - 1);
                            // (a place in the water is marked by a height no land has)
                            shores[i * Shore * Shore + k] = land.Rank(i, m, false).y < 0 ? new Vector3(0, float.NaN, 0) : land.Point(i, m);
                        }
                    }
                }

                Array.Clear(ashore, 0, ashore.Length);
                for (int i = 0; i < shores.Length; i++)
                {
                    Vector3 s = shores[i];
                    if (float.IsNaN(s.y)) continue;
                    Vector4 p = clip * new Vector4(s.x, s.y, s.z, 1);
                    if (p.w <= 1e-4f) continue;
                    int x = (int)((p.x / p.w * 0.5f + 0.5f) * wide / Cell), y = (int)((p.y / p.w * 0.5f + 0.5f) * high / Cell);
                    if (x >= 0 && y >= 0 && x < Across && y < Down) ashore[y * Across + x] = (byte)(land.Tiles[i / (Shore * Shore)].Zone + 1);
                }
            }

            /// <summary>Whether a place of the screen lies on another land than this one, or nearer to another than to it; with
            /// <paramref name="on"/>, whether it lies anywhere but on this one.</summary>
            bool Elsewhere(Vector2 at, int zone, bool on)
            {
                const int Far = 12, At = 1;
                int cx = (int)(at.x / Cell), cy = (int)(at.y / Cell);
                for (int r = 0; r <= (on ? At : Far); r++)
                {
                    bool other = false;
                    for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(Down - 1, cy + r); y++)
                    {
                        // the ring alone: its two whole rows, and between them the two ends
                        int step = y == cy - r || y == cy + r ? 1 : Mathf.Max(1, 2 * r);
                        for (int x = cx - r; x <= cx + r; x += step)
                        {
                            if (x < 0 || x >= Across || ashore[y * Across + x] == 0) continue;
                            if (ashore[y * Across + x] == zone + 1) return false;
                            other = true;
                        }
                    }

                    if (other) return true;
                }

                return on;
            }

            bool Project(int tile, float u, float v, float steps, out Vector2 at, out float unit)
            {
                FrontierLand land = FrontierRoot.Land;
                Vector2 c = land.Centre(tile);
                float g = land.Grow(tile);
                Vector4 p = clip * new Vector4(c.x + u * g, FrontierLaw.Shown(steps) * FrontierLaw.StepHeight * land.Lift, c.y + v * g, 1);
                unit = p.w > 1e-4f ? FrontierRoot.PixelsAtOne / scale / p.w : 0;
                at = new Vector2((p.x / p.w * 0.5f + 0.5f) * wide, (p.y / p.w * 0.5f + 0.5f) * high);
                return p.w > 1e-4f && at.x > -200 && at.y > -200 && at.x < wide + 200 && at.y < high + 200;
            }

            /// <summary>Adds a light to the map; its radius in px, 0 when it is out of sight.</summary>
            float Throw(int tile, float u, float v, float steps, float radius, float bright, out Vector2 p)
            {
                if (!Project(tile, u, v, steps, out p, out float unit))
                {
                    p = new Vector2(-1e4f, -1e4f);
                    return 0;
                }

                float r = Mathf.Max(1.6f, radius * unit * 1.1f);
                int x0 = Mathf.Max(0, (int)((p.x - r) / Cell)), x1 = Mathf.Min(Across - 1, (int)((p.x + r) / Cell));
                int y0 = Mathf.Max(0, (int)((p.y - r) / Cell)), y1 = Mathf.Min(Down - 1, (int)((p.y + r) / Cell));
                if (x1 < x0 || y1 < y0) return 0;
                float share = bright * Mathf.Min(1, 3.2f * r * r / (Cell * Cell * (x1 - x0 + 1) * (y1 - y0 + 1)));
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++) shine[(y + 1) * Row + x + 1] += share;
                }

                return radius * unit;
            }

            /// <summary>Keeps a light that is seen as a disc.</summary>
            void Disc(Vector2 at, float wide, int who, float bright)
            {
                if (wide <= 5) return;
                if (bright > Faint) discs.Add((at, wide, who, bright));
                if (bright > 0.5f) great.Add((at, wide, who));
            }

            /// <summary>Whether a light lies within a much greater one: its name would seem to be the other's.</summary>
            bool Lost(Vector2 at, float own, int who)
            {
                foreach ((Vector2 p, float wide, int other) in great)
                {
                    if (other != who && wide > 1.5f * own && (p - at).sqrMagnitude < wide * wide) return true;
                }

                return false;
            }

            /// <summary>Whether a light lies within a much greater one no fainter than it: the pointer then finds only that one.</summary>
            public bool Covered(Vector2 at, float own, int who, float bright)
            {
                foreach ((Vector2 p, float wide, int other, float light) in discs)
                {
                    if (other != who && wide > 1.5f * own && light > 0.9f * bright && (p - at).sqrMagnitude < wide * wide) return true;
                }

                return false;
            }

            /// <summary>
            /// Whether a name would seem to be another light's: that of one no smaller than its own which is nearer to its end, in its
            /// line, or of a much greater one, which draws the eye from further off.
            /// </summary>
            bool Mistaken(Rect b, Vector2 at, float own, int who)
            {
                Vector2 left = new Vector2(b.xMin, b.center.y), right = new Vector2(b.xMax, b.center.y);
                float end = Mathf.Min((left - at).magnitude, (right - at).magnitude) - own;
                float near = (new Vector2(Mathf.Clamp(at.x, b.xMin, b.xMax), Mathf.Clamp(at.y, b.yMin, b.yMax)) - at).magnitude - own;
                foreach ((Vector2 p, float wide, int other) in great)
                {
                    if (other == who || wide < 0.8f * own) continue;
                    float gap = Mathf.Max(0, Mathf.Max(b.xMin - p.x, p.x - b.xMax) - wide);
                    if (gap < 18 && gap < end && Mathf.Abs(p.y - left.y) < 0.5f * b.height + 0.3f * wide) return true;
                    if (wide > 1.5f * own && Mathf.Min((left - p).magnitude, (right - p).magnitude) - 2.2f * wide < near) return true;
                }

                return false;
            }

            /// <summary>Whether a name would stand on the body of a company.</summary>
            bool OnBody(Rect b)
            {
                for (int i = firstBody; i < great.Count; i++)
                {
                    (Vector2 p, float wide, _) = great[i];
                    if ((new Vector2(Mathf.Clamp(p.x, b.xMin, b.xMax), Mathf.Clamp(p.y, b.yMin, b.yMax)) - p).sqrMagnitude < wide * wide) return true;
                }

                return false;
            }

            /// <summary>Whether a name would stand across the thread from the picked light to the ground, or across the line to its card.</summary>
            bool Crossed(Rect b)
            {
                if (!tied) return false;
                if (b.xMin < tie.x && b.xMax > tie.x && b.yMax < tie.y) return true;
                float from = Mathf.Max(b.xMin, tie.x), to = Mathf.Min(b.xMax, card.x);
                if (from >= to || wide < high) return false;
                float slope = (card.y - tie.y) / (card.x - tie.x), a = tie.y + slope * (from - tie.x), z = tie.y + slope * (to - tie.x);
                return Mathf.Max(a, z) > b.yMin - 3 && Mathf.Min(a, z) < b.yMax + 3;
            }

            /// <summary>Whether two places of a name do not overlap.</summary>
            static bool Clear(Vector2 a, Vector2 b, float wide, float tall) => Mathf.Abs(a.x - b.x) > wide || Mathf.Abs(a.y - b.y) > 2 * tall;

            /// <summary>The brightest spot behind a name.</summary>
            float Brightest(Rect r)
            {
                float most = 0;
                for (float y = r.yMin; y <= r.yMax; y += Cell)
                {
                    for (float x = r.xMin; x <= r.xMax; x += Cell) most = Mathf.Max(most, Shine(new Rect(x, y, 0, 0)));
                }

                return most;
            }

            /// <summary>How much shines in a box of the screen, on average.</summary>
            float Shine(Rect r)
            {
                int x0 = Mathf.Clamp((int)(r.xMin / Cell), 0, Across - 1), x1 = Mathf.Clamp((int)(r.xMax / Cell), 0, Across - 1) + 1;
                int y0 = Mathf.Clamp((int)(r.yMin / Cell), 0, Down - 1), y1 = Mathf.Clamp((int)(r.yMax / Cell), 0, Down - 1) + 1;
                return (shine[y1 * Row + x1] - shine[y0 * Row + x1] - shine[y1 * Row + x0] + shine[y0 * Row + x0]) / ((x1 - x0) * (y1 - y0));
            }

            /// <summary>How many words of other parts, and whether a panel, a name would stand on.</summary>
            int Written(Rect b)
            {
                int n = labels.UnderHud(new Rect(b.x * scale, b.y * scale, b.width * scale, b.height * scale)) ? 1 : 0;
                foreach (Rect r in others) n += r.Overlaps(b) ? 1 : 0;
                return n;
            }

            /// <summary>
            /// Gives a name its place, or hides it: <paramref name="dark"/> is how much may shine there, <paramref name="rings"/> how
            /// far from the light it may go; <paramref name="must"/> takes the best place there is, however bright, and looks further
            /// round the light for it.
            /// </summary>
            public bool Place(Name n, float dark, bool must = false, int rings = 1)
            {
                if (n.Shown) n.Hide();
                if (!Project(n.Tile, n.U, n.V, n.Steps, out Vector2 at, out float unit) || at.x < 0 || at.y < 0 || at.x > wide || at.y > high) return false;
                float own = slim * n.Radius * unit;
                bool sure = must || n.Who == Name.Nobody;
                if (!sure && Lost(at, own, n.Who)) return false;
                // a cluster of few specks has no edge close up: its name stays by its heart
                float r = Mathf.Max(3, Mathf.Min(own, slim * 4.5f * n.Radius / SpeckRadius)), side = 0, level = 0;
                foreach ((int who, float light, float name) in said)
                {
                    if (who == n.Who && who != Name.Nobody) (side, level) = (at.y > light ? 1 : -1, name);
                }

                int place = -1, places = n.Round?.Length ?? Beside.Length * (!must ? rings : FrontierRoot.True > 0.5f ? 6 : 3);
                float tall = n.Spec.SizePx * n.Tall, room = n.Room * unit;
                Rect box = default;
                for (int k = 0; k < places; k++)
                {
                    costs[k] = float.PositiveInfinity;
                    // a name that must be read may also stand a little further off
                    int ring = n.Round != null ? 0 : k / Beside.Length;
                    Vector2 d = n.Round != null ? n.Round[k] : Beside[k % Beside.Length], o;
                    if (n.Round != null) o = new Vector2(n.Centred || Mathf.Abs(d.x) < 8 ? d.x - 0.5f * n.Wide : d.x > 0 ? d.x : d.x - n.Wide, d.y);
                    else
                    {
                        float off = (d.y == 0 ? r : 0.75f * r) + 8 + 22 * ring;
                        o = new Vector2(d.x > 0 ? off : d.x < 0 ? -off - n.Wide : -0.5f * n.Wide, d.y * (r + (d.x == 0 ? 6 + tall : 4) + 22 * ring));
                    }

                    Rect b = new Rect(at.x + o.x, at.y + o.y - tall, n.Wide, 2 * tall);
                    if (n.Round != null && d.magnitude > 46 + n.Radius * unit) continue;   // it would belong to a neighbour
                    // (on a phone map words keep the page's margin)
                    if (b.xMin < Ruler || b.xMax > wide - (upright ? Why.UI.HudKit.PortraitMargin : 4) || b.yMin < Buttons || b.yMax > high - 4) continue;
                    // on a phone no name stands under the head of the page (whose height is in the canvas's units)
                    if (upright && b.yMax * LabelSystem.UiScale > high * LabelSystem.UiScale - Why.UI.FrontierReadout.HeadFoot * UiFactory.CanvasScale) continue;
                    // a phone names few lands: a number or a name over another land would be read as that land's
                    // (a bare number stands on its own land or nowhere)
                    if (upright && !must && n.Zone >= 0 && Elsewhere(b.center, n.Zone, n.Who == Name.Nobody)) continue;
                    float light = Shine(new Rect(b.x - 0.25f * room, b.y, b.width + 0.5f * room, b.height + room));
                    if (light > (n.Before ? 1.5f * dark : dark) && !must) continue;
                    bool clear = true;
                    for (int i = 0; i < taken.Count && clear; i++) clear = !taken[i].Overlaps(b);
                    if (!clear || OnBody(b)) continue;
                    int words = Written(b);
                    if (words > 0 && !must) continue;
                    bool mistaken = n.Who != Name.Nobody && Mistaken(b, at, own, n.Who), crossed = Crossed(b);
                    if ((mistaken || crossed) && !must) continue;
                    // the reader looks to the right first, and what was asked for stands close to its light;
                    // a name that has a place keeps it unless another is clearly better; a sentence stands beside or below rather than above
                    float cost = n.Round != null ? 3 * light + 0.001f * (d.magnitude + 2 * Mathf.Max(0, d.y)) : light + 0.01f * (k % Beside.Length) + Mathf.Max(0.15f, 0.3f * dark) * ring;
                    if (mistaken) cost += 0.4f;
                    if (crossed) cost += 0.35f;
                    cost += 2 * words;
                    if (k == n.Place) cost -= 0.05f;
                    if (side * (b.center.y - level) < 0) cost += 1;
                    (costs[k], offsets[k]) = (cost, o);
                    if (place < 0 || cost < costs[place]) (place, box) = (k, b);
                }

                n.Place = place;
                if (place < 0) return false;
                // under Money rivers run through the air that are not on the map: the plate is denser from the start
                if (n.Spec.Plate.a > 0) n.Spec.Plate.a = FrontierState.Lens == Lens.Money ? 0.94f : Mathf.Lerp(Shade.a, 0.88f, Mathf.InverseLerp(0.1f, 0.4f, Brightest(box)));
                taken.Add(new Rect(box.x - Apart, box.y - Above, box.width + 2 * Apart, box.height + 2 * Above));
                said.Add((n.Who, at.y, box.center.y));
                n.Spec.PixelOffset = offsets[place];
                // where another part's name may stand it goes elsewhere: to the next best place that lies clear of the ones before
                Vector2[] spare = n.Spec.Fallbacks;
                for (int f = 0; f < spare.Length; f++)
                {
                    int next = -1;
                    for (int k = 0; k < places; k++)
                    {
                        if (float.IsPositiveInfinity(costs[k]) || next >= 0 && costs[k] >= costs[next]) continue;
                        bool clear = Clear(offsets[k], offsets[place], n.Wide, tall);
                        for (int g = 0; g < f && clear; g++) clear = Clear(offsets[k], spare[g], n.Wide, tall);
                        if (clear) next = k;
                    }

                    spare[f] = offsets[next < 0 ? place : next];
                }

                return n.Show();
            }
        }

        /// <summary>How bright each light is: eased toward what a pick asks for, uploaded only while it changes.</summary>
        public sealed class Lights : IDisposable
        {
            const int Side = 64;
            public readonly Texture2D Texture;
            readonly Color32[] pixels = new Color32[Side * Side];
            readonly Vector2[] now = new Vector2[Side * Side], want = new Vector2[Side * Side];
            bool moving = true;

            public Lights(string name)
            {
                Texture = new Texture2D(Side, Side, TextureFormat.RGBA32, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < want.Length; i++) now[i] = want[i] = new Vector2(1, 0);
                Ease();
            }

            /// <summary>Light number i wants this much of its brightness, and to stand this far ahead of the others.</summary>
            public void Want(int i, float light, float ahead)
            {
                want[i] = new Vector2(light, ahead);
                moving = true;
            }

            /// <summary>How bright light number i will be among lights of this brightness (as in FrStars.shader).</summary>
            public float Seen(int i, float all) => Mathf.Lerp(all, 1, want[i].y) * want[i].x;

            public void Ease()
            {
                if (!moving) return;
                float step = 3f * GraphTime.Delta;
                moving = false;
                for (int i = 0; i < now.Length; i++)
                {
                    now[i] = Vector2.MoveTowards(now[i], want[i], step);
                    moving |= now[i] != want[i];
                    pixels[i] = new Color32((byte)(255 * now[i].x), (byte)(255 * now[i].y), 0, 255);
                }

                Texture.SetPixels32(pixels);
                Texture.Apply(false);
            }

            public void Dispose()
            {
                if (Texture != null) UnityEngine.Object.Destroy(Texture);
            }
        }
    }
}
