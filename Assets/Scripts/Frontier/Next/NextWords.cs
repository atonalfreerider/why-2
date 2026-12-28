using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What "What next" says: one sentence for the moment, one small line that keeps it honest, the names at the ends of the
    /// arms, and the card of an arm. Every number comes from the file; what was simulated carries its sign.
    /// </summary>
    internal static class NextWords
    {
        const string On = "<b><cspace=-0.04em><color=#FFFFFF>", Off = "</color></cspace></b>";

        /// <summary>Letters that surely fit on one line of the sentence, and of its bold part.</summary>
        const int OneLine = 38, OneBold = 34;

        /// <summary>The first way to say a thing that stays on one line; the last of them where none does.</summary>
        static string Short(params string[] ways) => Line(OneLine, ways);

        static string Line(int letters, params string[] ways)
        {
            foreach (string way in ways)
            {
                if (way.Length <= letters) return way;
            }

            return ways[ways.Length - 1];
        }

        static int said = -1;
        static string sentence = "", honest = "", note = "";

        static readonly CultureInfo plain = CultureInfo.InvariantCulture;

        internal static void Forget() => said = looked = -1;

        internal static string Sentence()
        {
            Look();
            return sentence;
        }

        /// <summary>The small line under it: how far off this was, and how far off "nothing changes" would have been.</summary>
        internal static string Honest()
        {
            Look();
            return honest;
        }

        /// <summary>What there is to say about the year asked for, or nothing.</summary>
        internal static string Note()
        {
            Look();
            return note;
        }

        static void Look()
        {
            if (NextState.Away)
            {
                // a picture that is no river has its own two lines; the next year: its name, and how the test on the past came out
                sentence = NextPictures.Now.Sentence;
                honest = NextPictures.Now.Score;
                note = "";
                said = -1;
                return;
            }

            if (said == NextState.Version || NextState.Group == null) return;
            said = NextState.Version;
            honest = "";
            note = NextState.Stop != null ? "" : NextState.Lost != null ? $"{NextState.Lost.Word}: too little was known in {NextState.From} for a forecast."
                : NextState.Missing > 0 && NextState.Missing != NextState.From ? $"No forecast was made in {NextState.Missing}. This one is from {NextState.From}." : "";
            sentence = Say();
        }

        static string Say()
        {
            NextBook.Group g = NextState.Group;
            int from = NextState.From, until = from + NextState.Told;
            if (NextState.Stop != null) return Stopped(NextState.Stop);

            if (NextState.Picked is NextBook.Strand picked && NextState.Of(picked) != null)
            {
                if (carried != null)
                {
                    // one came from a company or a person: nobody forecast that, but its trade
                    honest = Even(Whose(picked));
                    string comes = Comes(picked, NextState.Of(picked)), whose = IsPerson(carried) ? Cut(picked.name) : picked.Word;
                    return $"No forecast for {carried.Name}.\n" + On + Line(OneBold, $"{whose} by {until}: {comes}", $"{whose}: {comes}", $"By {until}: {comes}") + Off;
                }

                // on a phone the card has all of it, and the picture needs the room
                if (NextState.Open && !NextStage.Upright) Usual(g);
                return Asked(picked);
            }

            NextBook.Example e = NextState.Example;
            if (e != null) return Test(e);

            if (NextState.Open)
            {
                Usual(g);
                return NextState.Unknown || NextState.Happened ? "Nobody knows yet.\n" + On + "Drag the light" + Off + " back to a year we know."
                    : $"This is what may come by {until}.\n" + On + "Drag the light back" + Off + " to test it.";
            }

            if (!NextState.Happened) return $"Predicted from {from}, with nothing later.\n" + On + "What happened?" + Off;
            if (NextState.Running) return $"Predicted from {from}, with nothing later.\nSolid light is what happened.";
            NextState.Score s = NextState.Reckon(g, NextState.Cast, NextState.After);
            if (s.Of == 0) return $"Predicted from {from}, with nothing later.\nToo little has been measured since.";
            honest = Even($"That guess: {g.Guess(NextState.After)}. {(s.Wide ? "The clouds were too wide to miss." : $"{(s.Inside == s.Of ? "All" : s.Inside == 0 ? "None" : $"{s.Inside} of {s.Of}")} ended in {(s.Of == 1 ? "its" : "their")} cloud.")} {Always(g)}".TrimEnd());
            return Nearer(g, s) + "\n" + On + Click + " one: why?" + Off;
        }

        /// <summary>What one does with a finger, and with a mouse.</summary>
        static string Click => SystemInfo.deviceType == DeviceType.Handheld ? "Tap" : "Click";

        /// <summary>What was picked where one came from, while what it belongs to is shown in its place (the layer says it).</summary>
        static Pick carried;

        internal static void Carry(Pick pick)
        {
            if (carried == pick) return;
            carried = pick;
            Forget();
        }

        /// <summary>Somebody, not something: nobody has a trade of his own.</summary>
        internal static bool IsPerson(Pick p) => p.Kind == "person" || p.Kind == "owner" || p.Kind == "famous";

        /// <summary>A name without what stands in brackets behind it.</summary>
        static string Cut(string name)
        {
            int at = name.IndexOf(" (", StringComparison.Ordinal);
            return at > 0 ? name.Substring(0, at) : name;
        }

        /// <summary>The trade of a company; for a person what the richest own.</summary>
        static string Whose(NextBook.Strand s) => IsPerson(carried) ? $"{((s.unit ?? "").StartsWith("% of ", StringComparison.Ordinal) ? $"That is their part {s.unit.Substring(2)}. " : "")}No single person is forecast here."
            : $"Its trade in the United States: {char.ToLowerInvariant(s.Word[0]) + s.Word.Substring(1)}. No single company is forecast here.";

        /// <summary>The count that can fail: how many came nearer to what happened than whoever knows only a simple rule.</summary>
        static string Nearer(NextBook.Group g, NextState.Score s)
        {
            int arms = 0;
            string last = "";
            foreach (NextBook.Strand a in g.Strands)
            {
                if (NextState.Of(a) == null) continue;
                arms++;
                last = a.Word;
            }

            string count = $"{s.Nearer} of {s.Of}";
            if (s.Of == 1) return s.Nearer == 1 ? Short($"{last}: nearer than a simple guess.", "Nearer than a simple guess.") : "A simple guess was nearer.";
            if (NextState.After < NextState.Told) return Short($"After {Years(NextState.After)} nearer than a guess: {count}.", $"So far nearer than a guess: {count}.");
            return s.Of < 0.6f * arms ? $"Of {s.Of} known, {s.Nearer} beat a simple guess." : $"Nearer than a simple guess: {count}.";
        }

        /// <summary>How the engine did against that guess in all tests of this river: one year proves little.</summary>
        static string Always(NextBook.Group g)
        {
            int k = g.Nearest(NextState.After);
            float?[] better = g.betterThanBest != null && k >= 0 && k < g.betterThanBest.Length ? g.betterThanBest[k] : null;
            if (better == null || better.Length < 3 || !better[0].HasValue || !better[1].HasValue || !better[2].HasValue) return "";
            return better[1] > 0 ? $"Over all tests the forecast comes {Mathf.RoundToInt(better[0].Value).ToString(plain)}% nearer." : better[2] < 0 ? "Over all tests the guess does better." : "Over all tests the forecast is no better.";
        }

        /// <summary>One arm: how it ended against the forecast, or what is forecast (a long name is left to the path and the card); and how to read the small streams at it.</summary>
        static string Asked(NextBook.Strand s)
        {
            NextBook.Cast c = NextState.Of(s);
            int until = c.from + NextState.Told, after = NextState.Measured(s, c, NextState.After);
            string comes = Comes(s, c), result = Short($"{s.Word} by {until}: {comes}.", $"By {until}: {comes}."), read;
            bool untold = c.Untold(NextState.Told);
            // how far off half of its kind were says nothing of one that is not told; its card says why
            if (untold) honest = "";
            if (NextState.Happened && !NextState.Running && !NextState.Open && after > 0)
            {
                bool missed = c.Missed(after);
                string came = Came(s, c, after, out _);
                result = Short($"{s.Word} by {c.from + after}: {came}.", $"By {c.from + after}: {came}.", $"{came}.");
                read = c.Untold(after) ? "It had been too far to say." : !missed ? "It stayed in its cloud."
                    : c.Real[after] > c.Mid[after] ? s.price ? "Why a lower price was expected" : "Why less was expected" : s.price ? "Why a higher price was expected" : "Why more was expected";
                return result + "\n" + On + read + Off;
            }

            if (untold) return result + "\n" + On + "A dip, or the end?" + Off;
            int lifts = 0, drags = 0;
            if (c.why != null) NextStreams.Drawn(c.why, out lifts, out drags);
            read = lifts + drags == 0 ? "" : drags == 0 ? "What lifts it runs in from above." : lifts == 0 ? "What drags it falls off it." : "Lifts run in, drags fall off.";
            return read.Length > 0 ? result + "\n" + On + read + Off : result;
        }

        // ------------------------------------------------------------------ tests of the past

        /// <summary>A test: the question, the number the forecast gave, and what came. Whoever else said something then stands beside it, never in its place.</summary>
        static string Test(NextBook.Example e)
        {
            string told = !string.IsNullOrEmpty(e.told) ? $"this forecast said {About(e.told)}" : e.engine ?? "";
            NextBook.Saying said = e.Said.Find(s => !string.IsNullOrEmpty(s.Brief) || !string.IsNullOrEmpty(s.what));
            string other = said == null ? "" : $"{Upper(said.who)}, {said.year}: {(string.IsNullOrEmpty(said.Brief) ? said.what.TrimEnd('.') : said.Brief)}.";
            if (NextState.Running) return $"{e.title}\nSolid light is what happened.";
            if (!NextState.Happened)
            {
                honest = Even(other.Length > 0 ? other : $"Reckoned from what was known in {e.year}, with nothing later.");
                return $"{e.title}\n" + On + (string.IsNullOrEmpty(e.told) ? "What happened?" : Line(OneBold, $"This forecast: {About(e.told)}.", $"Forecast: {About(e.told)}.", $"{Upper(About(e.told))}.")) + Off;
            }

            string unforeseen = string.IsNullOrEmpty(e.unforeseen) ? "" : $" Not foreseen: {e.unforeseen}.";
            honest = Even($"From {e.year}, {told} for {e.until}.{(said == null ? "" : " " + other)}{(unforeseen.Length > 0 ? unforeseen : " " + e.why)}");
            bool held = e.hit == "inside", same = Number(e.came) == Number(e.told);
            string came = string.IsNullOrEmpty(e.came) ? "" : same ? $"It was {e.came}, as foretold." : held
                ? Short($"It was {e.came}. Foretold: \u2248 {Number(e.told)}.", $"It was {e.came}. Foretold: \u2248 {Figure(e.told, e.came)}.", $"It was {e.came}.")
                : Short($"It was {e.came}, not \u2248 {Number(e.told)}.", $"It was {e.came}, not \u2248 {Figure(e.told, e.came)}.", $"It was {e.came}.");
            return (came.Length > 0 ? came : e.title) + "\n" + On + e.lesson + Off;
        }

        /// <summary>The figures at the head of a few words ("98% of homes": 98%), with the word that belongs to them.</summary>
        static string Number(string told)
        {
            if (string.IsNullOrEmpty(told)) return "";
            string[] w = told.Split(' ');
            int at = Array.FindIndex(w, x => x.Length > 0 && (char.IsDigit(x[0]) || x[0] == '$'));
            if (at < 0) return told;
            return at + 1 < w.Length && (w[at + 1] == "million" || w[at + 1] == "billion") ? w[at] + " " + w[at + 1] : w[at];
        }

        /// <summary>The figure alone where the other one has the same word behind it: "1.5" beside "1.23 billion".</summary>
        static string Figure(string told, string beside)
        {
            string number = Number(told);
            int at = number.IndexOf(' ');
            return at > 0 && Number(beside).EndsWith(number.Substring(at), StringComparison.Ordinal) ? number.Substring(0, at) : number;
        }

        /// <summary>The sign of what was reckoned stands before the figure, not before the words: "software \u2248 0.42%".</summary>
        static string About(string told)
        {
            int at = told.IndexOfAny(figures);
            return at < 0 ? told : told.Substring(0, at) + "\u2248 " + told.Substring(at);
        }

        static readonly char[] figures = "$0123456789".ToCharArray();

        static string Upper(string name) => string.IsNullOrEmpty(name) ? "Someone" : char.ToUpperInvariant(name[0]) + name.Substring(1);

        /// <summary>What somebody is called for short: the last of two or three names, of an office the last two words.</summary>
        internal static string Family(string who)
        {
            if (string.IsNullOrEmpty(who)) return "Said then";
            string[] w = who.Split(' ');
            if (w.Length > 3 && w[0].Equals("the", StringComparison.OrdinalIgnoreCase)) return w[w.Length - 2] + " " + w[w.Length - 1];
            return w.Length > 1 && w.Length < 4 && char.IsUpper(w[0][0]) ? w[w.Length - 1] : Upper(who);
        }

        // ------------------------------------------------------------------ stops of the past

        /// <summary>What was foretold without knowing the end comes first; what could be reckoned once one knew it is told apart.</summary>
        static string Stopped(NextBook.Stop s)
        {
            float bare = float.IsNaN(s.Bare) ? s.Said : s.Bare, off = Mathf.Abs(bare - s.Happened);
            bool nothing = Mathf.Abs(bare) < 0.005f;
            string did = nothing ? Mathf.Abs(s.Happened) < 0.03f ? "It foretold nothing, and little came." : "It did not see this coming."
                : off < 0.08f ? "It saw about this coming." : Mathf.Abs(bare) > Mathf.Abs(s.Happened) ? "It feared more than came." : "It feared too little.";
            NextBook.StopScore all = NextState.Book.OfStops;
            string score = "";
            NextBook.Tried first = all?.withPlainValues ?? all?.engine;
            if (first?.middleMiss is float miss)
            {
                score = $"In {first.of} stops it missed by {Points(miss)}, \u201Cnothing happens\u201D by {(all.nothingHappens?.middleMiss is float still ? Two(still) : "?")}.";
                if (all.nothingHappens?.middleMiss == null) score = $"In {first.of} stops it missed by {Points(miss)}.";
                if (first != all.engine && all.engine?.middleMiss is float knowing) score += $" Knowing the end: {Two(knowing)}.";
            }

            honest = Join(Even((s.Hindsight || string.IsNullOrEmpty(s.why) ? s.really : s.why) ?? ""), Even(score), "\n");
            // two lines: a long name leaves less room for what it is about
            return $"{s.year}: {s.title}." + (s.title.Length + 7 > OneLine ? " " : "\n") + On + did + Off;
        }

        static string Points(float miss)
        {
            string n = miss < 0.05f ? "0.1" : Two(miss);
            return n + (n == "1" ? " point" : " points");
        }

        /// <summary>
        /// How sure one can be of a forecast nobody can check yet: how far off half of the same kind were, and to which side of late;
        /// how far off one is who says that nothing changes, or, where that did better than the engine, that all goes on as it went.
        /// </summary>
        static void Usual(NextBook.Group g)
        {
            int k = g.Nearest(NextState.Told);
            float? Of(float?[] a) => a != null && k >= 0 && k < a.Length ? a[k] : null;
            if (!(Of(g.miss) is float miss)) return;
            float? lower = Of(g.cameLower);
            string side = lower >= Mostly ? ", lately mostly because it was too high" : lower <= 100 - Mostly ? ", lately mostly because it was too low" : "", guess = "";
            if (Of(g.still) is float still)
            {
                guess = Of(g.trend) is float trend && trend < miss && Far(g, trend) != Far(g, miss) ? $" \u201CNothing changes\u201D missed by {Far(g, still)}, \u201Csame pace\u201D by {Bare(Far(g, trend))}."
                    : $" {Guess} missed by {Far(g, still)}.";
            }

            honest = Even($"{Upper(Spelled(g.distances[k]))} years ahead, half the time it missed by more than {Far(g, miss)}{side}.{guess}");
        }

        static readonly string[] spelled = { "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };

        static string Spelled(int n) => n >= 0 && n < spelled.Length ? spelled[n] : n.ToString(plain);

        /// <summary>So many of 100 on one side are no accident.</summary>
        const float Mostly = 65;

        /// <summary>The number alone, where its unit was just said: "12 points, this by 5.9".</summary>
        static string Bare(string far) => far.EndsWith(" points", StringComparison.Ordinal) ? far.Substring(0, far.Length - 7) : far;

        /// <summary>What every forecast is measured against: whoever knows nothing can still say this.</summary>
        const string Guess = "Guessing \u201Cnothing changes\u201D";

        /// <summary>How far off something was: "27%", or "4 points" where a group is scored in points.</summary>
        static string Far(NextBook.Group g, float miss)
        {
            if (g.Points) return miss < 0.95f ? "1 point" : Points(miss);
            return miss > 0 && miss < 0.95f ? "1%" : Mathf.RoundToInt(miss).ToString("#,0", plain) + "%";
        }

        /// <summary>What a river is, and under it what it is counted in, where all of it is counted alike; of a stop what was measured.</summary>
        internal static string Title(NextBook.Group g, bool narrow)
        {
            if (NextState.Stop != null) return Halves(NextState.Stop.what ?? "", narrow);
            string name = Halves(g.title ?? g.name, narrow);
            if (g.Ways.Count < 2) return name + (string.IsNullOrEmpty(g.unit) || !g.Alike ? "" : "\n<size=88%><color=#8C8F99>" + g.unit + "</color></size>");
            // the same things counted in more ways than one: a click turns to the next
            string ways = "";
            foreach (NextBook.Group way in g.Ways) ways += (ways.Length > 0 ? narrow ? "\n" : "   " : "") + (way == g ? "<color=#D3D6DE>" : "<color=#7C808B>") + way.way + "</color>";
            return name + "\n<size=88%>" + ways + "</size>";
        }

        /// <summary>Long words over two lines of about the same length.</summary>
        static string Halves(string name, bool narrow)
        {
            if (name.Length <= (narrow ? 14 : 48)) return name;
            int best = -1;
            for (int i = 0; i < name.Length; i++)
            {
                if (name[i] == ' ' && (best < 0 || Mathf.Abs(i - name.Length / 2) < Mathf.Abs(best - name.Length / 2))) best = i;
            }

            return best < 0 ? name : name.Substring(0, best) + "\n" + name.Substring(best + 1);
        }

        /// <summary>Letters of the small line that fit beside the picture.</summary>
        const int OneSmall = 66;

        /// <summary>A sentence on as many lines as it needs, all of about the same length: no word stands alone on the last.</summary>
        static string Even(string text)
        {
            int lines = (text.Length + OneSmall - 1) / OneSmall, from = 0;
            char[] all = text.ToCharArray();
            for (int left = lines; left > 1; left--)
            {
                int at = from + (text.Length - from) / left, before = text.LastIndexOf(' ', Mathf.Min(at, text.Length - 1)), after = text.IndexOf(' ', at);
                int cut = after >= 0 && (before <= from || after - at < at - before) && after - from <= OneSmall ? after : before;
                if (cut <= from) break;
                all[cut] = '\n';
                from = cut + 1;
            }

            return new string(all);
        }

        static string Join(string a, string b, string between = " ") => string.IsNullOrEmpty(b) ? a == "Predicted: " ? "" : a ?? "" : string.IsNullOrEmpty(a) ? b : a + between + b;

        static string Years(int n) => n == 1 ? "1 year" : n.ToString(plain) + " years";

        // ------------------------------------------------------------------ colours and light

        static object keyed;
        static (string word, Color color, bool loose)[] key;
        static readonly (string, Color, bool)[] noKey = Array.Empty<(string, Color, bool)>();

        /// <summary>On a phone the list of tests unfolds over them: they step aside (the bar says it).</summary>
        internal static bool Covered;

        /// <summary>The colours of the wall of "What we said": the Tree's three, and steel for states.</summary>
        static readonly (string, Color, bool)[] saidKey =
        {
            ("Matter", GraphStyle.Matter, false), ("Life", GraphStyle.Life, false), ("Mind", GraphStyle.Humans, false), ("States", new Color(0.62f, 0.72f, 0.88f), false)
        };

        /// <summary>The tiers this river has, or the stop that is told, and what loose light means.</summary>
        internal static (string word, Color color, bool loose)[] Key()
        {
            if (Covered) return noKey;
            if (NextState.Away) return NextState.Picture == NextPicture.Said ? saidKey : noKey;
            NextBook.Group g = NextState.Group;
            object of = NextState.Stop != null ? NextState.Stop : g;
            if (of == keyed && key != null) return key;
            keyed = of;
            Vector4 all = Vector4.zero;
            if (NextState.Stop != null) all = NextState.Stop.Works;
            else if (g != null)
            {
                foreach (NextBook.Strand s in g.Strands) all += s.Works;
            }

            List<(string, Color, bool)> list = new List<(string, Color, bool)>();
            float some = 0.02f * (all.x + all.y + all.z + all.w);
            if (all.x > some) list.Add(("Matter", GraphStyle.Matter, false));
            if (all.y > some) list.Add(("Life", GraphStyle.Life, false));
            if (all.z > some) list.Add(("Mind", GraphStyle.Humans, false));
            if (all.w > some && list.Count < 3) list.Add(("Wealth", FrontierLaw.Capital, false));
            if (list.Count == 1) list[0] = ("Known", list[0].Item2, false);
            list.Add(("Possible", GraphStyle.Text, true));
            return key = list.ToArray();
        }

        /// <summary>What a road's breadth means, and, where all roads are there to be compared, what the height it ends at does.</summary>
        const string Broader = "The broader, the more ways go there", Higher = "Higher up: grows faster than the rest";

        /// <remarks>Each line stays left of the row of words at the foot: about 37 letters.</remarks>
        internal static string Light() => Covered || NextState.Away ? "" : NextState.Stop != null ? "Loose: what was foretold\nSolid: what happened"
            : !NextState.Happened || NextState.Open ? NextState.Picked != null || NextState.Example != null ? Broader : Higher + "\n" + Broader : Surprised ? "Loose: what could have come\nWhite: a surprise" : "Loose: what could have come\nSolid: what came";

        static int looked = -1;
        static bool surprised;

        /// <summary>Something of what one sees left its cloud.</summary>
        static bool Surprised
        {
            get
            {
                if (looked == NextState.Version) return surprised;
                looked = NextState.Version;
                surprised = false;
                NextBook.Group g = NextState.Group;
                bool alone = NextState.Picked != null || NextState.Example != null;
                for (int i = 0; i < g.Strands.Count && !surprised; i++)
                {
                    NextBook.Strand s = g.Strands[i];
                    if (!alone || NextState.Asks(s)) surprised = NextState.Of(s) is NextBook.Cast c && c.Missed(NextState.Measured(s, c, NextState.After));
                }

                return surprised;
            }
        }

        // ------------------------------------------------------------------ numbers

        /// <summary>A number with the two figures that count: "4.3", "59", "1,500", "2 billion".</summary>
        static string Two(float r)
        {
            if (r >= 1e9f) return Two(r / 1e9f) + " billion";
            if (r >= 1e6f) return Two(r / 1e6f) + " million";
            if (r < 9.95f) return r.ToString("0.#", plain);
            float step = Mathf.Pow(10, Mathf.Floor(Mathf.Log10(r)) - 1);
            return (Mathf.Round(r / step) * step).ToString("#,0", plain);
        }

        /// <summary>A step of something that is told in steps, not in shares.</summary>
        static string Step(NextBook.Strand s, float step)
        {
            string n = Two(Mathf.Abs(step));
            return n + (!(s.unit ?? "").StartsWith("%", StringComparison.Ordinal) ? "" : n == "1" ? " point" : " points");
        }

        /// <summary>
        /// Whether it is hard to say what comes: in the year that is told the upper end of the range is ten times the lower one or more, or
        /// the range takes most of a hundred. The middle of such a range says next to nothing, so it is not told as if it did.
        /// </summary>
        internal static bool Vague(NextBook.Strand s, NextBook.Cast c, int ahead)
        {
            if (s.Plain > 0 || c.Ahead < 1) return false;
            ahead = Mathf.Min(ahead, c.Ahead);
            return c.Vague(ahead) || s.Group.level && (s.unit ?? "").StartsWith("%", StringComparison.Ordinal) && Get(c.hi80, ahead) - Get(c.lo80, ahead) > 60;
        }

        const string Hard = "hard to say", Beyond = "too far to say", Same = "the same";

        /// <summary>What is foretold for the year that is told: how much it will change, or where it will stand in a group that is told by that.</summary>
        static string Comes(NextBook.Strand s, NextBook.Cast c)
        {
            int ahead = Mathf.Min(NextState.Told, c.Ahead);
            return c.Untold(ahead) ? Beyond : Vague(s, c, ahead) ? Hard : Reckoned(s, s.Times(s.Now(c), c.Mid[ahead])) ?? "\u2248 " + Becomes(s, c, c.Mid[ahead]);
        }

        /// <summary>
        /// In homes the rule sees nothing smaller than half of one in a hundred: such a number stands for "hardly any", and is told so.
        /// Null where a number is a number.
        /// </summary>
        static string Reckoned(NextBook.Strand s, float value) => s.Group.Points && value <= 0.501f && (s.unit ?? "").StartsWith("%", StringComparison.Ordinal) ? "under 1%" : null;

        /// <summary>Why nothing is said of a thing that falls and that the rule lets rise again, and how often such a rise came true.</summary>
        static string Turning(NextBook.Group g, bool now) => $"It {(now ? "is" : "was")} falling, and the rule cannot tell a dip from the end." +
            (g.comebacks is float n ? $" It let such things rise again, and {Mathf.RoundToInt(n).ToString(plain)} of 100 did." : " That it comes back is far from sure.");

        /// <summary>A thing so many doublings from where it stood: the amount in a group that is told by that, else the change; a price got cheaper or dearer.</summary>
        static string Becomes(NextBook.Strand s, NextBook.Cast c, float doublings) => s.Group.level || s.Group.Points ? Amount(s, s.Times(s.Now(c), doublings)) : Change(s, doublings);

        /// <summary>What came, and where that left the cloud what had been foretold: "+510%, not ≈ +17%".</summary>
        static string Came(NextBook.Strand s, NextBook.Cast c, int after, out bool left)
        {
            left = c.Missed(after);
            string came = Becomes(s, c, c.Real[after]);
            if (!left || Vague(s, c, after)) return came;
            string told = Becomes(s, c, c.Mid[after]);
            if (told == came) return came;
            if (Reckoned(s, s.Times(s.Now(c), c.Mid[after])) is string hardly) return came + ", not " + hardly;
            if (told == Same) told = "0%";
            // what both end in is said once: "240 times cheaper, not ≈ 11"
            foreach (string end in Alike)
            {
                if (came.EndsWith(end, StringComparison.Ordinal) && told.EndsWith(end, StringComparison.Ordinal)) told = told.Substring(0, told.Length - end.Length);
            }

            return came + ", not \u2248 " + told;
        }

        static readonly string[] Alike = { " times cheaper", " times dearer", " times" };

        /// <summary>In a test the numbers at the names are those the sentence tells of: what was foretold, what came. Null: none of its own.</summary>
        static string Tested(NextBook.Strand s, bool came)
        {
            NextBook.Example e = NextState.Example;
            int i = e == null || NextState.Picked != null ? -1 : e.Strands.IndexOf(s);
            string says = i == 0 ? came ? e.came : e.told : i == 1 && e.beside != null && e.beside.Length > 1 ? e.beside[came ? 1 : 0] : null;
            return string.IsNullOrEmpty(says) ? null : Number(says);
        }

        /// <summary>What had been foretold of an arm that is asked about alone, to stand at the end of its cloud once one sees what came; nothing where both are the same.</summary>
        internal static string Foretold(NextBook.Strand s, bool named)
        {
            NextBook.Cast c = NextState.Of(s);
            int after = NextState.Measured(s, c, NextState.After);
            if (after == 0 || c.Untold(after)) return "";
            string told = Tested(s, false), came = Tested(s, true);
            if (told != null && told == came) return "";
            return (named ? s.Word + ", foretold" : "foretold") + " <size=112%>" + (told != null ? "\u2248 " + told : Vague(s, c, after) ? Hard : Reckoned(s, s.Times(s.Now(c), c.Mid[after])) ?? "\u2248 " + Becomes(s, c, c.Mid[after])) + "</size>";
        }

        /// <summary>
        /// What an arm does, to be written behind its name: what is foretold for the year that is told; after reality has run what came, and
        /// where that left the cloud what had been foretold.
        /// </summary>
        internal static string Does(NextBook.Strand s, out bool left)
        {
            left = false;
            NextBook.Cast c = NextState.Of(s);
            if (c == null || c.Ahead < 1) return "";
            if (!NextState.Happened || NextState.Open) return Tested(s, false) is string told ? "\u2248 " + told : Comes(s, c);
            if (NextState.Running || NextState.After <= 0) return "";
            int after = NextState.Measured(s, c, NextState.After);
            if (after == 0) return "";
            string came = Came(s, c, after, out left);
            return Tested(s, true) ?? came;
        }

        /// <summary>
        /// The name of an arm with what it does, to stand at its end: on one line, on two, on two without what had been foretold, or the
        /// name alone. The figure is what one came for: it is larger and brighter than the name. Asked about alone, what had been foretold
        /// stands at the cloud instead, or behind it where the two are too close for that.
        /// </summary>
        internal static string Ends(NextBook.Strand s, int form, bool pointed, bool alone, bool close, out bool left)
        {
            string does = Does(s, out left), told = "";
            if (does.Length == 0 || form > 2) return s.Word;
            int not = does.IndexOf(", not ", StringComparison.Ordinal);
            if (not > 0)
            {
                if (form < 2 && !alone) told = "<color=#A9ADB8>" + does.Substring(not) + "</color>";
                does = does.Substring(0, not);
            }

            if (alone && close && form < 2 && Foretold(s, false) is string said && said.Length > 0) told = "<color=#A9ADB8>, " + said + "</color>";

            string name = left || pointed ? s.Word : (NextState.Happened && !NextState.Open ? "<color=#8C909B>" : "<color=#A9ADB8>") + s.Word + "</color>";
            return name + (form > 0 ? "\n" : "  ") + (left ? "<b>" : "") + "<size=112%>" + does + "</size>" + (left ? "</b>" : "") + told;
        }

        /// <summary>A change in plain figures: "+25%", "−18%", "12 times", "15 times cheaper".</summary>
        internal static string Change(NextBook.Strand s, float doublings)
        {
            if (float.IsNaN(doublings)) return "";
            if (s.Plain > 0) return (doublings < 0 ? "\u2212" : "+") + Step(s, doublings * s.Plain);
            float r = Mathf.Pow(2, doublings);
            if (r >= (s.price ? 1.95f : 3)) return Two(r) + (s.price ? " times dearer" : " times");
            if (s.price && r <= 1 / 1.95f) return Two(1 / r) + " times cheaper";
            if (r < 0.02f) return "1/" + Two(1 / r);
            int whole = Mathf.RoundToInt(100 * (r - 1));
            return whole == 0 ? Same : (whole < 0 ? "\u2212" : "+") + Mathf.Abs(whole).ToString(plain) + "%";
        }

        /// <summary>A change that was measured or predicted as a share of the whole: "−58%".</summary>
        internal static string Percent(float share)
        {
            int p = Mathf.RoundToInt(100 * share);
            return p == 0 ? "nothing" : (p < 0 ? "\u2212" : "+") + Mathf.Abs(p).ToString("#,0", plain) + "%";
        }

        /// <summary>An amount with what it is counted in, where that is short: "$3 per watt".</summary>
        internal static string Number(float value, NextBook.Strand s) => Amount(s, value) + s.Per;

        /// <summary>An amount with its sign: "$58,100", "14%", "2.3 trillion trillion".</summary>
        static string Amount(NextBook.Strand s, float value)
        {
            if (float.IsNaN(value)) return "";
            // a hair more, so that 61.5 is told alike wherever it comes from: a curve through it meets it to six figures only
            return (value < 0 ? "\u2212" : "") + s.Coin + Figures(Math.Abs(value) * s.Each * 1.000002) + ((s.unit ?? "").StartsWith("%", StringComparison.Ordinal) ? "%" : (s.unit ?? "").Contains("per 100 ") ? " per 100" : "");
        }

        /// <summary>A number as one reads it: two or three figures that count, whatever its size.</summary>
        static string Figures(double v)
        {
            if (v <= 0) return "0";
            string more = "";
            for (; v >= 1e15; v /= 1e12) more += " trillion";
            if (more.Length > 0) return (v >= 999.5e9 ? Two((float)(v / 1e12)) + " trillion" : Two((float)v)) + more;
            if (v >= 999500) return FrontierLaw.Short(v, 3);
            if (v >= 0.995) return v >= 99.5 ? (Math.Round(v / Tens(v, 3)) * Tens(v, 3)).ToString("#,0", plain) : FrontierLaw.Short(v);
            if (v < 1e-5) return "1/" + Two((float)(1 / v));
            return (Math.Round(v / Tens(v, 2)) * Tens(v, 2)).ToString("0.#######", plain);
        }

        /// <summary>One unit of the last of so many figures of a number.</summary>
        static double Tens(double v, int figures) => Math.Pow(10, Math.Floor(Math.Log10(v)) + 1 - figures);

        // ------------------------------------------------------------------ the card

        /// <summary>Rows and words a card has room for (the panel cuts what is more, from its end).</summary>
        const int RowsWide = 8, RowsUpright = 5, WordsAtMost = 60;

        /// <summary>What nobody could have known does not get a cause made up for it.</summary>
        const string NotKnown = "What pushed it there this forecast did not know.";

        /// <summary>
        /// An arm: how much it was, what was foretold and what came; then its causes, each in a sentence with its part of the push. They
        /// explain why it was expected, for the first ten years, never why it came. What has no room is told as one rest.
        /// </summary>
        internal static Card Card(NextBook.Strand s)
        {
            // asked for while its river is still on its way: then for the year it will come in
            NextBook.Group g = s.Group;
            bool shown = g == NextState.Group;
            int cast = shown ? NextState.Cast : g.CastAt(Mathf.Round(FrontierState.Year));
            bool open = NextState.IsOpen(g, cast), upright = NextStage.Upright;
            NextBook.Cast c = s.At[cast];
            Card card = new Card { Title = s.Word, Subtitle = Join(Full(s), s.Counted, ", "), Accent = s.Tint };
            if (c == null)
            {
                card.Text = $"In {g.Casts[cast]} too little was known about it to make a forecast.";
                return card;
            }

            int told = shown ? NextState.Told : g.Told, ahead = Mathf.Min(told, c.Ahead), until = c.from + ahead;
            int after = NextState.Measured(s, c, shown ? NextState.After : Mathf.Min(told, Mathf.Max(0, g.Last - c.from)));
            bool ran = shown && NextState.Happened && !NextState.Running && !open && after > 0, missed = ran && c.Missed(after);
            // one year for the range and for the two numbers: the last that was counted, where one compares
            if (ran) until = c.from + (ahead = Mathf.Min(after, c.Ahead));
            bool untold = c.Untold(ahead);
            float lo = c.Lost && untold ? float.NaN : Get(c.lo80, ahead), hi = c.Lost && untold ? float.NaN : Get(c.hi80, ahead);
            string range = float.IsNaN(lo) || float.IsNaN(hi) ? "" : $"Between {(Reckoned(s, lo) != null ? "hardly any" : "\u2248" + Amount(s, lo))} and \u2248{Amount(s, hi)} by {until}, eight times out of ten.";
            string lost = !missed ? "" : NextState.Example is NextBook.Example e && e.Strands.Contains(s) && s == e.Strands[0] && !string.IsNullOrEmpty(e.unforeseen) ? $"Not foreseen: {e.unforeseen}." : NotKnown;
            card.Text = missed && upright ? lost : range;
            card.Source = Source(c.from);
            if (!ran || !missed && !upright) card.Row((c.known ?? s.Since(c.from)).ToString(plain), Amount(s, s.Now(c)));
            card.Row($"{until}, foretold", untold ? Beyond : Vague(s, c, ahead) ? Hard : Reckoned(s, Get(c.mid, ahead)) ?? "\u2248 " + Amount(s, Get(c.mid, ahead)));
            if (ran) card.Row($"{c.from + after}, real", $"<color=#FFFFFF>{Amount(s, s.Value(c.from + after))}</color>");
            if (missed && !upright) card.Row($"<color=#FFFFFF>{lost}</color>", "");

            float all = 0;
            for (int i = 0; c.why != null && i < c.why.Length; i++) all += Mathf.Abs(c.why[i] ?? 0);
            // causes explain a number: where none can be told, that it cannot is the whole story
            if (untold) card.Text = Join(card.Text, Turning(g, c.from == g.Casts[g.Casts.Length - 1]));
            else if (all > 0)
            {
                if (!g.Proven) card.Text = Join(card.Text, "None of its causes is proven.");
                if (told > g.Told) card.Text = Join(card.Text, $"Causes: in the first {Spelled(g.Told)} years.");
                Causes(card, s, c, all, (upright ? RowsUpright : RowsWide) - card.Rows.Count);
            }

            return card;
        }

        static string Source(int from) => $"Simulated from {from} with nothing later. The numbers are today's, corrected ones; people of {from} saw rougher ones. Whoever chose the causes knew how history went.";

        /// <summary>The strongest causes, as many as have a stream, and what is left over in one row; long sentences give way to a name until all of it can be read at a glance.</summary>
        static void Causes(Card card, NextBook.Strand s, NextBook.Cast c, float all, int room)
        {
            NextBook.Group g = s.Group;
            NextStreams.Drawn(c.why, out int lifts, out int drags);
            int most = Mathf.Min(room, lifts + drags), first = card.Rows.Count;
            List<(NextBook.Cause cause, float part)> told = new List<(NextBook.Cause, float)>();
            float up = 0, down = 0;
            foreach (int i in Order(c.why))
            {
                float part = (c.why[i] ?? 0) / all;
                if (told.Count < most && g.CauseAt(i) is NextBook.Cause cause && Mathf.Abs(part) >= 0.005f) told.Add((cause, part));
                else if (part > 0) up += part;
                else down -= part;
            }

            // the rest needs a row of its own
            if (up + down >= 0.005f && told.Count == room && told.Count > 1)
            {
                float part = told[told.Count - 1].part;
                if (part > 0) up += part;
                else down -= part;
                told.RemoveAt(told.Count - 1);
            }

            string With(string says, NextBook.Cause cause) => !g.Proven || cause.Doubt.Length == 0 ? says : says + (says.EndsWith(".", StringComparison.Ordinal) ? "" : ".") + " <color=#7C808B>" + cause.Doubt + "</color>";
            foreach ((NextBook.Cause cause, float part) in told)
            {
                card.Row(With(cause.When(part > 0, c.from).says ?? cause.says ?? cause.name ?? "", cause), Mathf.RoundToInt(100 * Mathf.Abs(part)).ToString(plain) + (part > 0 ? "% lift" : "% drag"),
                    Mathf.Abs(part), part > 0 ? s.Tint : Ash);
            }

            if (up + down >= 0.005f)
            {
                string side = down <= 0.1f * (up + down) ? "lift" : up <= 0.1f * (up + down) ? "drag" : up >= down ? "mostly lift" : "mostly drag";
                card.Row("The rest", $"{Mathf.Max(1, Mathf.RoundToInt(100 * (up + down))).ToString(plain)}%, {side}", up + down, up >= down ? s.Tint : Ash);
            }

            // the longest sentence first
            for (int turn = 0; turn < told.Count && Count(card) > WordsAtMost; turn++)
            {
                int longest = -1, words = 0;
                for (int k = 0; k < told.Count; k++)
                {
                    int n = Count(card.Rows[first + k].Label) - Count(With(told[k].cause.Word(told[k].part > 0, c.from), told[k].cause));
                    if (n <= words) continue;
                    words = n;
                    longest = k;
                }

                if (longest < 0) return;
                card.Rows[first + longest].Label = With(told[longest].cause.Word(told[longest].part > 0, c.from), told[longest].cause);
            }
        }

        /// <summary>Words of a card as the panel counts them: the first sentence of its source stands for all of it; figures are no words.</summary>
        static int Count(Card card)
        {
            string from = card.Source ?? "";
            int stop = from.IndexOf(". ", StringComparison.Ordinal), n = Count(card.Title) + Count(card.Subtitle) + Count(card.Text) + Count(stop > 0 ? from.Substring(0, stop) : from);
            foreach (CardRow r in card.Rows) n += Count(r.Label) + Count(r.Value);
            return n;
        }

        static int Count(string text)
        {
            int n = 0;
            foreach (string w in (text ?? "").Split(' '))
            {
                foreach (char ch in w)
                {
                    if (!char.IsLetterOrDigit(ch)) continue;
                    n += char.IsLetter(ch) ? 1 : 0;
                    break;
                }
            }

            return n;
        }

        /// <summary>What drags has no colour of its own: it goes out.</summary>
        static readonly Color Ash = Color.Lerp(GraphStyle.TextDim, GraphStyle.Text, 0.4f);

        static float Get(float?[] a, int year) => a != null && year >= 1 && year <= a.Length && a[year - 1].HasValue ? a[year - 1].Value : float.NaN;

        /// <summary>What the whole name says beyond the word at the arm; empty when that says it all.</summary>
        static string Full(NextBook.Strand s)
        {
            string rest = s.name == s.Word ? "" : s.name.StartsWith(s.Word + ": ", StringComparison.Ordinal) ? s.name.Substring(s.Word.Length + 2) : s.name;
            return rest.Length == 0 ? "" : char.ToUpperInvariant(rest[0]) + rest.Substring(1);
        }

        /// <summary>The causes of a forecast, the strongest first.</summary>
        internal static int[] Order(float?[] why)
        {
            int[] order = new int[why.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Array.Sort(order, (a, b) => Mathf.Abs(why[b] ?? 0).CompareTo(Mathf.Abs(why[a] ?? 0)));
            return order;
        }
    }
}
