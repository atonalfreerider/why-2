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

        /// <summary>A drive's share of the whole motive (weight x its pole).</summary>
        public static float Share(MindState m, bool fear, int k) => fear ? m.Fear[k] * m.FearShare : m.Desire[k] * (1 - m.FearShare);
    }
}
