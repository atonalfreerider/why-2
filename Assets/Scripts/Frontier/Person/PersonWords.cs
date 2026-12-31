using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// What is written on the stage of one person: who they are, how much stays and what keeps others from their place, what runs on, the
    /// crown it comes from, what they put out, what may come of it. All by rule from <see cref="PersonNet"/>; at most one number a line,
    /// and "≈" before what is worked out. While somebody stands there the sentence, the questions and the key at the screen's edge are theirs.
    /// </summary>
    public sealed class PersonWords : GraphLayer
    {
        public override int Order => 88;

        public static PersonWords Now { get; private set; }

        /// <summary>The names beside one river: who, what stays, what runs on.</summary>
        sealed class Names
        {
            public LabelSpec Who, Stay, Run, Crown;
        }

        readonly Names[] two = { new Names(), new Names() };
        LabelSpec child, causes, may, wear, compare, past, thing, payer, queue;
        readonly LabelSpec[] rootNames = new LabelSpec[PersonThreads.Causes];
        LabelSpec[] outs, years, places;
        readonly List<LabelSpec> all = new List<LabelSpec>();
        readonly List<float> sizes = new List<float>();
        float larger = 1;
        ModeWords own, before;
        int said = -1, saidLives = -1;
        bool open, dirty, saidTall;
        LabelSystem labels;

        static readonly CultureInfo En = CultureInfo.InvariantCulture;
        static readonly Color Name = new Color(0.94f, 0.95f, 0.98f), Quiet = new Color(0.72f, 0.75f, 0.82f);

        /// <summary>The second line of a name: smaller and quieter; and only quieter.</summary>
        const string Small = "\n<size=86%>" + Soft, Soft = "<alpha=#E6>";

        /// <summary>The one number of a picture, much larger than what is said about it.</summary>
        static string Big(string number) => $"<size=135%><b>{number}</b></size>";

        /// <summary>On a screen held upright: where the dark begins under the words at its head, and where it ends over those at its foot, units from the top and (below 0) from the bottom.</summary>
        internal const float Head = 282, Foot = -320;

        /// <summary>Metres beyond the near bank at which the line of a year ends and the year is written.</summary>
        internal const float Past = 0.06f;

        // ---------------------------------------------------------------- how things are said

        /// <summary>"$100,000", "$8.9 million", "$720 billion": two digits.</summary>
        public static string Dollars(double usd)
        {
            double v = Math.Abs(usd);
            if (v < 0.5) return "$0";
            double p = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1);
            v = Math.Round(v / p) * p;
            string s = v < 1e6 ? v.ToString("N0", En) : v < 1e9 ? (v / 1e6).ToString("0.#", En) + " million" : v < 1e12 ? (v / 1e9).ToString("0.#", En) + " billion" : (v / 1e12).ToString("0.#", En) + " trillion";
            return (usd < 0 ? "-$" : "$") + s;
        }

        internal static string Count(double n)
        {
            if (n < 100) return n.ToString("0", En);
            double p = Math.Pow(10, Math.Floor(Math.Log10(n)) - 1);
            n = Math.Round(n / p) * p;
            return n < 1e6 ? n.ToString("N0", En) : n < 1e9 ? (n / 1e6).ToString("0.#", En) + " million" : (n / 1e9).ToString("0.#", En) + " billion";
        }

        /// <summary>"11 of 100 stay", or "1 of 2,400 stays".</summary>
        public static string Stays(PersonSelf s)
        {
            string about = s.Pulled || s.Own != null ? "\u2248" : "";
            if (s.Asleep && !s.Owns) return "Nothing stays here";
            int n = PersonLaw.Stay(s.Share);
            return n > 0 ? $"{about}{n} of 100 {(n == 1 ? "stays" : "stay")}" : $"\u22481 of {Count(1 / Math.Max(1e-12, s.Share))} stays";
        }

        /// <summary>The same as <see cref="Stays"/>, said of the money: "1 of every 100 dollars that run past".</summary>
        static string RunPast(PersonSelf s)
        {
            string about = s.Pulled || s.Own != null ? "\u2248" : "";
            int n = PersonLaw.Stay(s.Share);
            return n > 0 ? $"{about}{n} of every 100 dollars that run past" : $"\u22481 of every {Count(1 / Math.Max(1e-12, s.Share))} dollars that run past";
        }

        /// <summary>What a night brings: whoever has little is not told a rounded nothing.</summary>
        static string Nightly(double dollars) => dollars < 0.15 ? "a few cents" : dollars < 0.95 ? "less than a dollar" : "\u2248" + Dollars(dollars);

        /// <summary>How deep a moat is, in the words of the whole app: "≈ deep moat, ≈ 5 years" is how long a newcomer would need. Nobody measured it.</summary>
        internal static string Moat(string word, float years) => word == "deep" ? "\u2248\u00A0deep moat, " + Span(years) : word == "shallow" ? "\u2248\u00A0shallow moat, " + Span(years) : "\u2248\u00A0no moat";

        /// <summary>What keeps others from this place: by name, and how deep it is, in lines of so many letters.</summary>
        static string MoatOf(PersonSelf s, int most)
        {
            string says = s.Work.Moat.says;
            if (Mathf.Abs(s.Rarer) > 0.25f && PersonState.Net.RareIs.Length > 4) says = Could(s.Rare, "could do this work");
            // what the rings round their neck are, in the words of the crowns on the Tree; the reason stands before it, not as its end
            // past the rings that are drawn a ring is no longer a year: nothing is said of them
            string rows = s.MoatIs == "none" || Mathf.RoundToInt(s.MoatYears) > PersonMoat.MostYears ? "" : "\n<alpha=#B0>" + Wrapped("each ring is a year that a rival with enough money would need", most);
            // on the Tree farming as a whole has none, and this farm has one: without why, the two would seem to say different things
            string trade = "";
            if (s.MoatIs != "none" && s.Work.at == "farmers" && ChainField.Now?.OfFirm(s.Work.at) is ChainField.Moat whole && !whole.Any && !string.IsNullOrEmpty(whole.says))
                trade = "\n<alpha=#B0>" + Wrapped("the whole trade has \u2248\u00A0no moat: " + whole.says, most);
            return $"<alpha=#FF>{Moat(s.MoatIs, s.MoatYears)}{Soft}\n{Wrapped(says, most)}{rows}{trade}";
        }

        /// <summary>Years that were judged, as the whole app says them: whole ones from two on.</summary>
        static string Span(float years) =>
            years < 0.9f ? "≈ months" : years < 1.35f ? "≈ a year" : years < 1.75f ? "≈ 1½ years" : years < 40 ? $"≈ {Mathf.RoundToInt(years)} years" : "≈ a life";

        /// <summary>Breaks a text at its spaces into as few lines as so many letters allow, all about as long.</summary>
        static string Wrapped(string text, int most)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= most + 4) return text;
            StringBuilder b = new StringBuilder(text);
            int lines = Mathf.CeilToInt(text.Length / (float)most), from = 0;
            for (int k = lines; k > 1; k--)
            {
                int want = from + (text.Length - from) / k, best = -1;
                for (int i = from + 1; i < text.Length; i++)
                {
                    if (text[i] == ' ' && (best < 0 || Mathf.Abs(i - want) < Mathf.Abs(best - want))) best = i;
                }

                if (best < 0) break;
                b[best] = '\n';
                from = best + 1;
            }

            return b.ToString();
        }

        /// <summary>About how many units of the interface the longest line of a text is broad.</summary>
        internal static float Broad(string text, float size)
        {
            float most = 0, now = 0, scale = 1;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<')
                {
                    int end = text.IndexOf('>', i);
                    if (string.CompareOrdinal(text, i, "<size=", 0, 6) == 0) scale = SizeAt(text, i);
                    i = end < 0 ? text.Length : end;
                }
                else if (c == '\n') now = 0;
                else most = Mathf.Max(most, now += scale);
            }

            return most * size * 0.52f;
        }

        /// <summary>About how many units of the interface a text is high: the lines after the first are smaller.</summary>
        static float High(string text, float size)
        {
            // each line as high as the size it begins in
            float high = 0, scale = 1;
            bool begins = true;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<' && string.CompareOrdinal(text, i, "<size=", 0, 6) == 0) scale = SizeAt(text, i);
                if (c == '<')
                {
                    int end = text.IndexOf('>', i);
                    i = end < 0 ? text.Length : end;
                }
                else if (c == '\n')
                {
                    if (begins) high += scale;
                    begins = true;
                }
                else if (begins) (high, begins) = (high + scale, false);
            }

            return 1.2f * size * Mathf.Max(1, high);
        }

        /// <summary>The part of the label's size that a size tag at this place asks for.</summary>
        static float SizeAt(string text, int i)
        {
            float n = 0;
            for (int k = i + 6; k < text.Length && char.IsDigit(text[k]); k++) n = 10 * n + (text[k] - '0');
            return n > 0 ? n / 100 : 1;
        }

        /// <summary>What a thing they put out pays, and when.</summary>
        static string Pays(PersonNet.Output o, PersonSelf s)
        {
            if (o.id == "kin-care") return "unpaid,\nlasts longest";
            if (s.Owns && o.id == s.Work.First) return "pays day and night";
            if (o.fails >= 0.999f) return "never paid";
            if (o.id == "founder-share") return "3 of 4 get nothing";
            if (o.id == "good-name") return "lifts the price of all else";
            if (!(o.until > 0)) return "pays at once";
            return (o.fails > 0.5f ? "may pay in " : "pays in ") + Span(o.until.Value);
        }

        static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        static string Lower(string s) => char.ToLowerInvariant(s[0]) + s.Substring(1);

        /// <summary>"You", "A woman of 34", or whoever does this work.</summary>
        internal static string NameOf(PersonSelf s) => s.You ? "You" : s.Own != null ? Capital(s.Own.Who) : s.Work.Title;

        /// <summary>What somebody does who has a name of their own here.</summary>
        static string DoesWhat(PersonSelf s) => s.Saver ? "living from savings" : "as " + Lower(s.Work.Title);

        /// <summary>What they do, as it is called for them: whoever works shifts works shifts, a farmer has a harvest.</summary>
        static string Called(PersonNet.Output o, PersonSelf s) => o.id == s.Work.First ? s.Work.Called : o.Called;

        /// <summary>How fast a place grows, in words.</summary>
        static string Grows(PersonNet.Centre c)
        {
            if (c.id == "ai-tools") return "4 times as large in ten months";
            if (c.growth is float g)
            {
                if (g < -0.005f) return $"shrinks {-100 * g:0}% a year";
                return g < 0.02f ? "hardly grows" : g > 0.95f ? "doubles in a year" : $"grows {100 * g:0}% a year";
            }

            return c.nextShare is float n ? n < 0 ? $"{-100 * n:0}% fewer jobs in ten years" : $"{100 * n:0}% more jobs in ten years" : null;
        }

        /// <summary>What the lives ahead are counted into, ten years on.</summary>
        static string Counted(PersonLives l, bool tall) => tall
            ? $"\u2248 in ten years, of 100:\n{l.More} keep twice as much,\n{l.Same} about as much,\n{l.Less} less" + (l.Gone > 0 ? $",\n{l.Gone} no longer alive" : "")
            : $"\u2248 in ten years, of 100: {l.More} keep twice as much,\n{l.Same} about as much, {l.Less} less" + (l.Gone > 0 ? $",\n{l.Gone} no longer alive" : "");

        // ---------------------------------------------------------------- the words at the screen's edge

        static string Say(string plain, string bright) => $"{plain}\n<b><cspace=-0.04em><color=#FFFFFF>{bright}</color></cspace></b>";

        static readonly string[] Lines =
        {
            Say("Money runs through every mind.", "What runs past, and who\nelse could do it, decide\nwhat stays."), Say("What a mind holds, stays.", "The rest runs on and pays everyone else."),
            Say("Change what runs past,\nor who else could do it.", "See what stays."), Say("Each step up, ten times the followers.", "Who stops, sinks."),
            Say("Each road is a way their life could go.", "The broader it is, the likelier.")
        };

        // on a tall screen both halves of the first sentence have room in one line
        static readonly string Broadly = Say("Money runs through every mind.", "What runs past, and who else\ncould do it, decide what stays.");

        static string First => PersonRoot.Upright ? Broadly : Lines[0];

        static readonly string Mine = Say("Each road is a way your life could go.", "The broader it is, the likelier."), Either = Say("Each road is a way a life could go.", "The broader it is, the likelier."), Night = Say("Asleep, the mind holds nothing.", "Only what they own goes on."), Dry = Say("What is owned catches by itself.", "It pays while they sleep."), Choose = Say("Up: more money runs past.", "To the right: harder to replace."), Whom = Say("Beside whom?\nUp: more money runs past.", "To the right: harder to replace."),
            Beside = Say("The same day, two rivers.", "What each mind holds, stays."), Slice = Say("One works with one mind.", "One owns a share of what others do."),
            Errands = Say("Helpers run the errands.", "A person still says yes."), ErrandsMine = Say("Helpers run your errands.", "You still say yes.");

        static string firm;
        static int firmOf = -1;

        /// <summary>Of whoever owns a share of a giant firm: how many of its parts in a hundred, from the data.</summary>
        static string Firm(PersonSelf s)
        {
            int of = s.Work.Parts * 2 + (s.You ? 1 : 0);
            if (of != firmOf) (firmOf, firm) = (of, Say("Many do the work.", $"{(s.You ? "You own" : "One owns")} {s.Work.Parts} of 100 parts of it."));
            return firm;
        }

        static readonly string[] Much = { "Who stands here?", "What stays in the mind?", "Why does so much stay?", "Who sees them?", "What may come?" },
            Little = { "Who stands here?", "What stays in the mind?", "Why does so little stay?", "Who sees them?", "What may come?" },
            MuchMine = { "Who stands here?", "What stays in your mind?", "Why does so much stay?", "Who sees you?", "What may come?" },
            LittleMine = { "Who stands here?", "What stays in your mind?", "Why does so little stay?", "Who sees you?", "What may come?" },
            Both = { "Who stands here?", "What stays in the mind?", "Why does one keep more?", "Who sees them?", "What may come?" },
            Nights = { "Who sleeps here?", "What stays in the mind?", "What stays at night?", "Who sees them?", "What may come?" },
            NightsMine = { "Who sleeps here?", "What stays in your mind?", "What stays at night?", "Who sees you?", "What may come?" };

        static readonly (string word, Color color, bool loose)[] Key =
        {
            ("Things", GraphStyle.Matter, false), ("Care", GraphStyle.Life, false), ("Knowledge", GraphStyle.Humans, false), ("Keeps more than 9 in 10 people", FrontierLaw.Capital, false)
        };

        static readonly (string word, Color color, bool loose)[] SeenKey = { ("Seen", FrontierLaw.Attention, false), ("Paid for it", GraphStyle.Humans, false) };

        static string Sentence()
        {
            if (PersonDrivesLayer.CleanMode) return PersonDrivesLayer.CleanSentence();
            PersonSelf s = PersonState.Self;
            if (s == null) return First;
            if (PersonState.Choosing) return PersonState.ChoosingBeside ? Whom : Choose;
            int door = (int)FrontierState.Lens;
            // after one thing more the sentence says what it changed
            if ((door == 0 || door == (int)Lens.Future) && PersonState.Beside == null && !s.Asleep && PersonMade.Says(s) is string made) return made;
            if (door == 0 && PersonState.Beside != null) return s.Owns != PersonState.Beside.Owns ? Slice : Beside;
            // while helpers are out the picture is about them
            if (door == 0 && PersonAgents.Speaks) return s.You ? ErrandsMine : Errands;
            if (door == 0) return s.Work.Parts > 0 ? Firm(s) : s.Owns ? Dry : s.Asleep ? Night : First;
            return door != (int)Lens.Future ? Lines[door] : PersonState.Beside != null ? Either : s.You ? Mine : Lines[door];
        }

        /// <summary>Whether the roots carry their names: the line at the edge then says how to read their thickness.</summary>
        static bool rootsNamed;

        Vector2 rootsHead;

        static string LightIs()
        {
            if (PersonDrivesLayer.CleanMode)
                return FrontierState.Lens == Lens.Future
                    ? "800 simulated life paths — breadth shows probability"
                    : "5 fears into limbic brain · 5 desires from frontal cortex";
            if (PersonState.Choosing) return "The light is what stays in a year";
            if (rootsNamed) return "The thicker a root, the more it explains.";
            // at the first glance of a share the picture is the crown, and the line says how to read it
            PersonSelf one = PersonState.Self;
            if (one != null && one.Work.Parts > 0 && PersonState.Beside == null && FrontierState.Lens == Lens.People) return one.You ? "The crown is the firm. Gold is what you own of it." : "The crown is the firm. Gold is what they own of it.";
            switch (FrontierState.Lens)
            {
                case Lens.Attention: return "Each point is 1,000 accounts";
                case Lens.Future: return "Worked out from many Americans' lives. One person can be far off.";
                case Lens.Power: return PersonState.Self != null && PersonState.Self.Pulled ? "Worked out from 42 kinds of work. One person can be four times off." : "The river, rarity and the land explain 86 of 100 of the differences.";
                default:
                    if (PersonState.Self == null || PersonLaw.Points(PersonState.Self.Keeps) <= 0) return "Each strand is 1 of every 100 dollars that run past";
                    return "Each golden point overhead is what a cashier keeps in a year";
            }
        }

        /// <summary>Takes the edge of the screen for the one who stands there, or gives it back to the Tree.</summary>
        void Take(bool on)
        {
            ModeWords[] words = FrontierMode.Words;
            int why = (int)Mode.Why;
            if (on && words[why] != own)
            {
                before = words[why];
                own = new ModeWords
                {
                    Sentence = Sentence, Light = LightIs, Key = () => FrontierState.Lens == Lens.Attention ? SeenKey : Key, Questions = Much, Aside = () => true, YearNote = () => "",
                    Years = before?.Years, Stops = before?.Stops, Find = Find
                };
                words[why] = own;
            }
            else if (!on && own != null && words[why] == own)
            {
                words[why] = before;
                own = null;
            }
        }

        /// <summary>Somebody has no place on the Tree itself: the stage takes the camera; everything else is where the Tree has it.</summary>
        (Vector3 at, float distance)? Find(Pick pick) => pick != null && pick.Kind == PersonState.Kind ? null : before?.Find?.Invoke(pick);

        // ---------------------------------------------------------------- the names on the stage

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            all.Clear();
            sizes.Clear();
            larger = 1;
            open = false;
            own = before = null;
            rootsNamed = false;
            if (PersonRoot.Stage == null) return;
            labels = ctx.Labels;
            Hairs();
            PersonNet net = PersonState.Net;
            for (int i = 0; i < 2; i++)
            {
                // alone: another work, and the handles; beside each other the words over each head put the handles on them
                bool pair = i == 1;
                two[i].Who = Add(20, 9, TextAlignmentOptions.Center, () =>
                {
                    if (pair) PersonHandles.Take(PersonState.Self);
                    else PersonState.Choose(true, false);
                });
                two[i].Stay = Add(17, 8, TextAlignmentOptions.Left, () => PersonHandles.Take(pair ? PersonState.Beside : PersonState.Self));
                two[i].Run = Add(16, 5, TextAlignmentOptions.Center);
                two[i].Crown = Add(16, 6, TextAlignmentOptions.Right, PersonRoot.Leave);
            }

            child = Add(16, 5, TextAlignmentOptions.Left);
            causes = Add(15, 3, TextAlignmentOptions.Left, () => PersonThreads.Now?.Press());
            for (int i = 0; i < rootNames.Length; i++) (rootNames[i] = Add(16, 7, TextAlignmentOptions.Right)).Color = Color.white;
            may = Add(16, 7, TextAlignmentOptions.Center, () => FrontierState.Lens = Lens.Future);
            wear = Add(15, 6, TextAlignmentOptions.Left);
            past = Add(18, 8, TextAlignmentOptions.Left);
            thing = Add(16, 7, TextAlignmentOptions.Center);
            payer = Add(15, 5, TextAlignmentOptions.Center);
            queue = Add(15, 5, TextAlignmentOptions.Center);
            compare = Add(17, 7, TextAlignmentOptions.Center, () =>
            {
                if (like != null) FrontierState.Picked = PersonRoot.PickOf(like);
            });
            outs = new LabelSpec[net.Outputs.Count];
            for (int i = 0; i < outs.Length; i++)
            {
                int at = i;
                outs[i] = Add(15, 4, TextAlignmentOptions.Left, () => PersonState.Output(at, !PersonState.Self.Does[at]));
            }

            years = new LabelSpec[3];
            for (int i = 0; i < 3; i++) years[i] = Add(14, 7, TextAlignmentOptions.Center);
            places = new LabelSpec[3];
            for (int i = 0; i < 3; i++) places[i] = Add(15, 3, TextAlignmentOptions.Right);
            ctx.Labels.Replace(this, all);
            Register(net);
            Now = this;
        }

        LabelSpec Add(float size, float priority, TextAlignmentOptions align, Action click = null)
        {
            LabelSpec s = new LabelSpec { Text = " ", Fixed = true, Hidden = true, OnTop = true, Candidates = false, SizePx = size, Priority = priority, Align = align, Color = Name, OnClick = click };
            all.Add(s);
            sizes.Add(size);
            return s;
        }

        // ---------------------------------------------------------------- the thin lines from a name to its root

        Canvas hairs;
        readonly Image[] hair = new Image[PersonThreads.Causes + 5];

        void Hairs()
        {
            if (hairs == null) hairs = UiFactory.CreateCanvas("Root names", 1, transform);
            for (int i = 0; i < hair.Length; i++)
            {
                if (hair[i] != null) continue;
                hair[i] = UiFactory.Rect(hairs.transform, "Hairline").gameObject.AddComponent<Image>();
                hair[i].raycastTarget = false;
                hair[i].enabled = false;
            }
        }

        /// <summary>A line between two places of the picture, in units from the left and the top; light 0: none.</summary>
        void Hair(int i, Vector2 from, Vector2 to, float light)
        {
            Image line = hair[i];
            bool on = light > 0.02f;
            if (line.enabled != on) line.enabled = on;
            if (!on) return;
            float scale = LabelSystem.UiScale / Mathf.Max(1e-4f, hairs.scaleFactor), high = GraphRoot.Instance.Rig.Cam.pixelHeight / LabelSystem.UiScale;
            Vector2 a = new Vector2(from.x, high - from.y) * scale, d = new Vector2(to.x, high - to.y) * scale - a;
            line.color = new Color(1, 1, 1, light);
            line.rectTransform.Place(Vector2.zero, new Vector2(0, 0.5f), a, new Vector2(d.magnitude, 1.4f));
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// Each name of what made them stands at the far end of its own root, at its left, with a hairline to it. None is written unless all
        /// five ends are on the picture, above the words at its foot: a name that had to step aside would stand at another root.
        /// </summary>
        void RootNames(PersonCast cast, bool on, bool tall)
        {
            PersonThreads roots = PersonThreads.Now;
            float low = GraphRoot.Instance.Rig.Cam.pixelHeight / LabelSystem.UiScale + (tall ? Foot : -140), above = 0;
            for (int i = 0; on && i < rootNames.Length; i++)
            {
                Vector2 end = PersonRoot.Seen(cast.Two[0].Head + roots.End[i]);
                on = end.x > 60 && end.x < PersonRoot.Width && end.y < low + 20;
            }

            rootsNamed = on;
            for (int i = 0; i < rootNames.Length; i++)
            {
                if (!on)
                {
                    Put(rootNames[i], false, null, default, Vector2.zero);
                    Hair(i, default, default, 0);
                    continue;
                }

                Vector2 end = PersonRoot.Seen(cast.Two[0].Head + roots.End[i]);
                // one under the other, in the roots' order
                Vector2 name = new Vector2(end.x - (tall ? 22 : 30), Mathf.Max(end.y - 8, above + (tall ? 30 : 33)));
                float broad = Broad(PersonThreads.Cause(i), 16 * larger);
                // off the end of any side twig
                for (int k = 0; k < rootNames.Length; k++)
                {
                    Vector2 twig = PersonRoot.Seen(cast.Two[0].Head + roots.Twig[k]);
                    if (twig.x > name.x - broad - 8 && twig.x < name.x + 10 && Mathf.Abs(twig.y - name.y) < 15) name.x = twig.x - 12;
                }

                // and under the heads of those who wait or work behind, never across one
                for (int k = 0; k < PersonCast.Bystanders; k++)
                {
                    if (!cast.Reaches(k, out Vector3 top, out Vector3 neck)) continue;
                    Vector2 crownAt = PersonRoot.Seen(top), foot = PersonRoot.Seen(neck);
                    float tallAs = foot.y - crownAt.y;
                    if (name.x > crownAt.x - 0.45f * tallAs && name.x - broad < crownAt.x + 0.45f * tallAs && name.y > crownAt.y - 12 && name.y < foot.y + 0.15f * tallAs + 12) name.y = foot.y + 0.15f * tallAs + 14;
                }

                above = name.y;
                // on a wide screen "What made them" stands over its names, clear of the rings
                if (i == 0) rootsHead = name + new Vector2(85, -34);
                Put(rootNames[i], true, PersonThreads.Cause(i), PersonRoot.Spot(name.x, name.y), Vector2.zero);
                Hair(i, name + new Vector2(5, 0), end + new Vector2(-2, 0), 0.5f * roots.Shows);
            }
        }

        /// <summary>A place for words that begin there and are so wide: moved to the left as far as it takes to end before the rings of the moat.</summary>
        static Vector3 ClearOfRings(Vector3 stage, float wide)
        {
            PersonCast cast = PersonCast.Now;
            if (cast == null || !cast.Moat.Stands(0)) return stage;
            float outer = cast.Moat.Outer(0, out Vector3 middle), left = float.MaxValue;
            Vector2 p = PersonRoot.Seen(stage);
            for (int i = 0; i < 48; i++)
            {
                float round = Mathf.PI / 24 * i;
                Vector2 rim = PersonRoot.Seen(middle + outer * new Vector3(Mathf.Cos(round), 0, Mathf.Sin(round)));
                if (Mathf.Abs(rim.y - p.y) < 24) left = Mathf.Min(left, rim.x);
            }

            float x = p.x + wide + 14 > left ? left - wide - 14 : p.x;
            if (cast.Child > 0.5f)
            {
                Vector2 top = PersonRoot.Seen(cast.SmallTop), neck = PersonRoot.Seen(cast.SmallNeck);
                float round = 0.45f * (neck.y - top.y);
                if (p.y > top.y - 16 && p.y < neck.y + 30 && x + wide > neck.x - round - 8 && x < neck.x + round) x = neck.x - round - wide - 14;
            }

            return x < p.x ? PersonRoot.Spot(x, p.y) : stage;
        }

        static readonly Vector2[] banks = new Vector2[3];

        /// <summary>Whether the river of money is drawn across a part of the picture, units from the left and the top.</summary>
        static bool River(Rect part)
        {
            PersonRiverLayer river = PersonRiverLayer.Now;
            PersonCast cast = PersonCast.Now;
            if (river == null || cast == null) return false;
            Vector3 head = cast.Two[0].Head;
            bool run = false;
            for (float u = 0; u < 14; u += u < 3 ? 0.14f : 0.35f)
            {
                PersonRiverLayer.Way(u, head.x, 1, out Vector3 at, out Vector3 across, out float wide, out float shines);
                if (shines < 0.15f)
                {
                    run = false;
                    continue;
                }

                at = PersonRiverLayer.OnStage(at, u, head.z);
                Vector3 half = across * (0.5f * river.Own.Breadth * wide);
                for (int k = 0; k < 3; k++)
                {
                    Vector2 now = PersonRoot.Seen(at + half * (k - 1)), was = run ? banks[k] : now;
                    for (int i = 1; i <= 5; i++)
                        if (part.Contains(Vector2.Lerp(was, now, 0.2f * i))) return true;
                    banks[k] = now;
                }

                run = true;
            }

            return false;
        }

        /// <summary>How far down from beside its crown each name of a place that grows stands, and where it stands in this frame.</summary>
        readonly float[] placeDown = new float[3];
        readonly Rect[] placeRect = new Rect[3];

        static readonly float[] Downs = { 0, 34, -34, 52, -52, 70, -70 };

        /// <summary>A name of a place stands beside its crown: a little lower or higher where the river or another such name lies.</summary>
        float Down(int i, float left, float middle)
        {
            float wide = Broad(placeText[i], 15 * larger), deep = 34 * larger;
            bool Free(float down)
            {
                Rect r = new Rect(left, middle + down - deep / 2, wide, deep);
                for (int k = 0; k < i; k++)
                    if (placeRect[k].Overlaps(r)) return false;
                return !River(r);
            }

            if (!Free(placeDown[i]))
            {
                placeDown[i] = 0;
                foreach (float down in Downs)
                {
                    if (!Free(down)) continue;
                    placeDown[i] = down;
                    break;
                }
            }

            placeRect[i] = new Rect(left, middle + placeDown[i] - deep / 2, wide, deep);
            return placeDown[i];
        }

        // ---------------------------------------------------------------- a dark place for the words of each of two

        /// <summary>Where the words of two, and what is said of both, were put: so far from where they are wished, and the room they take.</summary>
        readonly Vector2[] moved = new Vector2[4];
        readonly Rect[] taken = new Rect[4];
        readonly bool[] chosen = new bool[4];
        readonly float[] poor = new float[4];
        /// <summary>How much was asked of the place that was found: it is judged by that, so that it is not looked for again and again.</summary>
        readonly int[] held = new int[4];

        /// <summary>All that words must not lie on, as it is on the picture in this frame: the two rivers, piece by piece, and round things.</summary>
        const int Pieces = 64;
        readonly Vector2[,] bankLeft = new Vector2[2, Pieces + 1], bankRight = new Vector2[2, Pieces + 1];
        readonly bool[,] bankLit = new bool[2, Pieces + 1];
        readonly List<Vector3> round = new List<Vector3>(512), leaves = new List<Vector3>(256);

        void Around(PersonCast cast)
        {
            round.Clear();
            leaves.Clear();
            Array.Clear(bankLit, 0, bankLit.Length);
            float unit = LabelSystem.UiScale;

            void Disc(Vector3 at, float metres)
            {
                Vector2 p = PersonRoot.Seen(at);
                round.Add(new Vector3(p.x, p.y, metres * PersonRoot.PixelsPerMetre(at) / unit));
            }

            PersonRiverLayer river = PersonRiverLayer.Now;
            for (int i = 0; i < 2; i++)
            {
                PersonCast.One o = cast.Two[i];
                if (o.Self == null || river == null) continue;
                float broad = PersonLaw.Breadth(o.Self.Flows);
                PersonRiver drawn = i == 0 ? river.Own : river.Other;
                for (int k = 0; k <= Pieces; k++)
                {
                    drawn.Course(k, Pieces, out Vector3 way, out Vector3 half, out float light);
                    bankLeft[i, k] = PersonRoot.Seen(way - half);
                    bankRight[i, k] = PersonRoot.Seen(way + half);
                    bankLit[i, k] = light > 0.12f;
                }

                // and what runs on behind the head
                for (float back = 0.15f; back <= 2.6f; back += 0.1f)
                {
                    float out_ = 0.27f + 0.66f * Mathf.Max(back - 0.22f, 0), spread = Mathf.Lerp(0.14f, 0.46f * broad, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.30f, 1.4f, back)));
                    float y = o.Head.y - 0.30f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.70f, 1.5f, back));
                    for (int side = -1; side <= 1; side += 2)
                        for (int k = 0; k <= 2; k++) Disc(new Vector3(o.Head.x + side * (out_ + 0.3f * k * spread), y, o.Head.z - back), 0.08f);
                }

                // the points that rise at the right of a head that has much
                Vector2 crown = PersonRoot.Seen(o.Body.Top);
                for (int k = 0; FrontierState.Lens != Lens.Future && PersonLaw.Points(o.Self.Keeps) > 0 && k <= 9; k++) round.Add(new Vector3(crown.x + 64, crown.y - 20 * k, 9));
                Disc(Vector3.Lerp(o.Body.Top, o.Body.Neck, 0.3f), 0.18f);
                Disc(Vector3.Lerp(o.Body.Top, o.Body.Neck, 0.75f), 0.14f);
                if (cast.Moat.Stands(i))
                {
                    float outer = cast.Moat.Outer(i, out Vector3 middle);
                    for (int k = 0; k < 32; k++) Disc(middle + outer * new Vector3(Mathf.Cos(Mathf.PI / 16 * k), 0, Mathf.Sin(Mathf.PI / 16 * k)), 0.05f);
                }
            }

            for (int i = 0; i < PersonCast.Bystanders; i++)
                if (cast.By(i, out Vector3 stands, out float grown)) Disc(stands, 0.3f * grown);
            for (int i = 0; i < PersonCast.Waiting; i++)
                if (cast.Waits(i, out Vector3 top)) Disc(top - Vector3.up * 0.15f, 0.17f);
            PersonSkyLayer sky = PersonSkyLayer.Now;
            // a ring of fire only: a few points stand like beads and have their own place above
            for (int i = 0; sky != null && sky.GoldRadius > 0 && cast.Two[0].Self != null && PersonLaw.Points(cast.Two[0].Self.Keeps) >= 60 && i < 48; i++)
                Disc(sky.GoldAt + sky.GoldRadius * new Vector3(Mathf.Cos(Mathf.PI / 24 * i), 0, Mathf.Sin(Mathf.PI / 24 * i)), 0.06f);
            PersonFieldLayer field = PersonFieldLayer.Now;
            for (int w = 0; field != null && FrontierState.Lens == Lens.Future && w < PersonRoads.Ways; w++)
            {
                for (float z = 0; z <= PersonRoads.Far; z += 0.12f)
                {
                    if (!field.Road(w, z, out Vector3 at, out float half)) break;
                    Disc(at, half);
                }
            }

            ChainGpu tree = ChainGpu.Now;
            for (int i = 0; tree != null && i < tree.At.Length; i++)
            {
                if (tree.Reach[i] <= 0.001f) continue;
                Vector3 at = PersonRoot.OnStage(tree.At[i]);
                Vector2 p = PersonRoot.Seen(at);
                leaves.Add(new Vector3(p.x, p.y, tree.Reach[i] * PersonRoot.Scale * PersonRoot.PixelsPerMetre(at) / unit));
            }
        }

        /// <summary>
        /// Whether words that take such a part of the picture would end well inside it and lie on nothing: with less asked for, on the
        /// crowns of the Tree, which are faint, and with nothing at all asked for, only on no other words.
        /// </summary>
        bool IsDark(int i, Rect r, int asked = 2)
        {
            bool tall = PersonRoot.Upright;
            float high = GraphRoot.Instance.Rig.Cam.pixelHeight / LabelSystem.UiScale;
            // the heading takes the upper left, the interface the foot
            if (r.xMin < 16 || r.xMax > PersonRoot.Width - 16 || r.yMin < (tall ? Head + 8 : r.xMin < 660 ? 185 : 64) || r.yMax > high + (tall ? Foot + 12 : -150)) return false;
            // the panel of the viewer's own numbers takes the lower half of a tall screen
            if (tall && PersonRoot.Aside > 0.5f && r.yMax > 0.52f * high) return false;
            for (int k = 0; k < i; k++)
                if (taken[k].Overlaps(r)) return false;
            // of two on a tall screen the first keeps to its side, so that there is room left for the other
            if (i == 0 && tall && PersonState.Beside != null && r.xMax > 0.57f * PersonRoot.Width) return false;
            if (asked == 0) return true;
            bool Hits(List<Vector3> discs)
            {
                foreach (Vector3 c in discs)
                {
                    float x = Mathf.Clamp(c.x, r.xMin, r.xMax) - c.x, y = Mathf.Clamp(c.y, r.yMin, r.yMax) - c.y;
                    if (x * x + y * y < c.z * c.z) return true;
                }

                return false;
            }

            if (Hits(round) || asked == 2 && Hits(leaves)) return false;

            for (int w = 0; w < 2; w++)
            {
                for (int k = 1; k <= Pieces; k++)
                {
                    if (!bankLit[w, k] || bankLeft[w, k].x < -5000 || bankLeft[w, k - 1].x < -5000) continue;
                    float top = 1e5f, foot = -1e5f;
                    Edge(bankLeft[w, k - 1], bankLeft[w, k]);
                    Edge(bankRight[w, k - 1], bankRight[w, k]);
                    if (top < r.yMax && foot > r.yMin) return false;

                    void Edge(Vector2 p, Vector2 q)
                    {
                        if (Mathf.Max(p.x, q.x) < r.xMin || Mathf.Min(p.x, q.x) > r.xMax) return;
                        float run = q.x - p.x, first = 0, last = 1;
                        if (Mathf.Abs(run) > 0.01f)
                        {
                            float a = Mathf.Clamp01((r.xMin - p.x) / run), b = Mathf.Clamp01((r.xMax - p.x) / run);
                            (first, last) = (Mathf.Min(a, b), Mathf.Max(a, b));
                        }

                        float one = Mathf.Lerp(p.y, q.y, first), other = Mathf.Lerp(p.y, q.y, last);
                        top = Mathf.Min(top, Mathf.Min(one, other));
                        foot = Mathf.Max(foot, Mathf.Max(one, other));
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// The middle of words so large: where they are wished if it is dark there, else the nearest dark place, higher rather than lower;
        /// it is kept as long as it stays dark. Where there is none at all they stay where they are wished.
        /// </summary>
        Vector2 Dark(int i, Vector2 want, float wide, float deep, bool ahead)
        {
            Rect At(Vector2 off) => new Rect(want.x + off.x - wide / 2 - 6, want.y + off.y - deep / 2 - 4, wide + 12, deep + 8);
            if (chosen[i] && IsDark(i, At(moved[i]), held[i])) poor[i] = 0;
            else
            {
                poor[i] += GraphTime.Delta;
                if (!chosen[i] || poor[i] > 0.3f)
                {
                    Vector2 best = default;
                    float least = float.MaxValue;
                    // under it only where nothing over it or beside it is free; looked ahead the roads lie there
                    for (int asked = 2; asked >= 0 && least == float.MaxValue; asked--)
                    {
                        held[i] = asked;
                        for (int y = -20; y <= (ahead && asked == 2 ? 2 : 24); y++)
                        {
                            for (int x = -16; x <= 16; x++)
                            {
                                Vector2 off = new Vector2(20 * x, 20 * y);
                                float cost = Mathf.Abs(off.x) + (off.y < 0 ? -off.y : 1.6f * off.y);
                                if (cost >= least || !IsDark(i, At(off), asked)) continue;
                                (best, least) = (off, cost);
                            }
                        }
                    }

                    (moved[i], chosen[i], poor[i]) = (best, true, 0);
                }
            }

            taken[i] = At(moved[i]);
            return want + moved[i];
        }

        /// <summary>Somebody can be looked up by the name of their work.</summary>
        static void Register(PersonNet net)
        {
            List<Pick> list = new List<Pick>();
            foreach (PersonNet.Work w in net.Works)
            {
                if (w.Person) list.Add(PersonRoot.PickOf(w));
            }

            FrontierSearchables.Register("work", () => list);
        }

        /// <summary>To which side of its place a name is written; it is laid anew when that changes.</summary>
        void Side(LabelSpec s, TextAlignmentOptions align)
        {
            if (s.Align == align) return;
            s.Align = align;
            labels.SetText(s, " ");
        }

        /// <summary>Whether a place is seen on the face. No name lies there: turned to the front by hand, what stands behind the head would.</summary>
        static bool OnFace(Vector3 stage)
        {
            PersonCast cast = PersonCast.Now;
            if (cast?.Two[0].Self == null) return false;
            PersonHead head = cast.Two[0].Body;
            Vector2 p = PersonRoot.Seen(stage), top = PersonRoot.Seen(head.Top), chin = PersonRoot.Seen(head.Chin);
            float high = chin.y - top.y, middle = 0.5f * (top.x + PersonRoot.Seen(head.Eyes).x);
            return p.y > top.y + 0.1f * high && p.y < chin.y && Mathf.Abs(p.x - middle) < 0.36f * high;
        }

        void Put(LabelSpec s, bool on, string text, Vector3 stage, Vector2 off)
        {
            on &= !string.IsNullOrEmpty(text) && !OnFace(stage);
            Vector3 at = PersonRoot.Stage.TransformPoint(stage);
            if (s.Hidden == on)
            {
                s.Hidden = !on;
                dirty = true;
            }

            if (!on) return;
            if (s.Text != text) labels.SetText(s, text);
            if ((s.Data - at).sqrMagnitude > 1e-14f || s.PixelOffset != off)
            {
                s.Data = at;
                s.PixelOffset = off;
                dirty = true;
            }
        }

        /// <summary>Whether the name of an output is written now, and to the left of its light.</summary>
        internal bool Shows(int output, out bool left)
        {
            LabelSpec l = output < outs.Length ? outs[output] : null;
            left = l != null && l.Align == TextAlignmentOptions.Right;
            return l != null && !l.Hidden;
        }

        /// <summary>The outputs whose names are on the picture just now, a bit for each: a name can be asked for and find no room.</summary>
        int drawn;

        internal bool Written(int output) => (drawn & 1 << output) != 0;

        /// <summary>Whether an output is one of the few that are named where one asks what may come, and which of them from the left.</summary>
        static bool Chance(int output, PersonSelf s, out int rank)
        {
            rank = 0;
            PersonFieldLayer field = PersonFieldLayer.Now;
            if (s == null || field == null) return false;
            for (int i = 0; i <= output; i++)
            {
                string id = PersonState.Net.Outputs[i].id;
                bool named = (field.Moves(i) || id == s.Work.First) && !(id == "kin-care" && s.Does[i]);
                if (i == output) return named;
                if (named) rank++;
            }

            return false;
        }

        /// <summary>Where the light of an output stands: over the water, in the direction that is its own.</summary>
        public static Vector3 Light(int output)
        {
            PersonNet.Output o = PersonState.Net.Outputs[output];
            PersonSelf s = PersonState.Self;
            Vector2 d = PersonLaw.Direction(o.id) * Mathf.Deg2Rad;
            // whoever owns stands beside the river, not in it: half way between them and its middle
            Vector3 at = new Vector3(0, 0.45f, 0.55f) + 1.4f * new Vector3(Mathf.Sin(d.x) * Mathf.Sin(d.y), Mathf.Sin(d.x) * Mathf.Cos(d.y), Mathf.Cos(d.x));
            // where the roads ahead are looked at, whatever would hang in their way goes up over them
            // (on an upright screen the roads stand higher in the picture)
            float over = PersonRoot.Upright ? 1.80f : 1.45f;
            float far = PersonRoot.Door(Lens.Future);
            if (at.x > -1.0f && at.x < 0.9f && at.y < over - 0.2f && at.z > 0.4f) at.y = Mathf.Lerp(at.y, over + 0.25f * PersonLaw.Chance(output, 49), far);
            // the few chances that are named there stand in one row over the roads, inside the picture; upright, one under the other
            if (far > 0 && PersonState.Beside == null && Chance(output, s, out int rank))
                at = Vector3.Lerp(at, PersonRoot.Upright ? PersonRoot.Spot(PersonRoot.Width * 0.56f, 300 + 54 * rank) : PersonRoot.Spot(PersonRoot.Width * (0.34f + 0.14f * rank), 168 + 40 * (rank % 2)), far);
            return at;
        }

        string sliceText, stayText, runText, crownText, crownName, mayText, roadsText, whoText, wearText, compareText, pastText, payerText, queueText;
        /// <summary>The same for the first glance on a tall screen, where there is room for little: their name, how much stays, and the moat.</summary>
        string shortText;
        float shortWide, shortHigh;
        float stayWide, stayHigh, crownWide, crownHigh, wearWide, compareWide, compareHigh, runWide, pastWide, pastHigh, wearHigh, mayWide, mayHigh;
        readonly string[] twoText = new string[2], twoMay = new string[2], pointText = new string[2];

        /// <summary>The kind of work that a pulled one has become like.</summary>
        PersonNet.Work like;

        /// <summary>What they put out: by name, and with what it pays.</summary>
        readonly string[] outName = new string[16], outText = new string[16], placeText = new string[3];
        float placeWide;

        /// <summary>The texts, written again only when something about them has changed.</summary>
        void Write(PersonSelf s, bool tall)
        {
            PersonNet net = PersonState.Net;
            float size = PersonRoot.Larger;
            whoText = Wrapped(NameOf(s), tall ? 17 : 28) + (s.Own != null ? Small + Wrapped(DoesWhat(s), tall ? 20 : 34) : "")
                // looked up from a past year of the Tree
                + (float.IsNaN(UI.FrontierSearch.CameFrom) ? "" : Small + "today");
            string sum = $"\u2248{Dollars(s.Keeps)} a year";
            sliceText = s.Work.Parts > 0 ? $"{(s.You ? "Your" : "Their")} share" : null;
            stayText = s.Asleep && !s.Owns
                ? Big(Stays(s)) + Small + (s.Does[net.Out("capital").Index] ? $"savings bring {Nightly(s.Saved * 0.067 / 365)} a night" : "until they wake")
                : s.Work.Parts > 0 ? Big(sum) + "\n<size=86%>" + Wrapped(RunPast(s), tall ? 24 : 30) + "\n" + MoatOf(s, tall ? 19 : 30)
                : Big(Stays(s)) + "\n" + sum + "\n<size=86%>" + MoatOf(s, tall ? 19 : 30);
            stayWide = Broad(stayText, 17 * size);
            stayHigh = High(stayText, 17 * size);
            // of the owner of a share only what it pays: at the foot the long block would lie on the roots
            shortText = s.Asleep && !s.Owns ? null : s.Work.Parts > 0 ? Big(sum) + $"\n<size=86%>{Moat(s.MoatIs, s.MoatYears)}"
                : s.Owns ? null : Wrapped(NameOf(s), 20) + "\n" + Big(Stays(s)) + $"\n{sum}\n<size=86%>{Moat(s.MoatIs, s.MoatYears)}";
            // on a tall screen this card is read first: that farming as a whole has no moat is said here, not only two steps further on
            if (tall && shortText != null && s.MoatIs != "none" && s.Work.at == "farmers" && s.Work.Moat.says.Contains("land") && ChainField.Now?.OfFirm(s.Work.at) is ChainField.Moat trade && !trade.Any)
                shortText += "\nthe trade has \u2248\u00A0no moat,\ngood land has";
            shortWide = shortText != null ? Broad(shortText, 17 * size) : 0;
            shortHigh = shortText != null ? High(shortText, 17 * size) : 0;
            int n = PersonLaw.Stay(s.Share);
            runText = s.Asleep && !s.Owns ? "100 run on" : n > 0 ? $"{100 - n} run on" + Small + "and pay everyone and everything else" : "The rest runs on" + Small + "and pays everyone and everything else";
            runWide = Broad(runText, 16 * size);
            ChainNet.Node crown = PersonRoot.Crown();
            string flows = "\u2248" + Dollars(s.Flows), whom = s.You ? "you" : s.Own != null || s.Owns ? "them" : "each " + Short(s.Work.Title);
            crownName = crown?.Brief;
            crownText = crown == null ? flows + " a year" + Small + Wrapped("runs past " + whom, 22) : crown.Brief + Small + (s.Work.stock ? "a pile of savings,\nnot a year's flow" : $"{flows} a year\nruns past {whom}");
            crownWide = Broad(tall ? crownName ?? "" : crownText, 16 * size);
            crownHigh = High(tall ? crownName ?? "" : crownText, 16 * size);
            // where one looks into the mind: how much runs past, what that is, and who counted it
            // upright beside an owner's head there is only a narrow column: the same words in more lines
            bool parted = tall && s.Owns;
            pastText = (s.Work.stock ? flows + (parted ? "\nlies there" : " lies there") : flows + (parted ? " a year\nruns past" : " a year runs past")) + Small + Wrapped(s.Work.flowIs, parted ? 20 : 38) + (tall || s.Pulled || s.Own != null ? "" : "\n<alpha=#99>" + Wrapped(s.Work.source, 46));
            pastHigh = High(pastText, 18 * size);
            // on a tall screen it comes in over the roots, and they are bright
            causes.Plate = tall ? new Color(0.012f, 0.016f, 0.028f, 0.82f) : default;
            pastWide = Broad(pastText, 18 * size);
            PersonLives lives = PersonFieldLayer.Now?.Of(s);
            mayText = lives == null ? null : "What may come" + Small + Counted(lives, tall);
            roadsText = lives == null ? null : "What may come" + Small + "\u2248 in ten years, on " + PersonLives.Lives.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture) + " lives worked out";
            mayWide = mayText != null ? Broad(mayText, 16 * size) : 0;
            mayHigh = mayText != null ? High(mayText, 16 * size) : 0;
            for (int i = 0; i < net.Outputs.Count; i++)
            {
                PersonNet.Output o = net.Outputs[i];
                outName[i] = Called(o, s);
                outText[i] = outName[i] + Small + Pays(o, s) + (PersonState.Touched == i && !string.IsNullOrEmpty(o.needs) ? "\n" + Wrapped("needs " + o.needs, tall ? 26 : 34) : "") + (PersonState.Agents && PersonAgents.Carries(o.id) ? "\n" + PersonAgents.Carried : "");
            }

            payerText = s.Work.Person ? Capital(s.River > 0.45f ? s.Work.Many : s.Work.Payer) : null;
            queueText = net.RareIs.Length > 4 ? Capital(HowMany(net.RareIs[Mathf.Clamp(Mathf.RoundToInt(s.Rare), 0, 4)])) + " could do this work" : null;
            ChainField.Moat m = s.Work.Moat;
            like = PersonState.Beside == null && s.Pulled ? net.Like(s.Rare, s.Flows, s.Work) : null;
            compareText = like != null ? "Now much like " + Lower(like.Title) + Small + "go there" : null;
            PersonSelf b = PersonState.Beside;
            for (int i = 0; i < 2; i++)
            {
                PersonSelf p = i == 0 ? s : b;
                twoText[i] = p == null || b == null ? null : Wrapped(NameOf(p), tall ? 20 : 30) + "\n" + Big(Stays(p)) + (p.Owns ? ", day and night" : "") + $"<size=86%>{Soft}\n\u2248{Dollars(p.Keeps)} a year\n<alpha=#FF>{Moat(p.MoatIs, p.MoatYears)}";
                PersonLives ways = b == null ? null : PersonFieldLayer.Now?.Of(p);
                twoMay[i] = p == null || b == null ? null : Wrapped(NameOf(p), tall ? 20 : 30) + (ways != null ? Small + Counted(ways, true) : "");
                int points = p == null || b == null ? 0 : PersonLaw.Points(p.Keeps);
                pointText[i] = points <= 0 ? null : "Each golden point" + Small + $"is what a cashier keeps in a year:\n{(points < 100 ? "" : "\u2248")}{Count(points)} of them";
            }

            if (b != null)
            {
                PersonSelf less = b.Keeps < s.Keeps ? b : s, more = less == b ? s : b;
                double kept = more.Keeps / Math.Max(1, less.Keeps), past = more.Flows / Math.Max(1, less.Flows);
                string who = more.You ? "you" : more.Own != null ? "them" : "the " + Short(more.Work.Title);
                compareText = past > 3 ? $"\u2248{Count(past)} times as much{Small}runs past {who}" : kept > 1.3 ? $"\u2248{(kept < 10 ? kept.ToString("0.#", En) : Count(kept))} times as much{Small}stays with {who}" : "About as much" + Small + "stays with both";
            }

            compareWide = compareText != null ? Broad(compareText, 17 * size) : 0;
            compareHigh = compareText != null ? High(compareText, 17 * size) : 0;
            wearText = By(m.by, s.MoatIs == "none") + Small + Wrapped(m.wears, tall ? 22 : 32);
            wearWide = Broad(wearText, 15 * size);
            wearHigh = High(wearText, 15 * size);
        }

        static float bankFor = float.NaN, rareFor = float.NaN;
        static string bankSays, rareSays;

        /// <summary>What the ring at the bank says; where two stand, in one line.</summary>
        internal static string BankSays(PersonSelf s)
        {
            bool alone = PersonState.Beside == null;
            float key = s.River + (alone ? 0 : 100);
            if (key == bankFor) return bankSays;
            bankFor = key;
            return bankSays = Mathf.Abs(s.River) < 0.02f ? "More runs past" : $"{Capital(Times(s.River))} runs past" + (s.River > 0.45f && alone ? Small + "through a machine that serves many at once" : "");
        }

        /// <summary>What the ring at the fingers says; where two stand, in one line.</summary>
        internal static string RareSays(PersonSelf s)
        {
            bool alone = PersonState.Beside == null;
            float key = s.Rare + (s.Rarer == 0 ? 100 : 0) + (alone ? 0 : 1000);
            if (key == rareFor) return rareSays;
            rareFor = key;
            string[] rare = PersonState.Net.RareIs;
            return rareSays = s.Rarer == 0 || rare.Length < 5 ? "Harder to replace" : Capital($"{(Mathf.Abs(s.Rarer) >= 0.95f ? $"{Mathf.Abs(s.Rarer):0.#} " + (Mathf.Abs(s.Rarer) < 1.05f ? "step " : "steps ") : "")}{(s.Rarer > 0 ? "harder" : "easier")} to replace") +
                (alone ? Small + Could(s.Rare, "could do it") : "");
        }

        /// <summary>Who could: "few could do it: years of study, or a licence".</summary>
        static string Could(float rare, string what)
        {
            string s = PersonState.Net.RareIs[Mathf.Clamp(Mathf.RoundToInt(rare), 0, 4)];
            int cut = s.IndexOfAny(new[] { ':', ',' });
            if (cut < 0 && s.EndsWith(" today", StringComparison.Ordinal)) cut = s.Length - 6;
            return cut < 0 ? s + " " + what : s.Substring(0, cut) + " " + what + s.Substring(cut);
        }

        /// <summary>How many, without what it takes: "few", "anyone".</summary>
        static string HowMany(string rare)
        {
            int cut = rare.IndexOfAny(new[] { ':', ',' });
            return cut < 0 ? rare : rare.Substring(0, cut);
        }

        /// <summary>What the ring round the head says.</summary>
        internal static string NightSays(PersonSelf s) => s.Asleep ? "Wake up" : "Night";

        /// <summary>What wears a moat down: from above, from below, from a state, from others who want the place. Where there is none, what presses in.</summary>
        static string By(string by, bool open)
        {
            switch (by)
            {
                case "technology": return open ? "Machines press in" : "Technology wears it";
                case "environment": return "The ground shifts";
                case "rules": return open ? "Rules change" : "Rules wear it";
                case "rivals": return open ? "Others press in" : "Rivals wear it";
                default: return "Nothing wears it";
            }
        }

        /// <summary>Whoever does this work, within a line: "a nurse", "a founder".</summary>
        internal static string Someone(PersonNet.Work w)
        {
            string s = Lower(w.Title);
            if (s.StartsWith("someone", StringComparison.Ordinal)) return "someone " + Lower(w.Short);
            int who = s.IndexOf(" who ", StringComparison.Ordinal), with = s.IndexOf(" with ", StringComparison.Ordinal), cut = who > 0 ? who : with;
            return cut > 0 ? s.Substring(0, cut) : s;
        }

        static string Short(string title)
        {
            string s = title.StartsWith("A ") ? title.Substring(2) : title.StartsWith("An ") ? title.Substring(3) : title.StartsWith("The ") ? title.Substring(4) : title;
            int of = s.IndexOf(" in ", StringComparison.Ordinal), with = s.IndexOf(" with ", StringComparison.Ordinal), who = s.IndexOf(" who ", StringComparison.Ordinal), at = s.IndexOf(" at ", StringComparison.Ordinal);
            int cut = of > 0 ? of : with > 0 ? with : who > 0 ? who : at > 0 ? at : -1;
            if (cut > 0) s = s.Substring(0, cut);
            return s == "Someone" ? "of them" : s;
        }

        static string Times(float steps)
        {
            double t = Math.Pow(10, Math.Abs(steps));
            string s = t < 9.5 ? t.ToString("0.#", En) : Count(t);
            return steps > 0 ? s + " times as much" : "1/" + s + " as much";
        }

        /// <summary>From where on, across, words so wide and high have none of the lights under them: those of the first glance, or all of them. Those lights have their own names on the other side.</summary>
        float Clear(PersonSelf s, float x, float y, float wide, float high, bool every)
        {
            List<PersonNet.Output> outputs = PersonState.Net.Outputs;
            int was = beside;
            beside = 0;
            for (int i = 0; i < 2 * outputs.Count; i++)
            {
                int k = i % outputs.Count;
                if (outputs[k].id == "kin-care" && (s.Does[k] || !every) || !every && (!s.Does[k] || !Lit(outputs[k].id, s))) continue;
                Vector2 p = PersonRoot.Seen(Light(k));
                float keep = (was & 1 << k) != 0 ? 22 : 12;
                if (Mathf.Abs(p.y - y) > high / 2 + keep || p.x < x - Aside || p.x > x + wide + keep) continue;
                x = p.x + Aside;
                beside |= 1 << k;
            }

            return x;
        }

        /// <summary>How far such words stand from a light.</summary>
        const float Aside = 30;

        /// <summary>
        /// Which lights such words stand beside, and which have their own name on the left, a bit for each output. The picture is never
        /// quite still: a name that has gone to one side stays there until its light has clearly passed over to the other.
        /// </summary>
        int beside, leaning;

        /// <summary>How far the words beside the crown stand from it: so far, but never across the ring of those who own it all, which hangs over the Tree there.</summary>
        Vector2 Under(Vector3 crown, Vector2 off)
        {
            ChainForm form = ChainForm.Now;
            if (form == null) return off;
            Vector2 p = PersonRoot.Seen(crown);
            float right = p.x + off.x, foot = -1e4f;
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12;
                Vector2 ring = PersonRoot.Seen(PersonRoot.OnStage(form.Crown + form.RingRadius * new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a))));
                if (ring.x > right - crownWide - 20 && ring.x < right + 20) foot = Mathf.Max(foot, ring.y);
            }

            // clear of it below; a crown high over the ring has its words over it anyway
            float middle = p.y - off.y;
            return middle > foot - 10 ? new Vector2(off.x, p.y - Mathf.Max(middle, foot + 14 + crownHigh / 2)) : off;
        }

        float aloof;

        /// <summary>How far to the left of the crown those words must stand to have no leaves of the Tree behind them.</summary>
        float Leafless(Vector2 crown, Vector2 off)
        {
            ChainGpu tree = ChainGpu.Now;
            Camera cam = GraphRoot.Instance.Rig.Cam;
            Matrix4x4 to = cam.projectionMatrix * cam.worldToCameraMatrix * ChainRoot.Transform.localToWorldMatrix;
            float high = cam.pixelHeight / LabelSystem.UiScale, wide = PersonRoot.Width, y = crown.y - off.y, right = crown.x + off.x, first = right;
            float unit = 0.5f * high * cam.projectionMatrix.m11 * ChainRoot.Transform.lossyScale.x;
            for (int round = 0; round < 2; round++)
            {
                for (int i = 0; i < tree.At.Length; i++)
                {
                    if (tree.Reach[i] <= 0.001f) continue;
                    Vector4 p = to * new Vector4(tree.At[i].x, tree.At[i].y, tree.At[i].z, 1);
                    if (p.w <= 0) continue;
                    float x = (0.5f + 0.5f * p.x / p.w) * wide, down = (0.5f - 0.5f * p.y / p.w) * high, broad = 1.15f * tree.Reach[i] * unit / p.w + 8;
                    if (Mathf.Abs(down - y) > crownHigh / 2 + 0.4f * broad || x - broad > right || x + broad < right - crownWide) continue;
                    right = Mathf.Min(right, x - broad);
                }
            }

            return off.x + Mathf.Max(right - first, -150);
        }

        /// <summary>How high and how low on the picture the river comes between these two places across it, in units from the top; top under foot where it does not pass.</summary>
        static void River(PersonCast.One o, float broad, float from, float to, out float upper, out float lower)
        {
            float top = 1e5f, foot = -1e5f;
            Vector2 left = default, right = default;
            bool was = false;
            for (int k = 0; k <= 48; k++)
            {
                float u = Mathf.Lerp(0, PersonRoot.Show.z, k / 48f);
                PersonRiverLayer.Way(u, o.Shift.x, PersonRoot.Upright ? 0.3f : 1, out Vector3 way, out Vector3 side, out float wide, out float light);
                way = PersonRiverLayer.OnStage(way, u, o.Shift.z);
                Vector3 half = new Vector3(side.x, side.y, -side.z) * (0.5f * broad * wide);
                Vector2 a = PersonRoot.Seen(way - half), b = PersonRoot.Seen(way + half);
                if (was && light > 0.15f)
                {
                    Edge(left, a);
                    Edge(right, b);
                }

                (left, right, was) = (a, b, true);
            }

            (upper, lower) = (top, foot);

            void Edge(Vector2 p, Vector2 q)
            {
                if (Mathf.Max(p.x, q.x) < from || Mathf.Min(p.x, q.x) > to) return;
                float run = q.x - p.x, first = 0, last = 1;
                if (Mathf.Abs(run) > 0.01f)
                {
                    float a = Mathf.Clamp01((from - p.x) / run), b = Mathf.Clamp01((to - p.x) / run);
                    (first, last) = (Mathf.Min(a, b), Mathf.Max(a, b));
                }

                float one = Mathf.Lerp(p.y, q.y, first), other = Mathf.Lerp(p.y, q.y, last);
                top = Mathf.Min(top, Mathf.Min(one, other));
                foot = Mathf.Max(foot, Mathf.Max(one, other));
            }
        }

        /// <summary>The three places that draw most among those their work and outputs reach.</summary>
        void Places(PersonSelf s)
        {
            PersonFieldLayer field = PersonFieldLayer.Now;
            for (int i = 0; i < 3; i++)
            {
                PersonNet.Centre c = field?.Draws(i);
                // upright a light stands close to the left of it: a long name in two lines
                placeText[i] = c == null ? null : (PersonRoot.Upright ? Wrapped(c.name, 14) : c.name) + Small + Grows(c);
            }

            placeWide = placeText[0] != null ? Broad(placeText[0], 15 * larger) : 0;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now == null) return;
            bool on = PersonRoot.Stage.gameObject.activeSelf && !PersonRoot.Leaving && PersonState.Self != null;
            Take(on);
            if (!on)
            {
                if (!open) return;
                open = false;
                rootsNamed = false;
                for (int i = 0; i < hair.Length; i++) Hair(i, default, default, 0);
                foreach (LabelSpec l in all) l.Hidden = true;
                labels.MarkDirty();
                said = -1;
                return;
            }

            open = true;
            if (larger != PersonRoot.Larger)
            {
                larger = PersonRoot.Larger;
                PersonRoot.Size(labels, all, sizes);
            }

            PersonSelf s = PersonState.Self;
            PersonFieldLayer field = PersonFieldLayer.Now;
            PersonCast cast = PersonCast.Now;
            bool alone = PersonState.Beside == null, tall = PersonRoot.Upright, calm = !PersonState.Choosing;
            if (own != null) own.Questions = s.Asleep && !s.Owns ? s.You ? NightsMine : Nights : !alone ? Both : s.Share < 0.05 ? s.You ? LittleMine : Little : s.You ? MuchMine : Much;
            if (said != PersonState.Version || saidLives != (field?.Version ?? 0) || saidTall != tall)
            {
                said = PersonState.Version;
                saidLives = field?.Version ?? 0;
                saidTall = tall;
                Write(s, tall);
                Places(s);
            }

            if (PersonDrivesLayer.CleanMode)
            {
                dirty = false;
                for (int i = 0; i < hair.Length; i++) Hair(i, default, default, 0);
                foreach (LabelSpec l in all)
                {
                    if (!l.Hidden) { l.Hidden = true; dirty = true; }
                }
                if (FrontierState.Lens == Lens.Future && field != null)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        Side(years[i], tall ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
                        Vector3 ends = field.YearEnd(0, i);
                        bool fits = true;
                        if (tall) ends = Year(i, ends, out fits);
                        Put(years[i], fits, YearText[i], ends, tall ? Vector2.zero : new Vector2(2, -4));
                    }
                }
                if (dirty) labels.MarkDirty();
                return;
            }

            dirty = false;
            Lens door = FrontierState.Lens;
            bool first = door == Lens.People && alone && PersonRoot.Near < 0.35f && calm, power = door == Lens.Power && calm && alone, ahead = door == Lens.Future && calm && alone,
                inside = (door == Lens.Money || door == Lens.People && PersonRoot.Near > 0.6f) && calm && alone, words = PersonRoot.Since > 3.0f, later = PersonRoot.Since > 5.0f, asleep = s.Asleep && !s.Owns, owns = s.Owns;
            float wide = PersonLaw.Breadth(s.Flows), bankAt = wide / 2, high = PersonLaw.Tall - PersonLaw.Belt, column = -(bankAt + (cast != null && cast.Queue ? 1.02f : 0.75f) + 0.35f * Mathf.Clamp01(wide - 2.4f));
            // the river of a giant's owner is broader than the picture: their words stand in a column at the left edge
            bool far = owns && wide > 3.3f && !tall;
            // whoever owns stands beside their river: what is over a head is over theirs
            float dry = owns ? -(bankAt + 0.5f) : 0;
            // on a screen held upright the panel of the viewer's own numbers takes the lower half: only what changes with them is said
            bool aside = tall && PersonRoot.Aside > 0.5f;

            // pulled far from what they are, their moat is another one; asleep they have none
            bool wears = words && power && alone && !asleep && Mathf.Abs(s.Rarer) < 0.5f, alike = words && power && alone && like != null;
            // how much stays, what wears that down and whom they are like now stand under each other at one edge: beside the river, on a tall screen at the right
            float under = -24, top = Head + (owns ? 13 : 24);
            if (power && !tall)
            {
                // the river and those who wait for the place stand behind, at the left: these words stand at the right edge
                Vector2 p = PersonRoot.Seen(new Vector3(0, 1.0f, 0.9f));
                under = -24;
                top = Mathf.Max(150, p.y - stayHigh / 2);
                float all = stayHigh + (wears ? wearHigh + 14 : 0) + (alike ? compareHigh + 14 : 0);
                // beside the owner of a giant all is full: there they stand at the other edge; over any other owner they end before the ring round the head
                if (far) (under, top) = (PersonRoot.Width - 130, 290);
                else if (owns && cast != null) top = Mathf.Min(top, PersonRoot.Seen(cast.Two[0].Body.Top).y - 28 - all);
            }
            else if (power && owns) under = 24; // upright whoever owns stands at the left, and whoever pays at the right

            // helpers fly where the name stands; the line under the heading has it too
            Who(s, cast, words && (first && !PersonAgents.Speaks || ahead && !owns) && !tall && !asleep && !far, high);
            Stay(s, words && (first || power || inside), first, power, far, tall, s.Asleep, bankAt, power ? PersonRoot.Spot(under, top + stayHigh / 2) : inside && !tall && cast != null ? Hand(cast, owns) : default);
            // where it is said how much of the firm is theirs, the crown says it: beside its gold plates stands the count
            bool sliced = s.Work.Parts > 0;
            Put(thing, words && (first && !sliced || inside && sliced) && owns && !aside && cast?.Two[0].Self != null, sliced ? sliceText : s.You ? "What you own" : "What they own", cast?.Two[0].Self == null ? default : sliced ? PersonRoot.Upright ? Below(cast.Two[0].Ring, -cast.Two[0].RingRadius - 0.13f, 118) : Below(cast.Two[0].Ring, cast.Two[0].RingRadius + 0.04f, 118) : s.Asleep ? Below(cast.Two[0].Ring, -cast.Two[0].RingRadius - 0.14f, 118) : Below(cast.Two[0].Ring, cast.Two[0].RingRadius + 0.06f, 118), sliced && !tall ? new Vector2(-28, -18) : Vector2.zero);
            // what runs on stands where the river comes out behind the head
            Put(two[0].Run, words && first && !tall && !owns && !(PersonThreads.Now != null && PersonThreads.Now.Asked > 0.3f), runText, PersonRoot.Within(new Vector3(0.10f, (cast?.Two[0].Self != null ? cast.Two[0].Head.y : 0.69f) - 1.05f, 0.95f), runWide, 0f), Vector2.zero);
            Vector3 crown = PersonRoot.Crown() != null && ChainGpu.Now != null ? PersonRoot.OnStage(ChainGpu.Now.At[PersonRoot.Crown().Index]) : PersonRiverLayer.Dark;
            // on a tall screen the path over the picture names it as well: what they put out goes first
            two[0].Crown.Priority = tall ? 5.5f : 6;
            bool names = words && first && !aside && (!tall || crownName != null && !(owns && wide > 3.3f));
            float leaves = PersonRoot.Crown() != null && ChainGpu.Now != null ? ChainGpu.Now.Reach[PersonRoot.Crown().Index] * PersonRoot.Scale * PersonRoot.PixelsPerMetre(crown) / LabelSystem.UiScale : 0;
            Vector2 apart = PersonRoot.Crown() == null ? new Vector2(62, 62) : Under(crown, tall ? new Vector2(-30, 14) : new Vector2(-Mathf.Max(36, leaves + 22), 42));
            if (names && !tall && PersonRoot.Crown() != null)
            {
                float to = Leafless(PersonRoot.Seen(crown), apart) - apart.x;
                aloof = two[0].Crown.Hidden ? to : Mathf.Lerp(aloof, to, 1 - Mathf.Exp(-4 * GraphTime.Delta));
                apart.x += aloof;
                if (cast?.Two[0].Self != null && alone)
                {
                    // and they stand over the river, however high it comes there
                    Vector2 by = PersonRoot.Seen(crown);
                    River(cast.Two[0], wide, by.x + apart.x - crownWide, by.x + apart.x, out float bank, out _);
                    apart.y = Mathf.Max(apart.y, by.y - bank + 8 + crownHigh / 2);
                    // a giant's sheaf is broad and faint far above its bright middle: over all of it
                    if (far) apart.y = Mathf.Max(apart.y, by.y - 176);
                }
            }

            if (names && tall && PersonRoot.Crown() != null && cast?.Two[0].Self != null && alone)
            {
                // upright the river can run through the place of the name: it stands under the river then
                Vector2 by = PersonRoot.Seen(crown);
                River(cast.Two[0], wide, by.x + apart.x - crownWide, by.x + apart.x, out float upper, out float lower);
                float middle = by.y - apart.y;
                if (upper < middle + crownHigh / 2 + 14 && lower > middle - crownHigh / 2 - 14) apart.y = by.y - (lower + 16 + crownHigh / 2);
            }

            Put(two[0].Crown, names, tall ? crownName : crownText, crown, apart);
            Vector2 end = names ? PersonRoot.Seen(crown) + new Vector2(apart.x, -apart.y) : default;
            source = names ? new Rect(end.x - crownWide, end.y - crownHigh / 2, crownWide, crownHigh) : default;
            float told = tall ? Head + 22 + pastHigh / 2 : 340;
            if (words && inside && !tall && !owns && FrontierState.Lens == Lens.Money && cast?.Two[0].Self != null)
            {
                // where the river runs behind them there, these lines stand under it
                River(cast.Two[0], wide, 24, 24 + pastWide, out float upper, out float lower);
                if (upper < told + pastHigh / 2 + 10 && lower > told - pastHigh / 2 - 10) told = lower + 14 + pastHigh / 2;
            }

            // an owner's river is behind their words at the left: of a giant's they stand at the right; upright, beside the head
            bool owned = owns && alone && FrontierState.Lens == Lens.Money && !asleep && PersonRoot.Aside <= 0.5f;
            Side(past, owned && far ? TextAlignmentOptions.Right : TextAlignmentOptions.Left);
            Vector3 stood = owned && far ? PersonRoot.Spot(PersonRoot.Width - 24, 300 + pastHigh / 2)
                : owned && tall && cast?.Two[0].Self != null ? PersonRoot.Spot(24, PersonRoot.Seen(cast.Two[0].Body.Top).y + 8 + pastHigh / 2) : PersonRoot.Spot(24, told);
            Put(past, words && inside, pastText, stood, Vector2.zero);
            bool kid = s.Does[PersonState.Net.Out("kin-care").Index] && alone && s.Work.Parts == 0;
            // never on a face: beside the child, toward the Tree; upright, where there is no room beside it, over its crown, clear of the roots
            Side(child, tall ? TextAlignmentOptions.Center : TextAlignmentOptions.Right);
            Vector3 beside = default;
            if (cast != null && !tall) beside = PersonRoot.Within(cast.Small + new Vector3(0.20f, -0.08f, -0.36f), 150, 1);
            else if (cast != null)
            {
                string childSays = s.You ? YourChild : TheirChild;
                Vector2 crownOf = PersonRoot.Seen(cast.SmallTop);
                beside = PersonRoot.Spot(Mathf.Max(crownOf.x, Broad(childSays, child.SizePx) / 2 + 24), crownOf.y - High(childSays, child.SizePx) / 2 - 2);
            }
            // upright their names and those of what made them share the same corner: while one asks for those, these step back
            bool there = words && first && kid && cast != null && cast.Child > 0.5f && !(tall && PersonThreads.Now != null && PersonThreads.Now.Asked > 0.3f);
            Put(child, there, s.You ? YourChild : TheirChild, beside, tall ? Vector2.zero : new Vector2(-4, 0));
            PersonThreads roots = PersonThreads.Now;
            // under the other doors the roots are dim or gone, and their names go with them
            RootNames(cast, words && roots != null && roots.Asked > 0.6f && roots.Shows > 0.2f && cast != null && alone && (door == Lens.People || door == Lens.Future), tall);
            // upright they come in at the left edge: their name stands over them there
            Put(causes, words && first && s.Work.Person && !owns && !asleep && !aside && !(tall && PersonThreads.Now != null && PersonThreads.Now.Asked > 0.6f), tall ? s.You ? "What made\nyou \u203A" : "What made\nthem \u203A" : s.You ? CausesMine : Causes, tall ? PersonRoot.Spot(24, Foot - 16) : rootsNamed ? PersonRoot.Spot(rootsHead.x, rootsHead.y) : ClearOfRings(new Vector3(0, -0.20f, -1.45f), Broad(s.You ? CausesMine : Causes, 15 * larger)), Vector2.zero);

            Side(may, aside || tall && first && !ahead ? TextAlignmentOptions.Right : tall ? TextAlignmentOptions.Left : TextAlignmentOptions.Center);
            // where helpers speak, what is counted of the ten years ahead steps back, and so do the small names in the sky
            bool helpers = PersonAgents.Speaks;
            // while what made them is asked for, the picture steps back from them and the words on the roads would lie on roads and river
            bool looksBack = door == Lens.People && PersonThreads.Now != null && PersonThreads.Now.Asked > 0.3f;
            bool say = later && (first && s.Work.Parts == 0 || ahead) && mayText != null && !helpers && !looksBack;
            Vector3 over = default;
            if (!say) this.beside = 0;
            else if (tall) over = aside ? PersonRoot.Spot(-24, Head + 12) : ahead ? PersonRoot.Spot(300, Foot - mayHigh / 2) : first ? PersonRoot.Spot(PersonRoot.Width - 24, 0.5f * PersonRoot.High) : PersonRoot.Spot(Clear(s, asleep ? 24 : 210, Head + 48, mayWide, mayHigh, false), Head + 48);
            else
            {
                // over the lives themselves, and beside every light that stands there
                // looked ahead, the roads fill the middle: what is counted stands over them, under the head of the picture
                // at the first glance they name the road: over its first plates, at the right of the head
                Vector2 p = ahead ? new Vector2(0.40f * PersonRoot.Width, far ? 110 : 82) : new Vector2(0.76f * PersonRoot.Width, 0.52f * GraphRoot.Instance.Rig.Cam.pixelHeight / LabelSystem.UiScale);
                float y = p.y - (far ? 34 : 0);
                over = PersonRoot.Spot(Clear(s, p.x - mayWide / 2, y, mayWide, mayHigh, ahead) + mayWide / 2, y);
            }

            // where the roads are walked, their own words count them: here stands only what is counted
            // at the first glance it only names the road; what is counted comes when one asks
            Put(may, say, ahead ? roadsText : first ? "What may come \u203A" : mayText, over, Vector2.zero);
            // the one the river rises from, and those who could stand here as well
            bool asked = words && power && alone && cast != null && !aside;
            // upright the path stands right over them: beside the head there is room
            Side(payer, tall ? TextAlignmentOptions.Left : TextAlignmentOptions.Center);
            // just over the head of one of them: higher it is nobody's name
            Put(payer, asked && (!tall || s.River <= 0.45f), payerText, asked && !tall ? cast.PayerTop : new Vector3(0.16f, 0.74f, -PersonRiver.Source), new Vector2(0, tall ? 0 : 10));
            Side(queue, TextAlignmentOptions.Center);
            bool waits = asked && cast.Queue && !s.Pulled && !asleep && !owns;
            // where they stand on the picture: what is said of them, and what stands beside the river, keeps clear of every one of them
            Rect line = Those(cast);
            // upright a broad river fills the picture: those who wait beside it stand outside, and nothing is said of them
            if (tall && waits) waits = line.center.x > 24;
            float says = Broad(queueText ?? "", 15 * larger);
            // over all their heads, with dark between
            Vector3 overThem = waits && line.width > 0 ? PersonRoot.Spot(Mathf.Clamp(line.center.x, says / 2 + 24, Mathf.Max(says / 2 + 24, PersonRoot.Width - says / 2 - 24)), line.yMin - (tall ? 68 : 30) * larger) : default;
            Put(queue, waits && line.width > 0, queueText, overThem, Vector2.zero);
            Side(wear, tall && owns ? TextAlignmentOptions.Left : TextAlignmentOptions.Right);
            Put(wear, wears, wearText, wears ? PersonRoot.Spot(under, top + stayHigh + 14 + wearHigh / 2) : default, Vector2.zero);
            Side(compare, !alone ? TextAlignmentOptions.Center : tall && owns ? TextAlignmentOptions.Left : TextAlignmentOptions.Right);
            if (alone) Put(compare, alike, compareText, PersonRoot.Spot(under, top + stayHigh + 14 + (wears ? wearHigh + 14 : 0) + compareHigh / 2), Vector2.zero);
            Outputs(s, field, first && later, ahead && later, tall, bankAt);
            // of two only the one who stands nearer has a year written, the one their words speak of
            PersonCast.One near = !alone && calm && words && door == Lens.Future && cast?.Two[1].Self != null && cast.Two[1].There > 0.6f ? cast.Two[1] : null;
            for (int i = 0; i < 3; i++)
            {
                // each year stands at the near end of its bar across the roads
                Side(years[i], tall ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
                Vector3 ends = field == null ? default : field.YearEnd(near == null ? 0 : 1, i);
                bool fits = true;
                Vector2 bar = tall ? PersonRoot.Seen(ends) : default;
                if (tall) ends = Year(i, ends, out fits);
                Vector2 year = tall ? PersonRoot.Seen(ends) : default;
                Hair(PersonThreads.Causes + 2 + i, bar + new Vector2(0, 6), year + new Vector2(0, -13), tall && ahead && words && fits && year.y - bar.y > 30 ? 0.3f : 0);
                Put(years[i], (ahead && words || near != null && i == 1) && fits, YearText[i], ends, tall ? Vector2.zero : new Vector2(2, -4));
                // a place that grows has its name beside its crown, on the side away from the trunk; low on the near side the river stands before it
                ChainNet.Node at = field?.Place(i);
                bool named = at != null && ahead && later && (!tall || i == 0) && ChainGpu.Now != null;
                Vector3 stands = named ? PersonRoot.OnStage(ChainGpu.Now.At[at.Index]) : default;
                Vector2 seen = named ? PersonRoot.Seen(stands) : default, from = named ? PersonRoot.Seen(crown) : default;
                bool right = named && !tall && seen.x > PersonRoot.Seen(PersonRoot.OnStage(Vector3.zero)).x;
                named &= right || seen.y < from.y + 78;
                if (named) Side(places[i], right ? TextAlignmentOptions.Left : TextAlignmentOptions.Right);
                float broad = named ? ChainGpu.Now.Reach[at.Index] * PersonRoot.Scale * PersonRoot.PixelsPerMetre(stands) / LabelSystem.UiScale : 0;
                Vector2 off = right ? new Vector2(broad + 10, 0) : new Vector2(Mathf.Min(-broad - 10, seen.y > from.y - 12 ? from.x - 60 - seen.x : 0), 0);
                if (named && !tall && !right) off.x = Mathf.Max(off.x, 24 + Broad(placeText[i], 15 * larger) - seen.x);
                if (named && !tall) off.y = -Down(i, seen.x + off.x - (right ? 0 : Broad(placeText[i], 15 * larger)), seen.y);
                else placeRect[i] = default;
                if (named && tall)
                {
                    // upright what they put out has its names beside the crowns: the name stands under its crown there
                    stands = PersonRoot.Spot(Mathf.Min(seen.x + placeWide / 2, PersonRoot.Width - 24), Mathf.Max(seen.y + broad + 32, 396));
                    off = Vector2.zero;
                }

                Put(places[i], named, placeText[i], stands, off);
            }

            if (!alone && cast != null) Around(cast);
            // on a tall screen the one at the left edge has less room to give: their words take their place first
            bool turned = tall && !alone && cast != null && PersonRoot.Seen(cast.Two[1].Body.Top).x < PersonRoot.Seen(cast.Two[0].Body.Top).x;
            for (int n = 0; n < 2; n++) Pair(turned ? 1 - n : n, n, cast, !alone && calm && words, tall, door);
            // what is said of both stands between them, on neither river
            bool both = !alone && calm && words && door != Lens.Future && cast != null;
            Vector3 between = new Vector3(tall ? 0 : PersonRoot.Between, tall ? -0.64f : -0.42f, -0.75f);
            if (both)
            {
                Vector2 at = Dark(2, PersonRoot.Seen(between), Broad(compareText ?? "", compare.SizePx), High(compareText ?? "", compare.SizePx), false);
                between = PersonRoot.Spot(at.x, at.y);
            }
            else (chosen[2], taken[2]) = (false, default);
            if (!alone) Put(compare, both, compareText, between, Vector2.zero);
            // while a helper is on its errand the words of the stage step back with the rest of the picture
            float back = PersonAgents.Dims;
            foreach (LabelSpec l in all)
            {
                if (l.Color.a != back) l.Color = new Color(l.Color.r, l.Color.g, l.Color.b, back);
            }

            if (dirty) labels.MarkDirty();
            Hush(GraphTime.Delta);
        }

        /// <summary>
        /// On a screen held upright the three lines end close to each other and close to the edge: each year is written under the near end of
        /// its own line, a step lower where the year before it reaches there; the first of them keeps off the way down, and gives way where
        /// that would leave it at another line.
        /// </summary>
        Vector3 Year(int i, Vector3 ends, out bool fits)
        {
            Vector2 p = PersonRoot.Seen(ends);
            float size = 14 * larger, wide = Broad(YearText[i], size), deep = 1.65f * size, x = Mathf.Min(p.x, PersonRoot.Width - 24 - wide / 2), y = p.y + 27;
            if (i == 0) x = Mathf.Max(x, Down(y) + 14 + wide / 2);
            if (i == 2 && PersonCast.Now != null && PersonCast.Now.Child > 0.5f) x = Mathf.Min(x, PersonRoot.Seen(PersonCast.Now.Small).x - 26 - wide / 2);
            fits = x - p.x < 0.7f * wide;
            if (i > 0 && new Rect(x - wide / 2 - 8, y - deep / 2, wide + 16, deep).Overlaps(yearBox)) y = yearBox.yMax + deep / 2;
            yearBox = fits ? new Rect(x - wide / 2, y - deep / 2, wide, deep) : default;
            return PersonRoot.Spot(x, y);
        }

        Rect yearBox;

        /// <summary>How far to the right the way down reaches at this height of the picture; far to the left where it does not come by there.</summary>
        static float Down(float y)
        {
            PersonFieldLayer field = PersonFieldLayer.Now;
            float right = -1e4f;
            Vector2 was = default;
            for (int k = 0; k <= 48 && field != null; k++)
            {
                if (!field.Road(PersonRoads.Sinks, k / 48f * PersonRoads.Far, out Vector3 at, out float half)) break;
                // its right edge, piece by piece
                Vector2 edge = PersonRoot.Seen(at + new Vector3(half, 0, 0));
                for (int step = 1; k > 0 && step <= 6; step++)
                {
                    Vector2 between = Vector2.Lerp(was, edge, step / 6f);
                    if (Mathf.Abs(between.y - y) < 14) right = Mathf.Max(right, between.x);
                }

                was = edge;
            }

            return right;
        }

        // ---------------------------------------------------------------- what lies behind words

        const int Hushed = 20;

        readonly List<(LabelSpec spec, Rect letters, float em)> standing = new List<(LabelSpec, Rect, float)>();
        readonly LabelSpec[] over = new LabelSpec[Hushed];
        readonly Vector4[] behind = new Vector4[Hushed];
        readonly float[] hush = new float[Hushed];
        static readonly int WordsId = Shader.PropertyToID("_PnWords"), HushId = Shader.PropertyToID("_PnHush");

        /// <summary>Tells the shaders where words stand on the picture: grains and strands behind them give less light, so that one can read.</summary>
        void Hush(float dt)
        {
            standing.Clear();
            labels.Shown(standing);
            Camera cam = GraphRoot.Instance.Rig.Cam;
            float w = Mathf.Max(1, cam.pixelWidth), h = Mathf.Max(1, cam.pixelHeight);
            for (int i = 0; i < Hushed; i++) hush[i] = Mathf.Max(0, hush[i] - dt / 0.4f);
            drawn = 0;
            foreach ((LabelSpec spec, Rect r, float _) in standing)
            {
                int output = Array.IndexOf(outs, spec);
                if (output >= 0 && r.width >= 4) drawn |= 1 << output;
                if (r.width < 4 || !all.Contains(spec) && !PersonSeen.Says(spec) && !PersonFieldLayer.Says(spec) && !PersonAgents.Says(spec)) continue;
                int at = Array.IndexOf(over, spec);
                for (int i = 0; at < 0 && i < Hushed; i++)
                {
                    if (hush[i] > 0) continue;
                    over[at = i] = spec;
                }

                if (at < 0) continue;
                hush[at] = Mathf.Min(1, hush[at] + 2 * dt / 0.4f);
                behind[at] = new Vector4(r.center.x / w, r.center.y / h, 0.5f * r.width / w, 0.5f * r.height / h);
            }

            Shader.SetGlobalVectorArray(WordsId, behind);
            Shader.SetGlobalFloatArray(HushId, hush);
        }

        const string TheirChild = "Their child" + Small + "unpaid work that\nlasts longest", YourChild = "Your child" + Small + "unpaid work that\nlasts longest", Causes = "What made them \u203A", CausesMine = "What made you \u203A";

        /// <summary>The part of the picture that those who wait for the place take up, units from the left and the top; empty where nobody does.</summary>
        static Rect Those(PersonCast cast)
        {
            Rect all = default;
            for (int k = 0; cast != null && cast.Queue && k < PersonCast.Waiting; k++)
            {
                if (!cast.Waits(k, out Vector3 top)) continue;
                Vector2 a = PersonRoot.Seen(top);
                float half = 0.36f * PersonRoot.PixelsPerMetre(top) / LabelSystem.UiScale;
                Rect one = Rect.MinMaxRect(a.x - half, a.y, a.x + half, PersonRoot.Seen(new Vector3(top.x, -PersonLaw.Belt, top.z)).y);
                all = all.width <= 0 ? one : Rect.MinMaxRect(Mathf.Min(all.xMin, one.xMin), Mathf.Min(all.yMin, one.yMin), Mathf.Max(all.xMax, one.xMax), Mathf.Max(all.yMax, one.yMax));
            }

            return all;
        }

        /// <summary>Who they are: beside the head, where the dark is.</summary>
        void Who(PersonSelf s, PersonCast cast, bool on, float high)
        {
            LabelSpec l = two[0].Who;
            // over the head, never on the face
            Vector3 at = cast?.Two[0].Self != null ? cast.Two[0].Body.Top + new Vector3(0, 0.09f, 0) : new Vector3(0, high + 0.22f, 0);
            Side(l, TextAlignmentOptions.Center);
            Put(l, on, whoText, at, new Vector2(0, 8));
        }

        /// <summary>Beside the rings round the neck, toward the viewer, or beside the thing they own.</summary>
        Vector3 Hand(PersonCast cast, bool owns)
        {
            bool cup = cast.Moat.Stands(0);
            Vector3 at = owns ? cast.Two[0].Ring : cup ? cast.Moat.Rim(0) : cast.Two[0].Body.Chin + new Vector3(0, -0.10f, 0);
            float broad = owns ? cast.Two[0].RingRadius : 0.10f;
            Vector2 p = PersonRoot.Seen(at);
            return PersonRoot.Spot(Mathf.Min(p.x + broad * PersonRoot.PixelsPerMetre(at) / LabelSystem.UiScale + 20, PersonRoot.Width - stayWide - 24), p.y);
        }

        /// <summary>Under a round thing of the stage, for words so wide.</summary>
        static Vector3 Below(Vector3 at, float radius, float wide)
        {
            Vector2 p = PersonRoot.Seen(at);
            return PersonRoot.Spot(Mathf.Clamp(p.x, wide / 2 + 24, PersonRoot.Width - wide / 2 - 24), p.y + radius * PersonRoot.PixelsPerMetre(at) / LabelSystem.UiScale + 14);
        }

        /// <summary>Words beside a round thing, to its left (-1) or right (1): on a tall screen the ring of their fortune hangs over it, and from near by there is no room over it.</summary>
        static Vector3 Beside_(Vector3 at, float radius, float wide, int side)
        {
            Vector2 p = PersonRoot.Seen(at);
            return PersonRoot.Spot(Mathf.Clamp(p.x + side * (radius * PersonRoot.PixelsPerMetre(at) / LabelSystem.UiScale + wide / 2 + 8), wide / 2 + 24, PersonRoot.Width - wide / 2 - 24), p.y + (side < 0 ? 16 : -16));
        }

        /// <summary>Where the words about the river stand on the picture, units from the left and the top.</summary>
        Rect source;

        /// <summary>How much stays, and what keeps others from their place: on the near bank, beside the handles, or beside the head.</summary>
        void Stay(PersonSelf s, bool on, bool first, bool power, bool far, bool tall, bool asleep, float bankAt, Vector3 column)
        {
            LabelSpec l = two[0].Stay;
            // upright the money fills the picture from the neck down: the answer stands where Power has it, at the upper right
            // and asleep "Nothing stays here" stands there too: at the foot it lay on the roots
            bool up = tall && (FrontierState.Lens == Lens.Money || asleep) && !s.Owns && PersonState.Beside == null && PersonRoot.Aside <= 0.5f;
            Side(l, up || power && !(tall && s.Owns) ? TextAlignmentOptions.Right : TextAlignmentOptions.Left);
            // on a tall screen whoever owns a share stands in the middle of the foot, and near to them fills it: left of them, or up under what runs past
            bool sliced = tall && s.Work.Parts > 0 && PersonState.Beside == null && PersonRoot.Aside <= 0.5f;
            Vector3 at = power ? column : up ? PersonRoot.Spot(PersonRoot.Width - 24, Head + 24 + stayHigh / 2) : sliced ? PersonRoot.Spot(24, FrontierState.Lens == Lens.Money ? 340 + pastHigh / 2 + 20 + stayHigh / 2 : Foot - stayHigh / 2) : tall ? PersonRoot.Aside > 0.5f ? PersonRoot.Spot(24, 612) : PersonRoot.Spot(s.Owns ? 304 : first ? Mathf.Min(PersonRoot.Seen(new Vector3(bankAt + 0.16f, 0, 0.05f)).x, PersonRoot.Width - stayWide - 20) : 84, Foot - stayHigh / 2)
                : far && first ? PersonRoot.Spot(PersonRoot.Width - stayWide - 40, 330) : !first ? PersonRoot.Aside > 0.5f || far ? PersonRoot.Spot(24, 340 + pastHigh / 2 + 20 + stayHigh / 2) : column
                : asleep && s.Owns ? new Vector3(bankAt * 0.45f + 0.55f, -0.90f, -0.35f) : PersonRoot.Within(new Vector3(0, 0.86f, 0.78f), stayWide);
            // an owner's money fills the left (a giant's) or all under the heading: how much stays stands at the right, where it is dark
            if (s.Owns && !power && FrontierState.Lens == Lens.Money && PersonState.Beside == null && PersonRoot.Aside <= 0.5f && (far || tall && PersonCast.Now != null))
            {
                Side(l, TextAlignmentOptions.Right);
                float middle = tall ? PersonRoot.Seen(PersonCast.Now.Two[0].Body.Top).y + 26 - stayHigh / 2 : 300 + pastHigh + 20 + stayHigh / 2;
                Put(l, on, stayText, PersonRoot.Spot(PersonRoot.Width - 24, middle), Vector2.zero);
                return;
            }

            // while one places oneself on a tall screen: under the heading at the left, beside the head, with the name of who is meant
            if (tall && !power && PersonRoot.Aside > 0.5f && PersonState.Beside == null && shortText != null)
            {
                Side(l, TextAlignmentOptions.Center);
                Vector2 want = new Vector2(24 + shortWide / 2, Head + 20 + shortHigh / 2);
                if (on && PersonCast.Now != null)
                {
                    Around(PersonCast.Now);
                    want = Dark(3, want, shortWide, shortHigh, false);
                }

                Put(l, on, shortText, PersonRoot.Spot(want.x, want.y), Vector2.zero);
                return;
            }

            // upright, at the first glance: under the heading, at the right, where the sky is empty
            if (tall && first && shortText != null && PersonRoot.Aside <= 0.5f)
            {
                Side(l, TextAlignmentOptions.Right);
                Put(l, on, shortText, PersonRoot.Spot(PersonRoot.Width - 24, 362 + shortHigh / 2), Vector2.zero);
                return;
            }

            Put(l, on, stayText, at, Vector2.zero);
        }

        /// <summary>Whether what somebody does stands over the water at the first glance: of an owner only what the river pays them for, and on a tall screen nothing.</summary>
        internal static bool Lit(string output, PersonSelf s) => !s.Owns || !PersonRoot.Upright && (output != "capital" || s.Work.First == "capital");

        /// <summary>What they put out: what they do is named; once one asks what may come only their work and the three things that would change most, with what they pay; the rest when the pointer is near.</summary>
        void Outputs(PersonSelf s, PersonFieldLayer field, bool first, bool ahead, bool tall, float bankAt)
        {
            for (int i = 0; i < outs.Length; i++)
            {
                string id = PersonState.Net.Outputs[i].id;
                bool kin = id == "kin-care", does = s.Does[i], near = i == PersonHandles.Over || i == PersonState.Touched, shown = ahead && (near || field != null && field.Moves(i) || id == s.Work.First) || first && does && !kin && Lit(id, s);
                // beside the crown nothing they put out is named until one reaches for it, and no child stands there
                if (s.Work.Parts > 0 && !near && (first || kin)) shown = false;
                // while helpers speak only the name one reaches for comes forward; a child's words stand beside the child and stay
                if (PersonAgents.Speaks && !near && !(kin && does)) shown = false;
                LabelSpec l = outs[i];
                l.Color = does || near ? Name : Quiet;
                l.Priority = near ? 9 : does ? 6 : 4;
                l.SizePx = (ahead ? 15 : 14) * larger;
                // a child stands there itself: its words are beside it
                bool there = kin && does;
                Vector3 at = there ? new Vector3(bankAt + (tall ? 0.28f : 0.36f), tall ? -0.55f : -0.42f, 2.2f) : Light(i);
                float across = tall && shown ? PersonRoot.Seen(at).x / PersonRoot.Width + ((leaning & 1 << i) != 0 ? 0.05f : 0) : 0.45f;
                bool left = there || across > 0.62f || across > 0.32f && PersonLaw.Left(id) || (beside & 1 << i) != 0 || shown && first && Touches(PersonRoot.Seen(at), Broad(outName[i], l.SizePx), (leaning & 1 << i) != 0 ? 24 : 10);
                leaning = left ? leaning | 1 << i : leaning & ~(1 << i);
                // in their row over the roads each name stands right of its light
                if (ahead && !there && Chance(i, s, out _)) left = false;
                if (shown) Side(l, left ? TextAlignmentOptions.Right : TextAlignmentOptions.Left);
                Put(l, shown, near || kin || !does ? outText[i] : outName[i], at, new Vector2(there && tall ? -50 : (left ? -1 : 1) * (ahead && !does ? 24 : 14), 0));
            }
        }

        /// <summary>Whether a name right of its light would come so near to the words about the river.</summary>
        bool Touches(Vector2 light, float broad, float keep) => source.width > 0 && light.x + 14 + broad + keep > source.xMin && light.x < source.xMax + keep && Mathf.Abs(light.y - source.center.y) < source.height / 2 + 9 + keep;

        /// <summary>Each of two has their words over the head, above those who wait there; beside golden points they stand to the left of them.</summary>
        void Pair(int i, int turn, PersonCast cast, bool on, bool tall, Lens door)
        {
            bool ahead = door == Lens.Future;
            string text = ahead ? twoMay[i] : twoText[i];
            PersonCast.One o = cast?.Two[i], other = cast?.Two[1 - i];
            bool there = on && o?.Self != null && other?.Self != null && o.There > 0.6f;
            int points = there ? PersonLaw.Points(o.Self.Keeps) : 0;
            float ring = points >= 60 ? 0.22f + 0.40f * Mathf.Log10(1 + points) / Mathf.Log10((float)PersonLaw.MostPoints) : 0;
            Vector3 top = there ? o.Body.Top : default;
            float broad = there ? Broad(text, 18 * larger) : 0;
            LabelSpec l = i == 0 ? two[1].Who : two[1].Stay, p = i == 0 ? two[1].Run : two[1].Crown;
            l.SizePx = 18 * larger;
            bool beads = there && points > 0 && ring <= 0 && !ahead;
            // a few points rise at the right of the head: the words end before them
            Vector3 over = PersonRoot.Within(top + new Vector3(beads ? 0.16f : 0, 0.12f, 0), broad, beads ? 1 : 0.5f);
            // on a tall screen the word of the night lies between their head and their words
            float half = there ? High(text, 18 * larger) / 2 : 0, up = Mathf.Max(80, half + (tall && door == Lens.Power && there && (PersonState.Held ?? PersonState.Self) == o.Self ? 48 : 0));
            if (there && cast.Queue && cast.Line == i)
            {
                Vector2 p0 = PersonRoot.Seen(over);
                float least = p0.y;
                for (int k = 0; k < PersonCast.Waiting; k++)
                {
                    if (!cast.Waits(k, out Vector3 head)) continue;
                    Vector2 h = PersonRoot.Seen(head);
                    if (Mathf.Abs(h.x - p0.x + (beads ? broad / 2 : 0)) < broad / 2 + 26) least = Mathf.Min(least, h.y);
                }

                if (least < p0.y) up = Mathf.Max(up, p0.y - least + 12 + half);
            }

            Vector3 stands = over;
            // rivers, crowns, rings and heads stand round the two: the words of each take the nearest dark place to the one over their head
            bool free = there && ring <= 0;
            if (free)
            {
                // beside the rising points they end before them
                Vector2 want = PersonRoot.Seen(over) - new Vector2(beads ? broad / 2 : 0, up), at = Dark(turn, want, broad, 2 * half, ahead);
                stands = PersonRoot.Spot(at.x + (beads ? broad / 2 : 0), at.y);
                // moved well away from their head, a thin line leads back to it
                Vector2 head = PersonRoot.Seen(o.Body.Top), from = new Vector2(Mathf.Clamp(head.x, at.x - broad / 2, at.x + broad / 2), at.y + half + 4);
                Hair(PersonThreads.Causes + i, from, head + new Vector2(0, -8), (at - want).sqrMagnitude > 90 * 90 && head.y - from.y > 20 ? 0.3f : 0);
            }
            else
            {
                Hair(PersonThreads.Causes + i, default, default, 0);
                taken[turn] = default;
                chosen[turn] = false;
            }

            Vector2 off = free ? Vector2.zero : new Vector2(0, up);
            float under = 0;
            bool right = false;
            if (ring > 0)
            {
                // beside a ring on the side away from the other one, while there is room for the words; on a tall screen, over it
                stands = top + new Vector3(0, tall ? 1.15f + 0.5f * ring : 1.15f, 0);
                if (tall) (stands, off) = (PersonRoot.Within(stands, broad, 0.5f), new Vector2(0, half + 10));
                else
                {
                    float round = 1.1f * ring * PersonRoot.PixelsPerMetre(stands) / LabelSystem.UiScale + 16, x = PersonRoot.Seen(stands).x, room = (i == 0 ? x : PersonRoot.Width - x) - round - broad;
                    outside[i] = room > (outside[i] ? 8 : 40);
                    right = outside[i] == (i == 1);
                    off = new Vector2(right ? round : -round, 0);
                    under = half + 12 + High(pointText[i] ?? "", 15 * larger) / 2;
                }
            }

            Side(l, right ? TextAlignmentOptions.Left : ring > 0 && !tall || beads ? TextAlignmentOptions.Right : TextAlignmentOptions.Center);
            Side(p, right ? TextAlignmentOptions.Left : TextAlignmentOptions.Right);
            Put(l, there, text, stands, off);
            Put(p, there && ring > 0 && !ahead && !tall, pointText[i], stands, off - new Vector2(0, under));
        }

        /// <summary>The words of each of two stand on the side of their ring that is away from the other one.</summary>
        readonly bool[] outside = { true, true };

        static readonly string[] YearText = { "5 years", "10 years", "20 years" };

        void OnDestroy()
        {
            if (Now == this) Now = null;
        }
    }
}
