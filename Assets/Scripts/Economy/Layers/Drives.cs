using UnityEngine;
using Why.Economy.Land;
using Why.Economy.Model;

namespace Why.Economy.Layers
{
    /// <summary>The five wants and five fears of the lives model (psyche.json), as they are written on the screen.</summary>
    public static class Drives
    {
        /// <summary>Drive ids in the lives model's order.</summary>
        public static string[] DesireIds => LivesInputs.DesireIds;
        public static string[] FearIds => LivesInputs.FearIds;

        /// <summary>One plain word or two for each id, in the lives model's order; only for the screen.</summary>
        static readonly string[] WantWords = { "Food", "Company", "Law", "Shelter", "Sex" };
        static readonly string[] FearWords = { "Hunger", "Being alone", "Murder", "Cold and illness", "No child" };

        public static string Word(bool fear, int k) => (fear ? FearWords : WantWords)[k];

        /// <summary>A drive's display name (psyche.json), else its id capitalised.</summary>
        public static string Name(bool fear, int k)
        {
            string id = (fear ? FearIds : DesireIds)[k];
            var list = fear ? LandService.Model?.Data?.Psyche?.Fears : LandService.Model?.Data?.Psyche?.Desires;
            if (list != null) foreach (var d in list) if (d != null && d.Id == id && !string.IsNullOrEmpty(d.Name)) return d.Name;
            return char.ToUpperInvariant(id[0]) + id.Substring(1);
        }

        /// <summary>The drive's sentence (psyche.json).</summary>
        public static string Sentence(bool fear, int k)
        {
            string id = (fear ? FearIds : DesireIds)[k];
            var list = fear ? LandService.Model?.Data?.Psyche?.Fears : LandService.Model?.Data?.Psyche?.Desires;
            if (list != null) foreach (var d in list) if (d != null && d.Id == id) return d.Blurb;
            return "";
        }

        /// <summary>The colours of the shards of a mind that decides (linear): what is wanted and what is feared.</summary>
        public static readonly Color ShardRose = new Color(.30f, .016f, .06f), ShardIce = new Color(.035f, .22f, .55f);

        /// <summary>The shards of a head's mind from the back of the head to the front: fear takes the hind ones.</summary>
        public static int[] ShardsBackFirst()
        {
            Vector3[] middles = HeadShapes.Middles;
            var order = new int[HeadShapes.Shards];
            var far = new float[HeadShapes.Shards];
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
                far[i] = middles[i].z + .12f * middles[i].y;
            }

            System.Array.Sort(far, order);
            return order;
        }

        /// <summary>Paints a head's mind as fear has of the motive: so many shards ice, the rest rose.</summary>
        public static void Paint(Head head, int[] order, float fearShare)
        {
            int ice = Mathf.RoundToInt(HeadShapes.Shards * Mathf.Clamp01(fearShare));
            for (int i = 0; i < order.Length; i++) head.Paint(order[i], i < ice ? ShardIce : ShardRose, 1);
        }

        /// <summary>The ten shares of the motive (wants first, then fears) as whole parts that add up to 100, those cut off
        /// least rounded up first.</summary>
        public static void Parts(MindState m, int[] into)
        {
            float all = 0;
            for (int k = 0; k < 10; k++) all += Share(m, k >= 5, k % 5);
            float scale = all > 1e-5f ? 100 / all : 0;
            var rest = new float[10];
            int left = scale > 0 ? 100 : 0;
            for (int k = 0; k < 10; k++)
            {
                float v = Share(m, k >= 5, k % 5) * scale;
                into[k] = Mathf.FloorToInt(v + 1e-3f);
                rest[k] = v - into[k];
                left -= into[k];
            }

            for (; left > 0; left--)
            {
                int most = 0;
                for (int k = 1; k < 10; k++)
                    if (rest[k] > rest[most]) most = k;
                into[most]++;
                rest[most] = -1;
            }
        }

        /// <summary>The strongest drives of a pole for a card, in the words and numbers of the views that draw the mind: each
        /// one's parts of 100 of all that moves them.</summary>
        public static string Top(MindState m, bool fear, int most)
        {
            var parts = new int[10];
            Parts(m, parts);
            int at = fear ? 5 : 0;
            int[] order = { 0, 1, 2, 3, 4 };
            System.Array.Sort(order, (a, b) => parts[at + b] != parts[at + a] ? parts[at + b].CompareTo(parts[at + a]) : a.CompareTo(b));
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < most; i++)
                sb.Append(i > 0 ? "  \u00B7  " : "").Append(Word(fear, order[i])).Append(' ').Append(parts[at + order[i]].ToString(System.Globalization.CultureInfo.InvariantCulture));
            return fear ? sb.Append("  (parts of 100 of what moves them)").ToString() : sb.ToString();
        }

        /// <summary>A drive's share of the whole motive (weight x its pole).</summary>
        public static float Share(MindState m, bool fear, int k) => fear ? m.Fear[k] * m.FearShare : m.Desire[k] * (1 - m.FearShare);
    }
}
