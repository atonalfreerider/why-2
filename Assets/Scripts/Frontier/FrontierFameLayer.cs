using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The famous: a night sky of people over the lands they belong to. A star is made of its followers, one speck a
    /// million, gold for the most watched and fading to grey, and stands at the height of their number, on the same ruler as money. Below it hangs the mist of everyone else
    /// who is watched, ten times thinner with every step up. Under the Attention lens the land quiets, the names come up and
    /// attention rises to them from the crowds.
    /// </summary>
    public sealed class FrontierFameLayer : GraphLayer
    {
        // a tier above the owners, whose layer reads the file
        public override int Order => 70;

        public override IEnumerable<string> RequiredTexts => new[] { FrontierSky.Path };

        /// <summary>Followers one speck stands for, in millions, and accounts one speck of the mist stands for (on a phone three times as many).</summary>
        const float MillionsPerSpeck = 1, AccountsPerMote = 20_000;

        /// <summary>Attention on its way: to how many stars it rises, and how many millions of followers one grain stands for.</summary>
        const int Risen = 60;

        const float MillionsPerGrain = 14;

        /// <summary>To a picked star it rises from every land: how many millions one grain is then, and how many grains at most.</summary>
        const float MillionsPerFollower = 2;

        const int Followers = 420;

        /// <summary>
        /// How bright the stars are under each lens, in the order of <see cref="Lens"/>, how much of their followers shows round them,
        /// and the mist.
        /// </summary>
        static readonly float[] Bright = { 0.4f, 0.12f, 0.15f, 1f, 0.15f }, Dust = { 0, 0, 0, 1f, 0 }, Misty = { 0.08f, 0, 0, 0.45f, 0 };

        /// <summary>How far the lands step back while the lens is on.</summary>
        const float Quiet = 0.32f;

        FrontierLand land;
        FrontierSky sky;
        FrontierSky.Points specks, glows, motes;
        FrontierFlows grains;
        Material speckMaterial, glowMaterial, moteMaterial, grainMaterial, threadMaterial, crowdMaterial;
        MeshRenderer speckRenderer, glowRenderer, moteRenderer, grainRenderer, threadRenderer, crowdRenderer;
        MeshFilter threadFilter, crowdFilter;
        FrontierSky.Lights lights;
        FrontierSky.Name[] names, mists, fields;
        FrontierSky.Name loud, foot;
        readonly FrontierSky.Tag footLabel = new FrontierSky.Tag();
        float perMote = AccountsPerMote;
        int asked = -1;

        /// <summary>The constellation whose name the pointer rests on, -1 without one.</summary>
        int field = -1;

        float shown, goal, dust, misty, lens, thread, quiet = 1, near = 1;

        public override void Prepare(GraphContext ctx)
        {
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            sky = ctx.Shared<FrontierSky>(FrontierSky.SharedKey);
            if (land == null || sky == null) return;
            float phone = Application.isMobilePlatform ? 3 : 1;
            specks = new FrontierSky.Points(1);
            glows = new FrontierSky.Points(2);
            motes = new FrontierSky.Points(3);
            foreach (FrontierSky.Star s in sky.Stars)
            {
                // from afar the few who are watched most outshine the hundreds behind them
                float great = Mathf.Clamp01(Mathf.Log10(s.Millions) / 2.9f);
                specks.Cluster(s.Tile, s.U, s.V, s.Steps, s.Index, Mathf.Max(1, Mathf.RoundToInt(s.Millions / MillionsPerSpeck / phone)), s.Radius,
                    0.08f + 1.95f * Mathf.Pow(great, 3.4f), 0.25f + 0.9f * great * great);
                glows.Glow(s.Tile, s.U, s.V, s.Steps, s.Index, s.Radius);
            }

            perMote = AccountsPerMote * phone;
            BuildMist(perMote);
            BuildGrains(MillionsPerGrain * phone);
        }

        /// <summary>A place on a land, any as likely as another: anyone of its people.</summary>
        Vector2 Anywhere(int tile, FrontierSky.Points chance, float inland = 0)
        {
            int n = land.Size;
            float half = land.Tiles[tile].half;
            for (int i = 0; i < 400; i++)
            {
                float x = chance.Chance(), y = chance.Chance();
                if (land.Field[tile * n * n + (int)(y * n) * n + (int)(x * n)].y > inland) return new Vector2(2 * x - 1, 2 * y - 1) * half;
            }

            return Vector2.zero;
        }

        /// <summary>Everyone else who is watched, spread over the lands by their people, as high as their followers.</summary>
        void BuildMist(float accounts)
        {
            double all = 0;
            foreach (FrontierLand.Tile t in land.Tiles) all += t.people;
            int count = (int)(sky.Ladder[0] / accounts);
            float drawn = 0;
            int made = 0;
            foreach (FrontierLand.Tile t in land.Tiles)
            {
                drawn += (float)(count * t.people / all);
                for (; made < Mathf.RoundToInt(drawn); made++)
                {
                    Vector2 m = Anywhere(t.Index, motes);
                    motes.Mote(t.Index, m.x, m.y, Ladder(motes.Chance()), 0.012f);
                }
            }
        }

        /// <summary>The height below which all but this share of the watched stay (thousand followers: 3, a million: 6).</summary>
        float Ladder(float share)
        {
            double n = Math.Log10(Math.Max(share, 1e-6) * sky.Ladder[0]);
            for (int i = 0; i + 1 < sky.Ladder.Length; i++)
            {
                double a = Math.Log10(sky.Ladder[i]), b = Math.Log10(sky.Ladder[i + 1]);
                if (n >= b) return 3 + i + (float)((a - n) / (a - b));
            }

            return 7;
        }

        void BuildGrains(float millions)
        {
            grains = new FrontierFlows();
            FrontierSky.Points chance = new FrontierSky.Points(4);
            for (int i = 0; i < Mathf.Min(Risen, sky.Stars.Count); i++)
            {
                FrontierSky.Star s = sky.Stars[i];
                int n = Mathf.Max(3, Mathf.RoundToInt(s.Millions / millions));
                for (int k = 0; k < n; k++)
                {
                    Vector2 m = Vector2.zero;
                    for (int j = 0; j < 12; j++)
                    {
                        m = Anywhere(s.Tile, chance, 0.01f);
                        if ((m - new Vector2(s.U, s.V)).magnitude < 0.35f + 0.5f * chance.Chance()) break;
                    }

                    grains.Packets(FlowEnd.Ground(s.Tile, m.x, m.y), FlowEnd.At(s.Tile, s.U, s.V, s.Steps), FrontierLaw.Watched(s.Millions * 1e6).linear, 1, 14 + 10 * chance.Chance(), 1.1f, 0.6f,
                        FlowRise.Up, bow: 0.16f * (chance.Chance() - 0.5f), streak: true);
                }
            }
        }

        public override void Upload(GraphContext ctx)
        {
            if (sky == null || !FrontierRoot.Ready) return;
            transform.SetParent(FrontierRoot.Transform, false);
            lights = sky.StarLights = new FrontierSky.Lights("FrontierStarLights");
            speckMaterial = FrontierSky.Material("FrontierStars", 0, FrontierLaw.Attention, lights, true);
            speckMaterial.SetFloat("_Glitter", 0.3f);
            glowMaterial = FrontierSky.Material("FrontierStarGlow", 1, FrontierLaw.Attention, lights, true);
            moteMaterial = FrontierSky.Material("FrontierMist", 2, FrontierLaw.Attention, lights, true);
            moteMaterial.SetVector("_Size", new Vector4(0.00012f, 0.75f, 2.2f, 0));
            grainMaterial = FrontierFlows.Material("FrontierAttention", 1, 3242);
            threadMaterial = FrontierFlows.Material("FrontierStarThread", 1, 3242);
            speckRenderer = AddMesh("Stars", specks.ToMesh("FrontierStars"), speckMaterial);
            glowRenderer = AddMesh("StarGlow", glows.ToMesh("FrontierStarGlow"), glowMaterial);
            moteRenderer = AddMesh("Mist", motes.ToMesh("FrontierMist"), moteMaterial);
            grainRenderer = AddMesh("Attention", grains.ToMesh("FrontierAttention"), grainMaterial);
            crowdMaterial = FrontierFlows.Material("FrontierCrowd", 1, 3242);
            crowdRenderer = AddMesh("Crowd", new Mesh { name = "FrontierCrowd" }, crowdMaterial);
            crowdFilter = crowdRenderer.GetComponent<MeshFilter>();
            crowdRenderer.enabled = false;
            threadRenderer = AddMesh("StarThread", new Mesh { name = "FrontierStarThread" }, threadMaterial);
            threadFilter = threadRenderer.GetComponent<MeshFilter>();
            threadRenderer.enabled = false;
            Debug.Log($"[Why] FrontierFameLayer: {sky.Stars.Count} stars of {specks.Count} specks, {motes.Count} motes of the mist, {grains.Count} grains rising");
            specks = glows = motes = null;
            grains = null;

            AddNames();
            foreach (FrontierSky.Star s in sky.Stars)
            {
                FrontierSky.Star me = s;
                FrontierSky.Spots(s.Millions > 90 ? 15 : 11, s.Radius, (px, from, to) => FrontierPicks.Add(this, me.Pick, px, when: () =>
                    me.Px >= from && me.Px < to && !me.Lost && FrontierState.Lens == Lens.Attention && InSight(me)));
                // under another lens only the greatest are seen, points among the gold lights: found by pointing right at them
                if (s.Millions > 50) FrontierPicks.Add(this, s.Pick, 5, when: () => FrontierState.Lens != Lens.Attention && InSight(me));
            }

            FrontierCards.Register("famous", Card);
            FrontierSearchables.Register("famous", All);
            FrontierState.PickedChanged += Picked;
            FrontierState.LensChanged += Turned;
            FrontierShots.Setting("star", v => FrontierState.Picked = sky.Stars.Find(s => s.Name == v.Replace('_', ' '))?.Pick);
        }

        /// <summary>Whether a star can be seen, and pointed at: at true height there are none.</summary>
        bool InSight(FrontierSky.Star s) => shown > 0.25f && s.Px > 1.7f && FrontierRoot.True < 0.5f;

        // ---------------------------------------------------------------- names

        void AddNames()
        {
            names = new FrontierSky.Name[sky.Stars.Count];
            foreach (FrontierSky.Star s in sky.Stars)
            {
                FrontierSky.Star me = s;
                FrontierSky.Name n = names[s.Index] = s.Label = new FrontierSky.Name(new LabelSpec
                {
                    Text = $"{s.Name} {FrontierSky.Watchers}{FrontierLaw.Short(s.Millions * 1e6, 3)}</color>", Priority = 4 + (s.Side >= 0 ? 1 : 0), Rank = s.Millions, SizePx = s.Millions > 400 ? 14 : 12.5f,
                    Color = FrontierLaw.Watched(s.Millions * 1e6, true), Plate = FrontierSky.Shade, OnClick = () => FrontierSky.Click(me.Pick)
                }, s.Tile, s.U, s.V, s.Steps, s.Radius) { Who = s.Index, Zone = s.Zone };
                FrontierLabels.Add(this, n.Spec, s.Tile, s.U, s.V, s.Steps, when: () => n.Shown);
            }

            // what a group of stars has in common, like the names between the stars of a chart
            fields = new FrontierSky.Name[sky.Constellations.Count];
            for (int i = 0; i < fields.Length; i++)
            {
                FrontierSky.Constellation c = sky.Constellations[i];
                string of = sky.Fields[c.Field];
                FrontierSky.Name n = fields[i] = new FrontierSky.Name(new LabelSpec
                {
                    Text = $"<i>{char.ToUpperInvariant(of[0])}{of.Substring(1)}</i>", Priority = 4.5f, SizePx = 14, Color = FrontierSky.Group, Plate = FrontierSky.Shade, OnClick = () => FrontierSky.GoTo(c.Pick)
                }, c.Pick.Tile, c.Pick.U, c.Pick.V, c.Pick.Steps, c.Spread, FrontierSky.Under) { Centred = true };
                FrontierLabels.Add(this, n.Spec, c.Pick.Tile, c.Pick.U, c.Pick.V, c.Pick.Steps, when: () => n.Shown);
            }

            // the sentence of this lens, in the quiet of the southern Atlantic, with whether they are the owners too: a click goes from one of those to the next
            int tile = land.Cities[0].tile;
            foreach (FrontierLand.City c in land.Cities) tile = c.name == "New York" ? c.tile : tile;
            Vector2 sea = new Vector2(-2.28f, -2.18f) - land.Centre(tile);
            loud = new FrontierSky.Name(new LabelSpec
            {
                Text = $"{sky.Stars.Count} people\nare watched by billions\n<size=76%>{FrontierSky.Watchers}{sky.Both} of them are billionaires</color></size>",
                Priority = 7, SizePx = 19, Color = FrontierLaw.Attention, OnClick = NextOfBoth
            }, tile, sea.x, sea.y, 0.1f, 0, FrontierSky.Open) { Centred = true, Room = 0.1f };
            FrontierLabels.Add(this, loud.Spec, tile, sea.x, sea.y, 0.1f, when: () => loud.Shown);

            // how many a speck of the mist stands for, in the dark of the sea by the land one looks at
            mists = new FrontierSky.Name[land.Tiles.Count];
            foreach (FrontierLand.Tile t in land.Tiles)
            {
                FrontierSky.Name n = mists[t.Index] = new FrontierSky.Name(new LabelSpec
                {
                    Text = $"Each faint speck is {perMote:N0} people\nwith a few thousand followers", Priority = 3, SizePx = 12, Color = FrontierSky.Aside, Plate = FrontierSky.Shade
                }, t.Index, 0, 0, 2, 1.3f, FrontierSky.Wide) { Room = 0.2f };
                FrontierLabels.Add(this, n.Spec, t.Index, 0, 0, 2, when: () => n.Shown);
            }

            FrontierLabels.Publish(this);
        }

        void NextOfBoth()
        {
            for (int i = 1; i <= sky.Owners.Count; i++)
            {
                FrontierSky.Owner o = sky.Owners[(asked + i) % sky.Owners.Count];
                if (o.Star < 0) continue;
                asked = o.Index;
                FrontierState.Picked = sky.Stars[o.Star].Pick;
                return;
            }
        }

        FrontierSky.Star Of(Pick p) => p?.Data as FrontierSky.Star ?? (p?.Data is FrontierSky.Owner o && o.Star >= 0 ? sky.Stars[o.Star] : null);

        /// <summary>Whose names stand where, after the view has changed: the most watched first, a few of every land from afar.</summary>
        void Choose()
        {
            foreach (FrontierSky.Name n in names) n.Hide();
            foreach (FrontierSky.Name n in mists) n.Hide();
            foreach (FrontierSky.Name n in fields) n.Hide();
            loud.Hide();
            if (!FrontierSky.Here || goal < 0.1f || FrontierRoot.True > 0.3f) return;
            FrontierSky.DarkPlaces dark = sky.Dark;
            FrontierSky.Star picked = Of(FrontierState.Picked);
            if (picked != null) dark.Place(names[picked.Index], 1, true);
            float d = FrontierRoot.Distance;
            bool far = d > FrontierOwnersLayer.Far, mine = FrontierState.Lens == Lens.Attention && FrontierSky.Known;
            if (mine && far && (picked == null || picked.Owner >= 0)) dark.Place(loud, 1, true);

            if (picked != null)
            {
                int friends = 14;
                foreach (int i in picked.Friends)
                {
                    if (friends > 0 && dark.Place(names[i], 0.2f)) friends--;
                }
            }

            if (foot != null) dark.Place(foot, 1, true);
            if (picked != null || !mine) return;
            // the greatest, then what the groups over the land one looks at are famous for, then the others. From afar a tall screen has the
            // lands' own names and only so many more that one can still read what it says at a glance
            int left = !far ? 28 : ScreenLayout.IsPortrait ? 7 : 25, first = 6;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < names.Length && left > 0 && (far || pass > 0 || first > 0); i++)
                {
                    FrontierSky.Star s = sky.Stars[i];
                    if (names[i].Shown || far && pass == 0 && s.Side < 0 || s.Px <= 0) continue;
                    // the greatest have their name even where it is not quite dark
                    if (!dark.Place(names[i], (far ? 0.08f : 0.1f) + 0.4f * Mathf.InverseLerp(250, 500, s.Millions))) continue;
                    left--;
                    first--;
                }

                if (far || pass > 0) continue;
                for (int i = 0; i < fields.Length && left > 0; i++)
                {
                    bool here = sky.Constellations[i].Pick.Zone == land.Tiles[FrontierRoot.FocusTile].Zone;
                    if (here && fields[i].Radius * FrontierRoot.PixelsAtOne / LabelSystem.UiScale > 24 * d && dark.Place(fields[i], 0.03f)) left--;
                }
            }

            // what the mist is takes the room that the names leave, and never the land: there it would speak of those who stand on it
            if (!far && d > 0.5f) dark.Place(mists[FrontierRoot.FocusTile], 0.0008f);
        }

        // ---------------------------------------------------------------- picking

        IEnumerable<Pick> All()
        {
            foreach (FrontierSky.Star s in sky.Stars) yield return s.Pick;
        }

        /// <summary>Who stands out: the picked one and who follows them back, or the constellation whose name the pointer rests on.</summary>
        void Light()
        {
            Pick pick = FrontierState.Picked;
            FrontierSky.Star s = Of(pick);
            bool any = FrontierSky.Is(pick);
            FrontierSky.Constellation of = !any && field >= 0 ? sky.Constellations[field] : null;
            for (int i = 0; i < sky.Stars.Count; i++)
            {
                FrontierSky.Star t = sky.Stars[i];
                bool me = s != null && i == s.Index, friend = s != null && s.Friends.Contains(i), one = of != null && t.Field == of.Field && t.Tile == of.Pick.Tile;
                lights.Want(i, !any && of == null || me || friend || one ? 1 : 0.25f, me ? 1 : friend || one ? 0.4f : 0);
            }
        }

        void Picked(Pick pick)
        {
            FrontierSky.Star s = Of(pick);
            Light();
            sky.Dark.Stale();
            thread = 0;
            foot = null;
            FrontierLabels.Clear(footLabel);
            if (s == null) return;
            if (s.Owner < 0)
            {
                foot = new FrontierSky.Name(new LabelSpec { Text = "fortune unknown", Priority = 6, SizePx = 12, Color = FrontierSky.Aside, Plate = FrontierSky.Shade }, s.Tile, s.U, s.V,
                    land.Steps(s.Zone, land.Rank(s.Tile, new Vector2(s.U, s.V)).x), 0, new[] { new Vector2(11, 0), new Vector2(-11, 0), new Vector2(11, -16), new Vector2(-11, -16) });   // beside the thread, not across it
                FrontierSky.Name f0 = foot;
                FrontierLabels.Add(footLabel, foot.Spec, s.Tile, s.U, s.V, when: () => f0.Shown && FrontierRoot.True < 0.3f);
                FrontierLabels.Publish(footLabel);
            }

            // down to where they stand: at the height of what they own if that is known, else to the ground
            FlowEnd low = s.Owner >= 0 ? FlowEnd.At(s.Tile, s.U, s.V, sky.Owners[s.Owner].Steps) : FlowEnd.Ground(s.Tile, s.U, s.V);
            FrontierFlows f = new FrontierFlows();
            f.Thread(low, FlowEnd.At(s.Tile, s.U, s.V, s.Steps), FrontierLaw.Watched(s.Millions * 1e6).linear, 1.5f, 0.8f, segments: 16, pulses: 0.25f);
            if (threadFilter.sharedMesh != null) Destroy(threadFilter.sharedMesh);
            threadFilter.sharedMesh = f.ToMesh("FrontierStarThread");

            // whom they are watched by: people of every land, as many from each as it has people (where followers live is not published)
            f = new FrontierFlows();
            FrontierSky.Points chance = new FrontierSky.Points((uint)s.Index + 50);
            double all = 0;
            foreach (FrontierLand.Tile t in land.Tiles) all += t.people;
            int crowd = Mathf.Clamp(Mathf.RoundToInt(s.Millions / MillionsPerFollower), 6, Application.isMobilePlatform ? Followers / 3 : Followers);
            for (int i = 0; i < crowd; i++)
            {
                double at = chance.Chance() * all;
                int tile = 0;
                while (tile < land.Tiles.Count - 1 && (at -= land.Tiles[tile].people) > 0) tile++;
                Vector2 m = Anywhere(tile, chance, 0.01f);
                f.Packets(FlowEnd.Ground(tile, m.x, m.y), FlowEnd.At(s.Tile, s.U, s.V, s.Steps), FrontierLaw.Watched(s.Millions * 1e6).linear, 1, 16 + 14 * chance.Chance(), 1.3f, 1.1f,
                    FlowRise.Straight, arc: 1.2f + 2.2f * chance.Chance(), bow: 0.5f * (chance.Chance() - 0.5f), streak: true);
            }

            if (crowdFilter.sharedMesh != null) Destroy(crowdFilter.sharedMesh);
            crowdFilter.sharedMesh = f.ToMesh("FrontierCrowd");
        }

        Card Card(Pick pick)
        {
            if (!(pick.Data is FrontierSky.Star s)) return null;
            FrontierSky.Owner o = s.Owner >= 0 ? sky.Owners[s.Owner] : null;
            string where = (s.LandSure < 0.6f ? "≈ " : "") + land.Zones[s.Zone].name;
            Card card = new Card
            {
                Title = s.Name, Subtitle = where, Accent = FrontierLaw.Watched(s.Millions * 1e6, true),
                Text = $"Watched by one person in ≈{FrontierLaw.Short(FrontierSky.Everyone / (s.Millions * 1e6))}. {(o != null ? $"One of {sky.Both} people on both ladders: watched and rich." : "Not on Forbes' list of billionaires.")}",
                Source = "Followers summed over Instagram, TikTok, YouTube and X, 2025; one person can count four times. Land and field judged by AI."
            };
            card.Row("Followers", FrontierLaw.Short(s.Millions * 1e6, 3), color: FrontierLaw.Watched(s.Millions * 1e6, true))
                .Row("Fortune", o != null ? FrontierLaw.In(FrontierLaw.Gilt, FrontierLaw.Money(o.Billions * 1e9, 3)) : "unknown", color: FrontierLaw.Capital)
                .Row("Field", (s.FieldSure < 0.6f ? "≈ " : "") + sky.Fields[s.Field]);
            if (s.Born > 0) card.Row(s.Group > 0 ? "Since" : "Born", (s.BornAssumed > 0 ? "≈" : "") + s.Born);
            if (s.Friends.Count > 0) card.Row("Mutual follows", s.Friends.Count == 1 ? "1 other star" : $"{s.Friends.Count} other stars");
            return card.Button("Go there", () => FrontierSky.GoTo(pick));
        }

        // ---------------------------------------------------------------- every frame

        void Turned(Lens to)
        {
            sky.Dark.Stale();
            if (to != Lens.Attention) Give();
        }

        /// <summary>The lands get their light back the moment the lens turns away: another part may want to change it.</summary>
        void Give()
        {
            if (quiet >= 1) return;
            quiet = 1;
            FrontierGroundLayer.Dim(this, 1);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (speckMaterial == null) return;
            if (FrontierRoot.Presence <= 0)
            {
                speckRenderer.enabled = glowRenderer.enabled = moteRenderer.enabled = grainRenderer.enabled = threadRenderer.enabled = crowdRenderer.enabled = false;
                return;
            }

            bool mine = FrontierState.Lens == Lens.Attention;
            float now = FrontierSky.Today;
            near = Mathf.MoveTowards(near, FrontierSky.Near, GraphTime.Delta);
            float want = Bright[(int)FrontierState.Lens] * now * FrontierSky.Near;
            if (goal != want) sky.Dark.Stale();
            goal = want;
            shown = Mathf.MoveTowards(shown, goal, 1.6f * GraphTime.Delta);
            dust = Mathf.MoveTowards(dust, Dust[(int)FrontierState.Lens], 1.6f * GraphTime.Delta);
            misty = Mathf.MoveTowards(misty, Misty[(int)FrontierState.Lens] * now * FrontierSky.Near, 1.2f * GraphTime.Delta);
            FrontierState.Ease(ref lens, mine);
            int on = fields.Length - 1;
            while (on >= 0 && ctx.Labels.Hovered != fields[on].Spec) on--;
            if (on != field)
            {
                field = on;
                Light();
            }

            if (mine)
            {
                quiet = Mathf.Lerp(1, Quiet, lens);
                FrontierGroundLayer.Dim(this, quiet);
            }

            float air = 1 - FrontierRoot.True;
            threadRenderer.enabled = crowdRenderer.enabled = Of(FrontierState.Picked) != null;
            speckRenderer.enabled = shown * air > 0.004f;
            glowRenderer.enabled = speckRenderer.enabled && (dust > 0.01f || threadRenderer.enabled);
            moteRenderer.enabled = misty * air > 0.004f;
            grainRenderer.enabled = lens * air > 0.004f;
            thread = Mathf.MoveTowards(thread, 1, 2.5f * GraphTime.Delta);
            sky.StarLight = goal * air;
            sky.LandLight = Mathf.Lerp(0.4f, 1, mine ? Quiet : 1);
            if (sky.Dark.Fresh) Choose();
            sky.Dark.Look(rig.Cam);
            if (shown <= 0) return;
            lights.Ease();
            speckMaterial.SetFloat(FrontierSky.AlphaId, shown);
            glowMaterial.SetFloat(FrontierSky.AlphaId, shown);
            speckMaterial.SetFloat(FrontierSky.DustId, dust);
            glowMaterial.SetFloat(FrontierSky.DustId, dust);
            moteMaterial.SetFloat(FrontierSky.AlphaId, misty);
            // the flows dim with the lands they start from: these do not step back with them
            FrontierFlows.SetAlpha(grainMaterial, Mathf.Clamp01(lens * air * now * near * (crowdRenderer.enabled ? 1 - 0.85f * thread : 1)));
            grainMaterial.SetFloat("_Boost", 1 / Mathf.Max(0.1f, quiet));
            FrontierFlows.SetAlpha(threadMaterial, thread * air);
            threadMaterial.SetFloat("_Boost", 1 / Mathf.Max(0.1f, quiet));
            FrontierFlows.SetAlpha(crowdMaterial, thread * air);
            crowdMaterial.SetFloat("_Boost", 1 / Mathf.Max(0.1f, quiet));
        }

        void OnDestroy()
        {
            FrontierState.PickedChanged -= Picked;
            FrontierState.LensChanged -= Turned;
            lights?.Dispose();
        }
    }
}
