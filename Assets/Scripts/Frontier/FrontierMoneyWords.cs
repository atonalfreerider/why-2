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

        /// <summary>Of what is spent: the part that runs from a fear, what is paid as wages, what is left to owners.</summary>
        public float fear, wages, owners;

        /// <summary>Of each dollar of income: what is not spent. Null where it is not known.</summary>
        public float? stays;

        /// <summary>For spend, split, paid and stays: measured, judged, assumed or unknown.</summary>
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
            if (version == signs.Version) return;
            version = signs.Version;
            FrontierLabels.Clear(this);
            if (signs.Tile < 0) return;
            LandMoney m = ofZone[land.Tiles[signs.Tile].Zone];
            MoneySigns at = signs.Signs;
            Say(this, 0, signs.Tile, at.Rivers, Fear, Each(m, m.fear), FrontierLaw.Fear, FrontierMoneySigns.Pair, 9, From, To);
            Say(this, 1, signs.Tile, at.Rivers, Desire, Each(m, 1 - m.fear), FrontierLaw.Desire, -FrontierMoneySigns.Pair, 9, From, To);
            Say(this, 2, signs.Tile, at.Wages, "wages", null, FrontierLaw.People, 0, 7, From, To);
            Say(this, 3, signs.Tile, at.Owners, "to owners", null, FrontierLaw.Capital, 0, 7, From, To);
            if (m.stays.HasValue) Say(this, 4, signs.Tile, at.Stays, "stays", About + Mathf.RoundToInt(100 * m.stays.Value) + "¢ of each dollar", FrontierLaw.Capital, 0, 8, From, To);
            FrontierLabels.Publish(this);
        }

        const string Fear = "away from fear", Desire = "toward desire";

        /// <summary>"≈": the split of a dollar is judged, not measured.</summary>
        const string About = "\u2248";

        static string Each(LandMoney m, float share) => About + FrontierLaw.Money(m.person * share, 2) + " a day per person";

        /// <summary>Names the two rivers where they pass the eye; with their numbers only where they begin to climb.</summary>
        public void Name(FrontierMoneyNear near)
        {
            if (versionNear == near.Version) return;
            versionNear = near.Version;
            FrontierLabels.Clear(close);
            if (near.Tile < 0) return;
            LandMoney m = ofZone[land.Tiles[near.Tile].Zone];
            for (int kind = 0; kind < near.Signs.Length; kind++)
            {
                MoneySign s = near.Signs[kind];
                bool fear = kind == (int)MoneyKind.Fear;
                Say(close, 5 + kind, near.Tile, s, fear ? Fear : Desire, s.Stem ? Each(m, fear ? m.fear : 1 - m.fear) : null, fear ? FrontierLaw.Fear : FrontierLaw.Desire, 0, 9, Person, From);
            }

            FrontierLabels.Publish(close);
        }

        /// <param name="which">Which of the names it is.</param>
        /// <param name="up">How many pixels above its place it stands.</param>
        void Say(object owner, int which, int tile, in MoneySign at, string name, string number, Color color, float up, float priority, float from, float to)
        {
            if (!at.Same(stood[which])) odd[which] = !odd[which];
            stood[which] = at;
            if (!at.Shows) return;
            string text = number == null ? name : name + "\n<size=76%><color=#" + ColorUtility.ToHtmlStringRGB(GraphStyle.Text) + ">" + number + "</color></size>";
            // to the label system the same text is the same label, which jumps where it is sent; another one comes up there while the first goes out
            if (odd[which]) text += "<i></i>";
            FrontierLabels.Add(owner, new LabelSpec
            {
                Text = text, Role = LabelRole.Name, SizePx = 18, Priority = priority, Color = Color.Lerp(color, Color.white, 0.45f), PixelOffset = new Vector2(at.Off * at.Side, at.Up + up),
                Plate = at.Behind < Bright ? Color.clear : new Color(0.01f, 0.015f, 0.03f, 0.48f * Mathf.InverseLerp(Bright, Brightest, at.Behind)),
                Align = at.Side < 0 ? TextAlignmentOptions.Right : at.Side > 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Center
            }, tile, at.At.x, at.At.y, at.At.z, 0, from, to, Shown);
        }

        static bool Shown() => FrontierState.Lens == Lens.Money && !FrontierState.TrueHeight;

        // ---------------------------------------------------------------- the card

        /// <summary>A land's card: where each hundred dollars go, and who gets what is spent.</summary>
        Card Write(Pick pick)
        {
            LandMoney m = pick.Zone >= 0 && pick.Zone < ofZone.Length ? ofZone[pick.Zone] : null;
            if (m == null) return null;
            bool known = m.stays.HasValue;
            float spent = known ? 1 - m.stays.Value : 1;
            Card card = new Card
            {
                Title = land.Zones[pick.Zone].name, Subtitle = known ? "Where each $100 goes" : "Where each $100 spent goes", Accent = FrontierLaw.Desire,
                Text = known ? "Only what stays lifts you. What is spent becomes other people's wages, and their owners' ground."
                    : "What is spent becomes other people's wages, and their owners' ground."
            };
            card.Row("Away from fear: a roof, enough to eat, doctors, debt", Hundred(m.fear * spent), m.fear * spent, FrontierLaw.Fear);
            card.Row("Toward desire: a nicer home, better food, being seen", Hundred((1 - m.fear) * spent), (1 - m.fear) * spent, FrontierLaw.Desire);
            card.Row("Stays", known ? Hundred(m.stays.Value) : "not known here", known ? m.stays.Value : float.NaN, FrontierLaw.Capital);
            card.Row("Of what is spent, wages", Hundred(m.wages), m.wages, FrontierLaw.People);
            card.Row("Of what is spent, left to owners", Hundred(m.owners), m.owners, FrontierLaw.Capital);
            card.Row("A person spends a day", (m.how["spend"] == "measured" ? "" : "≈") + FrontierLaw.Money(m.person, 2));
            card.Source = Sources(m) + " The rest of what is spent: taxes, wear and goods from abroad. Seen from afar one grain is " + FrontierLaw.Money(grain, 2) + " a day, in every land.";
            return card;
        }

        static string Hundred(float share) => "≈$" + Mathf.RoundToInt(100 * share);

        static string Sources(LandMoney m) => m.how["spend"] == "measured"
            ? "Spending, wages and owners: BEA, 2025. What stays: BEA saving rate. Fear and desire were judged, kind of spending by kind."
            : "≈ Assumed: spending from the size of the economy (IMF, 2024), the rest as in the United States at the same spending. The gold that settles is drawn as there, too.";
    }
}
