using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.UI;

namespace Why.CauseGraph
{
    /// <summary>
    /// The row at the foot of the graph: a word for each group that can be opened, each with a small stone before it and a number of the bodies
    /// that come. With "By name" open, the three years over it and a line that says what one sees; with "Streams" open, a line that says what is gold.
    /// </summary>
    internal sealed class CgScreenFoot
    {
        const float RowHigh = 30f, Mark = 13f, Apart = 26f, PortraitApart = 16f;

        sealed class Group
        {
            public int Index;
            public RectTransform Rect;
            public CgScreenStone Stone;
            public FrontierWord Word;
            public TextMeshProUGUI Many;
            public Image Under;
            public float Width;
        }

        public readonly RectTransform Rect;
        public readonly UiFade Fade;
        readonly List<Group> groups = new List<Group>();
        readonly RectTransform years;
        readonly FrontierWord[] year = new FrontierWord[3];
        readonly TextMeshProUGUI says, gold;
        /// <summary>On an upright screen the line that brings the list of proposals.</summary>
        readonly FrontierWord list;
        static readonly string[] YearWords = { "Now", "2027", "2029" };

        public CgScreenFoot(Transform parent, CgBook book)
        {
            Rect = HudSoft.Plate(parent, "Groups");
            for (int g = 0; g < book.groups.Length; g++)
            {
                CgGroup of = book.groups[g];
                var one = new Group { Index = g, Rect = UiFactory.Rect(Rect, of.id) };
                int index = g;
                one.Stone = CgScreenStone.Make(one.Rect, "Stone", true);
                one.Stone.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(0, -RowHigh * 0.5f), new Vector2(Mark, Mark));
                one.Word = new FrontierWord(one.Rect, "Word", of.name, 16, CgPage.Quiet, () => CgState.Ask(index, !CgState.Asked[index])) { Reach = 8 };
                float x = one.Word.Place(Mark + 7, RowHigh * 0.5f);
                one.Many = HudKit.Line(one.Rect, "Many", of.many.ToString(), 14, CgPage.Quiet);
                Vector2 n = HudKit.FitText(one.Many);
                HudKit.PlaceTopLeft(one.Many.rectTransform, x + 6, (RowHigh - n.y) * 0.5f + 0.5f, n);
                one.Width = Mathf.Ceil(x + 6 + n.x);
                one.Under = UiFactory.Panel(one.Rect, "Under", new Color(1, 1, 1, 0.85f), false);
                HudKit.PlaceTopLeft(one.Under.rectTransform, Mark + 7, RowHigh - 4, new Vector2(Mathf.Ceil(x - Mark - 7), 2));
                groups.Add(one);
            }

            years = UiFactory.Rect(Rect, "Years");
            for (int i = 0; i < 3; i++)
            {
                int at = i;
                year[i] = new FrontierWord(years, "Year", YearWords[i], 16, CgPage.Quiet, () => CgState.At(at)) { Reach = 8 };
            }

            says = HudKit.Line(Rect, "Says", "Left: shrinking. Right: growing. Gold: the largest.", 14, CgPage.Plain, FontStyles.Normal, TextAlignmentOptions.Center);
            gold = HudKit.Line(Rect, "Gold", "Gold rock: few can supply it. Gold stream: small sellers are paid there today.", 14, CgPage.Plain, FontStyles.Normal, TextAlignmentOptions.Center);
            int many = CgScreenList.Count(book);
            if (many > 0) list = new FrontierWord(Rect, "List", CgScreenList.Line(many), 16, Color.white, () => CgState.ShowList(true)) { Reach = 8 };
            LabelSystem.KeepClear(Rect);
            Fade = new UiFade(Rect.gameObject, 0, 4f, true);
        }

        /// <summary>Lays the row out as wide as <paramref name="room"/> allows; returns its size.</summary>
        public Vector2 Lay(float room, bool portrait)
        {
            float apart = portrait ? PortraitApart : Apart;
            var rows = new List<List<Group>>();
            float x = 0;
            foreach (Group g in groups)
            {
                if (rows.Count == 0 || x + apart + g.Width > room) { rows.Add(new List<Group>()); x = g.Width; }
                else x += apart + g.Width;
                rows[rows.Count - 1].Add(g);
            }

            float wide = 0;
            var widths = new float[rows.Count];
            for (int r = 0; r < rows.Count; r++)
            {
                foreach (Group g in rows[r]) widths[r] += g.Width;
                widths[r] += apart * (rows[r].Count - 1);
                wide = Mathf.Max(wide, widths[r]);
            }

            bool named = Asked("names"), streams = Asked("streams");
            years.gameObject.SetActive(named);
            says.gameObject.SetActive(named);
            gold.gameObject.SetActive(streams);
            float y = 0;
            if (named)
            {
                float sum = 0;
                foreach (FrontierWord w in year) sum += w.Fit();
                sum += 30 * 2;
                Vector2 s = HudKit.FitText(says);
                wide = Mathf.Max(wide, Mathf.Max(s.x, sum));
                float at = 0.5f * (wide - sum);
                HudKit.PlaceTopLeft(years, 0, y, new Vector2(wide, RowHigh));
                foreach (FrontierWord w in year) at = w.Place(at, RowHigh * 0.5f) + 30;
                y += RowHigh;
                HudKit.PlaceTopLeft(says.rectTransform, 0.5f * (wide - s.x), y, s);
                y += s.y + 8;
            }

            if (streams)
            {
                // (on a narrow screen the two sentences stand under one another)
                gold.textWrappingMode = TextWrappingModes.NoWrap;
                Vector2 s = HudKit.FitText(gold);
                if (s.x > room)
                {
                    gold.textWrappingMode = TextWrappingModes.Normal;
                    s = HudKit.FitText(gold, room);
                }

                wide = Mathf.Max(wide, s.x);
                HudKit.PlaceTopLeft(gold.rectTransform, 0.5f * (wide - s.x), y, s);
                y += s.y + 8;
            }

            if (list != null)
            {
                bool offered = streams && portrait;
                list.Text.gameObject.SetActive(offered);
                if (offered)
                {
                    float broad = list.Fit();
                    wide = Mathf.Max(wide, broad);
                    list.Place(0.5f * (wide - broad), y + RowHigh * 0.5f);
                    y += RowHigh;
                }
            }

            for (int r = 0; r < rows.Count; r++)
            {
                float at = Mathf.Round(0.5f * (wide - widths[r]));
                foreach (Group g in rows[r])
                {
                    HudKit.PlaceTopLeft(g.Rect, at, y, new Vector2(g.Width, RowHigh));
                    at += g.Width + apart;
                }

                y += RowHigh;
            }

            var size = new Vector2(Mathf.Ceil(wide), y);
            Rect.sizeDelta = size;
            return size;
        }

        /// <summary>Whether a group is open.</summary>
        public static bool Asked(string group)
        {
            CgBook b = CgBook.Current;
            int g = b?.GroupOf(group) ?? -1;
            return g >= 0 && CgState.Asked[g];
        }

        /// <summary>What is open and which year: said anew after a change.</summary>
        public void Show()
        {
            foreach (Group g in groups)
            {
                bool open = CgState.Asked[g.Index];
                g.Word.Rest = open ? Color.white : CgPage.Quiet;
                g.Stone.Hollow = !open;
                g.Under.enabled = open;
            }

            for (int i = 0; i < 3; i++)
            {
                year[i].Rest = CgState.When == i ? Color.white : CgPage.Quiet;
                year[i].Text.fontStyle = CgState.When == i ? FontStyles.Bold | FontStyles.Underline : FontStyles.Normal;
            }
        }

        public void Tick(float dt)
        {
            Fade.Tick(dt);
            if (Fade.Alpha <= 0) return;
            foreach (Group g in groups) g.Word.Tick(dt);
            list?.Tick(dt);
            if (years.gameObject.activeSelf) foreach (FrontierWord w in year) w.Tick(dt);
        }
    }
}
