using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    /// <summary>
    /// What stands by the land under the Tree (<see cref="ChainLandLayer"/>): "at home in" and the land's name, which leads to "Where"; for what
    /// is made in every land, "all over the world" where that name would stand. The names of the Tree have the right of way: where one of
    /// them wants the same place, these words go elsewhere.
    /// </summary>
    public sealed class ChainLandWords : GraphModule
    {
        /// <summary>Under the interface, with what else is said of the Tree.</summary>
        const int SortingOrder = 41;

        /// <summary>Seconds between two looks for a better place; how far from the land they stand, canvas units.</summary>
        const float Every = 0.3f, Off = 12;

        public override int Order => 79;

        GraphRoot root;
        Canvas canvas;
        RectTransform holder;
        TextMeshProUGUI words;
        UiFade fade;
        string said;

        /// <summary>The words for a land, made once: of which zone, standing still or not.</summary>
        (int zone, bool stopped) named = (-1, false);

        string name, everywhere;
        Vector2 size;
        int place = -1, layout;
        float looks;
        bool over;
        readonly List<(LabelSpec spec, Rect letters, float em)> names = new List<(LabelSpec, Rect, float)>();

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("Where it is at home", SortingOrder, transform);
            holder = UiFactory.Rect(canvas.transform, "Words");
            FrontierUi.Patch(holder).rectTransform.Fill(-26, -14, -26, -14);
            Image hit = holder.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = true;
            Button button = holder.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                HudKit.ReleaseSelection();
                if (ChainLandLayer.Now is { Everywhere: false }) ChainLandLayer.Now.Go();
            });
            FrontierUi.Clickable(holder.gameObject, on => over = on);
            words = FrontierUi.Bare(HudKit.Line(holder, "Words", "", 18, FrontierUi.Bright));
            words.textWrappingMode = TextWrappingModes.NoWrap;
            words.raycastTarget = false;
            words.rectTransform.Fill();
            fade = new UiFade(holder.gameObject, 0, 6, true);
        }

        void LateUpdate()
        {
            ChainLandLayer layer = ChainLandLayer.Now;
            string now = null;
            // they come when the camera has arrived: a place chosen on the way would be a poor one
            if (layer != null && FrontierHud.Shown && FrontierMode.Now == Mode.Why && !root.Rig.Flying)
            {
                if (layer.Everywhere) now = everywhere ??= "<color=#" + UiFactory.Hex(FrontierUi.Quiet) + "><size=18>all over the world</size></color>";
                else if (layer.Zone >= 0 && layer.There > 0.75f)
                {
                    if (!named.Equals((layer.Zone, layer.Stopped))) (named, name) = ((layer.Zone, layer.Stopped), Name(layer));
                    now = name;
                }
            }

            float dt = GraphTime.Delta;
            fade.Show(now != null);
            fade.Tick(dt);
            if (now == null)
            {
                if (fade.Alpha <= 0) (said, place) = (null, -1);
                return;
            }

            bool fresh = now != said || layout != ScreenLayout.Version;
            if (fresh)
            {
                said = now;
                layout = ScreenLayout.Version;
                words.text = now;
                words.alignment = TextAlignmentOptions.Center;
                size = HudKit.Measure(words, now);
                holder.sizeDelta = size;
                place = -1;
            }

            looks -= dt;
            if (place < 0 || looks <= 0)
            {
                looks = Every;
                place = Best(layer, place);
            }

            Vector2 at = Place(layer, place);
            holder.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(Mathf.Round(at.x), Mathf.Round(at.y)), size);
            Color c = over ? FrontierUi.Bright : Color.Lerp(FrontierUi.Plain, FrontierUi.Bright, 0.6f);
            if (words.color != c) words.color = c;
        }

        static string Name(ChainLandLayer layer)
        {
            string name = FrontierRoot.Land.Zones[layer.Zone].name + " \u203A";
            return layer.Stopped ? "<size=20>" + name + "</size>" : "<size=15><color=#" + UiFactory.Hex(FrontierUi.Quiet) + ">at home in</color></size>\n<size=20>" + name + "</size>";
        }

        /// <summary>A place for the middle of the words, canvas units from the lower left corner: beside the land first, then about the slab.</summary>
        Vector2 Place(ChainLandLayer layer, int k)
        {
            Camera cam = root.Rig.Cam;
            float scale = Mathf.Max(1e-4f, canvas.scaleFactor);
            if (layer.Everywhere) return (Vector2)cam.WorldToScreenPoint(ChainRoot.ToWorld(layer.Under)) / scale + new Vector2((k + 1) / 2 * (k % 2 == 0 ? -1 : 1) * (size.x * 0.6f + 40), -(k / 5) * 26);
            Vector3 centre = cam.WorldToScreenPoint(layer.Land);
            Vector2 at = (Vector2)centre / scale;
            float half = layer.LandHalf * ChainRoot.PixelsAtOne / Mathf.Max(0.1f, centre.z) / Mathf.Max(1e-4f, ChainRoot.Transform.localScale.x) / scale;
            Vector2 foot = (Vector2)cam.WorldToScreenPoint(layer.Below) / scale;
            switch (k)
            {
                case 0: return at + new Vector2(half + Off + size.x * 0.5f, 0);
                case 1: return at + new Vector2(-half - Off - size.x * 0.5f, 0);
                case 2: return at + new Vector2(half + Off + size.x * 0.5f, -size.y);
                case 3: return at + new Vector2(-half - Off - size.x * 0.5f, -size.y);
                case 4: return at + new Vector2(half + Off + size.x * 0.5f, size.y);
                case 5: return at + new Vector2(-half - Off - size.x * 0.5f, size.y);
                case 6: return new Vector2(at.x, at.y - half - Off - size.y * 0.5f);
                case 7: return new Vector2(at.x, at.y + half + Off + size.y * 0.5f);
                case 8: return at + new Vector2(half + 90 + size.x * 0.5f, 0);
                case 9: return at + new Vector2(-half - 90 - size.x * 0.5f, 0);
                case 10: return new Vector2(foot.x, foot.y - size.y * 0.5f);
                default: return at + new Vector2(half + 200 + size.x * 0.5f, 0);
            }
        }

        const int Places = 12;

        /// <summary>The first place on the screen on no name of the Tree and no words about it; the one they have is kept as long as it is free.</summary>
        int Best(ChainLandLayer layer, int had)
        {
            float scale = Mathf.Max(1e-4f, canvas.scaleFactor);
            names.Clear();
            root.Labels.Shown(names);
            bool Free(int k)
            {
                Vector2 at = Place(layer, k) * scale, s = size * scale;
                // the dark patch behind the words must not dim a name either
                Vector2 more = new Vector2(16, 3) * scale;
                Rect r = new Rect(at - 0.5f * s - more, s + 2 * more);
                if (r.xMin < 4 || r.xMax > ScreenLayout.Width - 4 || r.yMin < 4 || r.yMax > ScreenLayout.Height - 4) return false;
                if (ChainReasons.Covers(r)) return false;
                for (int i = 0; i < names.Count; i++)
                {
                    if (names[i].letters.Overlaps(r)) return false;
                }

                return true;
            }

            if (had >= 0 && Free(had)) return had;
            for (int k = 0; k < Places; k++)
            {
                if (Free(k)) return k;
            }

            return had < 0 ? 0 : had;
        }
    }
}
