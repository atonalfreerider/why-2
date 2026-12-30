using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Frontier;
using ChainShow = Why.Frontier.Scene;
using Subject = Why.Frontier.Lens;

namespace Why.UI
{
    /// <summary>
    /// All the ways to see on one sheet, in the order of time: how it came to be, how it is now, what could come. Each is a
    /// picture, a name and the question it answers; a click goes there, from wherever one is. Opened by the button at the top or
    /// C; closes with C, Esc or a click outside. A way whose part is not there is left out.
    /// </summary>
    public sealed class HudViews
    {
        sealed class View
        {
            /// <summary>Its picture is Resources/UI/views/&lt;Id&gt;.</summary>
            public string Id, Name, Asks;

            /// <summary>Its name where the tiles are too narrow for the whole of it; null: it has only the one.</summary>
            public string Brief;

            public Action Go;

            /// <summary>It can be opened; and it is what one sees now.</summary>
            public Func<bool> There, Here;
        }

        sealed class Tile
        {
            public View View;
            public RectTransform Rect;
            public Image Rim;
            public RawImage Picture;
            public TextMeshProUGUI Name, Asks;
            public bool Hovered;
            public float Lit;
        }

        sealed class Group
        {
            public TextMeshProUGUI Head;

            /// <summary>Where both fit into one row it stands beside the group before it.</summary>
            public bool Beside;

            public readonly List<Tile> Tiles = new List<Tile>();
        }

        const string Folder = "UI/views/";
        const float CloseSize = 36;
        const float Side = 88, TallSide = HudKit.PortraitMargin, Between = 18, Apart = 72, HeadHeight = 36, NameHeight = 25, AskLine = 18.5f, GroupGap = 26;

        /// <summary>
        /// The least and the greatest width of a picture (which holds 512 pixels), tried one after the other until the whole sheet is
        /// on the screen at once.
        /// </summary>
        static readonly (float least, float most)[] Widths = { (190, 256), (190, 226), (176, 192), (156, 178), (128, 156) };

        readonly GraphRoot root;
        readonly UiFade fade;
        readonly RectTransform panel, content;
        readonly ScrollRect scroll;
        readonly TextMeshProUGUI title, hint;
        readonly RectTransform close;
        readonly List<Group> groups = new List<Group>();
        Vector2 size;
        bool tall;

        /// <summary>What is still to be told once one has arrived.</summary>
        Action then;

        public bool Open => fade.Shown;

        static HudViews current;

        /// <summary>All the ways there are, by id and name, and the views on the line of time by their words there: what the search finds them by.</summary>
        internal static IEnumerable<(string id, string name)> Named()
        {
            if (current == null) yield break;
            foreach ((string _, View[] views) in current.Ways())
            {
                foreach (View v in views)
                {
                    if (v.There()) yield return (v.Id, v.Name);
                }
            }

            foreach ((string id, string name) in HudTimeTrack.Words())
            {
                if (ViewPresets.Get(id) != null) yield return (id, name);
            }
        }

        /// <summary>The sheet is open.</summary>
        internal static bool Up => current != null && current.Open;

        internal static void Close() => current?.Show(false);

        internal static void Unfold() => current?.Show(true);

        /// <summary>On an upright screen the field of the search stands at the top of the sheet: this far from the top, so far in from the sides.</summary>
        internal static Vector2 SearchPlace { get; private set; }

        /// <summary>Goes to one of the ways, or to a view of the line of time, from another part of the app, and does one thing more as soon as one is there.</summary>
        public static void Lead(string id, Action more)
        {
            HudViews me = current;
            if (me == null) return;
            foreach ((string _, View[] views) in me.Ways())
            {
                foreach (View v in views)
                {
                    if (v.Id != id || !v.There()) continue;
                    me.then = null;
                    v.Go();
                    Action first = me.then;
                    if (first != null)
                    {
                        me.then = () =>
                        {
                            first();
                            more?.Invoke();
                        };
                    }
                    // on the way into the present it waits, and is forgotten if one turns elsewhere
                    else if (me.root.CurrentPreset?.Id == GraphRoot.Frontier && (!FrontierRoot.Here || me.root.Rig.Flying)) me.then = more;
                    else more?.Invoke();
                    return;
                }
            }

            if (ViewPresets.Get(id) != null) me.root.Focus(id);
        }

        public HudViews(Transform parent, GraphRoot graphRoot)
        {
            root = graphRoot;
            current = this;
            panel = UiFactory.Rect(parent, "Views").Fill();
            Image back = panel.gameObject.AddComponent<Image>();
            back.color = new Color(0.006f, 0.008f, 0.014f); // solid: words through words are no words
            Button away = panel.gameObject.AddComponent<Button>();
            away.transition = Selectable.Transition.None;
            away.navigation = new Navigation { mode = Navigation.Mode.None };
            away.onClick.AddListener(() =>
            {
                HudKit.ReleaseSelection();
                Show(false);
            });

            title = HudKit.Line(panel, "Title", "Ways to see", 27, GraphStyle.Text);
            hint = HudKit.Line(panel, "Hint", "C or Esc to close", HudKit.SizeBody, GraphStyle.TextDim, FontStyles.Normal, TextAlignmentOptions.TopRight);
            close = (RectTransform)HudKit.Button(panel, "Close", "\u00D7", 22, () => Show(false)).transform;

            RectTransform window = UiFactory.Rect(panel, "Window");
            window.gameObject.AddComponent<RectMask2D>();
            window.gameObject.AddComponent<Image>().color = Color.clear; // so that wheel and finger move the sheet between the tiles too
            content = UiFactory.Rect(window, "Content");
            scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = window;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            fade = new UiFade(panel.gameObject, 0, 5f, true);
        }

        // ------------------------------------------------------------------ the ways

        /// <summary>All of them, in the groups they stand in.</summary>
        (string head, View[] views)[] Ways() => new[]
        {
            ("How it came to be", new[]
            {
                Clock("overview", "Everything", "How did it get from the Big Bang to us?"), Clock("cosmos", "Cosmos", "Where does matter come from?"),
                Clock("life", "Life", "Who grew out of whom?"), Clock("hominins", "Hominins", "Which ape became us?"), Clock("prehistory", "Prehistory", "How did we fill the Earth?"),
                Clock("civilizations", "Civilizations", "Who held power, from west to east?"), Clock("footprint", "Human footprint", "What do we take from life and matter?"),
                Clock("modern", "Modern era", "Who gained power since 1776?"), Clock("smv", "Women and men", "Who was sought after, and when?"),
                Clock("present", "Lives today", "Who is alive now?")
            }),
            ("Why it is as it is", new[]
            {
                Clock("rules", "The rules", "What has held since the first moment?"), Graph(), Tree("why", "The Tree", "What stands on what, and who is paid?", Subject.People), Tree("moats", "Moats", "Who is hard to push out?", Subject.Power),
                Told("laws", "The laws", "What holds in every trade?", "law", "erode", () => ChainScene.Now == ChainShow.Law), Told("pushes", "The shifting field", "What pushes it right now?", "push", "ai-work", () => ChainScene.Now == ChainShow.Push),
                Told("person", "One person", "What stays in one mind?", "person", "hospital-nurse", () => ChainRoot.Back > 0)
            }),
            ("What could come", new[]
            {
                Next("months", "Six months", "What runs, and what stands still?", NextPicture.Months),
                Next("wins", "What holds", "What is praised, and what holds?", NextPicture.Holds),
                Next("next", "Next year", "What would we have foreseen, and what came?", NextPicture.Year), Next("clocks", "Old clocks", "Which law saw it coming, and why?", NextPicture.Clocks),
                Next("stays", "Who stays", "Who will still be there in 2030?", NextPicture.Stays), Tree("futures", "Futures", "Who may be gone in ten years?", Subject.Future),
                Present("me", "Your ways up", "Where could you stand in ten years?", Mode.Where, Subject.People, () => FrontierState.Placing = true),
                Scene("life-story", "Your life", "Where do your next five years lead?", GraphScene.Personal)
            }),
            ("Where everyone stands", new[]
            {
                Present("where", "The lands", "Who stands where, and how high?", Mode.Where, Subject.People), Present("money", "The two rivers", "Where does each dollar go?", Mode.Where, Subject.Money),
                Present("power", "Power", "Which land leads, and by what?", Mode.Where, Subject.Power), Present("seen", "Being seen", "Who is watched, and by how many?", Mode.Where, Subject.Attention)
            }),
            ("An earlier drawing", new[]
            {
                Scene("economy", "The American economy", "The first drawing: 26 views of one country", GraphScene.Economy)
            })
        };

        /// <summary>Made when it is first opened: by then every part has said whether it is there.</summary>
        void Build()
        {
            foreach ((string head, View[] views) in Ways()) Add(head, views);
            groups[groups.Count - 1].Beside = true;
        }

        View Clock(string preset, string name, string asks, string brief = null) => new View
        {
            Id = preset, Name = name, Brief = brief, Asks = asks, There = () => ViewPresets.Get(preset) != null, Here = () => !Hud.FrontierShown && root.CurrentPreset?.Id == preset && CauseGraph.CgState.Want <= 0, Go = () => root.Focus(preset)
        };

        /// <summary>The graph of causes is no view of its own: it rises over "Everything".</summary>
        View Graph() => new View
        {
            Id = "graph", Name = "What rests on what", Brief = "Causes", Asks = "What leads to what?", There = () => CauseGraph.CgBook.Current != null,
            Here = () => CauseGraph.CgState.Want > 0, Go = () => CauseGraph.CgState.Go(CauseGraph.CgState.Graph)
        };

        View Scene(string id, string name, string asks, string scene) => new View { Id = id, Name = name, Asks = asks, There = () => true, Here = () => false, Go = () => GraphRoot.OpenScene(scene) };

        /// <summary>One way to see the present: its mode, the question asked of it, and what is done once one is there.</summary>
        View Present(string id, string name, string asks, Mode mode, Subject? lens, Action then = null) => new View
        {
            Id = id, Name = name, Asks = asks, There = () => FrontierMode.Has(mode),
            Here = () => Hud.FrontierShown && FrontierMode.Now == mode && (!lens.HasValue || FrontierState.Lens == lens) && FrontierState.Placing == (then != null),
            Go = () =>
            {
                bool here = FrontierRoot.Here;
                FrontierShots.Do("person", "none");
                // (also what still waits for the Tree of today: another way was chosen)
                ChainLaws.Close();
                ChainShift.Drop();
                ChainScene.Begin(ChainShow.None);
                FrontierState.Picked = null;
                FrontierState.Placing = false;
                if (lens.HasValue) FrontierArrival.Ask(lens.Value);
                FrontierMode.Forget(mode);
                bool turned = FrontierMode.Now != mode;
                FrontierMode.Now = mode;
                if (!here) root.Focus(GraphRoot.Frontier, 3f);
                else if (!turned) FrontierMode.Open();
                then?.Invoke();
            }
        };

        /// <summary>One of the pictures under "What next" that are no river.</summary>
        View Next(string id, string name, string asks, NextPicture which)
        {
            View v = Present(id, name, asks, Mode.Next, null);
            Action go = v.Go;
            v.There = () => FrontierMode.Has(Mode.Next) && NextPictures.Of(which) != null;
            v.Here = () => Hud.FrontierShown && FrontierMode.Now == Mode.Next && NextState.Picture == which;
            v.Go = () =>
            {
                bool here = FrontierRoot.Here;
                go();
                then = () => NextState.OpenPicture(which);
                if (here) Then();
            };
            return v;
        }

        /// <summary>The tree as it is today, with one of its questions asked.</summary>
        View Tree(string id, string name, string asks, Subject lens)
        {
            View v = Present(id, name, asks, Mode.Why, lens);
            Func<bool> here = v.Here;
            Action go = v.Go;
            v.Here = () => here() && ChainScene.Now == ChainShow.None && ChainRoot.Back <= 0;
            v.Go = () =>
            {
                FrontierState.Year = FrontierState.Today;
                go();
            };
            return v;
        }

        /// <summary>Something that is told before the tree, by the word its part listens to: it begins as soon as one is there.</summary>
        View Told(string id, string name, string asks, string word, string of, Func<bool> on)
        {
            View v = Tree(id, name, asks, Subject.People);
            Action go = v.Go;
            v.There = () => FrontierMode.Has(Mode.Why) && FrontierShots.Knows(word);
            v.Here = () => Hud.FrontierShown && FrontierMode.Now == Mode.Why && on();
            v.Go = () =>
            {
                bool here = FrontierRoot.Here;
                go();
                then = () => FrontierShots.Do(word, of);
                if (here) Then();
            };
            return v;
        }

        void Then()
        {
            Action now = then;
            then = null;
            now?.Invoke();
        }

        void Add(string head, View[] views)
        {
            Group g = new Group { Head = HudKit.Line(content, head, head, 17, Color.Lerp(GraphStyle.TextDim, GraphStyle.Text, 0.45f)) };
            foreach (View v in views)
            {
                if (v.There()) g.Tiles.Add(Make(v));
            }

            if (g.Tiles.Count == 0) g.Head.gameObject.SetActive(false);
            groups.Add(g);
        }

        Tile Make(View view)
        {
            Tile t = new Tile { View = view, Rect = UiFactory.Rect(content, view.Id) };
            Image hit = t.Rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            Button b = t.Rect.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() =>
            {
                HudKit.ReleaseSelection();
                Show(false);
                then = null;
                view.Go();
            });
            t.Rect.gameObject.AddComponent<HoverRelay>().Changed = over => t.Hovered = over;

            t.Rim = UiFactory.Panel(t.Rect, "Rim", Color.clear, false);
            t.Rim.pixelsPerUnitMultiplier = HudKit.CornerScale;
            Image frame = UiFactory.Panel(t.Rect, "Frame", new Color(0.03f, 0.035f, 0.05f), false);
            frame.pixelsPerUnitMultiplier = HudKit.CornerScale;
            frame.gameObject.AddComponent<Mask>();
            t.Picture = UiFactory.Rect(frame.transform, "Picture").Fill().gameObject.AddComponent<RawImage>();
            t.Picture.raycastTarget = false;
            t.Picture.color = Color.clear;
            t.Name = HudKit.Line(t.Rect, "Name", view.Name, 16.5f, GraphStyle.Text);
            t.Asks = UiFactory.Text(t.Rect, "Asks", view.Asks, HudKit.SizeBody, GraphStyle.TextDim);
            return t;
        }

        // ------------------------------------------------------------------ on screen

        public void Toggle() => Show(!Open);

        public void Show(bool show)
        {
            fade.Show(show); // first: a text that is not awake cannot be measured
            if (show && groups.Count == 0)
            {
                Build();
                foreach (Group g in groups)
                {
                    foreach (Tile t in g.Tiles) Load(t);
                }

                Layout(size, tall);
            }

            if (show) content.anchoredPosition = Vector2.zero;
        }

        /// <summary>The picture comes in beside the running app; until it is there the tile is dark.</summary>
        static void Load(Tile t)
        {
            ResourceRequest r = Resources.LoadAsync<Texture2D>(Folder + t.View.Id);
            r.completed += _ =>
            {
                if (t.Picture != null && r.asset is Texture2D picture) t.Picture.texture = picture;
            };
        }

        public void Layout(Vector2 screen, bool portrait)
        {
            size = screen;
            tall = portrait;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float below, out float above);
            float side = tall ? TallSide : Side, top = (tall ? 14 : 44) + above, inner = size.x - 2 * side;
            SearchPlace = new Vector2(side, top + 44);
            float finding = tall ? 46 : 0; // the field of the search, over the sheet
            hint.gameObject.SetActive(!tall);
            HudKit.PlaceTopLeft(title.rectTransform, side, top, HudKit.FitText(title));
            close.Place(Vector2.one, Vector2.one, new Vector2(-side, -top), new Vector2(CloseSize, CloseSize));
            hint.rectTransform.Place(Vector2.one, Vector2.one, new Vector2(-side - CloseSize - 14, -top - 9), HudKit.FitText(hint));
            scroll.viewport.Fill(0, below, 0, top + (tall ? 44 : 62) + finding);

            float y = 0, room = size.y - below - top - 62;
            foreach ((float least, float most) in Widths)
            {
                y = Lay(side, inner, least, most);
                if (tall || y - GroupGap <= room) break;
            }

            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = new Vector2(0, y);
            content.anchoredPosition = Vector2.zero;
        }

        /// <summary>Lays the groups out with pictures no narrower and no wider than this; how high that is.</summary>
        float Lay(float side, float inner, float least, float most)
        {
            float y = 0;
            for (int g = 0; g < groups.Count;)
            {
                // the groups that share this row, and how wide a picture then is
                int last = g + 1, tiles = groups[g].Tiles.Count;
                while (!tall && last < groups.Count && groups[last].Beside && tiles + groups[last].Tiles.Count <= Fit(inner, last - g, least)) tiles += groups[last++].Tiles.Count;
                float gaps = (last - g - 1) * (Apart - Between);
                int columns = tall ? 2 : Mathf.Max(1, Mathf.Min(tiles, Fit(inner, last - g - 1, least)));
                float width = Mathf.Min((inner - gaps + Between) / columns - Between, most), high = width * 9 / 16, asks = AskLine * (width < 170 ? 3 : 2) + 1, step = high + NameHeight + asks + 12, x = side;
                int at = 0;
                for (; g < last; g++)
                {
                    Group group = groups[g];
                    if (group.Tiles.Count == 0) continue;
                    HudKit.PlaceTopLeft(group.Head.rectTransform, x, y, HudKit.FitText(group.Head));
                    foreach (Tile t in group.Tiles)
                    {
                        if (at == columns)
                        {
                            at = 0;
                            x = side;
                            y += step;
                        }

                        Place(t, x, y + HeadHeight, width, high, asks);
                        x += width + Between;
                        at++;
                    }

                    x += Apart - Between;
                }

                y += HeadHeight + step + GroupGap;
            }

            return y;
        }

        /// <summary>How many pictures a row holds that is parted this many times into groups.</summary>
        static int Fit(float inner, int parted, float least) => Mathf.FloorToInt((inner - parted * (Apart - Between) + Between) / (least + Between));

        static void Place(Tile t, float x, float y, float width, float high, float asks)
        {
            HudKit.PlaceTopLeft(t.Rect, x, y, new Vector2(width, high + NameHeight + asks));
            HudKit.PlaceTopLeft(t.Rim.rectTransform, -2, -2, new Vector2(width + 4, high + 4));
            HudKit.PlaceTopLeft((RectTransform)t.Picture.transform.parent, 0, 0, new Vector2(width, high));
            t.Name.text = width < 170 ? t.View.Brief ?? t.View.Name : t.View.Name;
            HudKit.PlaceTopLeft(t.Name.rectTransform, 1, high + 7, new Vector2(width, NameHeight));
            HudKit.PlaceTopLeft(t.Asks.rectTransform, 1, high + 7 + NameHeight, new Vector2(width - 6, asks));
        }

        /// <summary>Its keys. True: it took one.</summary>
        public bool Keys(Keyboard kb)
        {
            if (!kb.cKey.wasPressedThisFrame) return false;
            Toggle();
            return true;
        }

        /// <summary>One turned elsewhere before one was there: what was to be told on arrival is told no more.</summary>
        public void Forget() => then = null;

        public void Tick(float dt)
        {
            fade.Tick(dt);
            if (then != null && FrontierRoot.Here && !root.Rig.Flying) Then();
            if (!panel.gameObject.activeSelf) return;
            foreach (Group g in groups)
            {
                foreach (Tile t in g.Tiles)
                {
                    bool here = t.View.Here();
                    t.Lit = Mathf.MoveTowards(t.Lit, t.Hovered ? 1 : 0, 6 * dt);
                    Color rim = Color.white;
                    rim.a = Mathf.Max(here ? 0.75f : 0, 0.5f * t.Lit);
                    t.Rim.color = rim;
                    t.Picture.color = t.Picture.texture != null ? Color.Lerp(new Color(0.8f, 0.8f, 0.8f), Color.white, t.Lit) : Color.clear;
                    t.Asks.color = Color.Lerp(GraphStyle.TextDim, GraphStyle.Text, t.Lit);
                }
            }
        }
    }
}
