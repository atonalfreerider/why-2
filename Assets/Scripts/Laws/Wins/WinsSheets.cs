using UnityEngine;

namespace Why.Laws
{
    /// <summary>How rows are laid out on sheets, so that each of them stands on one and none is left out. Counting only, for the tests.</summary>
    public static class WinsSheets
    {
        /// <summary>So many rows stand in a room, one more where all but a third of it has its place, never more than most of them.</summary>
        public static int Fit(float room, float lane, int most) => Mathf.Clamp(Mathf.FloorToInt((room + 0.3f * lane) / lane), 1, most);

        public static int Count(int of, int most) => Mathf.Max(1, (of + most - 1) / most);

        /// <summary>How many stand on each sheet where they are spread evenly: 17 at most 8 to a sheet are 6, 6 and 5, not 8, 8 and 1.</summary>
        public static int[] Even(int of, int most)
        {
            int[] many = new int[Count(of, most)];
            for (int k = 0; k < many.Length; k++) many[k] = of / many.Length + (k < of % many.Length ? 1 : 0);
            return many;
        }

        /// <summary>"15 to 28 of 71", or "17 of 59" where only one stands there.</summary>
        public static string Says(int begin, int many, int of) => (many > 1 ? begin + 1 + " to " : "") + (begin + many) + " of " + of;
    }
}
