using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What is written into the sky of those who are seen: its steps of ten, how many are up there, what it pays, where one's own light
    /// hangs, and what becomes of a post. Every post is sent from here; the points themselves are <see cref="PersonSkyLayer"/>.
    /// </summary>
    public sealed class PersonSeen : GraphLayer
    {
        public override int Order => 88;

        public static PersonSeen Now { get; private set; }

        /// <summary>Where a post can go: how long its fall takes on the stage.</summary>
        static readonly (string name, float seconds)[] places = { ("Instagram", 8.6f), ("X", 5.6f), ("YouTube", 13.0f) };

        /// <summary>Where the last post went.</summary>
        static int place;

        /// <summary>Seconds a post is in the air.</summary>
        public static float Lasts => places[place].seconds;

        /// <summary>How many see an average post there.</summary>
        public static double Views
        {
            get
            {
                double v = PersonNet.Fame.Beside(PersonState.Net.Seen.viewsPerPost, places[place].name);
                return v > 0 ? v : PersonNet.Fame.Beside(PersonState.Net.Seen.viewsPerPost, "Instagram");
            }
        }

        const int Steps = PersonRoot.Steps;

        readonly LabelSpec[] followers = new LabelSpec[Steps], pays = new LabelSpec[Steps];
        LabelSpec shift, whose, famous, nobody, post, sinks, further;
        readonly List<LabelSpec> all = new List<LabelSpec>();
        readonly List<float> sizes = new List<float>();
        float larger = 1;
        readonly string[] furtherText = new string[Steps + 1];
        readonly double[] pay = new double[Steps];
        readonly double[] count = new double[Steps];
        string nameText, shiftText, postText;
        int said = -1, saidPlace = -1;
        LabelSystem labels;
        bool dirty, open;

        static readonly Color bright = new Color(0.94f, 0.95f, 0.98f), quiet = new Color(0.72f, 0.75f, 0.82f), money = new Color(0.62f, 0.74f, 1f);

        const string Small = "\n<size=84%><alpha=#B4>";

        static double Of(int step) => Math.Pow(10, 3 + step);

        static string Followers(int step) => step < 3 ? Of(step).ToString("N0", System.Globalization.CultureInfo.InvariantCulture) : step == 3 ? "1 million" : "10 million followers";

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            all.Clear();
            sizes.Clear();
            larger = 1;
            open = false;
            said = saidPlace = -1;
            place = 0;
            if (PersonRoot.Stage == null) return;
            labels = ctx.Labels;
            PersonNet.Fame fame = PersonState.Net.Seen;
            for (int i = 0; i < Steps; i++)
            {
                int to = i + 1;
                foreach (double[] a in fame.accounts)
                {
                    if (Math.Abs(a[0] / Of(i) - 1) < 0.01) count[i] = a[1];
                }

                pay[i] = i == 0 ? 0 : i == Steps - 1 ? 0 : fame.Pays(Of(i));
                // one name for a step: how many followers, and under it how many accounts stand there
                followers[i] = Add(Followers(i) + Small + $"\u2248{PersonWords.Count(count[i])}{(i == Steps - 1 ? " accounts" : "")}", 16, 8, TextAlignmentOptions.Left, bright, () => PersonRoot.ClimbTo(to));
                pays[i] = Add(pay[i] > 0 ? $"\u2248{PersonWords.Dollars(pay[i])} a year" : " ", 15, 7, TextAlignmentOptions.Right, money);
            }

            // of a hundred on one step, how many stand on the next, or get there within a year where somebody followed them
            string Share(double of) => of >= 0.095 ? $"{100 * of:0}" : $"\u2248{Math.Max(1, Math.Round(100 * of)):0}";
            double[] climb = new double[2];
            for (int i = 0; i < Math.Min(2, fame.climb.Length); i++) climb[i] = Convert.ToDouble(fame.climb[i][1], System.Globalization.CultureInfo.InvariantCulture);
            furtherText[1] = $"Of 100 who are up here{Small}{Share(count[1] / Math.Max(1, count[0]))} have ten times as many followers";
            furtherText[2] = $"Of 100 who are up here{Small}{Share(climb[0])} get to the next step within a year";
            furtherText[3] = $"Of 100 who are up here{Small}{Share(climb[1])} gets to the next step within a year";
            furtherText[4] = $"Of 100 who are up here{Small}{Share(count[4] / Math.Max(1, count[3]))} have ten times as many followers";
            furtherText[5] = $"Only a few lights{Small}and much black between them";

            shift = Add(" ", 15, 8, TextAlignmentOptions.Right, money);
            whose = Add(" ", 16, 9, TextAlignmentOptions.Right, bright);
            famous = Add("The famous" + Small + "a few points; a great name lasts for decades", 16, 5, TextAlignmentOptions.Center, bright);
            nobody = Add("Nearly everybody" + Small + "is seen only by people they know", 16, 6, TextAlignmentOptions.Left, bright);
            post = Add(" ", 16, 8, TextAlignmentOptions.Left, bright, () => place = (place + 1) % places.Length);
            sinks = Add("Who stops, sinks", 15, 5, TextAlignmentOptions.Left, quiet);
            further = Add(" ", 17, 9, TextAlignmentOptions.Left, bright);
            labels.Replace(this, all);
            Now = this;
        }

        /// <summary>One of the words of this sky.</summary>
        internal static bool Says(LabelSpec s) => Now != null && Now.open && Now.all.Contains(s);

        LabelSpec Add(string text, float size, float priority, TextAlignmentOptions align, Color color, Action click = null)
        {
            LabelSpec s = new LabelSpec { Text = text, Fixed = true, Hidden = true, OnTop = true, Candidates = false, SizePx = size, Priority = priority, Align = align, Color = color, OnClick = click };
            all.Add(s);
            sizes.Add(size);
            return s;
        }

        void Put(LabelSpec s, bool on, string text, Vector3 stage, float x = 0, float y = 0)
        {
            Vector3 at = PersonRoot.Stage.TransformPoint(stage);
            Vector2 off = new Vector2(x, y);
            if (s.Hidden == on)
            {
                s.Hidden = !on;
                dirty = true;
            }

            if (!on) return;
            if (text != null && s.Text != text) labels.SetText(s, text);
            if ((s.Data - at).sqrMagnitude < 1e-14f && s.PixelOffset == off) return;
            s.Data = at;
            s.PixelOffset = off;
            dirty = true;
        }

        /// <summary>How much of all this is there.</summary>
        static float On => PersonState.Beside == null && PersonState.Self != null ? PersonRoot.Door(Lens.Attention) * PersonRoot.Came(2.6f, 3.6f) : 0;

        /// <summary>Where the money of a step hangs: near the right edge of the picture, at the height of its followers.</summary>
        static Vector3 Bead(float y) => PersonRoot.Across(PersonRoot.Upright ? 0.80f : 0.895f, y);

        /// <summary>One's own light: beside the head, at the height of one's followers.</summary>
        static Vector3 Own(PersonSelf s) => new Vector3(PersonCast.Now?.Two[0].Up.Place.x ?? 0, PersonLaw.Height(s.Followers) + 0.05f * lifted, 0) + new Vector3(-0.45f, 0, 0);

        /// <summary>Each post lifts one's own light a little; without one it sinks by a hair.</summary>
        static float lifted;

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now == null) return;
            bool on = PersonRoot.Stage.gameObject.activeSelf && !PersonRoot.Leaving && !PersonState.Choosing && On > 0.4f;
            if (!on)
            {
                if (!open) return;
                open = false;
                foreach (LabelSpec l in all) l.Hidden = true;
                labels.MarkDirty();
                return;
            }

            open = true;
            dirty = false;
            if (larger != PersonRoot.Larger)
            {
                larger = PersonRoot.Larger;
                PersonRoot.Size(labels, all, sizes);
            }

            PersonSelf s = PersonState.Self;
            float since = GraphTime.Now - PersonState.PostedAt;

            // while one looks on, one post goes up after another
            if (!s.Asleep && !s.Owns && PersonRoot.Door(Lens.Attention) > 0.95f && since > Lasts + 1.2f && PersonRoot.Climb < 0.5f) PersonState.Post();
            lifted = Mathf.MoveTowards(lifted, since < 20 ? 1 : -1, GraphTime.Delta / (since < 20 ? 1.5f : 14));
            if (said != PersonState.Version || saidPlace != place)
            {
                said = PersonState.Version;
                saidPlace = place;
                nameText = (s.You ? "You" : "Their name") + Small + (s.Own == null ? "\u2248" : "") + $"{PersonWords.Count(s.Followers)} followers";
                shiftText = $"\u2248{PersonWords.Dollars(s.Keeps)} a year" + Small + (s.You ? "your work, on the ground" : "their work, on the ground");
                double minutes = PersonNet.Fame.Beside(PersonState.Net.Seen.halfLifeMinutes, places[place].name);
                string gone = minutes < 90 ? $"{minutes:0} minutes" : minutes < 2880 ? $"{Math.Round(minutes / 60):0} hours" : $"{Math.Round(minutes / 1440):0} days";
                postText = "One lucky post" + Small + $"after {gone} on {places[place].name}\nhalf of it is gone";
            }

            bool tall = PersonRoot.Upright, ground = PersonRoot.Climb < 0.3f;
            float edge = tall ? 0.03f : 0.0125f;
            for (int i = 0; i < Steps; i++)
            {
                float y = PersonLaw.Height(Of(i));
                Put(followers[i], true, null, PersonRoot.Across(edge, y));
                Put(pays[i], pay[i] > 0 && !tall, null, Bead(y), pay[i] > 0 ? -10 - Mathf.Round(PersonLaw.Pool(pay[i]) * PersonRoot.PixelsPerMetre(Bead(y)) / LabelSystem.UiScale) : 0);
            }

            // on a wide screen they stand over their light: the buttons at the foot reach nearly to it
            Put(shift, ground, shiftText, Bead(tall ? 0.05f : 0.42f), tall ? -40 : -20);
            Put(whose, ground, nameText, Own(s), -14);
            Put(famous, !tall, null, PersonRoot.Across(0.58f, 6.12f));
            Put(nobody, ground && !tall, null, PersonRoot.Across(edge, 0.66f));
            Put(post, ground && since > 2.6f && since < Lasts + 1, postText, tall ? PersonRoot.Across(0.157f, PersonLaw.Height(3200)) : PersonRoot.Across(0.553f, PersonLaw.Height(6000)));
            // the head of the picture says it too: where helpers speak it steps back
            Put(sinks, !tall && !PersonState.Agents, null, Falling(1), 12);
            int step = Mathf.RoundToInt(PersonRoot.Climb);
            Put(further, step > 0 && Mathf.Abs(PersonRoot.Climb - step) < 0.1f, furtherText[step], new Vector3(tall ? -0.6f : 0.55f, PersonLaw.Height(Of(Mathf.Max(0, step - 1))) + 0.30f, 0));
            if (dirty) labels.MarkDirty();
        }

        /// <summary>The way of one who stopped: from the top of it (0) down to where they are now (1).</summary>
        static Vector3 Falling(float part)
        {
            float t = Mathf.Repeat(FlowClock.Wrapped / 26, 1), y = 5.25f - 1.15f * t * t;
            Vector3 a = PersonRoot.Across(0.635f, 5.0f);
            return new Vector3(a.x + 0.10f * Mathf.Sin(3 * t) * part, Mathf.Lerp(5.25f, y, part), 0);
        }

        /// <summary>The single lights among all the points: one's own, the money, the one who falls.</summary>
        public void Draw(PersonCast cast)
        {
            float on = On * (PersonState.Choosing ? 0.05f : 1);
            PersonSelf s = PersonState.Self;
            if (on <= 0.01f || s == null) return;
            Color white = FrontierLaw.Attention;
            Light(cast, PersonGlow.Point, Own(s), 0.10f, white, on * PersonRoot.Ground);
            for (int i = 0; i < Steps; i++)
            {
                if (pay[i] > 0) Light(cast, PersonGlow.Pool, Bead(PersonLaw.Height(Of(i))), PersonLaw.Pool(pay[i]), default, on);
            }

            Vector2 r = PersonLaw.Heart(s.Keeps, PersonState.Net.GoldFrom);
            float ground = Mathf.Clamp01(1 - PersonRoot.Climb);
            cast.Light(PersonGlow.Pool, Bead(0.05f), r.x, default, on * ground, 0, r.y / Mathf.Max(1e-4f, r.x), 9);
            for (int k = 0; k < 9; k++)
            {
                float part = 1 - k / 9f;
                Light(cast, PersonGlow.Point, Falling(part), k == 0 ? 0.075f : 0.030f, white, on * (k == 0 ? 0.8f : 0.34f * part));
            }
        }

        static void Light(PersonCast cast, PersonGlow what, Vector3 at, float radius, Color colour, float on) => cast.Light(what, at, radius, colour, on, 0, 0, 3);

        void OnDestroy()
        {
            if (Now == this) Now = null;
        }
    }
}
