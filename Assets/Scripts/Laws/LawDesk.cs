using System;
using UnityEngine;

namespace Why.Laws
{
    /// <summary>
    /// The book of laws as the app has it open: which law's card is shown, which law the pointer is on. Whoever shows something of a law (the
    /// roots, a formula on the clock, the column of what rules here, the search) asks here and is told here, and knows nothing of the others. Main thread.
    /// </summary>
    public static class LawDesk
    {
        /// <summary>The book; null until it is read, and where its file is missing.</summary>
        public static LawBook Book { get; internal set; }

        /// <summary>What was forecast on 27 December 2026 and locked; null where its file is missing.</summary>
        public static TodayBook Today { get; internal set; }

        /// <summary>The law whose card is open, or null.</summary>
        public static Law Shown { get; private set; }

        /// <summary>The law under the pointer, wherever it is shown, or null.</summary>
        public static Law Pointed { get; private set; }

        /// <summary>Raised when the card's law changed, and when the pointer's did.</summary>
        public static event Action<Law> ShownChanged, PointedChanged;

        /// <summary>Set by whoever can fly to the place where a law began to rule: whether it can, and the flight ("Go there" on the card).</summary>
        public static Func<Law, bool> CanGo;

        public static Action<Law> Go;

        /// <summary>Set by the old clocks: opens one of them by its id. They have to be what is shown, or about to be.</summary>
        public static Action<string> OpenClock;

        /// <summary>Opens a law's card; null closes it.</summary>
        public static void Show(Law law)
        {
            if (Shown == law) return;
            Shown = law;
            ShownChanged?.Invoke(law);
        }

        public static void Point(Law law)
        {
            if (Pointed == law) return;
            Pointed = law;
            PointedChanged?.Invoke(law);
        }

        /// <summary>Lets go of a law only if the pointer was still on it (another may have taken it in the same frame).</summary>
        public static void Unpoint(Law law)
        {
            if (Pointed == law) Point(null);
        }

        internal static void Clear()
        {
            Book = null;
            Today = null;
            Shown = Pointed = null;
            ShownChanged = PointedChanged = null;
            CanGo = null;
            Go = null;
            OpenClock = null;
            for (int i = 0; i < pictures.Length; i++) pictures[i] = null;
        }

        static readonly Texture2D[] pictures = new Texture2D[4];

        /// <summary>
        /// The picture a formula is on (Resources/Data/laws/formulas-n.png): one channel, the letters' shape in alpha, the colour is the
        /// shower's own. A RawImage takes it as it is (its uvRect is <see cref="LawFormula.Place"/>); a shader reads .a.
        /// </summary>
        public static Texture2D Picture(LawFormula formula)
        {
            if (formula == null || formula.picture < 0 || formula.picture >= pictures.Length) return null;
            if (pictures[formula.picture] == null) pictures[formula.picture] = Resources.Load<Texture2D>("Data/laws/formulas-" + formula.picture);
            return pictures[formula.picture];
        }
    }
}
