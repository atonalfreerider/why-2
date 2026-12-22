using UnityEngine;

namespace Why.Humans.Bands
{
    /// <summary>What the human layers show in each view: one place that says which part of the branch a view is about.</summary>
    public static class StreamViews
    {
        /// <summary>The view that follows one life (<see cref="Figures.FigureTracker"/>).</summary>
        public const string Follow = "figure";

        /// <summary>The one blue of people, a little brighter for women than for men: the quiet difference beside their places.</summary>
        public static readonly Color Women = new Color(0.13f, 0.37f, 1.12f), Men = new Color(0.07f, 0.23f, 0.95f);

        /// <summary>
        /// How present the civilization streams, their crowd and their lives are. The two bands of the United States, the three
        /// strata of the footprint and the human family (Why.Peoples) are drawn by their own layers, with nothing else over them.
        /// </summary>
        public static float Presence(string presetId)
        {
            switch (presetId)
            {
                case "hominins":
                case "prehistory":
                case "smv":
                case "footprint": return 0f;
                default: return 1f;
            }
        }

        /// <summary>How present the famous lives are in the streams: over the lands of the present the streams are only where all this came from.</summary>
        public static float Lives(string presetId) => presetId == "frontier" ? 0f : Presence(presetId);

        /// <summary>How present the lines of ordinary lives are in the streams: where one life is followed they are only its time.</summary>
        public static float Ordinary(string presetId) => presetId == Follow ? 0.3f : Presence(presetId);

        /// <summary>The view of the whole layer, whose free outer edge says how many people lived.</summary>
        public static bool Peopled(string presetId) => presetId == "civilizations";

        /// <summary>The view in which the measure of the streams' widths changes (the Histomap ends, world GDP begins) far enough from now to say so.</summary>
        public static bool Measured(string presetId) => presetId == "modern";

        /// <summary>The views whose subject is the streams across the layer, west to east: names at both ends, and the axis.</summary>
        public static bool Named(string presetId) => presetId == "civilizations" || presetId == "modern" || presetId == "present";
    }
}
