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
        /// <summary>Its hits hang over every card and list, a law's too (46), but not over a tour (50); and over the sheet "Views" while it stands in that one.</summary>
        const int SortingOrder = 48, OnSheet = 205;

        /// <summary>How far right a clock view's title and its sentence may reach.</summary>
        const float Titles = HudKit.Margin + 640f;

        /// <summary>After the present's interface (75), whose glass and greys it wears.</summary>
        public override int Order => 76;

        GraphRoot root;
        Canvas canvas;
        FrontierSearch search;
        (int, float, float, bool, bool, int) laid;

        public override void Init(GraphRoot graphRoot) => root = graphRoot;

        public override void OnLoaded(GraphRoot graphRoot)
        {
            canvas = UiFactory.CreateCanvas("Find", SortingOrder, transform);
            search = new FrontierSearch(UiFactory.Rect(canvas.transform, "Content").Fill());
            // "find=war": the box open with a word typed in it ("_" for a blank); "find=none" closes it
            FrontierShots.Setting("find", v =>
            {
                word = v == "none" ? null : v.Replace('_', ' ');
                asked = true;
            });
        }

        string word;
        bool asked;

        void OnDestroy()
        {
            search?.Leave();
            // the way back to a past year goes with the scene
            FrontierSearch.Stay();
        }

        void LateUpdate()
        {
            if (search == null) return;
            bool quiet = LawUi.Quiet, portrait = ScreenLayout.IsPortrait, sheet = portrait && HudViews.Up, present = FrontierHud.Shown;
            Vector2 size = UiFactory.CanvasSize;
            float aside = Hud.ButtonsReach + 12, room = 0;
            if (!portrait)
            {
                // in the present the three ways stand in the middle of the top; on the clock only the title stands at the left
                float taken = present ? size.x * 0.5f + FrontierSearch.HalfOfWays : Titles + 12;
                room = Mathf.Min(FrontierSearch.Width, Mathf.Max(present ? FrontierSearch.Least : 0, size.x - taken - aside));
            }

            bool shown = !quiet && !FrontierShots.Bared && !FrontierShots.CleanHud && (portrait ? sheet || present : room >= FrontierSearch.Least && !HudViews.Up);
            if (canvas.enabled != shown)
            {
                if (!shown) search.Leave();
                canvas.enabled = shown;
            }

            // the help lies over it: a box that opened under it would hold the keys unseen
            search.Usable = shown && !Hud.HelpOpen;
            if (shown)
            {
                (int, float, float, bool, bool, int) now = (ScreenLayout.Version, aside, room, sheet, present, Mathf.RoundToInt(size.x));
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
            // a slash where the box is not to be seen: upright the sheet comes and the box with it, wide the sheet goes and the box is there;
            // where neither brings it the slash is forgotten
            bool slash = search.Asked;
            if (opening)
            {
                opening = false;
                if (shown) search.Start();
            }
            else if (slash && !shown && !quiet && !Hud.HelpOpen)
            {
                if (portrait) HudViews.Unfold();
                else HudViews.Close();
                opening = true;
            }
        }

        /// <summary>In the last frame a slash asked for the box, and what stood in its way was sent off.</summary>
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
                search.Place(new Vector2(left, 20), room, new Vector2(size.x - aside - FrontierSearch.HitsWide, 62), FrontierSearch.HitsWide, false, true);
            }
        }
    }
}
