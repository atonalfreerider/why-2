using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>What a land's households do with their money (Tools/frontier/build_money.py).</summary>
    public sealed class LandMoney
    {
        public string id;

        /// <summary>What they spend: a year in billions of dollars, a day in dollars, and a person a day.</summary>
        public double spend, day, person;

        /// <summary>Of what is spent: the part that runs from a fear, what is paid as wages, what is left to owners, what buys food and drink at home.</summary>
        public float fear, wages, owners, food;

        /// <summary>Of each dollar of income: what is not spent.</summary>
        public float stays;

        /// <summary>Of what is spent: what buys matter, life and mind; and of the two rivers, from fear and toward desire, what buys matter and life.</summary>
        public float[] buys, needs, wants;

        /// <summary>For spend, split, paid and stays: measured, projected, judged, assumed, or before wear.</summary>
        public Dictionary<string, string> how;
    }

    /// <summary>
    /// The few words of the Money lens: five names on the rivers of one land, and what its card says. Every number that is not
    /// plainly measured carries "≈".
    /// </summary>
    public sealed class FrontierMoneyWords
    {
        /// <summary>The five names are there between these distances of the camera; closer, down to the last, only the two rivers are named where they pass.</summary>
        const float To = 14f, From = 0.75f, Person = 0.012f;

        /// <summary>From so much behind it on a name gets a dark plate, and all of it with so much.</summary>
        const float Bright = 0.04f, Brightest = 0.15f;

        readonly FrontierLand land;
        readonly LandMoney[] ofZone;
        readonly double grain;
        readonly object close = new object();             // owns the names seen from near
        readonly MoneySign[] stood = new MoneySign[7];    // where each name stood last, and whether it has moved an odd number of times
        readonly bool[] odd = new bool[7];
        int version, versionNear;
        bool told, toldNear;                              // whether the names carried their numbers

        /// <param name="ofZone">What is known of each zone, by index.</param>
        /// <param name="grain">Dollars a day a grain stands for.</param>
        public FrontierMoneyWords(FrontierLand land, LandMoney[] ofZone, double grain)
        {
            this.land = land;
            this.ofZone = ofZone;
            this.grain = grain;
            FrontierCards.Register("zone", Lens.Money, Write);
        }

        /// <summary>Puts the names of a land's circulation where they are read best just now.</summary>
        public void Name(FrontierMoneySigns signs)
        {
            bool now = Now;
            if (version == signs.Version && told == now) return;
            version = signs.Version;
            told = now;
            FrontierLabels.Clear(this);
            if (signs.Tile < 0) return;
            LandMoney m = ofZone[land.Tiles[signs.Tile].Zone];
            MoneySigns at = signs.Signs;
            Say(this, 0, signs.Tile, at.Fear, Fear, now ? Each(m, m.fear) : null, GraphStyle.Text, 9, From, To);
            Say(this, 1, signs.Tile, at.Desire, Desire, now ? Each(m, 1 - m.fear) : null, GraphStyle.Text, 9, From, To);
            Say(this, 2, signs.Tile, at.Wages, "wages", null, FrontierLaw.People, 7, From, To);
            Say(this, 3, signs.Tile, at.Owners, "to owners", null, FrontierLaw.People, 7, From, To);
            Say(this, 4, signs.Tile, at.Stays, "stays", now ? About + Mathf.RoundToInt(100 * m.stays) + "¢ of each dollar" : null, FrontierLaw.People, 8, From, To);
            FrontierLabels.Publish(this);
        }

        const string Fear = "away from fear", Desire = "toward desire";

        /// <summary>"≈": the split of a dollar is judged, not measured.</summary>
        const string About = "\u2248";

        /// <summary>What is spent is known for today: in other years the rivers keep their names and lose their numbers.</summary>
        static bool Now => Mathf.Abs(FrontierRoot.Year - FrontierState.Today) < 1.5f;

        static string Each(LandMoney m, float share) => About + FrontierLaw.Money(m.person * share, 2) + " a day per person";

        /// <summary>Names the two rivers where they pass the eye; with their numbers only where they begin to climb.</summary>
        public void Name(FrontierMoneyNear near)
        {
            bool now = Now;
            if (versionNear == near.Version && toldNear == now) return;
            versionNear = near.Version;
            toldNear = now;
            FrontierLabels.Clear(close);
            if (near.Tile < 0) return;
            LandMoney m = ofZone[land.Tiles[near.Tile].Zone];
            for (int kind = 0; kind < near.Signs.Length; kind++)
            {
                MoneySign s = near.Signs[kind];
                bool fear = kind == (int)MoneyKind.Fear;
                Say(close, 5 + kind, near.Tile, s, fear ? Fear : Desire, s.Stem && now ? Each(m, fear ? m.fear : 1 - m.fear) : null, GraphStyle.Text, 9, Person, From);
            }

            FrontierLabels.Publish(close);
        }

        /// <param name="which">Which of the names it is.</param>
        void Say(object owner, int which, int tile, in MoneySign at, string name, string number, Color color, float priority, float from, float to)
        {
            if (!at.Same(stood[which])) odd[which] = !odd[which];
            stood[which] = at;
            if (!at.Shows) return;
            string text = number == null ? name : name + "\n<size=76%><color=#" + ColorUtility.ToHtmlStringRGB(GraphStyle.Text) + ">" + number + "</color></size>";
            // to the label system the same text is the same label, which jumps where it is sent; another one comes up there while the first goes out
            if (odd[which]) text += "<i></i>";
            FrontierLabels.Add(owner, new LabelSpec
            {
                Text = text, Role = LabelRole.Name, SizePx = 18, Priority = priority, Color = Color.Lerp(color, Color.white, 0.45f), PixelOffset = new Vector2(at.Off * at.Side, at.Up),
                Plate = at.Behind < Bright ? Color.clear : new Color(0.01f, 0.015f, 0.03f, 0.48f * Mathf.InverseLerp(Bright, Brightest, at.Behind)),
                Align = at.Side < 0 ? TextAlignmentOptions.Right : at.Side > 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Center
            }, tile, at.At.x, at.At.y, at.At.z, 0, from, to, Shown);
        }

        // where one looks into a company, its own words say what its buyers want and fear
        static bool Shown() => FrontierState.Lens == Lens.Money && !FrontierState.TrueHeight && !FrontierCompaniesLayer.Within;

        // ---------------------------------------------------------------- the card

        /// <summary>A land's card: where each hundred dollars go, and who gets what is spent.</summary>
        Card Write(Pick pick)
        {
            LandMoney m = pick.Zone >= 0 && pick.Zone < ofZone.Length ? ofZone[pick.Zone] : null;
            if (m == null) return null;
            float spent = 1 - m.stays;
            string sure = m.how["spend"] == "measured" ? "" : About;
            Card card = new Card
            {
                Title = land.Zones[pick.Zone].name, Subtitle = Now ? "Where each $100 goes" : "Where each $100 goes today", Accent = FrontierTiers.Color(FrontierTiers.Most(m.buys[0], m.buys[1], m.buys[2])),
                Text = "Only what stays lifts you. Of each $100 spent, " + Hundred(m.wages) + " are paid as wages and " + Hundred(m.owners) + " are left to owners."
            };
            card.Row("Food, health, care", Hundred(m.buys[1] * spent), m.buys[1] * spent, FrontierTiers.Color(Tier.Life));
            card.Row("Homes, cars, clothes", Hundred(m.buys[0] * spent), m.buys[0] * spent, FrontierTiers.Color(Tier.Matter));
            card.Row("Learning, finance, fun", Hundred(m.buys[2] * spent), m.buys[2] * spent, FrontierTiers.Color(Tier.Mind));
            card.Row(m.how["stays"] == "measured" ? "Stays" : "Stays, before wear", Hundred(m.stays), m.stays);
            card.Row("Spent away from fear (a roof, food, doctors), the rest toward desire", Hundred(m.fear), m.fear);
            card.Row("A person spends a day", sure + FrontierLaw.Money(m.person, 2));
            card.Source = Sources(m) + " Seen from afar one grain is " + FrontierLaw.Money(grain, 2) + " a day, in every land.";
            return card;
        }

        static string Hundred(float share) => About + "$" + Mathf.RoundToInt(100 * share);

        static string Sources(LandMoney m) => m.how["split"] == "judged"
            ? "Spending, wages and owners: BEA, 2025. What it buys: national accounts. What stays: BEA saving rate. Fear and desire were judged, kind of spending by kind."
            : "What is spent, and on what: national accounts and the World Bank's price comparison." + (m.how["stays"] == "assumed" ? " What stays is assumed." : "")
                + " Fear against desire, wages and owners " + About + " as in the United States at the same spending.";
    }
}
