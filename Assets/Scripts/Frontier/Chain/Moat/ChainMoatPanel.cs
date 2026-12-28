using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// What stands at the edge of the screen while a moat is seen from near: at the top what a ring is (<see cref="ChainWords.Before"/>)
    /// and the way back; beside those who try what trying has cost so far, and where that is known from; at the foot the two next to it in
    /// the stream, who buys from it and what it needs, so that one moat can be held against another without going back.
    /// </summary>
    public sealed class ChainMoatPanel : GraphModule
    {
        public override int Order => 78;

        const int SortingOrder = 42;

        /// <summary>How far from the middle the two at the foot begin.</summary>
        const float Aside = 150;

        /// <summary>How far up the screen the words at its foot reach where it is held upright, 0 to 1: there the stems are dark.</summary>
        internal static float Reaches { get; private set; } = 0.30f;

        const string Rule = "Each ring is a year that a rival with enough money would need.", Open = "Without a moat many others can stand just as high.";

        GraphRoot root;
        Canvas canvas;
        UiFade fade;
        TextMeshProUGUI tried, source;
        Image ring;
        FrontierWord back, how, over, under;
        ChainNet.Node of, buyer, seller;
        string says;
        bool open, upright;
        Vector2 size, line, beside;
        float room;

        public override void Init(GraphRoot graphRoot) => root = graphRoot;

        public override void OnLoaded(GraphRoot graphRoot)
        {
            root = graphRoot;
            if (canvas == null) Build();
            ChainWords.Before.Insert(0, () => ChainScene.Now == Scene.Moat ? says : null);
            of = null;
        }

        void Build()
        {
            canvas = UiFactory.CreateCanvas("Moat", SortingOrder, transform);
            RectTransform all = UiFactory.Rect(canvas.transform, "All").Fill();
            tried = FrontierUi.Bare(HudKit.Line(all, "What trying cost", "", 16, FrontierUi.Plain));
            tried.textWrappingMode = TextWrappingModes.Normal;
            tried.lineSpacing = 4;
            source = FrontierUi.Bare(HudKit.Line(all, "Source", "", 14, FrontierUi.Quiet));
            source.textWrappingMode = TextWrappingModes.Normal;
            back = new FrontierWord(all, "Back", "", 14, FrontierUi.Quiet, () => ChainScene.End(Scene.Moat));
            how = new FrontierWord(all, "How that is known", "i", 14, FrontierUi.Quiet, () =>
            {
                open = !open;
                Lay();
            });
            over = new FrontierWord(all, "Who buys from it", "", 15, FrontierUi.Plain, () => ChainMoat.Open(buyer));
            under = new FrontierWord(all, "What it needs", "", 15, FrontierUi.Plain, () => ChainMoat.Open(seller));
            ring = FrontierUi.Picture(how.Rect, "Ring", FrontierMark.Ring, FrontierUi.Quiet, 22);
            ring.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22, 22));
            back.Reach = over.Reach = under.Reach = 6;
            LabelSystem.KeepClear(back.Rect);
            how.Reach = 10;
            // last: a word can only be measured once it has been there
            fade = new UiFade(all.gameObject, 0, 5, true);
        }

        /// <summary>The one next to it in the stream whose moat is known: who pays it most, or whom it can do without least; a firm before a trade, a trade before goods and people.</summary>
        static ChainNet.Node Next(ChainNet.Node n, bool buys)
        {
            ChainNet net = ChainState.Net;
            ChainNet.Node best = null;
            float most = 0;
            foreach (ChainNet.Link l in net.Links)
            {
                if (l.Moment != net.Now || (buys ? l.From : l.To) != n) continue;
                ChainNet.Node o = buys ? l.To : l.From;
                if (!ChainMoat.Known(o)) continue;
                float w = (buys ? 0.05f + l.ofSeller + ChainForm.Now.Thick(l) : 0.05f + l.need * (0.4f + l.Gate)) * (o.kind == "company" ? 4 : o.kind == "industry" ? 1 : 0.6f);
                if (w <= most) continue;
                most = w;
                best = o;
            }

            return best;
        }

        /// <summary>Its name and its years: beside each other, on a screen held upright under each other.</summary>
        static string Short(ChainNet.Node n, bool buys)
        {
            if (n == null) return "";
            ChainField.Moat m = ChainField.Now.Of(n);
            // the first word of a long name says too little here
            string name = n.Said.Length < 25 ? n.Said : n.Brief, years = $"<color=#9AA0AE>{(m.Any ? ChainMoatWords.Years(m) : m.Name)}</color>";
            if (!ScreenLayout.IsPortrait) return buys ? $"\u2039 {name} {years}" : $"{name} {years} \u203A";
            return buys ? $"\u2039 {name}\n<space=0.6em>{years}" : $"{name} \u203A\n{years}<space=0.6em>";
        }

        /// <summary>What one sees. An empty line under it keeps the interface's path away: here one step back is the thing itself.</summary>
        static string Says(ChainNet.Node n) => $"{(ChainField.Now.Of(n).Any ? Rule : Open)}\n<size={(ScreenLayout.IsPortrait ? 24 : 58)}><alpha=#00>.";

        void Write(ChainNet.Node n)
        {
            of = n;
            open = false;
            ChainField.Moat m = ChainField.Now.Of(n);
            says = Says(n);
            tried.text = string.IsNullOrEmpty(m.tried) ? "" : m.tried + ".";
            source.text = (m.Any ? "The years are judged from who tried and what became of it, not measured. The market does not price it so. " : "") + (string.IsNullOrEmpty(m.source) ? "" : "Source: " + m.source + ".");
            // a short name whole: "Doctors and nurses" are not "Doctors"
            back.Text.text = "\u2039 Back to " + (n.Said.Length < 25 ? n.Said : n.Brief);
            buyer = Next(n, true);
            seller = Next(n, false);
        }

        void Lay()
        {
            upright = ScreenLayout.IsPortrait;
            Vector2 all = size = ((RectTransform)canvas.transform).rect.size;
            HudKit.SafeInsets(canvas.scaleFactor, out float safeFoot, out float safeTop);
            says = Says(of);
            over.Show(buyer != null);
            under.Show(seller != null);
            over.Text.text = Short(buyer, true);
            under.Text.text = Short(seller, false);
            over.Text.alignment = TextAlignmentOptions.Left;
            under.Text.alignment = TextAlignmentOptions.Right;
            source.gameObject.SetActive(open);
            how.Rest = ring.color = open ? FrontierUi.Bright : FrontierUi.Quiet;
            tried.fontSize = upright ? 14 : 17;
            if (upright)
            {
                // over the key to the plates: what trying cost, and under it the two next to it
                float left = HudKit.PortraitMargin, wide = all.x - 2 * left, foot = all.y - 224 - safeFoot, text = foot - 34;
                line = FrontierUi.Balanced(tried, wide - 34);
                HudKit.PlaceTopLeft(tried.rectTransform, left, text - line.y, line);
                Reaches = 1 - (text - line.y - 4) / all.y;
                how.Place(left + line.x + 12, text - 0.5f * line.y);
                Vector2 s = FrontierUi.Balanced(source, wide);
                HudKit.PlaceTopLeft(source.rectTransform, left, text - 12 - line.y - s.y, s);
                HudKit.PlaceTopLeft(over.Rect, left, foot - 21, new Vector2(over.Fit() + 12, 42));
                float w = under.Fit() + 12;
                HudKit.PlaceTopLeft(under.Rect, all.x - left - w, foot - 21, new Vector2(w, 42));
                back.Place(left, 176 + safeTop);
            }
            else
            {
                // to both sides of the stem
                float foot = all.y - 150 - safeFoot, axis = 0.505f * all.x;
                line = FrontierUi.Balanced(tried, room = 300);
                over.Fit();
                HudKit.PlaceTopLeft(over.Rect, axis - Aside - over.Rect.sizeDelta.x, foot - 13, over.Rect.sizeDelta);
                under.Place(axis + Aside, foot);
                back.Place(HudKit.Margin, 130 + safeTop);
                beside = Vector2.zero;
            }
        }

        /// <summary>On a wide screen the line of what trying cost stands beside those who try, at the left of the outermost of them.</summary>
        void Beside(ChainMoatStage stage)
        {
            Camera cam = root.Rig.Cam;
            float k = Mathf.Max(1e-4f, canvas.scaleFactor), x = float.PositiveInfinity, y = 0;
            for (int i = 0; i < stage.Rivals.Count; i++)
            {
                Vector3 p = cam.WorldToScreenPoint(ChainRoot.ToWorld(stage.Rivals[i].Rest));
                if (p.z <= 0 || p.x >= x) continue;
                x = p.x;
                y = p.y;
            }

            if (float.IsPositiveInfinity(x))
            {
                Vector3 p = cam.WorldToScreenPoint(ChainRoot.ToWorld(stage.Centre - Vector3.right * MoatRings.Outer(stage.Ring)));
                x = p.x - 200 * k;
                // under the word that nobody tries, which stands level with the middle
                y = p.y - (36 + 0.5f * line.y) * k;
            }

            float free = x / k - (stage.Named > 0 ? 78 : 44) - HudKit.Margin, broad = free < 190 ? 250 : Mathf.Min(free, 300);
            if (Mathf.Abs(broad - room) > 6)
            {
                room = broad;
                line = FrontierUi.Balanced(tried, room);
            }

            Vector2 at = new Vector2(Mathf.Clamp(x / k - (stage.Named > 0 ? 78 : 44) - line.x, HudKit.Margin, 0.5f * size.x), Mathf.Clamp(size.y - y / k - 0.5f * line.y, 200, size.y - 330));
            // where the window is so narrow that the rings and those outside them leave no room, it stands at the top, under the way back
            if (free < 190) at = new Vector2(HudKit.Margin, 172);
            if ((at - beside).sqrMagnitude < 0.25f) return;
            beside = at;
            HudKit.PlaceTopLeft(tried.rectTransform, at.x, at.y, line);
            how.Place(at.x + 9, at.y + line.y + 21);
            HudKit.PlaceTopLeft(source.rectTransform, at.x, at.y + line.y + 38, FrontierUi.Balanced(source, 300));
        }

        void Update()
        {
            if (canvas == null || root == null || !root.IsLoaded) return;
            ChainMoatStage stage = ChainMoatStage.Now;
            ChainNet.Node n = ChainScene.Now == Scene.Moat ? ChainState.Picked : null;
            if (n != null && n != of && ChainMoat.Known(n) && fade.Alpha < 0.05f)
            {
                Write(n);
                Lay();
            }

            bool on = stage != null && n != null && n == of && stage.Node == n && stage.Open > 0.6f && FrontierHud.Shown;
            fade.Show(on);
            fade.Tick(GraphTime.Delta);
            if (!on) return;
            if (upright != ScreenLayout.IsPortrait || (((RectTransform)canvas.transform).rect.size - size).sqrMagnitude > 1) Lay();
            if (!upright) Beside(stage);
            float dt = GraphTime.Delta;
            back.Tick(dt);
            how.Tick(dt);
            over.Tick(dt);
            under.Tick(dt);
        }
    }
}
