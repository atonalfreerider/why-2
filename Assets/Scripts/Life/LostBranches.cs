using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Life
{
    /// <summary>
    /// The branches of life that ended (life_lost.json, written with its sources by Tools/splinters/life_lost.py). The tree of life
    /// holds only families alive today; these stand beside them, each just outside the living clade it is placed next to. While a
    /// lost branch lives it takes its room from everyone else, and when it ends those beside it spread into the room it leaves; the
    /// tree's outer edge stays where the living families put it (see <see cref="LifeLayer"/>).
    ///
    /// Immutable once built: safe on the worker threads that build the layers.
    /// </summary>
    public sealed class LostBranches
    {
        public const string DataPath = "Data/life_lost";

        /// <summary>Highlight ids: 64 for each branch, in the free part of the life range (the tree's nodes end near 13 100).</summary>
        public const int IdBase = GraphIds.LifeBase + 5_000, IdsEach = 64;

        /// <summary>
        /// The room a branch takes, in families of the tree: RoomScale x (species or genera known)^RoomPower. Drawn, not measured:
        /// 22,000 trilobites get eight times the room of 14 sabre-tooths, so both can be seen.
        /// </summary>
        const float RoomScale = 11f, RoomPower = 0.28f;

        /// <summary>A branch that lived shorter than this arc does not reach its full room: it would push the others aside in a jolt.</summary>
        const float FullArc = 0.012f, ShortPower = 0.6f;

        /// <summary>Arc over which the others spread into the room of a branch that ended outside a mass extinction.</summary>
        const float LeaveArc = 0.007f;

        /// <summary>The share of its life a branch takes to reach its full room, and the least arc for it.</summary>
        const float RiseShare = 0.55f, LeastRise = 0.0024f;

        public sealed class Branch
        {
            public string Id, Name, Beside, Blurb;
            public double StartMya, EndMya;

            /// <summary>Arc where it begins and where its strands end (just before the cliff of the extinction that ended it).</summary>
            public float UStart, UEnd;

            /// <summary>The mass extinction that ended it (-1: none of them).</summary>
            public int Extinction = -1;

            /// <summary>The tree's lineages below this index lie inside it, the others outside.</summary>
            public int Place;

            /// <summary>The living lineage it leaves from.</summary>
            public int Host;

            public float Room;
            public int Strands;
            public IdRange Ids;
        }

        sealed class Dto
        {
            [JsonProperty("id")] public string Id;
            [JsonProperty("name")] public string Name;
            [JsonProperty("beside")] public string Beside;
            [JsonProperty("start")] public double Start;
            [JsonProperty("end")] public double End;
            [JsonProperty("known")] public double Known;
            [JsonProperty("knownAs")] public string KnownAs;
            [JsonProperty("blurb")] public string Blurb;
        }

        sealed class FileDto
        {
            [JsonProperty("groups")] public List<Dto> Groups = new List<Dto>();
        }

        public static readonly LostBranches None = new LostBranches(null, MassExtinctions.None, null);

        readonly List<Branch> branches = new List<Branch>();

        public IReadOnlyList<Branch> Branches => branches;

        /// <param name="placeOf">The lineage index just outside a clade, and the living lineage a branch leaves from there at an arc;
        /// null when the clade is not in the tree.</param>
        public LostBranches(string json, MassExtinctions extinctions, Func<string, float, (int place, int host)?> placeOf)
        {
            if (string.IsNullOrEmpty(json) || placeOf == null) return;
            FileDto file;
            try
            {
                file = JsonConvert.DeserializeObject<FileDto>(json);
            }
            catch (JsonException e)
            {
                Debug.LogWarning("[Why] could not read the lost branches: " + e.Message);
                return;
            }

            foreach (Dto d in file?.Groups ?? new List<Dto>())
            {
                float start = DeepTime.Arc(d.Start * 1e6), end = DeepTime.Arc(d.End * 1e6);
                (int place, int host)? at = placeOf(d.Beside, start);
                if (at == null || !(start > end) || d.Known <= 0)
                {
                    Debug.LogWarning($"[Why] lost branch '{d.Id}' cannot be placed beside '{d.Beside}'");
                    continue;
                }

                Branch b = new Branch
                {
                    Id = d.Id, Name = d.Name, Beside = d.Beside, StartMya = d.Start, EndMya = d.End, UStart = start, UEnd = end,
                    Place = at.Value.place, Host = at.Value.host,
                    Room = RoomScale * Mathf.Pow((float)d.Known, RoomPower) * Mathf.Pow(Mathf.Min(1, (start - end) / FullArc), ShortPower),
                    Strands = Mathf.Clamp(Mathf.RoundToInt(4 * Mathf.Log10((float)d.Known)) + 2, 6, 20),
                    Blurb = $"{d.Blurb}\n\n{Lived(d)} {Known(d)} are known."
                };
                for (int k = 0; k < extinctions.Count; k++)
                {
                    if (Math.Abs(extinctions[k].Mya - d.End) > 0.5) continue;
                    b.Extinction = k;
                    b.UEnd = extinctions[k].UTop + MassExtinctions.Cliff;
                }

                branches.Add(b);
            }

            // inner to outer; of two at one place the older stands outside
            branches.Sort((a, b) => a.Place != b.Place ? a.Place.CompareTo(b.Place) : a.UStart.CompareTo(b.UStart));
            for (int i = 0; i < branches.Count; i++)
                branches[i].Ids = new IdRange(IdBase + i * IdsEach, IdBase + (i + 1) * IdsEach - 1);
        }

        static string Lived(Dto d) =>
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0} to {1:0} million years ago.", d.Start, d.End);

        static string Known(Dto d) =>
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:#,0} {1}", d.Known, d.KnownAs);

        /// <summary>The summed weight branch i claims at an arc, before the tree is brought back to its width.
        /// <paramref name="growth"/>: how much a branch of its age has grown (the tree's own law).</summary>
        float WeightOf(int i, float u, float growth)
        {
            Branch b = branches[i];
            if (u >= b.UStart) return 0f;
            float left = b.Extinction >= 0
                ? Mathf.Clamp01((u - (b.UEnd - 2 * MassExtinctions.Cliff)) / MassExtinctions.Cliff)
                : 1f - Smooth((b.UEnd - u) / LeaveArc);
            return b.Room * growth * Smooth((b.UStart - u) / RiseArc(b)) * left;
        }

        static float RiseArc(Branch b) => Mathf.Max(RiseShare * (b.UStart - b.UEnd), LeastRise);

        /// <summary>The step a line needs at an arc to follow a branch as it takes its room and leaves it (infinite elsewhere).</summary>
        public float StepAt(float u)
        {
            const int steps = 18;
            float step = float.PositiveInfinity;
            foreach (Branch b in branches)
            {
                float rise = RiseArc(b);
                if (u <= b.UStart + rise / steps && u >= b.UStart - rise) step = Mathf.Min(step, rise / steps);
                if (b.Extinction < 0 && u <= b.UEnd + LeaveArc / steps && u >= b.UEnd - LeaveArc) step = Mathf.Min(step, LeaveArc / steps);
            }

            return step;
        }

        /// <summary>
        /// The summed weight inside a point of the tree: <paramref name="inside"/> of the living lineages plus the lost branches
        /// below <paramref name="place"/> (and, of branch <paramref name="own"/>, the share <paramref name="across"/>), brought back
        /// so that all together weigh <paramref name="total"/>, what the living lineages weigh.
        /// </summary>
        public float Inside(float u, float inside, float total, int place, float span, float rootGrowth, int own = -1,
            float across = 0)
        {
            if (branches.Count == 0) return inside;
            float all = 0, below = 0;
            for (int i = 0; i < branches.Count; i++)
            {
                if (u >= branches[i].UStart) continue;
                float age = (branches[i].UStart - u) / span;
                float w = WeightOf(i, u, 1f + rootGrowth * age * age);
                all += w;
                if (own >= 0 ? i < own : branches[i].Place <= place) below += w;
                else if (i == own) below += across * w;
            }

            return all <= 0 ? inside : (inside + below) * (total / Mathf.Max(total + all, 1e-6f));
        }

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
