using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>One line of a card: a label, a value, and a bar when the value is a share.</summary>
    public sealed class CardRow
    {
        public string Label, Value;

        /// <summary>0..1 draws a bar of that length; NaN none.</summary>
        public float Share = float.NaN;

        /// <summary>So much of the bar is drawn solid, the rest as loose grain: what could have come otherwise.</summary>
        public float Solid = 1;

        public Color Color = FrontierLaw.People;
    }

    /// <summary>A drawn part of a card, under its words: whoever writes a card may bring one (the coming years of a firm and of a state).</summary>
    public interface ICardPart
    {
        /// <summary>How wide the card wants to be on a wide screen (canvas units); 0: as any card.</summary>
        float Wide { get; }

        /// <summary>Lays itself out in the card, its left top at (left, y), so wide; returns its height. Called whenever the card is.</summary>
        float Build(RectTransform card, float left, float y, float width);

        /// <summary>The card no longer holds it.</summary>
        void Hide();

        /// <summary>A frame while the card stands.</summary>
        void Tick(float dt);
    }

    /// <summary>What the panel says about a picked thing: a title, one plain sentence, a few rows, and what can be done.</summary>
    public sealed class Card
    {
        public string Title, Subtitle;

        /// <summary>One or two short sentences.</summary>
        public string Text;

        public readonly List<CardRow> Rows = new List<CardRow>();

        /// <summary>Where the numbers come from, and which are assumed.</summary>
        public string Source;

        public readonly List<(string label, Action act)> Buttons = new List<(string, Action)>();

        public Color Accent = FrontierLaw.People;

        /// <summary>Every word of it is meant: on a wide screen nothing is cut and the source is not folded.</summary>
        public bool Whole;

        /// <summary>A drawing under the words, or null.</summary>
        public ICardPart Part;

        public Card Row(string label, string value, float share = float.NaN, Color? color = null, float solid = 1)
        {
            Rows.Add(new CardRow { Label = label, Value = value, Share = share, Color = color ?? FrontierLaw.People, Solid = solid });
            return this;
        }

        public Card Button(string label, Action act)
        {
            Buttons.Add((label, act));
            return this;
        }
    }

    /// <summary>
    /// Who writes the cards: each layer registers a writer for the kinds of things it makes. The panel asks again whenever
    /// the pick or the year changes, so a writer reads the year from <see cref="FrontierRoot.Year"/>.
    /// </summary>
    public static class FrontierCards
    {
        static readonly Dictionary<string, Func<Pick, Card>> writers = new Dictionary<string, Func<Pick, Card>>(StringComparer.Ordinal);

        /// <summary>The writer for a kind of thing.</summary>
        public static void Register(string kind, Func<Pick, Card> write) => writers[kind] = write;

        /// <summary>The writer for a kind of thing under one lens: a land's card tells of its state under Power, of its future under Future.</summary>
        public static void Register(string kind, Lens lens, Func<Pick, Card> write) => writers[kind + "|" + lens] = write;

        static Func<Pick, Card> why;

        /// <summary>Who writes the cards while the present is seen by its causes, whatever the kind.</summary>
        public static void RegisterWhy(Func<Pick, Card> write) => why = write;

        static Func<Pick, Card, Card> coming;

        /// <summary>Who has the last word on a card of the present: it may put another in its place or add to it (null: nobody wrote one).</summary>
        public static void RegisterComing(Func<Pick, Card, Card> write) => coming = write;

        /// <summary>Raised by a writer whose card has turned to its other side: the panel asks again.</summary>
        public static int Asks { get; private set; }

        public static void AskAgain() => Asks++;

        /// <summary>The card of a pick under the mode and the lens in use, or null when nobody writes one.</summary>
        public static Card For(Pick pick)
        {
            if (pick == null) return null;
            if (FrontierMode.Now == Mode.Why && why?.Invoke(pick) is Card cause) return cause;
            string kind = pick.Kind ?? "";
            Card card = writers.TryGetValue(kind + "|" + FrontierState.Lens, out Func<Pick, Card> own) ? own(pick) : null;
            card ??= writers.TryGetValue(kind, out Func<Pick, Card> write) ? write(pick) : null;
            return coming != null ? coming(pick, card) : card;
        }

        internal static void Reset()
        {
            writers.Clear();
            why = null;
            coming = null;
        }
    }
}
