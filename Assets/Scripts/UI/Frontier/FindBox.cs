using System;
using UnityEngine;
using Why.Frontier;
using Why.Laws;

namespace Why.UI
{
    /// <summary>
    /// Where the box that finds things (<see cref="FrontierSearch"/>) stands, in every view of the clock and of the present: on a
    /// wide screen left of the buttons, no wider than there is room and over no title; upright at the top of the sheet "Views",
    /// and in the present also where it stood, beside the buttons. A slash opens it. Nothing of it while a tour or a film runs.
    /// </summary>
    [GraphScenes(GraphScene.Why)]
    public sealed class FindBox : GraphModule
    {
        /// <summary>With the frontier's panels, and over the sheet "Views" while it stands in that one.</summary>
        const int SortingOrder = 42, OnSheet = 205;

        const float Width = 300f, Least = 110f, HalfOfWays = 160f;

        /// <summary>How far right a clock view's title and its sentence may reach.</summary>
        const float Titles = HudKit.Margin + 640f;

        /// <summary>After the present's interface (75), whose glass and greys it wears.</summary>
        public override int Order => 76;

        GraphRoot root;
        Canvas canvas;
        FrontierSearch search;
        Action then;
        (int, float, bool, bool, int) laid;

        public override void Init(GraphRoot graphRoot) => root = graphRoot;

        public override void OnLoaded(GraphRoot graphRoot)
        {
            canvas = UiFactory.CreateCanvas("Find", SortingOrder, transform);
            search = new FrontierSearch(UiFactory.Rect(canvas.transform, "Content").Fill())
            {
                // on the way to the present: what was asked for is done on arrival
                Lead = (way, more) =>
                {
                    HudViews.Lead(way, null);
                    then = more;
                }
            };
            // "find=war": the box open with a word typed in it ("_" for a blank); "find=none" closes it
            FrontierShots.Setting("find", v =>
            {
                word = v == "none" ? null : v.Replace('_', ' ');
                asked = true;
            });
        }

        string word;
        bool asked;

        void OnDestroy() => search?.Leave();

        void LateUpdate()
        {
            if (search == null) return;
            if (then != null && FrontierRoot.Here && !root.Rig.Flying)
            {
                Action now = then;
                then = null;
                now();
            }

            bool quiet = LawUi.Quiet, portrait = ScreenLayout.IsPortrait, sheet = portrait && HudViews.Up, present = FrontierHud.Shown;
            Vector2 size = UiFactory.CanvasSize;
            float aside = Hud.ButtonsReach + 12, room = 0;
            if (!portrait)
            {
                // in the present the three ways stand in the middle of the top; on the clock only the title stands at the left
                float taken = present ? size.x * 0.5f + HalfOfWays : Titles + 12;
                room = Mathf.Min(Width, Mathf.Max(present ? Least : 0, size.x - taken - aside));
            }

            bool shown = !quiet && (portrait ? sheet || present : room >= Least && !HudViews.Up);
            if (canvas.enabled != shown)
            {
                if (!shown) search.Leave();
                canvas.enabled = shown;
            }

            search.Usable = shown;
            if (shown)
            {
                (int, float, bool, bool, int) now = (ScreenLayout.Version, aside + room, sheet, present, Mathf.RoundToInt(size.x));
                if (now != laid)
                {
                    laid = now;
                    Lay(size, portrait, sheet, room, aside);
                }
            }

            if (asked && shown && (!portrait || present || sheet))
            {
                asked = false;
                search.Write(word);
                // closed again: upright the sheet that came with it goes too
                if (word == null && sheet) HudViews.Close();
            }
            else if (asked && !shown && portrait && !quiet)
            {
                HudViews.Unfold();
            }

            search.Tick(GraphTime.Delta, !quiet);
            // a slash where the box is not to be seen: upright the sheet comes, and the box with it
            if (!shown && !quiet && portrait && search.Asked)
            {
                HudViews.Unfold();
                opening = true;
            }
            else if (opening && shown && sheet)
            {
                opening = false;
                search.Start();
            }
        }

        bool opening;

        void Lay(Vector2 size, bool portrait, bool sheet, float room, float aside)
        {
            canvas.sortingOrder = sheet ? OnSheet : SortingOrder;
            HudKit.SafeInsets(UiFactory.CanvasScale, out _, out float safeTop);
            if (sheet)
            {
                Vector2 at = HudViews.SearchPlace;
                float wide = size.x - 2 * at.x;
                search.Place(at, wide, at + new Vector2(0, 42), wide, true, false);
            }
            else if (portrait)
            {
                const float m = HudKit.PortraitMargin;
                search.Place(new Vector2(m, m + safeTop - 3), size.x - 2 * m - 236, new Vector2(m, m + safeTop + 38), size.x - 2 * m, true, false);
            }
            else
            {
                float left = size.x - aside - room;
                search.Place(new Vector2(left, 20), room, new Vector2(size.x - aside - Width, 62), Width, false, true);
            }
        }
    }
}
