using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// The way from the Tree to one pair of hands: while a crown is picked it is written under what is said of it who works there, and in a
    /// crown one has come near to stands the first of them. Whoever is clicked on is found in the river of money, and the crown is behind them.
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

        /// <summary>The words in the crown one has come near to; the crowns somebody works at, the best known of them for each; whom the words name now.</summary>
        readonly LabelSpec here = new LabelSpec { Text = "Who works here", Fixed = true, Hidden = true, OnTop = true, Candidates = false, SizePx = 16, Priority = 70, Align = TextAlignmentOptions.Center, Color = Color.white, Plate = new Color(0.02f, 0.025f, 0.04f, 0.88f) };

        readonly List<(int crown, PersonNet.Work who)> worked = new List<(int, PersonNet.Work)>();
        PersonNet.Work named;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("Who works there", SortingOrder, transform);
            line = UiFactory.Rect(canvas.transform, "Who works there");
            head = FrontierUi.Bare(HudKit.Line(line, "Head", "Who works there", FrontierUi.Small, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Left));
            fade = new UiFade(line.gameObject, 0, 4, true);
            LabelSystem.KeepClear(line);
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            loaded = PersonRoot.Stage != null;
            if (!loaded) return;
            worked.Clear();
            List<PersonNet.Work> all = new List<PersonNet.Work>(PersonState.Net.Works);
            all.Sort((a, b) => PersonChooser.Rank(a.id).CompareTo(PersonChooser.Rank(b.id)));
            foreach (PersonNet.Work w in all)
            {
                ChainNet.Node node = w.Person ? ChainState.Net.Of(w.at) : null;
                if (node != null && !worked.Exists(x => x.crown == node.Index)) worked.Add((node.Index, w));
            }

            here.OnClick = () => FrontierState.Picked = PersonRoot.PickOf(named);
            root.Labels.Replace(this, new[] { here });
        }

        /// <summary>From the nearness at which a crown fills a third of the picture it says who works there.</summary>
        void Near(bool on)
        {
            int best = -1;
            Vector3 stands = default;
            if (on && ChainGpu.Now != null)
            {
                Camera cam = root.Rig.Cam;
                float w = cam.pixelWidth, h = cam.pixelHeight, most = Mathf.Min(w, h) / 6;
                for (int i = 0; i < worked.Count; i++)
                {
                    int at = worked[i].crown;
                    Vector3 p = cam.WorldToScreenPoint(ChainRoot.ToWorld(ChainGpu.Now.At[at]));
                    if (p.z <= 0) continue;
                    float reach = ChainGpu.Now.Reach[at] * ChainRoot.PixelsAtOne / p.z;
                    if (reach <= most) continue;
                    // the words stand at its middle, or, when that is out of the picture, on whatever of it is still in it
                    Vector3 q = new Vector3(Mathf.Clamp(p.x, 0.25f * w, 0.75f * w), Mathf.Clamp(p.y, 0.3f * h, 0.7f * h), p.z);
                    if (((Vector2)(q - p)).sqrMagnitude > 0.81f * reach * reach) continue;
                    (best, most, stands) = (i, reach, q);
                }
            }

            bool changed = here.Hidden != best < 0;
            here.Hidden = best < 0;
            if (best >= 0)
            {
                Vector3 world = root.Rig.Cam.ScreenToWorldPoint(stands);
                changed |= here.Data != world;
                here.Data = world;
                if (named != worked[best].who)
                {
                    named = worked[best].who;
                    root.Labels.SetText(here, $"Who works here: {PersonWords.Someone(named)} \u203A");
                }
            }

            if (changed) root.Labels.MarkDirty();
        }

        void Update()
        {
            if (!loaded) return;
            bool on = FrontierHud.Shown && FrontierMode.Now == Mode.Why && PersonState.Self == null && !FrontierState.Placing && !root.TourActive && ChainState.Net.Today && ChainState.Shock == null && ChainScene.Now == Scene.None;
            // once a crown is open its own line says who works there
            Near(on && ChainState.Main == null);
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

        /// <summary>How far from the top of the canvas this line reaches, under the card of the thing; 0: it is not shown. What is written below begins under it.</summary>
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
