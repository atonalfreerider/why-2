using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Laws
{
    /// <summary>A formula drawn by Tools/laws/plates.py: which picture it is on and where, in pixels from the top left.</summary>
    public sealed class LawFormula
    {
        public int picture, x, y, w, h;

        /// <summary>How wide it is for its height.</summary>
        [JsonIgnore] public float Aspect => h > 0 ? w / (float)h : 1;

        /// <summary>Its place on the picture as a texture counts: from the bottom left, 0..1.</summary>
        [JsonIgnore] public Rect Place => new Rect(x / Size, 1 - (y + h) / Size, w / Size, h / Size);

        /// <summary>Pixels of a picture to a side, and of a letter on it.</summary>
        internal const float Size = 4096;

        public const float Letter = 64;
    }

    /// <summary>One sign of a law's formula: what it means and what it is counted in.</summary>
    public sealed class LawSign
    {
        public string sign = "", means = "", unit = "";
    }

    /// <summary>The one question a law was asked, what it said and what was measured. All of it is text, ready made.</summary>
    public sealed class LawCheck
    {
        public string question = "", said = "", measured = "", error = "", unit = "", basis = "", miss = "", source = "", url = "";

        /// <summary>The number it is checked against is itself the outcome of a model or a scaling up.</summary>
        public bool Estimate => basis == "estimate";

        /// <summary>Its numbers were fitted to the same measurements it is checked against.</summary>
        public bool fitted;

        /// <summary>Right on it, or within a tenth of what was measured.</summary>
        public bool near;
    }

    /// <summary>The law drawn: a line and what was measured, both in 0..1 from the left and from the bottom; the ends of both axes as text.</summary>
    public sealed class LawCurve
    {
        public string x = "", xunit = "", xfrom = "", xto = "", y = "", yunit = "", yfrom = "", yto = "", source = "";
        public bool logx, logy;

        /// <summary>The stones are estimates, not measured.</summary>
        public bool guess;
        public float[][] line = Array.Empty<float[]>(), points = Array.Empty<float[]>();

        /// <summary>Where the line stands at so far from the left (its points run from left to right); its end beyond them.</summary>
        public float At(float x)
        {
            float[] before = null;
            foreach (float[] p in line)
            {
                if (p == null || p.Length < 2) continue;
                if (p[0] >= x) return before == null || p[0] <= before[0] ? p[1] : before[1] + (p[1] - before[1]) * (x - before[0]) / (p[0] - before[0]);
                before = p;
            }

            return before == null ? 0 : before[1];
        }

        /// <summary>The line is drawn at this place from the left, or all but: only there can something measured miss it.</summary>
        public bool Reaches(float x)
        {
            float from = float.MaxValue, to = float.MinValue;
            foreach (float[] p in line)
            {
                if (p == null || p.Length < 2) continue;
                from = Math.Min(from, p[0]);
                to = Math.Max(to, p[0]);
            }

            return x >= from - 0.02f && x <= to + 0.02f;
        }

        /// <summary>A number of the law that a reader may turn, with the line for each of its values; null where there is none.</summary>
        public LawTurn turn;

        /// <summary>A second line that belongs to the first (hunter and hunted), and what the two are called; null and none where there is one.</summary>
        public float[][] second;

        public string[] names;

        /// <summary>A share of the picture's height by which something measured stands off the line, from which the miss is drawn.</summary>
        public const float SeenMiss = 0.1f;

        /// <summary>Once read: what is not whole is none, and every line runs from left to right, as all who read one take it to.</summary>
        internal void Settle()
        {
            if (!Drawn(line)) line = Array.Empty<float[]>();
            if (!Drawn(second)) second = null;
            if (turn != null && !(line.Length > 0 && turn.Whole)) turn = null;
            Forward(line);
            Forward(second);
            if (turn == null) return;
            foreach (float[][] l in turn.lines) Forward(l);
            if (turn.seconds == null) return;
            foreach (float[][] l in turn.seconds) Forward(l);
        }

        static void Forward(float[][] l)
        {
            if (Drawn(l) && l[0][0] > l[l.Length - 1][0]) Array.Reverse(l);
        }

        /// <summary>At least two points of two numbers each, and no gap between them.</summary>
        internal static bool Drawn(float[][] l) => l != null && l.Length > 1 && Array.TrueForAll(l, p => p != null && p.Length > 1);

        /// <summary>Something measured stands visibly off the line.</summary>
        [JsonIgnore]
        public bool Misses
        {
            get
            {
                foreach (float[] p in points)
                {
                    if (p != null && p.Length > 1 && Reaches(p[0]) && Math.Abs(p[1] - At(p[0])) > SeenMiss) return true;
                }

                return false;
            }
        }
    }

    /// <summary>One number of a law turned: what it is called and counted in, its values, and for each what the law then forecasts and how its
    /// line runs. The value <see cref="start"/> is that of the book's own case, the picture as it stands without turning.</summary>
    public sealed class LawTurn
    {
        public string name = "", unit = "", what = "";

        /// <summary>The unit where the value is 1, where it is another word then ("1 Sun", not "1 Suns").</summary>
        public string one = "";

        public string[] values = Array.Empty<string>(), says = Array.Empty<string>();
        public int start;

        /// <summary>One looks for the value that fits what was measured: the measurements belong to every value, not to the book's case only.</summary>
        public bool seek;

        public float[][][] lines = Array.Empty<float[][]>(), seconds;

        /// <summary>A value, a sentence and a line for each.</summary>
        public bool Whole => values != null && says != null && lines != null && values.Length >= 2 && says.Length == values.Length && lines.Length == values.Length
            && start >= 0 && start < values.Length && Array.TrueForAll(lines, LawCurve.Drawn)
            && (seconds == null || seconds.Length == 0 || seconds.Length == values.Length && Array.TrueForAll(seconds, LawCurve.Drawn));
    }

    /// <summary>One old clock a law spoke in: how far it missed, where the best simple guess missed by 100; -1 nearer than that, 0 as near, 1 farther.</summary>
    public sealed class LawClock
    {
        public string clock = "", name = "";
        public int miss, how;
    }

    /// <summary>How a law did when the clock was set back: a sentence, and the clocks it spoke in, the nearest first.</summary>
    public sealed class LawClocks
    {
        public string says = "";
        public LawClock[] rows = Array.Empty<LawClock>();
    }

    /// <summary>One of the fifteen kinds of law.</summary>
    public sealed class LawForm
    {
        public string id = "", name = "", line = "", says = "", question = "";
        public LawFormula formula;

        [JsonIgnore] public readonly List<Law> Laws = new List<Law>();
    }

    /// <summary>A question the kinds answer: one main root.</summary>
    public sealed class LawQuestion
    {
        public string id = "", text = "";
    }

    /// <summary>A time in which laws began to rule.</summary>
    public sealed class LawEra
    {
        public string id = "", name = "", tier = "";
    }

    /// <summary>How surely a law holds.</summary>
    public enum LawGrade { Law, Rule, Model, Conjecture, Fell }

    /// <summary>One law of the book.</summary>
    public sealed class Law
    {
        public string id = "", name = "", title = "", who = "", era = "", tier = "", grade = "", why = "", says = "", line = "", foretells = "", holds = "", breaks = "", sees = "", ends = "";
        public string[] forms = Array.Empty<string>(), kin = Array.Empty<string>();
        public LawSign[] signs = Array.Empty<LawSign>();

        /// <summary>Words somebody would type who does not know our name for it, parted by "\u00B7".</summary>
        public string words = "";

        /// <summary>When it began to rule: years after the Big Bang (matter), or years before 2026; one of the two is there.</summary>
        public double? from, ago;

        /// <summary>For a law that fell, the one line that says why.</summary>
        public string fell = "";

        /// <summary>It rules to this day.</summary>
        public bool still = true;

        public LawCheck check;
        public LawCurve curve;
        public LawFormula formula;

        /// <summary>Null where it spoke in none of the old clocks.</summary>
        public LawClocks clocks;

        [JsonIgnore] public GraphLevel Level;
        [JsonIgnore] public LawGrade Grade;
        [JsonIgnore] public LawEra Era;
        [JsonIgnore] public readonly List<LawForm> Forms = new List<LawForm>();

        /// <summary>Laws of the same shape in the other tiers.</summary>
        [JsonIgnore] public readonly List<Law> Kin = new List<Law>();

        /// <summary>How long ago it began to rule, in years before now.</summary>
        [JsonIgnore] public double YearsAgo => ago ?? Math.Max(0, LawBook.Age - (from ?? 0));

        /// <summary>Its grade in plain words, as the card says it.</summary>
        [JsonIgnore]
        public string GradeWords => Grade == LawGrade.Law ? "law of nature" : Grade == LawGrade.Rule ? "holds, with a known miss" : Grade == LawGrade.Model ? "a model"
            : Grade == LawGrade.Conjecture ? "a guess" : "fell";
    }

    /// <summary>
    /// The book of laws (Resources/Data/laws/laws.json, written by Tools/laws/export.py): every law with its question, its forecast and what
    /// was measured, the fifteen kinds they are of, the five questions the kinds answer, which laws are at work in which view, and which law is
    /// at work between a cause and its effect. Read once; nobody writes to it.
    /// </summary>
    public sealed class LawBook
    {
        public const string Path = "Data/laws/laws";

        /// <summary>Years from the Big Bang to now, as the book counts them.</summary>
        internal const double Age = 13.787e9;

        public LawForm[] forms = Array.Empty<LawForm>();
        public LawQuestion[] questions = Array.Empty<LawQuestion>();
        public LawEra[] eras = Array.Empty<LawEra>();
        public Law[] laws = Array.Empty<Law>();
        public Dictionary<string, string[]> views = new Dictionary<string, string[]>();
        public Dictionary<string, string> steps = new Dictionary<string, string>();

        /// <summary>For each view the times whose laws rule there.</summary>
        public Dictionary<string, string[]> times = new Dictionary<string, string[]>();

        /// <summary>The steps whose law speaks of the cause itself, and not of what came of it.</summary>
        public HashSet<string> causes = new HashSet<string>();

        /// <summary>
        /// The laws that go along with the story (written from Tools/laws/along.py): for a stop of the guided tour, and for a first moment of
        /// matter, the law at work there; for a view of the ages of people pairs of a turning point and its law, the foremost first. A stop or a
        /// moment without one shows nothing.
        /// </summary>
        public Dictionary<string, string> tour = new Dictionary<string, string>(), first = new Dictionary<string, string>();

        // Nested Lists instead of string[][] to avoid Unity 6000.7 IL2CPP Type.FullName SIGSEGV on jagged arrays in generic arguments.
        public Dictionary<string, List<List<string>>> over = new Dictionary<string, List<List<string>>>();

        readonly Dictionary<string, Law> byId = new Dictionary<string, Law>(StringComparer.Ordinal);
        readonly Dictionary<string, List<Law>> inView = new Dictionary<string, List<Law>>(StringComparer.Ordinal);

        public static LawBook Load(string text)
        {
            LawBook book = JsonConvert.DeserializeObject<LawBook>(text);
            if (book?.laws == null || book.laws.Length == 0) return null;
            Dictionary<string, LawForm> kinds = new Dictionary<string, LawForm>(StringComparer.Ordinal);
            foreach (LawForm f in book.forms) kinds[f.id] = f;
            foreach (Law l in book.laws) book.byId[l.id] = l;
            foreach (Law l in book.laws)
            {
                l.Level = l.tier == "matter" ? GraphLevel.Matter : l.tier == "life" ? GraphLevel.Life : GraphLevel.Humans;
                l.Grade = l.grade == "law" ? LawGrade.Law : l.grade == "rule" ? LawGrade.Rule : l.grade == "model" ? LawGrade.Model : l.grade == "fell" ? LawGrade.Fell : LawGrade.Conjecture;
                l.Era = Array.Find(book.eras, e => e.id == l.era);
                l.words ??= "";
                l.curve?.Settle();
                foreach (string f in l.forms)
                {
                    if (!kinds.TryGetValue(f, out LawForm kind)) continue;
                    l.Forms.Add(kind);
                    kind.Laws.Add(l);
                }

                foreach (string k in l.kin)
                {
                    if (book.byId.TryGetValue(k, out Law kin)) l.Kin.Add(kin);
                }
            }

            foreach (KeyValuePair<string, string[]> v in book.views)
            {
                List<Law> here = new List<Law>();
                foreach (string id in v.Value)
                {
                    if (book.byId.TryGetValue(id, out Law l)) here.Add(l);
                }

                book.inView[v.Key] = here;
            }

            return book;
        }

        static readonly List<Law> none = new List<Law>();

        /// <summary>
        /// The times of a view with their laws, each time's in the book's order, and after them what rules in the view from another time,
        /// under that time; none for a view without a list of its own.
        /// </summary>
        public List<(LawEra era, List<Law> laws)> Times(string view)
        {
            var found = new List<(LawEra, List<Law>)>();
            if (view == null || times == null || !times.TryGetValue(view, out string[] ids) || ids == null) return found;
            foreach (string id in ids) Gather(Array.Find(eras, e => e.id == id), l => true);
            List<Law> own = inView.TryGetValue(view, out List<Law> here) ? here : none;
            foreach (LawEra era in eras)
            {
                if (Array.IndexOf(ids, era.id) < 0) Gather(era, own.Contains);
            }

            return found;

            void Gather(LawEra era, Predicate<Law> its)
            {
                if (era == null) return;
                List<Law> of = new List<Law>();
                foreach (Law l in laws)
                {
                    if (l.era == era.id && its(l)) of.Add(l);
                }

                if (of.Count > 0) found.Add((era, of));
            }
        }

        /// <summary>The time whose laws hold under all the others, since the first instant.</summary>
        public const string BeforeTime = "before";

        /// <summary>A view's times with the laws from before time in front of them, all of them: where the way "Under it all" leads.</summary>
        public List<(LawEra era, List<Law> laws)> TimesFromTheStart(string view)
        {
            var found = Times(view);
            found.RemoveAll(t => t.era.id == BeforeTime);
            LawEra before = Array.Find(eras, e => e.id == BeforeTime);
            List<Law> its = new List<Law>(Array.FindAll(laws, l => l.era == BeforeTime));
            if (before != null && its.Count > 0) found.Insert(0, (before, its));
            return found;
        }

        public Law Of(string id) => id != null && byId.TryGetValue(id, out Law l) ? l : null;

        /// <summary>The laws at work in a view, or in a picture of the present ("where", "why", "next", "person", "machines"); never null.</summary>
        public IReadOnlyList<Law> In(string view) => view != null && inView.TryGetValue(view, out List<Law> here) ? here : none;

        /// <summary>The law at work at a stop of the guided tour (its id); null where none is told.</summary>
        public Law OfStop(string stop) => stop != null && tour.TryGetValue(stop, out string id) ? Of(id) : null;

        /// <summary>The law at work at a first moment of matter (its id); null where none is told.</summary>
        public Law OfFirst(string moment) => moment != null && first.TryGetValue(moment, out string id) ? Of(id) : null;

        /// <summary>The turning points that stand over a view of the ages of people with their laws, the foremost first; never null.</summary>
        public List<(string moment, Law law)> Over(string view)
        {
            var found = new List<(string, Law)>();
            if (view == null || !over.TryGetValue(view, out List<List<string>> pairs) || pairs == null) return found;
            foreach (List<string> p in pairs)
            {
                if (p != null && p.Count > 1 && byId.TryGetValue(p[1], out Law l)) found.Add((p[0], l));
            }

            return found;
        }

        /// <summary>The law at work between two turning points (their ids); null where none is known.</summary>
        public Law Between(string cause, string effect) => steps.TryGetValue(cause + " > " + effect, out string id) ? Of(id) : null;

        /// <summary>That law speaks of the cause itself, and not of what came of it.</summary>
        public bool OfCause(string cause, string effect) => causes.Contains(cause + " > " + effect);
    }
}
