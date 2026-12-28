using System.Collections.Generic;
using UnityEngine;
using Why.Economy.Land;

namespace Why.Economy.Draw
{
    /// <summary>
    /// The land of the economy as one solid body (Docs/handoff/forms.md): a strip of facets for every three years of the wake, each
    /// industry a ridge with two faces, each layer of the economy a terrace, cut off at the year shown, where the layers lie on each
    /// other as slabs. It hides what is behind it. Only the edges of the terraces and of the cut are lit.
    /// </summary>
    public static class HillGround
    {
        /// <summary>Years from one row of facets to the next.</summary>
        const int Step = 3;

        /// <summary>Stone, layer by layer from the bedrock up: steel for the state, dark red for raw matter, slate for what is made of them.</summary>
        static readonly Color[] Stone =
        {
            new Color(.36f, .41f, .50f), new Color(.44f, .13f, .09f), new Color(.20f, .23f, .30f), new Color(.25f, .29f, .38f), new Color(.31f, .36f, .47f)
        };

        /// <summary>The colour of a layer's stone (0: the bedrock, 1 to 4: raw materials to tech).</summary>
        public static Color Of(int tier) => Stone[Mathf.Clamp(tier, 0, 4)];

        /// <summary>A place across the wave where the form turns: how far across, whose layer lies from here to the next one, and how much of an edge runs
        /// along time there.</summary>
        readonly struct Turn
        {
            public readonly float X, Edge;
            public readonly int Tier;

            public Turn(float x, int tier, float edge)
            {
                X = x;
                Tier = tier;
                Edge = edge;
            }
        }

        static List<Turn> Turns(HillLandscape land, int year)
        {
            var list = new List<Turn> { new Turn(HillLandscape.FootX - 10, 0, .5f) };
            for (int k = 1; k <= 4; k++)
            {
                Vector2 band = land.TierBand(year, k);
                list.Add(new Turn(band.x - 8, k, .3f));    // the foot of the step up to this layer
                list.Add(new Turn(band.x, k, 1));          // its edge
                foreach (IndustryHill hill in land.Hills)
                {
                    if (hill.Tier != k) continue;
                    Vector2 b = land.IndustryBand(year, hill.Industry);
                    list.Add(new Turn(b.x, k, .22f));
                    list.Add(new Turn(b.x + b.y, k, 0));
                }
            }

            float top = land.TierBand(year, 4).y;
            list.Add(new Turn(top + 4, 4, .6f));
            list.Add(new Turn(top + 20, 0, .3f));
            return list;
        }

        /// <summary>The wake: every third year a row across, back from the year shown; what is long ago lies darker.</summary>
        public static void Wake(HillLandscape land, Cut cut)
        {
            var years = new List<int>();
            for (int y = land.Year; y > land.FirstYear; y -= Step) years.Add(y);
            years.Add(land.FirstYear);
            Vector3[] Row(int year, float z, bool flat)
            {
                List<Turn> t = Turns(land, year);
                var row = new Vector3[t.Count];
                for (int i = 0; i < row.Length; i++) row[i] = new Vector3(t[i].X, flat ? 0 : land.SliceHeight(year, t[i].X), z);
                return row;
            }

            float fill = cut.Fill, first = HillLandscape.Z(land.FirstYear);
            Vector3[] near = Row(land.Year, land.CrestZ, false);
            for (int r = 0; r < years.Count; r++)
            {
                int year = years[r];
                bool last = r == years.Count - 1;
                List<Turn> turns = Turns(land, year);
                Vector3[] far = last ? Row(year, first - 14, true) : Row(years[r + 1], HillLandscape.Z(years[r + 1]), false);
                float age = Mathf.InverseLerp(land.CrestZ, first, near[0].z), bright = Mathf.Lerp(1, .42f, age);
                cut.Fill = fill * bright;
                for (int i = 0; i + 1 < near.Length; i++)
                {
                    // the step up to a layer shows the stone of that layer
                    Color c = Stone[turns[i].Tier] * bright;
                    c.a = 1;
                    float left = turns[i].Edge * bright, right = turns[i + 1].Edge * bright, front = r == 0 ? 1 : 0;
                    // two facets: near left, near right, far right | near left, far right, far left (each side named by the corner opposite to it)
                    cut.Tri(near[i], near[i + 1], far[i + 1], c, new Vector3(right, 0, front));
                    cut.Tri(near[i], far[i + 1], far[i], c, new Vector3(0, left, 0));
                }

                // down to the foot of the bedrock on both sides
                Skirt(cut, near[0], far[0], bright);
                Skirt(cut, near[near.Length - 1], far[far.Length - 1], bright);
                near = far;
            }

            cut.Fill = fill;
        }

        static void Skirt(Cut cut, Vector3 a, Vector3 b, float bright)
        {
            Color c = Stone[0] * bright;
            c.a = 1;
            Vector3 a0 = new Vector3(a.x, HillLandscape.Bedrock, a.z), b0 = new Vector3(b.x, HillLandscape.Bedrock, b.z);
            cut.Tri(a0, a, b, c, new Vector3(.5f * bright, 0, 0));
            cut.Tri(a0, b, b0, c, new Vector3(0, .3f * bright, 0));
        }

        /// <summary>The cut at the year shown: the bedrock and the four layers on it, each a slab of its own stone, and the hills of the industries on top.</summary>
        public static void Face(HillLandscape land, Cut cut)
        {
            List<Turn> turns = Turns(land, land.Year);
            float z = land.CrestZ, fill = cut.Fill;
            float Top(int tier, float x) => tier < 0 ? HillLandscape.Bedrock : tier == 0 ? 0 : land.LayerAt(land.Year, tier, x);
            cut.Fill = fill * 1.2f;
            // the bedrock in eight blocks
            float x0 = turns[0].X, x1 = turns[turns.Count - 1].X;
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Lerp(x0, x1, i / 8f), b = Mathf.Lerp(x0, x1, (i + 1) / 8f);
                cut.Tri(new Vector3(a, HillLandscape.Bedrock, z), new Vector3(b, HillLandscape.Bedrock, z), new Vector3(b, 0, z), Stone[0], new Vector3(0, 0, .5f));
                cut.Tri(new Vector3(a, HillLandscape.Bedrock, z), new Vector3(b, 0, z), new Vector3(a, 0, z), Stone[0], new Vector3(.8f, 0, 0));
            }

            // each layer from its own step to the far side, in blocks as wide as the layers above it
            for (int k = 1; k <= 4; k++)
            {
                var at = new List<float>();
                for (int j = k; j <= 4; j++)
                {
                    Vector2 band = land.TierBand(land.Year, j);
                    if (j == k) at.Add(band.x - 8);
                    at.Add(band.x);
                    at.Add((band.x + band.y) * .5f);
                }

                at.Add(land.TierBand(land.Year, 4).y + 4);
                at.Add(x1);
                for (int i = 0; i + 1 < at.Count; i++)
                {
                    float a = at[i], b = at[i + 1];
                    Vector3 la = new Vector3(a, Top(k - 1, a), z), lb = new Vector3(b, Top(k - 1, b), z), ha = new Vector3(a, Top(k, a), z), hb = new Vector3(b, Top(k, b), z);
                    if (hb.y - lb.y > .01f) cut.Tri(la, lb, hb, Stone[k], new Vector3(0, 0, 0));
                    if (ha.y - la.y > .01f || hb.y - lb.y > .01f) cut.Tri(la, hb, ha, Stone[k], new Vector3(.8f, 0, 0));
                }
            }

            // the hills on top: each a triangle over its layer's edge, cut where the ridge is cut
            for (int i = 1; i + 1 < turns.Count; i++)
            {
                float a = turns[i].X, b = turns[i + 1].X;
                Vector3 la = new Vector3(a, Top(4, a), z), lb = new Vector3(b, Top(4, b), z), ha = new Vector3(a, land.SliceHeight(land.Year, a), z), hb = new Vector3(b, land.SliceHeight(land.Year, b), z);
                Color c = Color.Lerp(Stone[turns[i].Tier], Color.white, .12f);
                if (hb.y - lb.y > .05f) cut.Tri(la, lb, hb, c, Vector3.zero);
                if (ha.y - la.y > .05f) cut.Tri(la, hb, ha, c, new Vector3(1, 0, 0));
                else if (hb.y - lb.y > .05f) cut.Tri(la, lb, hb, c, new Vector3(0, 1, 0));
            }

            cut.Fill = fill;
        }
    }
}
