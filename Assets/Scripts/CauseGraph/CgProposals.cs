using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Why.Personal;

namespace Why.CauseGraph
{
    public sealed class CgShare
    {
        public string drive = "";
        public float share;
    }

    public sealed class CgMark
    {
        public string name = "";
        public float of100;
    }

    public sealed class CgSource
    {
        public string name = "", url = "";
    }

    /// <summary>Dollars a month, a year after the start.</summary>
    public sealed class CgIncome
    {
        public double low, middle, high;
        public string why = "";
    }

    /// <summary>What a hundred such tries came to after one year and after three: nothing, under $1,000 a month, up to $5,000, more.</summary>
    public sealed class CgTries
    {
        public int[] year = Array.Empty<int>(), three = Array.Empty<int>();

        [JsonIgnore] public bool Good => year != null && three != null && year.Length == 4 && three.Length == 4 && year.Sum() == 100 && three.Sum() == 100;
    }

    /// <summary>What a passing swarm sees of it: a call with its description, and one question with its answer (each the text of a JSON object).</summary>
    public sealed class CgFace
    {
        public string tool = "", says = "", asks = "", answers = "", unit = "";

        /// <summary>The fields of a question or an answer, one by one; the whole text as one if it is no object.</summary>
        public static List<(string name, string value)> Fields(string json)
        {
            var found = new List<(string, string)>();
            if (string.IsNullOrWhiteSpace(json)) return found;
            try
            {
                foreach (JProperty p in JObject.Parse(json).Properties())
                    found.Add((p.Name, Words(p.Value)));
            }
            catch (JsonException)
            {
                found.Add(("", json));
            }

            return found;
        }

        /// <summary>A value in words: lists and objects inside an answer without brackets, an empty one as "none".</summary>
        static string Words(JToken value)
        {
            var parts = new List<string>();
            switch (value)
            {
                case JArray many:
                    foreach (JToken one in many) parts.Add(Words(one));
                    break;
                case JObject inner:
                    foreach (JProperty p in inner.Properties()) parts.Add(p.Name.Replace('_', ' ') + " " + Words(p.Value));
                    break;
                default:
                    if (value.Type == JTokenType.Null) return "none";
                    if (value.Type == JTokenType.Boolean) return (bool)value ? "yes" : "no";
                    return Convert.ToString(((JValue)value).Value, System.Globalization.CultureInfo.InvariantCulture);
            }

            return parts.Count == 0 ? "none" : string.Join(", ", parts);
        }
    }

    /// <summary>A business that would stand in the throat of one stream. Everything but id, name, line and stream may be missing.</summary>
    public sealed class CgProposal
    {
        public string id = "", name = "", line = "", stream = "";
        public int rank;
        public string throat = "", sells = "", buyer = "", price = "", found_by = "", run_by_swarm = "", holds = "", killed_by = "", law = "";
        public string start_cost = "", cheap_test = "", worth = "", doubt = "", later = "";
        public string author = "", mode = "", leverage = "", critique = "";

        /// <summary>Which of the four things it sells that no swarm can make for itself: yesterday, an outsider, a body and a name, a permission.</summary>
        public string cannot_make = "";

        public CgFace face;
        public CgShare[] pushed_by = Array.Empty<CgShare>();
        public string[] first_30_days = Array.Empty<string>();
        public CgIncome income;
        public CgTries tries;
        public CgMark[] marks = Array.Empty<CgMark>();
        public CgSource[] sources = Array.Empty<CgSource>();
    }

    /// <summary>
    /// Businesses that would stand in the throat of a stream: the person's own (~/.why-personal/proposals.json), or a made-up example. A run that
    /// takes pictures reads the example alone, unless it was started with -proposalsinpictures and a whole path. Nothing that stands in an own
    /// file goes into a log: a fault is told by its kind or by the proposal's place in the list. (Order S43.)
    /// </summary>
    public static class CgProposals
    {
        public const string SamplePath = "Data/graph/sample-proposals";
        public const string Switch = "-proposalsinpictures";
        const long MostBytes = 512 * 1024;
        const int Most = 40;

        /// <summary>
        /// How far behind the narrow place the best ring stands, how far behind it each next one, and how far the last may stand, so that none
        /// reaches those who sell (units of the graph).
        /// </summary>
        public const float FirstRing = 0.36f, NextRing = 0.22f, LastRing = 0.76f;

        /// <summary>What shows is the made-up example (the cards say so).</summary>
        public static bool IsExample { get; private set; } = true;

        /// <summary>An own file of proposals was read: its words must not reach a log by any way.</summary>
        public static bool Own { get; private set; }

        static readonly Dictionary<string, CgProposal> byNode = new Dictionary<string, CgProposal>();

        /// <summary>The proposal behind a body of kind Proposal, or null.</summary>
        public static CgProposal Of(CgNode node) => node != null && byNode.TryGetValue(node.id, out CgProposal p) ? p : null;

        public static string NodeId(CgProposal p) => "proposal:" + p.id;

        /// <summary>The file a run that takes pictures was told to read, or null. Only a whole path counts.</summary>
        public static string OnPurpose(string[] args)
        {
            int i = Array.IndexOf(args, Switch);
            return i >= 0 && i + 1 < args.Length && Path.IsPathRooted(args[i + 1]) ? args[i + 1] : null;
        }

        /// <summary>The own files that may be read in this run.</summary>
        public static string[] Paths(bool pictured, string[] args, string ownFolder)
        {
            if (!pictured) return new[] { Path.Combine(ownFolder, "proposals.json") };
            string named = OnPurpose(args);
            return named == null ? Array.Empty<string>() : new[] { named };
        }

        /// <summary>Reads the text of one file. Throws if it is no such file; a faulty proposal is left out and told by its place.</summary>
        public static List<CgProposal> Read(string json, CgBook book, List<string> faults)
        {
            JObject root = JObject.Parse(json);
            if (!(root["proposals"] is JArray list)) throw new InvalidDataException("no list of proposals");
            var found = new List<CgProposal>();
            var ids = new HashSet<string>();
            JsonSerializer reader = JsonSerializer.Create(new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
            for (int k = 0; k < list.Count && found.Count < Most; k++)
            {
                CgProposal p;
                try
                {
                    p = list[k].ToObject<CgProposal>(reader);
                }
                catch (Exception e)
                {
                    faults.Add($"number {k + 1} cannot be read ({e.GetType().Name})");
                    continue;
                }

                if (p == null || string.IsNullOrWhiteSpace(p.id) || string.IsNullOrWhiteSpace(p.name) || string.IsNullOrWhiteSpace(p.line) || string.IsNullOrWhiteSpace(p.stream))
                {
                    faults.Add($"number {k + 1} lacks its id, name, line or stream");
                    continue;
                }

                if (book.Of("good:" + p.stream) == null)
                {
                    faults.Add($"number {k + 1} names a stream the graph does not have");
                    continue;
                }

                if (!ids.Add(p.id))
                {
                    faults.Add($"number {k + 1} has the id of one before it");
                    continue;
                }

                if (p.rank <= 0) p.rank = k + 1;
                // nulls inside lists would fail later, in every frame
                p.pushed_by = (p.pushed_by ?? Array.Empty<CgShare>()).Where(x => x?.drive != null).ToArray();
                p.first_30_days = (p.first_30_days ?? Array.Empty<string>()).Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
                p.marks = (p.marks ?? Array.Empty<CgMark>()).Where(x => x?.name != null).ToArray();
                p.sources = (p.sources ?? Array.Empty<CgSource>()).Where(x => x != null).ToArray();
                found.Add(p);
            }

            return found.OrderBy(p => p.rank).ToList();
        }

        /// <summary>
        /// The first own file that can be read, or the example. say is given one line about which it is, and one for every fault; no line holds a path
        /// or a word of an own file.
        /// </summary>
        public static List<CgProposal> Load(string[] paths, string example, CgBook book, bool onPurpose, Action<bool, string> say, out bool own)
        {
            own = false;
            foreach (string path in paths)
            {
                try
                {
                    var file = new FileInfo(path);
                    if (!file.Exists)
                    {
                        if (onPurpose) say(true, "proposals: nothing lies where the switch points; the example is shown");
                        continue;
                    }

                    if (file.Length > MostBytes) throw new InvalidDataException("too large");
                    var faults = new List<string>();
                    List<CgProposal> read = Read(File.ReadAllText(path), book, faults);
                    foreach (string f in faults) say(true, "proposals: " + f);
                    say(false, onPurpose ? "proposals: an own file, pictured on purpose" : "proposals: an own file");
                    own = true;
                    return read;
                }
                catch (Exception e)
                {
                    // neither the path nor what stands in the file goes into a log
                    say(true, "proposals: the own file could not be read (" + e.GetType().Name + "); the example is shown");
                }
            }

            if (string.IsNullOrEmpty(example)) return new List<CgProposal>();
            var wrong = new List<string>();
            List<CgProposal> made = Read(example, book, wrong);
            foreach (string f in wrong) say(true, "proposals, in the example: " + f);
            say(false, "proposals: the made-up example");
            return made;
        }

        /// <summary>Before anything is drawn: puts them into the book, each as a body with its links.</summary>
        internal static void Join(CgBook book)
        {
            byNode.Clear();
            (Own, IsExample) = (false, true);
            if (book.GroupOf("streams") < 0 || book.Of("swarm") == null) return;
            bool pictured = PersonalProfile.Pictured;
            string[] paths = Paths(pictured, Environment.GetCommandLineArgs(), Path.GetDirectoryName(PersonalProfile.DefaultOfflinePath()) ?? "");
            TextAsset example = Resources.Load<TextAsset>(SamplePath);
            if (example == null) Debug.LogError("[Why] proposals: the made-up example is missing");
            try
            {
                List<CgProposal> all = Load(paths, example != null ? example.text : null, book, pictured, (bad, line) =>
                {
                    if (bad) Debug.LogError("[Why] " + line);
                    else Debug.Log("[Why] " + line);
                }, out bool own);
                (Own, IsExample) = (own, !own);
                Put(book, all);
            }
            catch (Exception e)
            {
                Debug.LogError("[Why] proposals could not be joined to the graph: " + e.GetType().Name);
            }
        }

        /// <summary>Gives every proposal its place behind the narrow place of its stream, one behind the other, the best nearest.</summary>
        public static void Put(CgBook book, List<CgProposal> all)
        {
            byNode.Clear();
            var nodes = new List<CgNode>();
            var links = new List<CgLink>();
            var taken = new Dictionary<string, int>();
            CgNode swarm = book.Of("swarm"), food = book.Of("person:food");
            var many = all.GroupBy(p => p.stream).ToDictionary(g => g.Key, g => g.Count());
            foreach (CgProposal p in all)
            {
                CgNode good = book.Of("good:" + p.stream);
                taken.TryGetValue(p.stream, out int k);
                taken[p.stream] = k + 1;
                float far = FirstRing + Mathf.Min(NextRing, (LastRing - FirstRing) / Mathf.Max(1, many[p.stream] - 1)) * k;
                var n = new CgNode
                {
                    id = NodeId(p), kind = "proposal", level = "swarm", tier = 2, ago = 0, name = p.name, says = p.line, size = 0.10f,
                    wide = Behind(good.wide, swarm.wide, far), tall = Behind(good.tall, swarm.tall, far)
                };
                byNode[n.id] = p;
                nodes.Add(n);
                links.Add(new CgLink { from = good.id, to = n.id, kind = "stream", part = 1 });
                if (food != null) links.Add(new CgLink { from = n.id, to = food.id, kind = "stream", part = 1 });
            }

            if (nodes.Count > 0) book.Add(nodes, links);
        }

        /// <summary>The way a stream runs: from the head of the swarm outward through its throat.</summary>
        static float[] Behind(float[] good, float[] head, float far)
        {
            if (good == null || head == null) return good;
            Vector2 way = new Vector2(good[0] - head[0], good[1] - head[1]).normalized;
            return new[] { good[0] + way.x * far, good[1] + way.y * far, good[2] };
        }
    }
}
