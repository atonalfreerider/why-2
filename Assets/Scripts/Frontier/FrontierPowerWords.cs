using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What is said about a land's size: the sentence of the measure the map is drawn by, the share under a land's name, the one line about
    /// a year that has not come, and the card that takes a land's power apart into its seven levers.
    /// </summary>
    public static class PowerWords
    {
        /// <summary>By <see cref="Measure"/>.</summary>
        static readonly string[] laws =
        {
            "Land is power, the mean of seven shares.",
            "Land is now what each one makes in a year.",
            "Land is now what each one spends on arms.",
            "Land is now atom bombs.\nMost lands have none.",
            "Land is now whose money the world saves and trades.",
            "Land is now what each one spends on research.",
            "Land is now what each one's firms are worth.",
            "Land is now what each one sells to the others.",
            "Land is now people.\nEveryone has the same room."
        };

        static readonly string[] wholes =
        {
            "of the world's power", "of all that is made", "of all spent on arms", "of all atom bombs", "of all money saved and traded", "of all research", "of all that firms are worth", "of all sold abroad"
        };

        /// <summary>Below this a land has nothing of a lever.</summary>
        const float None = 0.0005f;

        /// <summary>From here on a land's share stands under its name while the whole world is seen; once it stands there it stays down to the second.</summary>
        const float Told = 0.0295f, Kept = 0.02f;

        /// <summary>A tall screen has room for the numbers of so many lands.</summary>
        const int MostTall = 3;

        /// <summary>So many years from today a state is still ruled as it is today; what its walls, gates and purse say holds as long.</summary>
        const float Holds = 2.5f;

        static PowerShares Shares => FrontierRoot.Land.Shares;

        /// <summary>The year shown has not come yet.</summary>
        public static bool Later => FrontierState.Year > FrontierState.Today + 0.5f;

        /// <summary>The year shown is over.</summary>
        static bool Past => FrontierState.Year < FrontierState.Today - 0.5f;

        /// <summary>What land means as the map is drawn now; from afar what one can do with it, closer what stands round it.</summary>
        public static string Law
        {
            get
            {
                string law = laws[(int)FrontierRoot.Measure];
                if (FrontierRoot.Measure != Measure.Power) return law;
                // the walls are as high as today's states build them; the soldiers are known of every year
                return law + (FrontierRoot.Between < 0.5f ? "\nPick a land to see its seven." : FrontierRoot.Known > 0.5f ? "\nWalls are what a state spends per person." : "\nThe lights along the coasts are soldiers.");
            }
        }

        /// <summary>A land and its share of what the map is as large as, for the word beside the pointer: "United States: 33 of 100 of the world's power".</summary>
        public static string Pointed(int zone)
        {
            Measure m = FrontierRoot.Measure;
            string name = FrontierRoot.Land.Zones[zone].name;
            if (m == Measure.People) return name;
            Vector2 r = Now(zone, m);
            return r.y < None ? name + ": none " + wholes[(int)m] : name + ": " + (r.x < r.y || Later || m == Measure.Bombs ? "\u2248" : "") + Between(r) + " of 100 " + wholes[(int)m];
        }

        /// <summary>A land's share in the year shown: twice the same number, for a later year its range, while one possible world is shown what the land has there.</summary>
        static Vector2 Now(int zone, Measure m)
        {
            if (m == Measure.Power && FrontierWorldLands.Shown(zone, out float there)) return Vector2.one * there;
            return Later ? Shares.Range(zone, m, After) : Vector2.one * Shares.Share(zone, m, Mathf.Min(FrontierRoot.Year, FrontierLand.BaseYear));
        }

        /// <summary>What a later year may bring: for all lands (-1) how to read their coasts, for one its share.</summary>
        public static string Coming(int zone)
        {
            Measure m = FrontierRoot.Measure;
            if (zone < 0 || m == Measure.People) return "Solid land stays in 19 of 20 futures.\nLoose grain may come or go.";
            string name = FrontierRoot.Land.Zones[zone].name;
            Vector2 r = Shares.Range(zone, m, After);
            if (r.y < None) return $"{name}: none {wholes[(int)m]} now.\nWho will have some, past shares do not say.";
            return $"{name} in {FrontierState.YearOf(FrontierState.Year)}: \u2248{Between(r)} of every 100\n{wholes[(int)m]}.";
        }

        /// <summary>The year asked for on the scale of the last numbers: they are of 2025, and from today on it counts from there.</summary>
        static float After => Count(FrontierState.Year);

        /// <summary>A later year as the shares count it: 2050 lies 25 years after the last numbers, today none.</summary>
        public static float Count(float year) => Count(year, FrontierRoot.Land.LastYear);

        public static float Count(float year, float last) =>
            FrontierLand.BaseYear + Mathf.Max(0, year - FrontierState.Today) * (last - FrontierLand.BaseYear) / (last - FrontierState.Today);

        /// <summary>The two ends of a range, in as many figures as the larger one needs: "8 to 23", "1.1 to 6.5"; one number where they are the same.</summary>
        static string Between(Vector2 r)
        {
            if (r.x == r.y) return PowerShares.Say(r.x);
            if (r.y < 0.0995f) return (100 * r.x).ToString("0.0", CultureInfo.InvariantCulture) + " to " + (100 * r.y).ToString("0.0", CultureInfo.InvariantCulture);
            return Mathf.RoundToInt(100 * r.x).ToString(CultureInfo.InvariantCulture) + " to " + Mathf.RoundToInt(100 * r.y).ToString(CultureInfo.InvariantCulture);
        }

        // ---------------------------------------------------------------- under the names

        const int Slot = 10_000_000, First = 1_100_000_000;

        /// <summary>
        /// What a land's name has under it, as one number; 0 for nothing. Who asks who holds power is told so at every land that has room; in
        /// another year than this one the largest say it under every lens, or one would take a smaller land close by for a larger one far off.
        /// </summary>
        /// <param name="all">There is room for it at every land.</param>
        /// <param name="told">It stands there already.</param>
        /// <param name="place">Which of the lands it is by size, from 0.</param>
        public static int Key(int zone, bool all, bool told, int place)
        {
            Measure m = FrontierRoot.Measure;
            bool asked = FrontierState.Lens == Lens.Power, away = Mathf.Abs(FrontierState.Year - FrontierState.Today) > 0.5f;
            if (m == Measure.People || !asked && (!away || FrontierRoot.Between > 0.5f) || ScreenLayout.IsPortrait && !all && place >= MostTall) return 0;
            bool world = m == Measure.Power && FrontierWorldLands.Shown(zone, out _);
            float s = Shares.Share(zone, m, Mathf.Min(FrontierRoot.Year, FrontierLand.BaseYear)), least = (told ? Kept : Told) * (Later && !world ? 1.5f : 1);
            if (!all && s < least) return 0;
            Vector2 r = Now(zone, m);
            if (Later && r.y < None) return First + (int)m * Slot + 999;
            if (!Later) return First + (int)m * Slot + Mathf.RoundToInt(1000 * r.x) * 1001 + 1000;
            // as it will be said, or two numbers that read alike would be two
            int step = r.y >= 0.0995f ? 10 : 1;
            return First + (int)m * Slot + step * Mathf.RoundToInt(1000 * r.x / step) * 1001 + Mathf.Min(999, step * Mathf.RoundToInt(1000 * r.y / step));
        }

        /// <summary>The words of such a number.</summary>
        public static string Say(int key)
        {
            int k = (key - First) % Slot, low = k / 1001, high = k % 1001;
            if (low == 0 && high >= 999) return high == 999 ? "none now" : "none";
            // nobody counts another state's bombs: they are always about so many
            string about = high < 1000 || (key - First) / Slot == (int)Measure.Bombs ? "\u2248" : "";
            return about + (high == 1000 ? PowerShares.Say(low / 1000f) : Between(new Vector2(low / 1000f, high / 1000f))) + " of 100";
        }

        // ---------------------------------------------------------------- the card

        static bool state;

        /// <summary>What is known of the states is of today: how they are ruled, what they fear, what they pay for.</summary>
        static bool Holding => Mathf.Abs(FrontierRoot.Year - FrontierState.Today) < Holds;

        /// <summary>The card shows how the picked land is ruled: then its treasury and its alliances are seen as well.</summary>
        public static bool Ruled => state && Holding;

        /// <summary>
        /// Who writes a land's card under the lens of power: first why it is so large, behind a button how it is ruled.
        /// </summary>
        public static Func<Pick, Card> Writer(Func<Pick, Card> ruled) => pick =>
        {
            if (pick.Zone < 0) return null;
            return Ruled ? ruled(pick)?.Button("Why so large?", () => Turn(pick, false)) : Apart(pick);
        };

        /// <summary>Asks the card for its other side.</summary>
        static void Turn(Pick pick, bool on)
        {
            state = on;
            FrontierState.Picked = new Pick
            {
                Kind = pick.Kind, Name = pick.Name, Zone = pick.Zone, Tile = pick.Tile, U = pick.U, V = pick.V, Steps = pick.Steps, Data = pick.Data, Id = pick.Id, Stand = pick.Stand, Reach = pick.Reach
            };
        }

        /// <summary>From the card of a land's people to that of its power.</summary>
        public static void Ask()
        {
            state = false;
            FrontierState.Lens = Lens.Power;
        }

        /// <summary>A land's share of the world's power, for a card under another lens.</summary>
        public static void Row(Card card, int zone)
        {
            bool later = Later;
            Vector2 r = later ? Shares.Range(zone, Measure.Power, After) : Vector2.one * Shares.Share(zone, Measure.Power, FrontierRoot.Year);
            card.Row("Share of the world's power", (later ? "\u2248" + Between(r) : PowerShares.Say(r.x)) + " of 100", r.y, FrontierLaw.State, r.x / r.y);
        }

        /// <summary>What an earlier year did not know yet: how large the land is today, that the Soviet Union would end and that there would be a European one.</summary>
        static string Since(int zone)
        {
            string today = PowerShares.Say(Shares.Share(zone, Measure.Power, FrontierLand.BaseYear)) + " of every 100";
            PowerShares.Earlier before = Shares.lands[zone].before;
            if (Shares.union.land == Shares.lands[zone].id && FrontierState.Year < Shares.union.until) return $"It ends on 25 December 1991.\nRussia, the largest part, has {today} today.";
            return (before != null && FrontierState.Year < before.until ? before.text + " " : "") + $"Today it has {today}.";
        }

        static readonly List<(float share, int lever)> order = new List<(float, int)>();

        static Card Apart(Pick pick)
        {
            PowerShares shares = Shares;
            int z = pick.Zone;
            bool later = Later;
            float year = later ? After : Mathf.Min(FrontierRoot.Year, FrontierLand.BaseYear);
            string part = later ? "\u2248" + Between(shares.Range(z, Measure.Power, year)) : PowerShares.Say(shares.Share(z, Measure.Power, year));
            Card card = new Card
            {
                Title = FrontierRoot.Land.Zones[z].name, Accent = FrontierLaw.State,
                Subtitle = part + " of 100 of the world's power" + (later || Past ? " in " + FrontierState.YearOf(FrontierState.Year) : ""),
                Text = Past ? Since(z) : later ? "Solid is what 19 of 20 futures leave it. The rest may come or go." : shares.lands[z].since,
                Source = later ? "9 of 10 futures, by how shares moved since 1980. UN, IMF, SIPRI, FAS, OECD, World Bank, BIS." : "UN, IMF, SIPRI, FAS, OECD, World Bank, BIS. That the seven count alike is judged; bombs are estimates."
            };
            order.Clear();
            for (int m = 1; m < PowerShares.Count; m++) order.Add((shares.Share(z, (Measure)m, year), m));
            order.Sort((a, b) => b.share.CompareTo(a.share));
            foreach ((float share, int m) in order)
            {
                Color c = m == (int)Measure.Make ? FrontierTiers.Color(Tier.Matter) : m == (int)Measure.Know ? FrontierTiers.Color(Tier.Mind) : FrontierLaw.State;
                string lever = shares.measures[m].word;
                // a bar is as long as its number: the whole track is all of the world's
                if (!later)
                {
                    card.Row(lever, share < None ? "none" : (m == (int)Measure.Bombs ? "\u2248" : "") + PowerShares.Say(share) + " of 100", share < None ? 0 : share, c);
                    continue;
                }

                Vector2 r = shares.Range(z, (Measure)m, year);
                card.Row(lever, r.y < None ? "none now" : "\u2248" + Between(r) + " of 100", r.y < None ? 0 : r.y, c, r.y < None ? 1 : r.x / r.y);
            }

            if (Holding) card.Button("How it is ruled", () => Turn(pick, true));
            if (later) card.Button("Today", () => FrontierState.Year = FrontierState.Today);
            else card.Button("And in 2050?", () => FrontierState.Year = FrontierRoot.Land.LastYear);
            return card;
        }
    }
}
