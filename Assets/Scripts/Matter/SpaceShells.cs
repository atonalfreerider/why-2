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
    /// The way from one blade to the next larger one, counted in tens: every blade is a thousand times wider than the next smaller, so a
    /// wedge between two of them has three ribs, one for each ten times.
    /// </summary>
    public sealed class SpaceGap
    {
        public SpaceShell Smaller, Larger;

        /// <summary>The smaller blade's place among the blades, from the smallest.</summary>
        public int Rank;

        /// <summary>The zeros of how many times wider the larger is.</summary>
        public int Ribs;
    }

    /// <summary>
    /// The blades of space from everything we can see down to one person: marks on a ruler of sizes, each a thousand times wider than
    /// the next. A body stands where its own true size puts it, on a blade or close to it; what lies between two blades (the Solar
    /// System, the Earth, the Moon) has a name and no blade.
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

        /// <summary>The ways between each blade and the next, from the smallest.</summary>
        public static List<SpaceGap> Gaps(IReadOnlyList<SpaceShell> blades)
        {
            List<SpaceGap> gaps = new List<SpaceGap>();
            for (int i = 0; i + 1 < blades.Count; i++)
                gaps.Add(new SpaceGap { Smaller = blades[i], Larger = blades[i + 1], Rank = i, Ribs = (int)Math.Round(blades[i + 1].Size - blades[i].Size) });

            return gaps;
        }

        static int IdOf(double size) => Ids.Min + (int)Math.Round(size);
    }

    /// <summary>The measures of a blade, written once: the mesh, the shader (which takes them as its properties) and <see cref="SpaceSight"/> use them.</summary>
    public static class BladeForm
    {
        /// <summary>Facets along a blade (they run outward, so one more waits at its root), and rows of them from its rim down to its foot (ROWS of Why/SpaceBlade).</summary>
        public const int Along = 30, Rows = 3;

        /// <summary>E-folds a facet is long.</summary>
        public const float FacetLong = 0.3f;

        /// <summary>E-folds after which a blade ends: on the clock, and in the three views of cosmic time.</summary>
        public const float EndsOnClock = 2.3f, EndsInLens = 3.4f;

        /// <summary>Angle a blade reaches down at its root and at its tip (radians), and the e-folds over which it narrows.</summary>
        public const float RootAngle = 1.35f, TipAngle = 0.40f, Narrows = 1.9f;

        /// <summary>The lip outside the rim and the ridge along the blade stand out by these shares of how far out they are.</summary>
        public const float Lip = 0.07f, Ridge = 0.07f;

        /// <summary>E-folds the foot of a blade lies behind its rim; its tip ends <see cref="RakeAtTip"/> times as much behind.</summary>
        public const float Rake = 0.6f, RakeAtTip = 1.3f;

        /// <summary>The angle a blade reaches down where it has swung so many e-folds (the shader's Reaches).</summary>
        public static float Reaches(float swing) => Mathf.Lerp(RootAngle, TipAngle, Mathf.SmoothStep(0, 1, swing / Narrows));

        /// <summary>The growth from which a blade stands and up to which it reaches when it is all open. The greatest stand from the start of the picture.</summary>
        public static void Stretch(SpaceLaw law, double size, float ends, out double from, out double full)
        {
            double born = law.Born(size);
            from = size > SpaceLaw.Bound ? law.TableFrom : Math.Max(born, law.TableFrom);
            full = Math.Min(born + ends, law.TableTo);
        }
    }
}
