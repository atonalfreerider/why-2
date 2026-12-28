using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    /// <summary>
    /// What stands by the land under the Tree (<see cref="ChainLandLayer"/>): "at home in" and the land's name, which leads to "Where". It
    /// belongs to the picked crown: its place is found as soon as the camera knows where it goes, on no crown and off the card, and the
    /// names of the Tree keep clear of it (<see cref="Takes"/>). While a whole land stands still the names have the right of way. Where
    /// there is no place for it, it stays away.
    /// </summary>
    public sealed class ChainLandWords : GraphModule
    {
        /// <summary>Under the interface, with what else is said of the Tree.</summary>
        const int SortingOrder = 41;

        /// <summary>Seconds between two looks for a better place; how far from the land or the slab they stand, canvas units; how near to the edge, px.</summary>
        const float Every = 0.3f, Off = 12, Edge = 24;

        /// <summary>From this cost on a place is none; what it costs to lie on a crown that is lit, and on one in the dark.</summary>
        const float None = 10, OnLit = 4, OnDark = 0.4f;

        public override int Order => 79;

        static ChainLandWords only;

        GraphRoot root;
        Canvas canvas;
        RectTransform holder;
        TextMeshProUGUI words;
        UiFade fade;
        string said, called;

        /// <summary>The words for a land, made once: of which zone, standing still or not.</summary>
        (int zone, bool stopped) named = (-1, false);

        Vector2 size;
        int place = -1, layout, laid;
        float looks;
        bool over;
        readonly List<(LabelSpec spec, Rect letters, float em)> names = new List<(LabelSpec, Rect, float)>();

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            only = this;
            canvas = UiFactory.CreateCanvas("Where it is at home", SortingOrder, transform);
            holder = UiFactory.Rect(canvas.transform, "Words");
            FrontierUi.Patch(holder).rectTransform.Fill(-14, -8, -14, -8);
            Image hit = holder.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = true;
            Button button = holder.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                HudKit.ReleaseSelection();
                if (ChainLandLayer.Now != null) ChainLandLayer.Now.Go();
            });
            FrontierUi.Clickable(holder.gameObject, on => over = on);
            words = FrontierUi.Bare(HudKit.Line(holder, "Words", "", 18, FrontierUi.Bright));
            words.textWrappingMode = TextWrappingModes.NoWrap;
            words.raycastTarget = false;
            words.rectTransform.Fill();
            fade = new UiFade(holder.gameObject, 0, 6, true);
        }

        /// <summary>The room these words take under a picked firm, or will take when the camera has come to rest, px: no name of the Tree goes there.</summary>
        internal static bool Takes(bool then, out Rect room)
        {
            room = default;
            ChainLandLayer layer = ChainLandLayer.Now;
            if (only == null || layer == null || layer.Zone < 0 || layer.Stopped || !FrontierHud.Shown) return false;
            only.Find(layer);
            if (only.place < 0) return false;
            room = only.Room(layer, only.place, then ? only.root.Rig.Goal : (CameraPose?)null);
            return true;
        }

        void LateUpdate()
        {
            ChainLandLayer layer = ChainLandLayer.Now;
            float dt = GraphTime.Delta;
            looks -= dt;
            // they come when the camera has arrived, and go when the card is pushed up over them
            bool here = layer != null && layer.Zone >= 0 && FrontierHud.Shown && FrontierMode.Now == Mode.Why, shows = here && layer.There > 0.75f && !root.Rig.Flying;
            if (here) Find(layer);
            if (shows) shows = place >= 0 && !Beneath(Room(layer, place, null));
            fade.Show(shows);
            fade.Tick(dt);
            if (!here || place < 0)
            {
                if (!here && fade.Alpha <= 0) (said, place) = (null, -1);
                return;
            }

            if (fade.Alpha <= 0 && !shows) return;
            Vector2 at = Place(layer, place, null);
            holder.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(Mathf.Round(at.x), Mathf.Round(at.y)), size);
            Color c = over ? FrontierUi.Bright : Color.Lerp(FrontierUi.Plain, FrontierUi.Bright, 0.6f);
            if (words.color != c) words.color = c;
        }

        /// <summary>The words and their place, anew where the land, the screen or the slab is another; at rest now and then.</summary>
        void Find(ChainLandLayer layer)
        {
            if (called == null || !named.Equals((layer.Zone, layer.Stopped))) (named, called) = ((layer.Zone, layer.Stopped), Called(layer));
            if (called != said || layout != ScreenLayout.Version)
            {
                said = called;
                layout = ScreenLayout.Version;
                words.text = said;
                words.alignment = TextAlignmentOptions.Center;
                size = HudKit.Measure(words, said);
                holder.sizeDelta = size;
                place = -1;
                looks = 0;
            }

            if (laid != layer.Laid)
            {
                laid = layer.Laid;
                place = -1;
                looks = 0;
            }

            if (looks > 0) return;
            looks = Every;
            place = Best(layer, place);
        }

        static string Called(ChainLandLayer layer)
        {
            string name = ChainWords.Titled(ChainWords.Country(layer.Zone)) + " \u203A";
            return layer.Stopped ? "<size=18>" + name + "</size>" : "<size=15><color=#" + UiFactory.Hex(FrontierUi.Quiet) + ">at home in</color></size>\n<size=18>" + (name.StartsWith("The ") ? "the " + name.Substring(4) : name) + "</size>";
        }

        /// <summary>A place of the chain on the canvas, from the lower left corner; seen from a pose, or as the camera sees it now.</summary>
        Vector2 On(Vector3 chain, CameraPose? from)
        {
            float scale = Mathf.Max(1e-4f, canvas.scaleFactor);
            if (from is CameraPose pose) return (ChainRoot.OnScreen(chain, pose) * ScreenLayout.Height + 0.5f * new Vector2(ScreenLayout.Width, ScreenLayout.Height)) / scale;
            return (Vector2)root.Rig.Cam.WorldToScreenPoint(ChainRoot.ToWorld(chain)) / scale;
        }

        const int Places = 10;

        /// <summary>A place for the middle of the words: beyond the end of the slab that is nearer to the land, then beside the land itself, last at the other end.</summary>
        Vector2 Place(ChainLandLayer layer, int k, CameraPose? from)
        {
            (Vector3 land, Vector3 left, Vector3 right) = layer.Ends;
            Vector2 at = On(land, from), a = On(left, from), b = On(right, from);
            bool near = b.x - at.x < at.x - a.x;
            float half = (On(land + new Vector3(layer.LandHalf, 0, 0), from) - at).magnitude, wide = Off + 0.5f * size.x;
            float beyond = near ? b.x + wide : a.x - wide, other = near ? a.x - wide : b.x + wide, side = near ? 1 : -1;
            switch (k)
            {
                case 0: return new Vector2(beyond, at.y);
                case 1: return new Vector2(beyond, at.y + 0.5f * size.y);
                case 2: return new Vector2(beyond, at.y - 0.5f * size.y);
                case 3: return new Vector2(beyond, at.y + size.y);
                case 4: return new Vector2(beyond + side * 40, at.y);
                case 5: return new Vector2(at.x + side * (half + wide), at.y);
                case 6: return new Vector2(at.x - side * (half + wide), at.y);
                case 7: return new Vector2(other, at.y);
                case 8: return new Vector2(other, at.y + 0.5f * size.y);
                default: return new Vector2(other, at.y - 0.5f * size.y);
            }
        }

        static readonly float[] Costs = { 0, 0.1f, 0.15f, 0.6f, 0.7f, 1.2f, 1.6f, 2, 2.1f, 2.2f };

        /// <summary>The room of the words at a place, with a little air, px.</summary>
        Rect Room(ChainLandLayer layer, int k, CameraPose? from)
        {
            float scale = Mathf.Max(1e-4f, canvas.scaleFactor);
            Vector2 s = (size + new Vector2(12, 4)) * scale;
            return new Rect(Place(layer, k, from) * scale - 0.5f * s, s);
        }

        /// <summary>It reaches under the card or the rows at the foot.</summary>
        static bool Beneath(Rect r) => r.yMin < Mathf.Max((0.5f + ChainLandLayer.Floor(ChainLandLayer.Now.Stopped)) * ScreenLayout.Height, ScreenLayout.IsPortrait ? ChainReasons.SheetTop : 0);

        /// <summary>The best place: seen from where the camera goes, off the card and the edges, on as few crowns as can be; the one they have is kept while hardly another is better. -1: there is none.</summary>
        int Best(ChainLandLayer layer, int had)
        {
            CameraPose goal = root.Rig.Goal;
            bool rests = !root.Rig.Flying;
            names.Clear();
            if (layer.Stopped) root.Labels.Shown(names);
            int best = -1;
            float least = None;
            for (int k = 0; k < Places; k++)
            {
                float cost = Costs[k] - (k == had ? 0.3f : 0);
                if (cost >= least) continue;
                Rect r = Room(layer, k, rests ? (CameraPose?)null : goal);
                if (r.xMin < Edge || r.xMax > ScreenLayout.Width - Edge || r.yMax > ScreenLayout.Height - Edge || Beneath(r)) continue;
                cost += Crowns(r, goal);
                for (int i = 0; i < names.Count && cost < least; i++) cost += names[i].letters.Overlaps(r) ? None : 0;
                if (cost >= least) continue;
                (best, least) = (k, cost);
            }

            return best;
        }

        /// <summary>What it costs to lie on the crowns that are there.</summary>
        float Crowns(Rect r, CameraPose goal)
        {
            float cost = 0, high = ScreenLayout.Height;
            Vector2 middle = 0.5f * new Vector2(ScreenLayout.Width, high);
            foreach (ChainNet.Node n in ChainState.Net.Nodes)
            {
                if (!n.Here || ChainTreeLaw.Leaves(n) <= 0) continue;
                ChainForm.Body b = ChainForm.Now.Of(n);
                Vector2 at = ChainRoot.OnScreen(b.At, goal) * high + middle, half = (ChainRoot.OnScreen(b.At + new Vector3(b.Broad, b.Tall, 0), goal) - ChainRoot.OnScreen(b.At, goal)) * high;
                if (Mathf.Abs(at.x - r.center.x) < 0.5f * r.width + 0.9f * half.x && Mathf.Abs(at.y - r.center.y) < 0.5f * r.height + 0.9f * half.y) cost += Mathf.Max(ChainState.Cause[n.Index], ChainState.Effect[n.Index]) > 0 ? OnLit : OnDark;
            }

            return cost;
        }
    }
}
