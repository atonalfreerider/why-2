using System;
using System.Collections.Generic;
using System.Globalization;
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

        /// <summary>How wide it is, as people say it: "100,000 light-years", "12,700 km".</summary>
        public string Width => SpaceLod.Length(Size);

        public string Wide => Width + " across";
    }

    /// <summary>
    /// The way from one blade to the next larger one, counted in tens: how many times wider the larger is, and a small fin for each zero of that
    /// number, so that one can count them.
    /// </summary>
    public sealed class SpaceGap
    {
        public SpaceShell Smaller, Larger;

        /// <summary>The smaller blade's place among the blades, from the smallest.</summary>
        public int Rank;

        /// <summary>How many times wider the larger is, rounded as it is said.</summary>
        public double Times;

        /// <summary>The zeros of <see cref="Times"/>.</summary>
        public int Fins;

        /// <summary>The size (log10 m) at which a fin stands: the fins share the way between the two blades evenly, about ten times apart.</summary>
        public double FinSize(int k) => Smaller.Size + (Larger.Size - Smaller.Size) * (k + 0.5) / Fins;

        public double Middle => 0.5 * (Smaller.Size + Larger.Size);

        public string Words => SpaceShells.TimesWords(Times);
    }

    /// <summary>The blades of space from everything we can see down to one person.</summary>
    public static class SpaceShells
    {
        /// <summary>Highlight ids of the blades that are no body's, one for each power of ten.</summary>
        public static readonly IdRange Ids = new IdRange(GraphIds.Matter(960), GraphIds.Matter(998));

        /// <summary>
        /// The blades of what we know: the item of matter.json as large as that, or a size (log10 of a diameter in metres) where the data has none: a
        /// hundred light-years, a thousand kilometres, one, a person.
        /// </summary>
        static readonly (string key, string item, double size, string name, string says)[] Known =
        {
            ("everything", "universe", 0, "Everything we can see", "Light from farther away has not had the time to reach us."),
            ("supercluster", "laniakea", 0, "Our supercluster", "A hundred thousand galaxies that stream together. No gravity holds it: it still grows with space."),
            ("milky_way", "milky_way", 0, "Milky Way", "Our galaxy: hundreds of billions of stars that circle together."),
            ("stars", null, 17.976, "The stars around us", "The Sun's nearest neighbours, about two thousand stars."),
            ("cloud", "solar_nebula", 0, "Cloud of gas and dust", "The cloud that fell together into the Sun and its planets."),
            ("solar_system", "other_planets", 0, "Solar System", "Out to the orbit of Neptune, the outermost planet."),
            ("sun", "sun", 0, "The Sun", "A hundred and nine Earths side by side."),
            ("earth", "earth", 0, "Earth", "All the life we know is in here."),
            ("country", null, 6, "A large country", "A day on the road."),
            ("village", null, 3, "A village", "A quarter of an hour on foot."),
            ("you", null, SpaceLaw.PersonSize, "You", "The smallest blade, and the last to leave our line.")
        };

        /// <summary>What the pointer says of the Moon, which has no blade of its own.</summary>
        public static readonly SpaceShell Moon = new SpaceShell { Key = "moon", Size = 6.541, Name = "The Moon", Says = "About a quarter as wide as the Earth." };

        /// <summary>All blades, from the smallest to the largest: a blade's place in the list is its rank.</summary>
        public static List<SpaceShell> All(MatterLayout layout)
        {
            List<SpaceShell> all = new List<SpaceShell>();
            foreach ((string key, string item, double size, string name, string says) in Known)
            {
                SpaceShell shell = new SpaceShell { Key = key, Item = item, Size = size, Name = name, Says = says };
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

            all.Sort((a, b) => a.Size.CompareTo(b.Size));
            return all;
        }

        /// <summary>The ways between each blade and the next, from the smallest.</summary>
        public static List<SpaceGap> Gaps(IReadOnlyList<SpaceShell> blades)
        {
            List<SpaceGap> gaps = new List<SpaceGap>();
            for (int i = 0; i + 1 < blades.Count; i++)
            {
                double times = Said(Math.Pow(10, blades[i + 1].Size - blades[i].Size));
                gaps.Add(new SpaceGap { Smaller = blades[i], Larger = blades[i + 1], Rank = i, Times = times, Fins = (int)Math.Floor(Math.Log10(times) + 1e-9) });
            }

            return gaps;
        }

        /// <summary>A number as it is said: to one digit where that is within a tenth of it, else to two.</summary>
        public static double Said(double v)
        {
            double unit = Math.Pow(10, Math.Floor(Math.Log10(v)));
            double one = Math.Round(v / unit) * unit;
            return Math.Abs(one / v - 1) <= 0.1 ? one : Math.Round(v / unit * 10) * unit / 10;
        }

        public static string TimesWords(double times) =>
            (times >= 1e6 ? (times / 1e6).ToString("#,0.#", CultureInfo.InvariantCulture) + " million" : times.ToString("#,0", CultureInfo.InvariantCulture)) + " times wider";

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

        /// <summary>E-folds before the end of the blades at which the fins stand.</summary>
        public const float FinsBack = 0.16f;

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
