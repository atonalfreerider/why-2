using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>One blade of space: as large as something we know.</summary>
    public sealed class SpaceShell
    {
        /// <summary>What it is as large as ("solar_system").</summary>
        public string Key;

        /// <summary>The item of matter.json it is as large as, or null.</summary>
        public string Item;

        /// <summary>log10 of its diameter in metres.</summary>
        public double Size;

        /// <summary>Its name at its tip, and in a sentence what is as large as that.</summary>
        public string Name, Says;

        /// <summary>Its highlight id: that of the body as large as it, else its own.</summary>
        public int Id;

        /// <summary>What the card at the pointer calls it.</summary>
        public string Heading => Name;

        /// <summary>A blade's width as it is written under its name: the size of the mark, in round words. Null for a thing that
        /// stands between two blades, whose width is its own.</summary>
        public string Round;

        /// <summary>How wide it is, as people say it: "100,000 light-years", "12,700 km".</summary>
        public string Width => Round ?? SpaceLod.Length(Size);

        public string Wide => Width + " across";
    }

    /// <summary>
    /// The blades of space from everything we can see down to one person: marks on a ruler of sizes, each a thousand times wider than
    /// the next. What lies between two of them (the Solar System, the Earth, the Moon) has a name and no blade.
    /// </summary>
    public static class SpaceShells
    {
        /// <summary>Highlight ids of the blades that are no body's, one for each power of ten.</summary>
        public static readonly IdRange Ids = new IdRange(GraphIds.Matter(960), GraphIds.Matter(998));

        /// <summary>The powers of ten from one blade to the next.</summary>
        public const int Step = 3;

        /// <summary>
        /// The blades, from the largest: log10 of the metres across, the item of matter.json there (or null where the data has none), its
        /// name and how wide in round words.
        /// </summary>
        static readonly (string key, string item, double size, string name, string width, string says)[] Known =
        {
            ("everything", "universe", 27, "Everything we can see", "93 billion light-years", "Light from farther away has not had the time to reach us."),
            ("supercluster", "virgo_supercluster", 24, "Our supercluster", "100 million light-years",
                "Some hundred groups of galaxies, ours near the edge. No gravity holds it: it still grows with space."),
            ("milky_way", "milky_way", 21, "Milky Way", "100,000 light-years", "Our galaxy: hundreds of billions of stars that circle together."),
            ("stars", null, 18, "The stars around us", "100 light-years", "The Sun's nearest neighbours, about two thousand stars."),
            ("cloud", "solar_nebula", 15, "The cloud the Sun came from", "a tenth of a light-year", "The cloud that fell together into the Sun and its planets."),
            // Mercury to Mars and the asteroid belt beyond them, out to 3.2 times as far from the Sun as the Earth (NASA, Asteroid Facts)
            ("rocky", null, 12, "Where the rocky planets are", "1 billion km", "Mercury, Venus, the Earth and Mars, and beyond them a belt of broken rock."),
            ("sun", "sun", 9, "The Sun", "1 million km", "1.4 million km from side to side: a hundred and nine Earths."),
            ("country", null, 6, "A large country", "1,000 km", "A day on the road."),
            ("village", null, 3, "A village", "1 km", "A quarter of an hour on foot."),
            ("you", null, 0, "As wide as you", "1 metre", "The smallest blade, and the last to leave our line.")
        };

        /// <summary>What the pointer says of the Moon, which has no blade of its own.</summary>
        public static readonly SpaceShell Moon = new SpaceShell { Key = "moon", Size = 6.541, Name = "The Moon", Says = "About a quarter as wide as the Earth." };

        /// <summary>The other things that lie between two blades, where the data has them: the Solar System and the Earth.</summary>
        public static List<SpaceShell> Between(MatterLayout layout)
        {
            List<SpaceShell> between = new List<SpaceShell>();
            foreach ((string key, string item, string name, string says) in new[]
                     {
                         ("solar_system", "other_planets", "Solar System", "Out to the orbit of Neptune, the outermost planet."),
                         ("earth", "earth", "Earth", "All the life we know is in here.")
                     })
            {
                MatterBand band = layout.Find(item);
                if (band != null) between.Add(new SpaceShell { Key = key, Item = item, Size = band.Size, Id = band.Id, Name = name, Says = says });
            }

            return between;
        }

        /// <summary>All blades, from the smallest to the largest: a blade's place in the list is its rank.</summary>
        public static List<SpaceShell> All(MatterLayout layout)
        {
            List<SpaceShell> all = new List<SpaceShell>();
            foreach ((string key, string item, double size, string name, string width, string says) in Known)
            {
                SpaceShell shell = new SpaceShell { Key = key, Item = item, Size = size, Round = width, Name = name, Says = says };
                MatterBand band = item != null ? layout.Find(item) : null;
                if (item == "universe") shell.Id = layout.UniverseId;
                else if (band != null) shell.Id = band.Id;
                else shell.Id = IdOf(size);

                all.Add(shell);
            }

            all.Sort((a, b) => a.Size.CompareTo(b.Size));
            return all;
        }

        static int IdOf(double size) => Ids.Min + (int)Math.Round(size);
    }

    /// <summary>The measures of a sail, written once: the mesh, the shader (which takes them as its properties) and <see cref="SpaceSight"/> use them.</summary>
    public static class BladeForm
    {
        /// <summary>Facets along a blade (they run outward, so one more waits at its root), and rows of them from its rim down to its foot (ROWS of Why/SpaceBlade).</summary>
        public const int Along = 15, Rows = 3;

        /// <summary>E-folds a facet is long: it spans this share of how far away things are on its blade.</summary>
        public const float FacetLong = 0.25f;

        /// <summary>How deep a sail hangs at its root (depths of the law): a narrow blade, so that the black between two roots stays. The law says how much deeper it
        /// hangs farther out (<see cref="SpaceLaw.Hangs"/>): as the distance grows, so does its breadth, all the way to its end, where it fades. A foot that lies
        /// behind its rim takes up at most this share of the way back to the Big Bang: there was nothing before.</summary>
        public const float RootDeep = 0.2f, FootStays = 0.9f;

        /// <summary>The ridge stands out by this share of how deep the sail hangs there; the lip outside the rim is so broad a share of how far out it is.</summary>
        public const float Ridge = 0.14f, Lip = 0.05f;

        /// <summary>The share of its light a sail keeps at its foot, and the share of its length from which on it fades toward its tip.</summary>
        public const float FootLight = 0.11f, FadesFrom = 0.55f;

        /// <summary>A place of a sail: along the path, outward from it, and how high, after s e-folds of the blade of a size, so many rows down from its rim
        /// (-1: the edge of its lip). The shader's Corner; bend: the radius of the path there.</summary>
        public static void Corner(SpaceLaw law, double size, float s, int row, float open, double bend, out double along, out double outward, out float high)
        {
            float t = Mathf.Max(row, 0) / (float)Rows, q = s / (float)law.Ends;
            double out0 = law.Outward(s), rim = law.Along(size, s);
            double deep = (law.Depth * RootDeep * Soft(0, 0.12f, q) + law.Hangs * out0) * open;
            double lip = row < 0 ? Lip * (out0 + 0.6 * law.Depth * Soft(0, 0.1f, q)) : 0;
            along = rim + Math.Max(law.Leans(size) * deep * t / (1 + out0 / bend), -FootStays * Math.Max(rim - law.First, 0));
            outward = out0 + lip + (row == 1 ? Ridge * deep : 0);
            high = (float)(-deep * t - 0.35 * lip);
        }

        static float Soft(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3 - 2 * t);
        }
    }
}
