using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.Frontier;

namespace Why.UI
{
    /// <summary>
    /// What stands beside the ring one points at, or that a finger has touched: whose neck it is, and under that who holds it. On dark
    /// ground of its own, like all that is said at the pointer, close to the ring, on no name and on as few leaves as can be: nothing
    /// steps back for it.
    /// </summary>
    public sealed class ChainHandWords : GraphModule
    {
        /// <summary>Under the interface: its cards and its search lie over this.</summary>
        const int SortingOrder = 41;

        const float Size = 15, NameSize = 16;

        /// <summary>How wide a line may be, and on a screen held upright, where it would not find room beside the ring.</summary>
        const float Wide = 300, WideUpright = 150;

        public override int Order => 78;

        GraphRoot root;
        Canvas canvas;
        RectTransform holder;
        TextMeshProUGUI words;
        UiFade fade;
        ChainNet.Node told;
        Vector2 size, off;
        int layout;
        readonly List<(ChainNet.Node of, Vector3 at, float half)> rings = new List<(ChainNet.Node, Vector3, float)>();
        readonly List<(LabelSpec spec, Rect letters, float em)> names = new List<(LabelSpec, Rect, float)>();

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("Who holds it", SortingOrder, transform);
            holder = UiFactory.Rect(canvas.transform, "Words");
            FrontierUi.Patch(holder).rectTransform.Fill(-28, -16, -28, -16);
            words = FrontierUi.Bare(HudKit.Line(holder, "Words", "", Size, FrontierUi.Plain));
            words.textWrappingMode = TextWrappingModes.Normal;
            words.rectTransform.Fill();
            fade = new UiFade(holder.gameObject, 0, 9, false);
        }

        void LateUpdate()
        {
            ChainNet.Node now = FrontierHud.Shown && FrontierMode.Now == Mode.Why && ChainClampsLayer.Now != null ? ChainClampsLayer.Now.Told : null;
            fade.Show(now != null);
            fade.Tick(GraphTime.Delta);
            if (now == null && fade.Alpha <= 0)
            {
                told = null;
                return;
            }

            rings.Clear();
            ChainClampsLayer.Now.Rings(rings);
            int at = rings.FindIndex(r => r.of == (now ?? told));
            if (at < 0) return;
            if (now != null && (now != told || layout != ScreenLayout.Version))
            {
                told = now;
                layout = ScreenLayout.Version;
                Say(at);
            }

            Vector2 place = (Vector2)root.Rig.Cam.WorldToScreenPoint(ChainRoot.ToWorld(rings[at].at)) / canvas.scaleFactor + off;
            holder.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(Mathf.Round(place.x), Mathf.Round(place.y)), size);
        }

        /// <summary>The words, and the place for them, seen from where the camera is now.</summary>
        void Say(int own)
        {
            bool upright = ScreenLayout.IsPortrait;
            words.text = $"<size={NameSize}><color=#{UiFactory.Hex(FrontierUi.Bright)}>{ChainWords.Label(told)}</color></size>\n{ChainHands.Now.Said(told.Index)}";
            size = FrontierUi.Balanced(words, upright ? WideUpright : Wide);
            ChainNet net = ChainState.Net;
            ChainForm form = ChainForm.Now;
            ChainSpots places = new ChainSpots(net, root.Rig.Pose, ChainRoot.Free);
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (n.Here && ChainTreeLaw.Leaves(n) > 0) places.Thing(n, form.Of(n), 18);
            }

            float scale = Mathf.Max(0.1f, ScreenLayout.LabelScale);
            names.Clear();
            root.Labels.Shown(names);
            foreach ((LabelSpec _, Rect r, float _) in names) places.Keep((r.center - 0.5f * new Vector2(ScreenLayout.Width, ScreenLayout.Height)) / scale, 0.5f * r.size / scale + new Vector2(9, 5));
            foreach ((ChainNet.Node of, Vector3 at, float half) in rings) places.Mark(net.Nodes.Count + of.Index, places.On(at), half * new Vector2(1.15f, 1));
            // under a finger, or under the hand of the pointer, one reads nothing
            Vector2 middle = places.On(rings[own].at), ring = rings[own].half * new Vector2(1.15f, 1), letters = 0.5f * canvas.scaleFactor / scale * size;
            if (upright) places.Keep(middle, new Vector2(24, 24));
            else places.Keep(middle + new Vector2(10, -12), new Vector2(12, 14));
            ChainSpots.Spot spot = places.For(middle, ring, letters, false, net.Nodes.Count + told.Index)[0];
            off = spot.From(ring, letters);
            // they begin, or end, at the ring
            words.alignment = off.x > letters.x ? TextAlignmentOptions.Left : off.x < -letters.x ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
            off *= scale / canvas.scaleFactor;
        }
    }
}
