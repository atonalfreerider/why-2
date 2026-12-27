using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What "What next" is asked to show: which river, from which year, whether reality runs through the forecast, which arm is
    /// asked about, which example or stop is told. The year asked for is <see cref="FrontierState.Year"/>; the curtain glides to
    /// it. Written by the bar, by picks and by the curtain; read by the picture each frame. Main thread.
    /// </summary>
    public static class NextState
    {
        /// <summary>Seconds reality takes to run through the whole forecast, and through a short one.</summary>
        const float RunSeconds = 4f, RunShort = 1.8f;

        /// <summary>A year with no forecast of its own is left for the one before it after resting so long.</summary>
        const float Settles = 0.3f;

        /// <summary>Seconds the old river takes to run out, and the new one to come in.</summary>
        const float OutSeconds = 0.55f, InSeconds = 1.5f;

        public static NextBook Book { get; private set; }

        /// <summary>The picture that is open: the river, or one that stands beside the rivers in the row (<see cref="NextPictures"/>).</summary>
        public static NextPicture Picture { get; private set; }

        /// <summary>Another picture than the river is open: the river waits behind it.</summary>
        public static bool Away => Picture != NextPicture.River;

        /// <summary>The tab "Next year" (<see cref="NextYear"/>) is open: it is the first.</summary>
        public static bool Yearly => Picture == NextPicture.Year;

        public static void OpenYear() => OpenPicture(NextPicture.Year);

        /// <summary>One of the pictures that are no river.</summary>
        public static void OpenPicture(NextPicture picture)
        {
            if (Picture == picture || Group == null || !NextPictures.Ready(picture)) return;
            End();
            FrontierState.Picked = null;
            Picked = Lost = null;
            Example = null;
            Happened = Unknown = false;
            Ran = Solid = 0;
            Picture = picture;
            Changed();
        }

        /// <summary>A river is asked for: the picture before it gives way, and the river comes in anew.</summary>
        static bool Leave()
        {
            if (!Away) return false;
            Picture = NextPicture.River;
            coming = null;
            Gone = Come = 0;
            lastWant = float.NaN;
            Changed();
            return true;
        }

        /// <summary>The river shown, and the one asked for (another only while the old one runs out).</summary>
        public static NextBook.Group Group { get; private set; }

        public static NextBook.Group Chosen => coming ?? Group;

        /// <summary>The year the curtain stands at now.</summary>
        public static float Turned { get; private set; }

        /// <summary>The forecast in use: the last one made in the year asked for or before it.</summary>
        public static int Cast { get; private set; }

        public static int From => Group.Casts[Cast];

        /// <summary>The forecast in use of a thing; null where there is none, and where its river is not the one shown.</summary>
        public static NextBook.Cast Of(NextBook.Strand s) => s != null && s.Group == Group ? s.At[Cast] : null;

        /// <summary>The curtain is held by the pointer or a finger.</summary>
        public static bool Held { get; set; }

        /// <summary>Reality is asked for; how far it has run (0 to 1 of <see cref="Reach"/>), and how strongly it shows.</summary>
        public static bool Happened { get; private set; }

        public static float Ran { get; private set; }
        public static float Solid { get; private set; }
        public static bool Running => Happened && Ran < 1;

        /// <summary>What happened was asked for a year whose future nobody knows.</summary>
        public static bool Unknown { get; private set; }

        /// <summary>The year asked for that had no forecast of its own, 0 when it had one.</summary>
        public static int Missing { get; private set; }

        public static NextBook.Strand Picked { get; private set; }

        /// <summary>What was asked about when the year turned to one that knew too little of it, or null.</summary>
        public static NextBook.Strand Lost { get; private set; }

        /// <summary>That is asked about again where enough is known again, unless something else was asked in between.</summary>
        static Pick lostPick;

        public static NextBook.Example Example { get; private set; }
        public static NextBook.Stop Stop { get; private set; }

        /// <summary>One asks about this one alone: it was picked, or a test tells of it. Its step is larger, and it keeps its light.</summary>
        public static bool Asks(NextBook.Strand s) => s != null && (s == Picked || Picked == null && Example != null && Example.Strands.Contains(s));

        /// <summary>Years ahead that are told: as far as the tests of this river carry, in a test of the past up to its end.</summary>
        public static int Told => Example != null && Example.until > Example.year ? Example.until - Example.year : Group != null ? Group.Told : 10;

        /// <summary>The same as the picture has it now: it glides from one to the other.</summary>
        public static float Span { get; private set; } = 10;

        /// <summary>How far the river has come in after another was chosen, and how far the last one has run out.</summary>
        public static float Come { get; private set; } = 1;

        public static float Gone { get; private set; }

        /// <summary>Goes up when something changed that the words tell of.</summary>
        public static int Version { get; private set; }

        /// <summary>Seconds since a stop of the past was chosen.</summary>
        public static float StopTime { get; private set; }

        static NextBook.Group coming;
        static float comingYear, askedAt, lastWant, still;
        static bool dragged;

        /// <summary>While a stop is told the year line stands at its year; before it stood at this one.</summary>
        static float before = float.NaN, stopYear;

        internal static void Reset(NextBook book)
        {
            Book = book;
            coming = null;
            Group = null;
            Picked = Lost = null;
            lostPick = null;
            Example = null;
            Stop = null;
            before = float.NaN;
            Happened = Unknown = Held = dragged = false;
            Ran = Solid = Gone = Aside = 0;
            Come = 1;
            Missing = 0;
            Picture = NextPicture.River;
            if (book != null && book.Groups.Count > 0) Take(book.Groups[0], float.PositiveInfinity);
        }

        /// <summary>Years that must have passed before one can say how a forecast did.</summary>
        const int Enough = 3;

        /// <summary>The newest forecasts are still open: nobody knows yet.</summary>
        public static bool Open => IsOpen(Group, Cast);

        internal static bool IsOpen(NextBook.Group g, int cast) => g.Last - g.Casts[cast] < Mathf.Min(Enough, g.Told);

        /// <summary>How far the river has stepped aside for a stop of the past, 0 to 1.</summary>
        public static float Aside { get; private set; }

        /// <summary>Years after the forecast in use that have been measured.</summary>
        public static int Known => Mathf.Max(0, Group.Last - From);

        /// <summary>How many years ahead reality is told: as far as the forecast is, and as far as it is known.</summary>
        public static float Reach => Mathf.Min(Told, Mathf.Max(0, Group.Last - Turned));

        /// <summary>The same for the forecast in use, in whole years.</summary>
        public static int After => Mathf.Min(Told, Known);

        public static int LastCast => Group.Casts[Group.Casts.Length - 1];

        static void Changed() => Version++;

        // ------------------------------------------------------------------ what one can ask

        /// <summary>Another river. The one that is there runs out first.</summary>
        public static void Choose(NextBook.Group group, float year = float.NaN)
        {
            if (group == null) return;
            End();
            Lost = null;
            bool returns = Leave();
            if (group == Chosen)
            {
                if (!float.IsNaN(year)) FrontierState.Year = year;
                if (!float.IsNaN(year)) comingYear = year;
                Changed();
                return;
            }

            if (Example != null && Example.Group != group) Example = null;
            if (Picked != null && Picked.Group != group) FrontierState.Picked = null;
            Unknown = false;
            float to = float.IsNaN(year) ? FrontierState.Year : year;
            if (NextStage.Shown < 0.3f || returns) Take(group, to);
            else
            {
                coming = group;
                comingYear = to;
                askedAt = FrontierState.Year;
            }

            Changed();
        }

        /// <summary>For a passage: this river (null: the one asked for) is there at once, whole.</summary>
        internal static void There(NextBook.Group group)
        {
            End();
            bool returns = Away && group != null;
            if (returns) Picture = NextPicture.River;
            group ??= Chosen;
            if (group != null && (group != Group || returns)) Take(group, FrontierState.Year);
            coming = null;
            Gone = 0;
            Come = 1;
            Changed();
        }

        /// <summary>For a passage: the river that waits takes the place of the one that is there.</summary>
        internal static void Turnover()
        {
            if (coming == null) return;
            Take(coming, comingYear);
            Gone = 0;
            Come = 1;
        }

        static void Take(NextBook.Group group, float year)
        {
            coming = null;
            Group = group;
            int first = group.Casts[0], last = LastCast;
            Turned = Mathf.Clamp(year, first, last);
            Cast = group.CastAt(Mathf.Round(Turned));
            if (FrontierMode.Now == Mode.Next) FrontierState.Year = Mathf.Min(year, FrontierMode.Span.last);
            lastWant = float.NaN;
            Missing = 0;
            Lost = null;
            // reality waits until the new river is there, then runs through it
            Ran = 0;
            Span = Told;
            Changed();
        }

        /// <summary>Reality runs through the forecast; asked again it runs once more. The newest forecast has none yet.</summary>
        public static void Play()
        {
            if (Group == null) return;
            Lost = null;
            Unknown = Open;
            if (!Unknown)
            {
                Happened = true;
                Ran = 0;
                Solid = 1;
            }

            Changed();
        }

        /// <summary>Reality steps back: the forecast alone, as it looked then.</summary>
        public static void Hide()
        {
            Happened = Unknown = false;
            Lost = null;
            Changed();
        }

        /// <summary>Reality at once, all of it (frames taken for a check).</summary>
        internal static void Lay()
        {
            Play();
            Ran = 1;
        }

        /// <summary>An example: its year, its arms, what was said; reality waits to be asked.</summary>
        public static void Show(NextBook.Example example)
        {
            if (example == Example)
            {
                example = null;
            }

            FrontierState.Picked = null;
            End();
            Lost = null;
            Happened = Unknown = false;
            Ran = Solid = 0;
            Example = example;
            if (example != null) Choose(example.Group, example.year);
            Changed();
        }

        /// <summary>A stop of the past: what the engine said it would do beside what it did. Null ends it.</summary>
        public static void Tell(NextBook.Stop stop)
        {
            StopTime = 0;
            if (stop == null || stop == Stop) End();
            else
            {
                FrontierState.Picked = null;
                Leave();
                Example = null;
                Lost = null;
                if (Stop == null) before = FrontierState.Year;
                Stop = stop;
                FrontierState.Year = stop.year;
                stopYear = FrontierState.Year;
            }

            Changed();
        }

        /// <summary>No stop is told any more: the year is again the one that was asked for before.</summary>
        static void End()
        {
            if (Stop == null) return;
            Stop = null;
            if (FrontierMode.Now == Mode.Next && !float.IsNaN(before)) FrontierState.Year = before;
            before = float.NaN;
        }

        /// <summary>The present is seen another way, or this way again: the year of a stop belongs only to this one.</summary>
        internal static void Seen(bool here)
        {
            if (Stop == null) return;
            if (!here)
            {
                if (!float.IsNaN(before)) FrontierState.Year = before;
                return;
            }

            before = FrontierState.Year;
            FrontierState.Year = Stop.year;
            stopYear = FrontierState.Year;
        }

        /// <summary>The same things counted in their next way (output of a whole land, output of one of its people).</summary>
        public static void Turn()
        {
            List<NextBook.Group> ways = Chosen?.Ways;
            if (ways == null || ways.Count < 2) return;
            NextBook.Group next = ways[(ways.IndexOf(Chosen) + 1) % ways.Count];
            // what is asked about stays asked about
            NextBook.Strand same = Picked == null ? null : next.Strands.Find(s => s.Key == Picked.Key);
            if (same != null && PickOf != null) FrontierState.Picked = PickOf(same);
            else Choose(next);
        }

        /// <summary>The pick that stands for a thing (the layer has them).</summary>
        internal static System.Func<NextBook.Strand, Pick> PickOf;

        /// <summary>The stop is told once more.</summary>
        public static void Again() => StopTime = 0;

        internal static void Pick(NextBook.Strand strand)
        {
            if (strand == Picked) return;
            Picked = strand;
            if (strand != null)
            {
                End();
                Lost = null;
                float year = Tells(strand, FrontierState.Year);
                if (Yearly || strand.Group != Chosen || year != FrontierState.Year) Choose(strand.Group, year);
            }

            Changed();
        }

        /// <summary>The year asked for, or the nearest one that has a forecast of a thing.</summary>
        static float Tells(NextBook.Strand s, float year)
        {
            int[] casts = s.Group.Casts;
            int at = s.Group.CastAt(Mathf.Round(year));
            if (s.At[at] != null) return year;
            for (int d = 1; d < casts.Length; d++)
            {
                if (at - d >= 0 && s.At[at - d] != null) return casts[at - d];
                if (at + d < casts.Length && s.At[at + d] != null) return casts[at + d];
            }

            return year;
        }

        // ------------------------------------------------------------------ a frame

        /// <summary>Nobody sees it: what was still on its way has arrived.</summary>
        internal static void Settle()
        {
            Aside = Stop != null ? 1 : 0;
            Solid = Happened ? 1 : 0;
            if (Happened) Ran = 1;
            Span = Told;
        }

        internal static void Tick(float dt)
        {
            if (Group == null) return;
            // with a passage the known plates regroup at the edge; it says when the other river takes its place
            if (coming != null && Passage.Regroups())
            {
            }
            else if (coming != null)
            {
                Gone = Mathf.MoveTowards(Gone, 1, dt / OutSeconds);
                if (Gone >= 1)
                {
                    // a year turned to while the old river ran out is the newer word
                    Take(coming, FrontierState.Year != askedAt ? FrontierState.Year : comingYear);
                    Gone = 0;
                    Come = 0;
                }
            }
            else Come = Mathf.MoveTowards(Come, 1, dt / InSeconds);

            StopTime += dt;
            if (Stop != null && FrontierMode.Now == Mode.Next && Mathf.Abs(FrontierState.Year - stopYear) > 0.5f)
            {
                // the year was turned: back to the forecasts, to the one of that year
                before = float.NaN;
                End();
                Changed();
            }

            Aside = Mathf.MoveTowards(Aside, Stop != null ? 1 : 0, dt / 0.7f);
            Turn(dt);
            Span = Mathf.Abs(Told - Span) < 0.02f ? Told : Mathf.Lerp(Span, Told, 1 - Mathf.Exp(-6 * dt));
            Solid = Mathf.MoveTowards(Solid, Happened ? 1 : 0, dt / 0.5f);
            if (!Happened)
            {
                if (Solid <= 0) Ran = 0;
                return;
            }

            if (Ran >= 1 || coming != null || Come < 0.9f || NextStage.Shown < 0.9f) return;
            float reach = Reach;
            Ran = Mathf.MoveTowards(Ran, 1, dt / Mathf.Lerp(RunShort, RunSeconds, reach / 20f));
            if (Ran >= 1) Changed();
        }

        /// <summary>The curtain glides to the year asked for and settles where a forecast was made.</summary>
        static void Turn(float dt)
        {
            if (FrontierMode.Now != Mode.Next || coming != null || Stop != null) return;
            int first = Group.Casts[0], last = LastCast;
            float want = Mathf.Clamp(FrontierState.Year, first, last), to = Held ? Catch(Group, want) : dragged ? Group.Casts[Close(Group, want)] : want;
            Turned = Mathf.Lerp(Turned, to, 1 - Mathf.Exp(-(Held ? 22 : 8) * dt));
            if (Mathf.Abs(to - Turned) < 3e-3f) Turned = to;
            // the light in one's hand shows the forecast nearest to it; a year that was asked for, the last one made until then
            int cast = Held || dragged ? Close(Group, want) : Group.CastAt(Mathf.Round(want));
            if (cast != Cast)
            {
                Cast = cast;
                Unknown = false;
                if (Example != null && From != Example.year) Example = null;
                if (Picked != null && Picked.Group == Group && Picked.At[cast] == null)
                {
                    NextBook.Strand lost = Picked;
                    Pick pick = FrontierState.Picked;
                    FrontierState.Picked = null;
                    Lost = lost;
                    lostPick = pick;
                }
                else if (Lost != null && Lost.At[cast] != null)
                {
                    Lost = null;
                    FrontierState.Picked = lostPick;
                }

                Changed();
            }

            if (!(Mathf.Abs(want - lastWant) < 1e-3f) || Held)
            {
                if (!float.IsNaN(lastWant) && Mathf.Abs(want - lastWant) > 0.6f) Missing = 0;
                lastWant = want;
                still = 0;
                dragged |= Held;
                return;
            }

            still += dt;
            if (still < Settles && !dragged || Mathf.Abs(want - From) < 1e-3f)
            {
                if (still >= Settles) dragged = false;
                return;
            }

            // the year asked for has no forecast of its own: another one speaks for it
            Missing = dragged ? 0 : Mathf.RoundToInt(want);
            dragged = false;
            FrontierState.Year = From;
            lastWant = From;
            Changed();
        }

        /// <summary>The forecast made nearest to a year.</summary>
        internal static int Close(NextBook.Group g, float year)
        {
            int at = g.CastAt(year);
            return at + 1 < g.Casts.Length && g.Casts[at + 1] - year < year - g.Casts[at] ? at + 1 : at;
        }

        /// <summary>The light is drawn to the years in which a forecast was made: near one it stays there, between two it goes over quickly.</summary>
        static float Catch(NextBook.Group g, float year)
        {
            int a = g.CastAt(year), b = Mathf.Min(a + 1, g.Casts.Length - 1);
            if (b == a) return g.Casts[a];
            float t = Mathf.Clamp01((year - g.Casts[a]) / (g.Casts[b] - g.Casts[a])), u = 2 * Mathf.Min(t, 1 - t);
            u = 0.5f * u * u * u;
            return Mathf.Lerp(g.Casts[a], g.Casts[b], t < 0.5f ? u : 1 - u);
        }

        // ------------------------------------------------------------------ the score

        /// <summary>How one forecast did against what happened.</summary>
        public struct Score
        {
            /// <summary>So many of so many came nearer than the best simple guess; so many ended inside their cloud.</summary>
            public int Nearer, Of, Inside;

            /// <summary>Most clouds were so wide that hardly anything could have missed them.</summary>
            public bool Wide;

            /// <summary>How far off the middle was, and how far off "nothing changes" would have been, percent or points as its group is scored, in the middle of all.</summary>
            public float Miss, Still;
        }

        static readonly List<float> off = new List<float>(), none = new List<float>();

        /// <summary>A cloud from an amount to eight times as much is too wide to miss, in doublings.</summary>
        const float TooWide = 3;

        /// <summary>The last year ahead that was measured, at most so many and not much less: some things are counted only every ten years. 0 where there is none.</summary>
        internal static int Measured(NextBook.Strand s, NextBook.Cast c, int after)
        {
            if (c == null) return 0;
            for (int h = Mathf.Min(after, c.Ahead), least = Mathf.Max(1, Mathf.Min(after - 3, (after + 1) / 2)); h >= least; h--)
            {
                if (!float.IsNaN(s.Value(c.from + h)) && !float.IsNaN(c.Real[h])) return h;
            }

            return 0;
        }

        public static Score Reckon(NextBook.Group g, int cast, int after)
        {
            Score score = default;
            int wide = 0;
            off.Clear();
            none.Clear();
            foreach (NextBook.Strand s in g.Strands)
            {
                NextBook.Cast c = s.At[cast];
                int h = Measured(s, c, after);
                // what was too far to say is no forecast that could be counted
                if (h == 0 || c.turns) continue;
                score.Of++;
                if (!c.Missed(h)) score.Inside++;
                if (c.High80[h] - c.Low80[h] >= TooWide) wide++;
                float value = s.Filled(c.from + h), simple = g.Simple(s, c, h), engine;
                if (g.Points)
                {
                    off.Add(engine = Mathf.Abs(value - (c.mid[h - 1] ?? value)));
                    none.Add(Mathf.Abs(value - s.Now(c)));
                    simple = Mathf.Abs(value - simple);
                }
                else
                {
                    engine = Mathf.Abs(c.Real[h] - c.Mid[h]);
                    simple = Mathf.Abs(s.Doublings(value, simple));
                    if (s.Plain <= 0)
                    {
                        off.Add(engine);
                        none.Add(Mathf.Abs(c.Real[h]));
                    }
                }

                if (engine < simple) score.Nearer++;
            }

            score.Wide = score.Of > 0 && 2 * wide > score.Of;
            score.Miss = Middle(off, g.Points);
            score.Still = Middle(none, g.Points);
            return score;
        }

        /// <summary>The middle of all, in points as they are, doublings in percent.</summary>
        static float Middle(List<float> all, bool points)
        {
            if (all.Count == 0) return float.NaN;
            all.Sort();
            int n = all.Count;
            float m = 0.5f * (all[(n - 1) / 2] + all[n / 2]);
            return points ? m : 100 * (Mathf.Pow(2, m) - 1);
        }

        /// <summary>Whether reality left the range at the end, and where it stood against the middle, in doublings (NaN: not known).</summary>
        public static bool Left(NextBook.Strand s, int cast, int after, out float real)
        {
            NextBook.Cast c = s.At[cast];
            int h = Measured(s, c, after);
            real = h > 0 ? c.Real[h] - c.Mid[h] : float.NaN;
            return h > 0 && c.Missed(h);
        }
    }
}
