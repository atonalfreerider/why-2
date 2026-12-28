using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Laws
{
    /// <summary>
    /// What "What holds" shows (Data/laws/wins.json, written by Tools/laws/wins/export.py): ideas on why states, firms and persons win, each
    /// with the tests it has been put to, and those who foretell, each with the record that was counted. Every name, number and sentence
    /// about them comes from the file.
    /// </summary>
    public sealed class WinsBook
    {
        public const string Path = "Data/laws/wins";

        public sealed class Test
        {
            public string who = "", cases = "", result = "", url = "";
            public int year;

            /// <summary>1 speaks for the idea, -1 against it, 0 mixed.</summary>
            [JsonProperty("for")] public int speaks;
        }

        public sealed class Idea
        {
            public string id = "", about = "", name = "", who = "", grade = "", claim = "", against = "", when = "", now = "", watch = "", url = "";
            public int year;

            /// <summary>What one would do by it.</summary>
            [JsonProperty("do")] public string deed = "";

            /// <summary>How it is called elsewhere ("five forces"), where a name is in common use; the search finds it by these too.</summary>
            [JsonProperty("known_as")] public string[] known = Array.Empty<string>();

            /// <summary>Words by which people look for it though they are not its name ("mergers and acquisitions"): for the search only, the card does not say them.</summary>
            [JsonProperty("sought_as")] public string[] sought = Array.Empty<string>();

            /// <summary>In the order of their years.</summary>
            public Test[] tests = Array.Empty<Test>();

            /// <summary>Its name stands in the picture at first.</summary>
            public bool first;

            /// <summary>Its place among those of its kind that hold also, or most, while things change; 0 where it is none of them.</summary>
            public int change;

            /// <summary>All but its name by which the search finds it, with " | " between them: how it is called elsewhere, its subject, whose it is.</summary>
            [JsonIgnore] public string Also
            {
                get
                {
                    List<string> all = new List<string>(known);
                    all.AddRange(sought);
                    all.Add(who);
                    return string.Join(" | ", all);
                }
            }

            public int For => Array.FindAll(tests, t => t.speaks > 0).Length;
            public int Against => Array.FindAll(tests, t => t.speaks < 0).Length;
        }

        public sealed class Count
        {
            public string by = "", what = "", result = "", against = "", url = "";

            /// <summary>Counted by those it is about.</summary>
            public bool home;

            /// <summary>What its number says ("miss: 0 is best"); empty where the result says so itself.</summary>
            [JsonProperty("says_what")] public string saysWhat = "";

            /// <summary>Counted by us, neither by them nor by others.</summary>
            [JsonIgnore] public bool Ours => by.StartsWith("our own ", StringComparison.Ordinal);
        }

        public sealed class Said
        {
            public string text = "", number = "", said = "", url = "";

            /// <summary>The day it speaks of.</summary>
            [JsonProperty("for")] public string until = "";
        }

        public sealed class Voice
        {
            public string id = "", name = "", line = "", grade = "", field = "", why = "";
            public Count[] counts = Array.Empty<Count>();
            public Said[] says = Array.Empty<Said>();
        }

        /// <summary>The grades of the ideas from the best tested to the fallen, of the records from good to unsettled, the kinds from above to below; each with its words.</summary>
        public Dictionary<string, string> grades = new Dictionary<string, string>(), records = new Dictionary<string, string>(), kinds = new Dictionary<string, string>();

        public Idea[] ideas = Array.Empty<Idea>();
        [JsonProperty("forecasters")] public Voice[] voices = Array.Empty<Voice>();

        /// <summary>The keys of the three, in the order of the file.</summary>
        [JsonIgnore] public string[] Grades, Records, Kinds;

        /// <summary>Reads the file. Null where there is none; an idea or a voice that lacks what the picture needs is left out and named in the log.</summary>
        public static WinsBook Load(string text)
        {
            // what stands there as null is as if it were not there: every field keeps what it has before anything is read
            WinsBook b = string.IsNullOrEmpty(text) ? null : JsonConvert.DeserializeObject<WinsBook>(text, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
            if (b == null) return null;
            b.Grades = Keys(b.grades);
            b.Records = Keys(b.records);
            b.Kinds = Keys(b.kinds);
            if (b.Grades.Length != 4 || b.Records.Length != 4 || b.Kinds.Length != 3 || b.ideas == null || b.voices == null)
            {
                Debug.LogError("[Why] " + Path + ": no four grades, four records and three kinds; the picture is left out");
                return null;
            }

            b.ideas = Array.FindAll(b.ideas, i => Whole(i?.id, b.Lacks(i)));
            b.voices = Array.FindAll(b.voices, v => Whole(v?.id, b.Lacks(v)));
            return b;
        }

        static string[] Keys(Dictionary<string, string> of) => of == null ? Array.Empty<string>() : new List<string>(of.Keys).ToArray();

        static bool Whole(string id, string lacks)
        {
            if (lacks != null) Debug.LogError($"[Why] {Path}: '{id}' is left out, {lacks}");
            return lacks == null;
        }

        string Lacks(Idea i)
        {
            if (string.IsNullOrEmpty(i?.id) || string.IsNullOrEmpty(i.name)) return "it has no name";
            if (Array.IndexOf(Grades, i.grade) < 0) return "nobody knows its grade";
            if (Array.IndexOf(Kinds, i.about) < 0) return "it is about nobody";
            i.tests = Array.FindAll(i.tests ?? Array.Empty<Test>(), t => !string.IsNullOrEmpty(t?.result));
            return null;
        }

        string Lacks(Voice v)
        {
            if (string.IsNullOrEmpty(v?.id) || string.IsNullOrEmpty(v.name)) return "it has no name";
            if (Array.IndexOf(Records, v.grade) < 0) return "nobody knows its record";
            v.counts = Array.FindAll(v.counts ?? Array.Empty<Count>(), c => !string.IsNullOrEmpty(c?.result));
            v.says = Array.FindAll(v.says ?? Array.Empty<Said>(), s => !string.IsNullOrEmpty(s?.text));
            return null;
        }

        /// <summary>The place of a grade: 0 well tested, 3 fallen.</summary>
        public int Grade(Idea i) => Array.IndexOf(Grades, i.grade);

        public int Kind(Idea i) => Array.IndexOf(Kinds, i.about);
        public int Record(Voice v) => Array.IndexOf(Records, v.grade);

        /// <summary>Those of one kind that hold while things change, in their order.</summary>
        public List<Idea> Changing(string about)
        {
            List<Idea> found = new List<Idea>(Array.FindAll(ideas, i => i.about == about && i.change > 0 && !string.IsNullOrEmpty(i.deed)));
            found.Sort((a, b) => a.change.CompareTo(b.change));
            return found;
        }
    }
}
