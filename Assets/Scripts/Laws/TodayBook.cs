using System;
using Newtonsoft.Json;

namespace Why.Laws
{
    /// <summary>
    /// The forecasts locked on 27 December 2026 (Resources/Data/laws/today.json, written by Tools/laws/today/export.py): who of the leaders,
    /// the chiefs and the richest is still there at which date, and the coming years of states and firms. Every sentence is ready made, every
    /// chance is counted from past cases; <c>reader</c> is the word of a model that reads and knows the names. Read once.
    /// </summary>
    public sealed class TodayBook
    {
        public const string Path = "Data/laws/today";

        public sealed class Date
        {
            /// <summary>As a year with a fraction: 2028.0 is the end of 2027.</summary>
            public float at;

            public string name = "";
        }

        /// <summary>One of the three rows of heads. <c>dates[0]</c> is today; the chances of a head belong to the dates after it.</summary>
        public sealed class Group
        {
            public string id = "", name = "", counted = "", tried = "", foot = "";
            public bool steel;
            public Date[] dates = Array.Empty<Date>();
        }

        public sealed class Person
        {
            public string id = "", group = "", seat = "", name = "", office = "", since = "", why = "";
            public string[] such = Array.Empty<string>();

            /// <summary>In the first row, not in the dim one behind it.</summary>
            public bool front;

            /// <summary>How large the seat is: people or money, for the order of size only.</summary>
            public double size;

            public float[] chance = Array.Empty<float>(), reader = Array.Empty<float>();

            /// <summary>What it was sorted by was judged, not looked up.</summary>
            public bool judged;
        }

        /// <summary>A range: eight times of ten what comes lies between low and high.</summary>
        public class Span
        {
            public float now, low, middle, high;
            public string text = "";

            /// <summary>The same in the few words the Tree has room for.</summary>
            public string brief = "";

            /// <summary>What stands under the mark of <c>now</c>, and what the range was counted from.</summary>
            public string post = "", basis = "";

            /// <summary>A state's: now, low, middle and high as they stand at their marks.</summary>
            public string[] marks = Array.Empty<string>();

            /// <summary>Hardly any firm like it in the past (<see cref="TodayBook.rare"/> says so).</summary>
            public bool rare;
        }

        /// <summary>A range for one date.</summary>
        public sealed class Dated : Span
        {
            public float at;
        }

        /// <summary>A yes or no: the count, the reader's word, the sentence.</summary>
        public sealed class Chance
        {
            public float at, chance, reader;

            /// <summary>The sentence of the count, the same with what it was counted from, and the reader's word as a line of its own.</summary>
            public string text = "", brief = "", says = "";
        }

        public sealed class State
        {
            public string id = "", name = "", makesText = "";
            public Span people, growth;

            /// <summary>What it makes in a year now and in 2031, billions of dollars; the low and the high end of the latter; the two names.</summary>
            public float[] makes = Array.Empty<float>(), makesRange = Array.Empty<float>();

            public string[] makesPosts = Array.Empty<string>(), makesMarks = Array.Empty<string>();

            public string makesHead = "";

            public Chance voters, war;
        }

        public sealed class Firm
        {
            public string id = "", name = "", salesNow = "", place = "";
            public Dated[] sales = Array.Empty<Dated>();
            public Span keeps;
            public Chance[] ten = Array.Empty<Chance>();

            /// <summary>What the two chances of <c>ten</c> were counted from.</summary>
            public string tenBasis = "";
        }

        public string made = "", title = "", never = "", readerIs = "", rare = "";

        /// <summary>How often such ranges held in the past: "sales", "keeps", "growth".</summary>
        public System.Collections.Generic.Dictionary<string, string> held = new System.Collections.Generic.Dictionary<string, string>();

        public Group[] groups = Array.Empty<Group>();
        public Person[] heads = Array.Empty<Person>();
        public State[] states = Array.Empty<State>();
        public Firm[] firms = Array.Empty<Firm>();

        public static TodayBook Load(string text) => string.IsNullOrEmpty(text) ? null : JsonConvert.DeserializeObject<TodayBook>(text);

        public Firm FirmOf(string id) => Array.Find(firms, f => f.id == id);

        public State StateOf(string id) => Array.Find(states, s => string.Equals(s.id, id, StringComparison.OrdinalIgnoreCase));

        public Person[] In(Group group) => Array.FindAll(heads, h => h.group == group.id);
    }
}
