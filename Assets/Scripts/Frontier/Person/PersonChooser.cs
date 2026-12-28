using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// All kinds of work in one field, to choose from: to the right harder to replace, up more money runs past, and each is the light of what
    /// stays with it. Firms and states, whose money no body holds, are flat rings. It hangs before the stage, which goes dark behind it.
    /// </summary>
    public sealed class PersonChooser : GraphLayer
    {
        public override int Order => 88;

        public static PersonChooser Now { get; private set; }

        /// <summary>How far the field has come, 0 to 1.</summary>
        public static float Shown { get; private set; }

        /// <summary>Radius of the light of $100,000 a year, and of a ring, in pixels of a screen 1080 high.</summary>
        const float Radius = 9.6f, RingRadius = 13;

        const int NamesWide = 40, NamesTall = 20;

        /// <summary>After a choice the chart stands so long, with the way from where one was to where one goes.</summary>
        const float Stands = 1.5f;

        /// <summary>The place in the order of drawing of the dark that hides the stage behind the chart: over everything of the graph.</summary>
        internal const int Veiled = 3600;

        sealed class Spot
        {
            public PersonNet.Work Work;

            /// <summary>On the screen, pixels from the lower left; where it would lie if no other light were near.</summary>
            public Vector2 At, Home;

            public float Size;
            public bool Ring, Named, Left;
            public Vector2 Off;

            /// <summary>Where its name lies on the screen while nothing points at it: a click on the word chooses as its light does.</summary>
            public Rect Box;
            public LabelSpec Name;
            public string Short, Long;
        }

        readonly List<Spot> spots = new List<Spot>();
        readonly LabelSpec[] edge = new LabelSpec[9];
        readonly Vector2[] edgeAt = new Vector2[9];
        readonly List<LabelSpec> all = new List<LabelSpec>();
        readonly List<float> sizes = new List<float>();
        /// <summary>The words of the one pointed at: of their own, so that they are placed before every name and none can take their room.</summary>
        LabelSpec told;

        readonly Vector2[] elsewhere = new Vector2[2];
        float larger = 1;
        Spot over, from, to;
        float since;
        bool beside;
        Transform veil;
        Material dark;
        PersonWheel.Band way;
        int wide, high;
        bool laidBeside;
        bool written;
        LabelSystem labels;
        CameraRig rig;

        static readonly string[] first =
        {
            "cashier", "giant-founder", "nvidia", "farmer-india", "hospital-nurse", "surgeon", "visa", "booking", "income-tax", "school-teacher", "ride-driver", "software-engineer", "big-firm-boss", "basketball-player", "app-maker",
            "landlord", "truck-driver", "cocoa-farmer", "blackrock", "suez-canal", "google-search", "home-carer", "hairdresser", "franchise-owner", "waiter", "garment-worker", "ai-lab-worker", "pharmacist", "store-manager", "musician",
            "member-of-congress", "financial-adviser", "mobile-money-agent", "asml", "saudi-oil", "house-agent", "us-farmer", "fast-food-worker", "call-centre-agent", "video-maker-100k"
        };

        static readonly Color bright = new Color(0.94f, 0.95f, 0.98f), plain = new Color(0.76f, 0.79f, 0.85f), quiet = new Color(0.56f, 0.59f, 0.66f), steel = new Color(0.62f, 0.68f, 0.76f), dim = new Color(0.44f, 0.46f, 0.52f);

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            Shown = 0;
            spots.Clear();
            all.Clear();
            sizes.Clear();
            larger = 1;
            over = from = to = null;
            wide = high = 0;
            written = false;
            if (PersonRoot.Stage == null) return;
            labels = ctx.Labels;
            foreach (PersonNet.Work w in PersonState.Net.Works)
            {
                if (w.flows <= 0) continue;
                Spot s = new Spot { Work = w, Ring = w.Giant, Short = w.Short ?? w.who };
                s.Name = Add(s.Short, 15, 20, plain);
                spots.Add(s);
            }

            // whose name counts first comes first
            spots.Sort((a, b) => Rank(a.Work.id).CompareTo(Rank(b.Work.id)));
            string[] words = { "anyone", "many", "few", "a few thousand", "nobody else" }, sums = { "$1,000", "$1 million", "$1 billion", "$1 trillion" };
            for (int i = 0; i < 9; i++) edge[i] = Add(i < 5 ? words[i] : sums[i - 5], 15, 12, quiet);
            for (int i = 0; i < 5; i++) edge[i].Align = TextAlignmentOptions.Center;
            // a label with no words at all is not taken in
            told = Add(" ", 15, 60, bright);
            told.Plate = new Color(0.012f, 0.016f, 0.028f, 0.94f);
            told.Fallbacks = elsewhere;
            labels.Replace(this, all);
            Veil(PersonRoot.Stage);
            way = new PersonWheel.Band(PersonRoot.Stage, "Choice", 1, Veiled + 2, false);
            Now = this;
        }

        /// <summary>A sheet of dark right behind the chart: whoever stands there, what they wear, their river and road are gone behind it.</summary>
        void Veil(Transform stage)
        {
            Mesh m = new Mesh { name = "PersonVeil" };
            m.SetVertices(new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(-1, 1, 0), new Vector3(1, 1, 0) });
            m.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0, false);
            m.bounds = new Bounds(Vector3.zero, new Vector3(400, 400, 400));
            m.UploadMeshData(true);
            dark = new Material(Shader.Find("Why/PnBand")) { name = "PersonVeil", renderQueue = Veiled };
            dark.SetFloat("_Strands", 0);
            dark.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            dark.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            dark.SetFloat("_Depth", 0);
            dark.SetFloat("_Test", (float)UnityEngine.Rendering.CompareFunction.Always);
            GameObject go = new GameObject("Veil");
            go.transform.SetParent(stage, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = dark;
            PersonRoot.Plain(r);
            go.SetActive(false);
            veil = go.transform;
        }

        /// <summary>Whose name counts first comes first.</summary>
        internal static int Rank(string id)
        {
            int i = Array.IndexOf(first, id);
            return i < 0 ? 1000 : i;
        }

        LabelSpec Add(string text, float size, float priority, Color color)
        {
            LabelSpec s = new LabelSpec { Text = text, Fixed = true, Hidden = true, OnTop = true, Candidates = false, SizePx = size, Priority = priority, Align = TextAlignmentOptions.Left, Color = color };
            all.Add(s);
            sizes.Add(size);
            return s;
        }

        // ---------------------------------------------------------------- where everything lies

        static float Unit => LabelSystem.UiScale;

        void Lay(int w, int h)
        {
            wide = w;
            high = h;
            bool tall = h > w;
            float x0 = tall ? 0.13f : 0.12f, x1 = tall ? 0.90f : 0.895f, y0 = tall ? 0.27f : 0.215f, y1 = tall ? PersonState.ChoosingBeside ? 0.755f : 0.80f : 0.865f;
            // on a tall screen the words under the chart stay over the legend, however short the screen is
            if (tall) y0 = Mathf.Max(y0, 0.035f + 330 * Unit / h);
            foreach (Spot s in spots)
            {
                s.At = s.Home = new Vector2(w * Mathf.Lerp(x0, x1, s.Work.rare / 4), h * Mathf.LerpUnclamped(y0, y1, ((float)Math.Log10(s.Work.flows) - 2.9f) / 10.6f));
                s.Size = Unit * (s.Ring ? RingRadius : Mathf.Max(2.2f, Radius * Mathf.Sqrt((float)(s.Work.keeps / 1e5))));
                s.Named = false;
            }

            // no light lies on another: they step aside a little, never far
            Vector2[] push = new Vector2[spots.Count];
            for (int round = 0; round < 160; round++)
            {
                Array.Clear(push, 0, push.Length);
                for (int i = 0; i < spots.Count; i++)
                {
                    for (int j = i + 1; j < spots.Count; j++)
                    {
                        Vector2 d = spots[i].At - spots[j].At;
                        float apart = Mathf.Max(0.01f, d.magnitude), near = spots[i].Size + spots[j].Size + 6 * Unit - apart;
                        if (near <= 0) continue;
                        d *= 0.25f * near / apart;
                        push[i] += d;
                        push[j] -= d;
                    }
                }

                for (int i = 0; i < spots.Count; i++) spots[i].At += push[i] + 0.02f * (spots[i].Home - spots[i].At);
            }

            // a name stands beside its light where there is room: to the right, to the left, above, below
            List<Rect> taken = new List<Rect>();
            // the room round a light shrinks with a small screen as the words' own distance does: else every name lies on its own light
            float m = Mathf.Min(1, Unit);
            foreach (Spot s in spots) taken.Add(new Rect(s.At.x - s.Size - 3 * m, s.At.y - s.Size * (s.Ring ? 0.5f : 1) - 3 * m, 2 * s.Size + 6 * m, 2 * s.Size * (s.Ring ? 0.5f : 1) + 6 * m));
            taken.Add(tall ? new Rect(0, h * 0.82f, w, h * 0.18f) : new Rect(0, h * 0.86f, w * 0.30f, h * 0.14f));
            for (int i = 0; i < 5; i++) edgeAt[i] = new Vector2(w * Mathf.Lerp(x0, x1, i / 4f), h * (y0 - (tall ? 0.035f : 0.045f)));
            for (int i = 0; i < 4; i++) edgeAt[5 + i] = new Vector2(24 * Unit, h * Mathf.LerpUnclamped(y0, y1, (3 * i + 0.1f) / 10.6f));
            // on a tall screen the lowest sum stands among the lowest lights: the name of a small one gives way to it
            if (tall)
            {
                float em = 15 * PersonRoot.Larger * Unit;
                taken.Add(new Rect(edgeAt[5].x - 4, edgeAt[5].y - 0.62f * em, edge[5].Text.Length * 0.55f * em + 8, 1.24f * em));
            }

            int named = 0;
            foreach (Spot s in spots)
            {
                if (named >= (tall ? NamesTall : NamesWide)) break;
                float em = 15 * PersonRoot.Larger * Unit, long_ = s.Short.Length * 0.50f * em, r = s.Size + 7 * Unit, v = s.Size * (s.Ring ? 0.5f : 1) + 13 * Unit;
                for (int k = 0; k < 4 && !s.Named; k++)
                {
                    Vector2 o = k == 0 ? new Vector2(r, 0) : k == 1 ? new Vector2(-r - long_, 0) : new Vector2(-long_ / 2, k == 2 ? v : -v);
                    Rect box = new Rect(s.At.x + o.x - 4 * m, s.At.y + o.y - 0.62f * em, long_ + 8 * m, 1.24f * em);
                    if (box.xMin < 8 || box.xMax > w - 8) continue;
                    bool free = true;
                    foreach (Rect t in taken) free &= !t.Overlaps(box);
                    if (!free) continue;
                    taken.Add(box);
                    s.Box = box;
                    s.Named = true;
                    s.Left = k == 1;
                    s.Off = new Vector2(k == 0 ? r : k == 1 ? -r : -long_ / 2, o.y) / Unit;
                    named++;
                }
            }
        }

        // ---------------------------------------------------------------- every frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now == null) return;
            this.rig = rig;
            bool on = PersonState.Choosing && PersonRoot.Stage.gameObject.activeSelf && !PersonRoot.Leaving;
            Shown = Mathf.MoveTowards(Shown, on ? 1 : 0, GraphTime.Delta / 0.55f);
            if (to != null)
            {
                // closed in the meantime: nothing is chosen; else, when the way has been seen, the choice is made
                if (!PersonState.Choosing) from = to = null;
                else if (GraphTime.Now - since >= Stands) Take(to.Work);
            }

            Drawn();
            if (Shown <= 0 && !written) return;
            if (larger != PersonRoot.Larger)
            {
                larger = PersonRoot.Larger;
                PersonRoot.Size(labels, all, sizes);
            }

            if (rig.Cam.pixelWidth != wide || rig.Cam.pixelHeight != high || laidBeside != PersonState.ChoosingBeside)
            {
                // the question whom to stand beside takes a line more over the chart
                laidBeside = PersonState.ChoosingBeside;
                Lay(rig.Cam.pixelWidth, rig.Cam.pixelHeight);
            }
            bool words = on && Shown > 0.5f;
            if (!words || over == null) told.Hidden = true;
            foreach (Spot s in spots)
            {
                bool o = s == over, marked = s == from || s == to, seen = words && (s.Named || o || marked || s.Work == PersonState.Self?.Work);
                s.Name.Hidden = !seen;
                if (!seen) continue;
                // beside somebody only a pair of hands can stand: what nobody's hands hold is dim there, and says where it leads
                bool away = Dim(s);
                LabelSpec name = s.Name;
                if (o)
                {
                    // what is no pair of hands opens in the Tree, wherever one chooses from
                    s.Long ??= s.Work.Person ? Says(s) : Says(s) + Opens(s.Work);
                    name.Hidden = true;
                    name = told;
                    name.Hidden = false;
                }

                string text = o ? s.Long : s.Short;
                if (name.Text != text) labels.SetText(name, text);
                // a name one points at stays where it is and grows there; only where the longer words would leave the picture they change sides
                // the longer words are a good part of a tall screen wide: there they take whichever side has more room
                float keeps = high > wide ? 0.5f : 0.28f;
                bool left = !s.Named ? s.At.x > (o ? 1 - keeps : 0.72f) * wide : !o ? s.Left : s.Left ? s.At.x >= keeps * wide : s.At.x > (1 - keeps) * wide;
                name.Align = left ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
                name.Data = At(s.At);
                // round the one that is pointed at, and the one who stands there now, lies a ring: their words begin beyond it
                bool ringed = o || marked || s.Work == PersonState.Self?.Work;
                float r = s.Size / Unit + 9 + (ringed ? 14 : 0);
                name.PixelOffset = !s.Named || left != s.Left ? new Vector2(left ? -r : r, 0) : s.Off + (ringed && s.Off.y == 0 ? new Vector2(left ? -14 : 14, 0) : Vector2.zero);
                name.Color = ringed ? bright : away ? dim : plain;
                if (!o) continue;
                // near the head or the foot of the picture, where the interface lies, its words step down or up
                float step = 46 * PersonRoot.Larger;
                elsewhere[0] = name.PixelOffset + new Vector2(0, s.At.y > 0.5f * high ? -step : step);
                elsewhere[1] = name.PixelOffset + new Vector2(0, s.At.y > 0.5f * high ? -2 * step : 2 * step);
            }

            for (int i = 0; i < 9; i++)
            {
                edge[i].Hidden = !words;
                if (words) edge[i].Data = At(edgeAt[i]);
            }

            if (words || written) labels.MarkDirty();
            written = words;
        }

        /// <summary>The dark behind the chart, before the eye wherever it stands; and the way from the old place to the new one.</summary>
        void Drawn()
        {
            bool on = Shown > 0.001f;
            if (veil.gameObject.activeSelf != on) veil.gameObject.SetActive(on);
            if (!on)
            {
                from = to = null;
                way.Show(false);
                return;
            }

            Camera cam = rig.Cam;
            Transform stage = PersonRoot.Stage;
            float far = 0.52f * rig.Pose.Distance, high_ = far * Mathf.Tan(0.5f * cam.fieldOfView * Mathf.Deg2Rad) * 1.05f, metre = Mathf.Max(1e-5f, stage.lossyScale.x);
            veil.position = cam.transform.position + cam.transform.forward * far;
            veil.rotation = cam.transform.rotation;
            veil.localScale = new Vector3(high_ * cam.aspect / metre, high_ / metre, 1);
            dark.SetVector(HueId, new Vector4(0.0022f, 0.0028f, 0.0048f, Mathf.SmoothStep(0, 1, Shown)));

            if (from == null)
            {
                way.Show(false);
                return;
            }

            Spot goes = to ?? arrived;
            if (goes == null) return;
            Vector2 run = goes.At - from.At;
            float length = Mathf.Max(1, run.magnitude);
            // it ends short of the two rings
            Vector2 a = from.At + run / length * Mathf.Min(from.Size + 13 * Unit, 0.4f * length), b = goes.At - run / length * Mathf.Min(goes.Size + 13 * Unit, 0.4f * length);
            Vector2 lift = new Vector2(0, Mathf.Min(0.18f * length, 90 * Unit));
            Vector3 p0 = stage.InverseTransformPoint(At(a)), p1 = stage.InverseTransformPoint(At(Vector2.Lerp(a, b, 0.33f) + lift)), p2 = stage.InverseTransformPoint(At(Vector2.Lerp(a, b, 0.67f) + lift)), p3 = stage.InverseTransformPoint(At(b));
            float px = Mathf.Max(1e-3f, PersonRoot.PixelsPerMetre(p0)), wide_ = 4.5f * Unit / px;
            // the stage is turned down behind the chart, and with it all that is drawn in it: make up for that
            way.Lay(p0, p1, p2, p3, wide_, wide_, bright, 0.9f * Mathf.SmoothStep(0, 1, Shown) / Mathf.Max(0.02f, PersonRoot.Show.x), Mathf.SmoothStep(0, 1, (GraphTime.Now - since) / 0.6f), length / (260 * Unit));
        }

        static readonly int HueId = Shader.PropertyToID("_Hue");

        /// <summary>Where the way led, while the chart goes away.</summary>
        Spot arrived;

        /// <summary>A kind of work has been chosen: whoever stands there does it now, or somebody who does it stands beside them.</summary>
        void Take(PersonNet.Work w)
        {
            arrived = to;
            to = null;
            if (beside)
            {
                PersonState.Stand(w);
                PersonState.Choose(false);
            }
            else FrontierState.Picked = PersonRoot.Does(w);
        }

        /// <summary>What a light says when one points at it: how much stays of what runs past, and how deep the moat is.</summary>
        static string Says(Spot s)
        {
            PersonNet.Work w = s.Work;
            int n = PersonLaw.Stay(w.share);
            string stays = n > 0 ? $"{n} of 100 {(n == 1 ? "stays" : "stay")}" : "less than 1 of 100 stays", moat = PersonWords.Moat(w.Moat.word, w.Moat.years);
            return $"{w.Title ?? w.Short}\n<size=84%><alpha=#B4>{stays}: \u2248{PersonWords.Dollars(w.keeps)} a year\n{moat}";
        }

        /// <summary>What a click on what is no pair of hands leads to, by the crown's own name: what is counted there is that of all of its kind.</summary>
        static string Opens(PersonNet.Work w)
        {
            ChainNet.Node node = ChainState.Net.Of(w.at);
            return node == null ? "\nopens in the Tree" : $"\nopens {ChainWords.Call(node)} in the Tree";
        }

        /// <summary>A place before the stage that is seen at this point of the screen.</summary>
        Vector3 At(Vector2 screen) => rig.Cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 0.5f * rig.Pose.Distance));

        /// <summary>The lights themselves, among those of the stage.</summary>
        public void Draw(PersonCast cast)
        {
            if (Shown <= 0 || rig == null) return;
            float on = Mathf.SmoothStep(0, 1, Shown) / Mathf.Max(0.02f, PersonRoot.Show.x);
            Transform stage = PersonRoot.Stage;
            for (int i = 0; i < spots.Count; i++)
            {
                Spot s = spots[i];
                Vector3 at = stage.InverseTransformPoint(At(s.At));
                float px = Mathf.Max(1e-3f, PersonRoot.PixelsPerMetre(at)), more = s == over ? 1.35f : 1;
                if (s.Ring) cast.Light(PersonGlow.Loop, at, s.Size / px, s.Work.kind == "state" ? steel : FrontierLaw.Capital, (Dim(s) ? 0.35f : 0.95f) * on * more, 0, 0, i);
                else
                {
                    double k = s.Work.keeps;
                    float r = Mathf.Max(s.Size, 2.2f * Unit), gold = k > PersonState.Net.GoldFrom ? Mathf.Sqrt((float)((k - PersonState.Net.GoldFrom) / k)) : 0;
                    cast.Light(PersonGlow.Pool, at, r / px, default, 0.95f * on * more, 0, gold, i);
                }

                if (s == over || s == from || s == to || s.Work == PersonState.Self?.Work) cast.Light(PersonGlow.Ring, at, (s.Size + 10 * Unit) / 0.82f / px, bright, 0.75f * on, 0, 0, i);
            }
        }

        // ---------------------------------------------------------------- choosing

        static bool Dim(Spot s) => PersonState.ChoosingBeside && !s.Work.Person;

        /// <summary>What lies under a point of the screen, if anything; a click takes it.</summary>
        public bool Hit(Vector2 screen, bool act)
        {
            // while the way of a choice is shown there is nothing more to choose
            if (to != null) return true;
            Spot best = null;
            float least = float.PositiveInfinity;
            foreach (Spot s in spots)
            {
                float d = Mathf.Max(0, (s.At - screen).magnitude - s.Size);
                if (d >= least || d > 18 * Unit) continue;
                least = d;
                best = s;
            }

            // off every light, the word under the pointer is the one meant
            if (least > 4 * Unit)
            {
                foreach (Spot s in spots)
                {
                    if (!s.Named || !s.Box.Contains(screen)) continue;
                    best = s;
                    break;
                }
            }

            over = best;
            if (best == null || !act) return best != null;
            over = null;
            PersonNet.Work w = best.Work;
            if (!w.Person)
            {
                // nobody's hands: one goes to its crown on the Tree
                ChainNet.Node node = ChainState.Net.Of(w.at);
                PersonState.Choose(false);
                if (node != null) FrontierState.Picked = ChainLayer.PickOf(node);
            }
            else if (PersonState.Self?.Work == w) PersonState.Choose(false);
            else
            {
                from = spots.Find(x => x.Work == PersonState.Self?.Work);
                (to, since, beside) = (best, GraphTime.Now, PersonState.ChoosingBeside);
                if (from == null) Take(w);
            }

            return true;
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
            Shown = 0;
        }
    }
}
