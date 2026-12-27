using System;
using UnityEngine;

namespace Why
{
    /// <summary>The human family and how it spread, as Tools/peoples/build.py writes it (Data/peoples.json). Times are years ago.</summary>
    [Serializable]
    public sealed class PeoplesData
    {
        public const string Resource = "Data/peoples";

        /// <summary>Highlight ids of the family's views (70 000 .. 79 999): species, peoples, tries, marks.</summary>
        public const int IdBase = 70_000, PeopleIdBase = 71_000, TryIdBase = 72_000, MarkIdBase = 73_000;

        public static readonly IdRange Ids = new IdRange(IdBase, 79_999);

        /// <summary>Brain size (cm3) that stands at the height of life, and at the height of humans.</summary>
        public float brainLow, brainHigh;

        /// <summary>Our own line's brain size: years ago, cm3, and so on.</summary>
        public float[] trunk;

        public Species[] species;

        /// <summary>From west to east.</summary>
        public People[] peoples;

        /// <summary>Calendar years of the peoples' <see cref="People.millions"/>.</summary>
        public float[] popYears;

        public Try[] tries;
        public Mark[] marks;
        public Shape[] shapes;

        /// <summary>One kind of hominin: the span of its fossils, its brain, and where it stands in the views.</summary>
        [Serializable]
        public sealed class Species
        {
            public string id, name, latin, blurb, debated, parent, label, meets;
            public double start, end, part, stands, meetsAt;
            public float brain, height, lane, aside;
            public int on, small;
            public Body body;

            public bool HasBody => body != null && body.head != null && body.head.Length > 0;
        }

        /// <summary>The proportions of a body as the data give them; a species that has one has its head stand on the graph (heads.json).</summary>
        [Serializable]
        public sealed class Body
        {
            public float[] head;
            public float hip, arms, girth, lean, crouch, belly, funnel, neck, hand, foot;
            public int grip;
        }

        /// <summary>
        /// A people: when it left the one before it, when it had settled, how many millions it was, the share (percent) of
        /// Neanderthal and Denisovan ancestry it carries on, and its place in the Histomap's units (0 west .. 1699 east).
        /// </summary>
        [Serializable]
        public sealed class People
        {
            public string id, name, parent, blurb, debated;
            public double leaves, settled;
            public float units, neander, denisova;
            public float[] millions;
        }

        /// <summary>An early step out of Africa that left no line to anyone alive.</summary>
        [Serializable]
        public sealed class Try
        {
            public string id, name, parent, blurb;
            public double leaves, end;
            public float aside;
        }

        /// <summary>Something people could do, standing where and when it was first found.</summary>
        [Serializable]
        public sealed class Mark
        {
            public string id, name, on, blurb, debated;
            public double at;
        }

        /// <summary>A mark's drawing: lines and dots, one unit tall, its foot at 0.</summary>
        [Serializable]
        public sealed class Shape
        {
            public string id;
            public Stroke[] lines;
            public float[] dots;
        }

        [Serializable]
        public sealed class Stroke
        {
            public int closed;
            public float[] xy;
        }

        public Shape ShapeOf(string id) => Array.Find(shapes, s => s.id == id);

        public static PeoplesData Parse(string json) => string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<PeoplesData>(json);

        /// <summary>Height (data y) of a brain size: the height of life for an ape's, the height of humans for ours.</summary>
        public float HeightOf(float brain) =>
            Mathf.LerpUnclamped(GraphStyle.LifeY, GraphStyle.HumansY, (brain - brainLow) / (brainHigh - brainLow));

        /// <summary>Brain size of our own line, a smooth curve through <see cref="trunk"/> in log time.</summary>
        public float TrunkBrain(double yearsAgo)
        {
            int n = trunk.Length / 2;
            if (yearsAgo >= trunk[0]) return trunk[1];
            if (yearsAgo <= trunk[2 * n - 2]) return trunk[2 * n - 1];
            int i = 0;
            while (i < n - 2 && yearsAgo < trunk[2 * i + 2]) i++;
            float x0 = X(i), x1 = X(i + 1), h = x1 - x0, t = ((float)Math.Log(yearsAgo) - x0) / h;
            float a = trunk[2 * i + 1], b = trunk[2 * i + 3];
            float t2 = t * t, t3 = t2 * t;
            return a * (2 * t3 - 3 * t2 + 1) + Slope(i) * h * (t3 - 2 * t2 + t) + b * (3 * t2 - 2 * t3) + Slope(i + 1) * h * (t3 - t2);

            float X(int k) => (float)Math.Log(trunk[2 * k]);
            float Rise(int k) => (trunk[2 * k + 3] - trunk[2 * k + 1]) / (X(k + 1) - X(k));

            // monotone: flat where the line turns, else the harmonic mean of the slopes on both sides
            float Slope(int k)
            {
                if (k == 0 || k == n - 1) return 0;
                float l = Rise(k - 1), r = Rise(k);
                return l * r <= 0 ? 0 : 2 * l * r / (l + r);
            }
        }

        public float TrunkHeight(double yearsAgo) => HeightOf(TrunkBrain(yearsAgo));

        /// <summary>
        /// The tiers' colours as light: a shader adds up linear light, which shows <see cref="GraphStyle"/>'s values, meant for the
        /// screen, as pastels.
        /// </summary>
        public static readonly Color Red = Light(GraphStyle.Matter), Green = Light(GraphStyle.Life), Blue = Light(GraphStyle.Humans);

        static Color Light(Color shown) => Color.Lerp(shown, shown.linear, 0.6f);

        /// <summary>Green for life, blue from where our species begins.</summary>
        public static Color TierColor(double yearsAgo)
        {
            float t = Mathf.InverseLerp((float)Math.Log(3.6e5), (float)Math.Log(2.6e5), (float)Math.Log(Math.Max(yearsAgo, 1)));
            return Color.Lerp(Green, Blue, t * t * (3 - 2 * t));
        }
    }
}
