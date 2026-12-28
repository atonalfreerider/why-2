using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// The way from the Tree to one pair of hands: while a crown is picked it is written under what is said of it who works there.
    /// Whoever is clicked on is found in the river of money, and the crown is behind them.
    /// </summary>
    public sealed class PersonDoor : GraphModule
    {
        /// <summary>After the words about a picked crown (77), under which it stands.</summary>
        public override int Order => 78;

        /// <summary>Beside those words.</summary>
        const int SortingOrder = 41;

        /// <summary>The most names in the line, how far it stands under the words, and how high a line is.</summary>
        const int Most = 3;

        const float Under = 22, UnderUpright = 12, High = 24;

        GraphRoot root;
        Canvas canvas;
        RectTransform line;
        UiFade fade;
        TextMeshProUGUI head;
        readonly List<FrontierWord> names = new List<FrontierWord>();
        ChainNet.Node of;
        Vector3 laid;
        bool loaded;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("Who works there", SortingOrder, transform);
            line = UiFactory.Rect(canvas.transform, "Who works there");
            head = FrontierUi.Bare(HudKit.Line(line, "Head", "Who works there", FrontierUi.Small, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Left));
            fade = new UiFade(line.gameObject, 0, 4, true);
            LabelSystem.KeepClear(line);
        }

        public override void OnLoaded(GraphRoot graphRoot) => loaded = PersonRoot.Stage != null;

        void Update()
        {
            if (!loaded) return;
            bool on = FrontierHud.Shown && FrontierMode.Now == Mode.Why && PersonState.Self == null && !FrontierState.Placing && !root.TourActive && ChainState.Net.Today && ChainState.Shock == null && ChainScene.Now == Scene.None;
            ChainNet.Node now = on ? ChainState.Main : null;
            if (now != null && now != of)
            {
                // letters can only be measured while they are switched on
                fade.Show(true);
                Name(now);
            }

            bool shown = now != null && names.Count > 0 && ChainReasons.Foot > 0;
            fade.Show(shown);
            Foot = shown ? Line(now) + 13 : 0;
            Right = shown ? line.anchoredPosition.x + line.sizeDelta.x : 0;
            fade.Tick(GraphTime.Delta);
            if (fade.Alpha <= 0) return;
            Lay();
            foreach (FrontierWord w in names) w.Tick(GraphTime.Delta);
        }

        /// <summary>How far from the top of the canvas this line reaches, under the card of the thing; 0: it is not shown.</summary>
        internal static float Foot { get; private set; }

        /// <summary>How far from the left of the canvas it reaches; 0: it is not shown.</summary>
        internal static float Right { get; private set; }

        static float Line(ChainNet.Node node) => ChainReasons.Foot + (PersonRoot.Upright ? UnderUpright : Under) + High * Between(node);

        /// <summary>How far under the words of its card this line will reach, before it is written; 0: nobody is known to work there.</summary>
        internal static float Lines(ChainNet.Node node)
        {
            if (PersonState.Net == null || !ChainState.Net.Today) return 0;
            foreach (PersonNet.Work w in PersonState.Net.Works)
            {
                if (w.Person && w.at == node.id) return Line(node) - ChainReasons.Foot + 13;
            }

            return 0;
        }

        /// <summary>Those who work at this crown, the best known first.</summary>
        void Name(ChainNet.Node node)
        {
            of = node;
            laid = default;
            foreach (FrontierWord w in names)
            {
                w.Act = null; // the pointer may be over it
                Destroy(w.Rect.gameObject);
            }

            names.Clear();
            List<PersonNet.Work> here = new List<PersonNet.Work>();
            foreach (PersonNet.Work w in PersonState.Net.Works)
            {
                if (w.Person && w.at == node.id) here.Add(w);
            }

            here.Sort((a, b) => PersonChooser.Rank(a.id).CompareTo(PersonChooser.Rank(b.id)));
            for (int i = 0; i < here.Count && i < Most; i++)
            {
                PersonNet.Work w = here[i];
                names.Add(new FrontierWord(line, w.id, PersonWords.Someone(w) + " \u203A", FrontierUi.Small, FrontierUi.Plain, () => FrontierState.Picked = PersonRoot.PickOf(w)) { Reach = 4 });
            }
        }

        /// <summary>How many lines of others stand between the words and this one: what pushes the crown up now, and what pushes it down.</summary>
        static int Between(ChainNet.Node node)
        {
            bool up = false, down = false;
            foreach (ChainField.Push p in ChainField.Now.UnderWay)
            {
                up |= Array.IndexOf(p.Up, node) >= 0;
                down |= Array.IndexOf(p.Down, node) >= 0;
            }

            return (up ? 1 : 0) + (down ? 1 : 0);
        }

        void Lay()
        {
            bool tall = PersonRoot.Upright;
            Vector2 size = ((RectTransform)canvas.transform).rect.size;
            Vector3 now = new Vector3(size.x, size.y, ChainReasons.Foot);
            if (now == laid) return;
            laid = now;
            // on a tall screen the crown stands right of the line, and it has room for fewer
            head.text = tall ? "At work" : "Who works there";
            float m = tall ? HudKit.PortraitMargin : HudKit.Margin, y = Line(of), x = HudKit.Measure(head, head.text).x;
            HudKit.PlaceTopLeft(head.rectTransform, 0, 0, new Vector2(x + 4, 26));
            x += 12;
            foreach (FrontierWord w in names)
            {
                w.Show(true);
                float end = w.Place(x, 13);
                if (end > size.x - 2 * m) w.Show(false);
                else x = end + 16;
            }

            HudKit.PlaceTopLeft(line, m, y - 13, new Vector2(x, 26));
        }
    }
}
