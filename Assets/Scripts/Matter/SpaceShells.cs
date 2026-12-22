using System;
using System.Collections.Generic;

namespace Why.Matter
{
    /// <summary>One shell of space: as large as something we know, or a power of ten between two of those.</summary>
    public sealed class SpaceShell
    {
        /// <summary>What it is as large as ("solar_system"), or null.</summary>
        public string Key;

        /// <summary>log10 of its diameter in metres.</summary>
        public double Size;

        /// <summary>The bright ones are the sizes we know by name.</summary>
        public bool Bright;

        /// <summary>Its name on the rim, and in a sentence what is as large as that.</summary>
        public string Name, Says;

        /// <summary>Its highlight id: that of the body as large as it, else its own.</summary>
        public int Id;

        /// <summary>What the card at the pointer calls it, and how wide it is.</summary>
        public string Heading => Name ?? Wide;

        public string Wide => SpaceLod.Length(Size) + " across";
    }

    /// <summary>The shells of space from everything we can see down to one person.</summary>
    public static class SpaceShells
    {
        /// <summary>Highlight ids of the shells that are no body's, one for each power of ten.</summary>
        public static readonly IdRange Ids = new IdRange(GraphIds.Matter(960), GraphIds.Matter(998));

        /// <summary>
        /// The shells of what we know: the item of matter.json as large as that, or a size (log10 of a diameter in metres) where the data has none: a
        /// hundred light-years, a light-year, the way from the Sun to the Earth, a thousand kilometres, one, a person.
        /// </summary>
        static readonly (string key, string item, double size, bool bright, string name, string says)[] Known =
        {
            ("everything", "universe", 0, true, "Everything we can see", "Light from farther away has not had the time to reach us."),
            ("supercluster", "laniakea", 0, true, "Our supercluster", "A hundred thousand galaxies that stream together. No gravity holds it: it still grows with space."),
            ("near_galaxies", "virgo_supercluster", 0, false, "The galaxies near ours", "A few hundred groups of galaxies. The space between them still grows."),
            ("local_group", "local_group", 0, false, "Our group of galaxies", "The Milky Way, Andromeda and their small companions. Gravity holds them, so space does not part them."),
            ("milky_way", "milky_way", 0, true, "Milky Way", "Our galaxy: hundreds of billions of stars that circle together."),
            ("stars", null, 18, true, "The stars around us", "The Sun's nearest neighbours, about two thousand stars."),
            ("light_year", null, 15.976, false, "A light-year", "As far as light runs in a year."),
            ("cloud", "solar_nebula", 0, true, "Cloud of gas and dust", "The cloud that fell together into the Sun and its planets."),
            ("solar_system", "other_planets", 0, true, "Solar System", "Out to the orbit of Neptune, the outermost planet."),
            ("sun_to_earth", null, 11.175, false, "Sun to Earth", "Light needs eight minutes for it."),
            ("sun", "sun", 0, true, "The Sun", "A hundred and nine Earths side by side."),
            ("earth", "earth", 0, true, "Earth", "All the life we know is in here."),
            ("country", null, 6, true, "As wide as a country", "A day on the road."),
            ("village", null, 3, true, "As wide as a village", "A quarter of an hour on foot."),
            ("you", null, SpaceLaw.PersonSize, true, "You", "The smallest shell, and the last to leave our line.")
        };

        /// <summary>What the pointer says of the Moon, which has no shell of its own.</summary>
        public static readonly SpaceShell Moon = new SpaceShell { Key = "moon", Size = 6.541, Name = "The Moon", Says = "About a quarter as wide as the Earth." };

        /// <summary>The largest and the smallest power of ten; one closer than this to a known size leaves its place to it.</summary>
        const int Largest = 26, Smallest = 0;
        const double Clear = 0.5;

        /// <summary>
        /// All shells in the order they are drawn: the bright ones from the inside out, each hiding what lies behind it, then those between
        /// from the outside in, laid over them.
        /// </summary>
        public static List<SpaceShell> All(MatterLayout layout)
        {
            List<SpaceShell> all = new List<SpaceShell>();
            foreach ((string key, string item, double size, bool bright, string name, string says) in Known)
            {
                SpaceShell shell = new SpaceShell { Key = key, Size = size, Bright = bright, Name = name, Says = says };
                MatterBand band = item != null ? layout.Find(item) : null;
                if (item == "universe")
                {
                    shell.Size = MatterScale.UniverseSize;
                    shell.Id = layout.UniverseId;
                }
                else if (band != null)
                {
                    shell.Size = band.Size;
                    shell.Id = band.Id;
                }
                else if (item != null) continue; // the data has no such body
                else shell.Id = IdOf(size);

                all.Add(shell);
            }

            for (int k = Largest; k >= Smallest; k--)
            {
                bool free = true;
                foreach (SpaceShell shell in all) free &= shell.Key == null || Math.Abs(shell.Size - k) >= Clear;
                if (free) all.Add(new SpaceShell { Size = k, Id = IdOf(k) });
            }

            all.Sort((a, b) => a.Bright != b.Bright ? (a.Bright ? -1 : 1) : a.Bright ? a.Size.CompareTo(b.Size) : b.Size.CompareTo(a.Size));
            return all;
        }

        static int IdOf(double size) => Ids.Min + (int)Math.Round(size);
    }
}
