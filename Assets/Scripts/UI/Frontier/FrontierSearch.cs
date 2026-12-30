using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;
using Why.Causes;
using Why.Figures;
using Why.Frontier;
using Why.Laws;

namespace Why.UI
{
    /// <summary>
    /// The box that finds things by name, in every view of the clock (<see cref="FindBox"/> says where it stands): lands, cities and
    /// whatever the parts of the frontier have put on <see cref="FrontierSearchables"/>, the laws, the moments of the clock, the views
    /// and the famous lives. A slash or a click opens it, two letters show up to seven hits, Enter goes to the first (or the one the
    /// arrows chose) and picks it, Escape closes it. The order of the hits is <see cref="Finder"/>'s.
    /// </summary>
    internal sealed class FrontierSearch
    {
        const int MaxHits = 7;
        const float BoxHeight = 36f, RowHeight = 34f;

        /// <summary>The box: as wide as it gets, and the narrowest; its hits on a wide screen; half of what the three ways to see take in the middle of the top, with some air.</summary>
        internal const float Width = 300f, Least = 110f, HitsWide = 440f, HalfOfWays = 160f;

        /// <summary>Where a hit leads: one of these is set.</summary>
        sealed class Target
        {
            public Pick Pick;
            public int City = -1, Land = -1;
            public float Lon = float.NaN, Lat;
            public string Name, View;
            public Law Law;
            public TurningPoint Moment;
            public Figure Life;
            /// <summary>A body of the graph of causes, by its id.</summary>
            public string Body;
        }

        sealed class Hit
        {
            public RectTransform Rect;
            public Image Fill;
            public TextMeshProUGUI Name, Note;
        }

        readonly RectTransform box, list;
        readonly TMP_InputField field;
        readonly TextMeshProUGUI hint, key, nothing;
        readonly Hit[] hits = new Hit[MaxHits];
        readonly Finder finder = new Finder();
        List<Finder.Entry> found = new List<Finder.Entry>();
        readonly UiFade listFade;
        int count, chosen, openedFrame, laws;
        float closed, hitsWide = HitsWide;
        bool shielding, slash, down, up, leave, enter, escapeHeld, enterHeld;
        Keyboard heard;

        public bool Open { get; private set; }

        /// <summary>The box holds the keys, and its list of hits comes down: what stands in its place steps back.</summary>
        public static bool Listing { get; private set; }

        /// <summary>The box is on screen and a slash may open it.</summary>
        public bool Usable { get; set; }

        /// <summary>A slash was typed where the box is not on screen but could be brought: who places it does that.</summary>
        public bool Asked
        {
            get
            {
                bool was = slash;
                slash = false;
                return was;
            }
        }

        /// <summary>A person was looked up in this past year of the Tree: "today" stands under the name, and leaving them leads back; else NaN.</summary>
        internal static float CameFrom { get; private set; } = float.NaN;

        /// <summary>One goes on from there: nothing leads back to that year.</summary>
        internal static void Stay() => CameFrom = float.NaN;

        public FrontierSearch(RectTransform parent)
        {
            Listing = false;
            Stay();
            box = FrontierUi.Glass(parent, "Search");
            RectTransform area = UiFactory.Rect(box, "Text area").Fill(16, 2, 40, 2);
            area.gameObject.AddComponent<RectMask2D>();
            hint = HudKit.Line(area, "Hint", "Find anything", 15, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Left);
            hint.rectTransform.Fill();
            TextMeshProUGUI typed = HudKit.Line(area, "Typed", "", 16, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.Left);
            typed.rectTransform.Fill();
            typed.richText = false;
            key = HudKit.Line(box, "Key", "/", 15, GraphStyle.TextDim, FontStyles.Normal, TextAlignmentOptions.Center);
            key.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(28, 28));

            field = box.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = area;
            field.textComponent = typed;
            field.placeholder = hint;
            field.fontAsset = typed.font;
            field.pointSize = 16;
            field.caretColor = Color.white;
            field.customCaretColor = true;
            field.selectionColor = new Color(1, 1, 1, 0.2f);
            field.transition = Selectable.Transition.None;
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            field.richText = false;
            field.characterLimit = 40;
            // the slash that opens the box is not part of a name
            field.onValidateInput = (_, __, c) => c == '/' ? '\0' : c;
            field.onSelect.AddListener(_ => Begin());
            field.onDeselect.AddListener(_ => End());
            field.onSubmit.AddListener(_ => Go(chosen));
            field.onValueChanged.AddListener(_ => Find());

            list = FrontierUi.Glass(parent, "Hits");
            for (int i = 0; i < MaxHits; i++)
            {
                int k = i;
                Image fill = UiFactory.Panel(list, "Hit " + i, Color.clear);
                fill.pixelsPerUnitMultiplier = HudKit.CornerScale;
                FrontierPress press = fill.gameObject.AddComponent<FrontierPress>();
                press.Pressed = () => Go(k);
                press.Entered = () => chosen = k;
                FrontierUi.Clickable(fill.gameObject);
                hits[i] = new Hit
                {
                    Rect = fill.rectTransform, Fill = fill,
                    Name = HudKit.Line(fill.transform, "Name", "", 16, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.Left),
                    Note = HudKit.Line(fill.transform, "Note", "", FrontierUi.Small, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Right)
                };
                hits[i].Name.richText = false;
                hits[i].Name.overflowMode = TextOverflowModes.Ellipsis;
            }

            nothing = HudKit.Line(list, "Nothing", "Nothing here by that name", 15, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Left);
            listFade = new UiFade(list.gameObject, 0, 8, true);
            // no name peeks out from under them
            LabelSystem.KeepClear(UiFactory.Rect(box, "Clear").Fill(-12, -12, -12, -12));
            LabelSystem.KeepClear(UiFactory.Rect(list, "Clear").Fill(-12, -12, -12, -12));
        }

        /// <summary>In a window squarer still the three ways move out of the middle by this much, for the box beside them.</summary>
        internal static float Lack(float across) => Mathf.Max(0, Least - (across * 0.5f - HalfOfWays - (Hud.ButtonsReach + 12)));

        /// <summary>
        /// Puts the box at a place from the top left, so wide, and its hits under it, so wide and from where (from the same corner);
        /// <paramref name="keyed"/>: the slash is named in it.
        /// </summary>
        public void Place(Vector2 at, float width, Vector2 hitsAt, float wide, bool upright, bool keyed)
        {
            hitsWide = wide;
            HudKit.PlaceTopLeft(box, at.x, at.y, new Vector2(width, BoxHeight));
            FrontierUi.Solid(box, upright);
            // the list lies over whatever card stands, and a wide one would show through it
            FrontierUi.Solid(list, true);
            hint.text = width < 210 ? "Find" : "Find anything";
            key.gameObject.SetActive(keyed);
            HudKit.PlaceTopLeft(list, hitsAt.x, hitsAt.y, new Vector2(hitsWide, 40));
            for (int i = 0; i < MaxHits; i++) HudKit.PlaceTopLeft(hits[i].Rect, 6, 6 + i * RowHeight, new Vector2(hitsWide - 12, RowHeight));
            // where the first hit's name would stand
            HudKit.PlaceTopLeft(nothing.rectTransform, 18, 11, new Vector2(hitsWide - 36, 24));
            for (int i = 0; i < found.Count; i++) Row(i);
            Size();
        }

        /// <summary>
        /// A hit's name and, at the right, what it is, with the word it was found by where the name does not have it and there is room for
        /// both; the name takes all the room that leaves.
        /// </summary>
        void Row(int i)
        {
            Finder.Entry e = found[i];
            Hit h = hits[i];
            float room = hitsWide - 48, wide = HudKit.Measure(h.Note, e.Note).x;
            h.Name.text = e.Name;
            h.Note.text = e.Note;
            if (e.By != null)
            {
                string both = e.Note + " \u00B7 " + e.By;
                float longer = HudKit.Measure(h.Note, both).x;
                if (HudKit.Measure(h.Name, e.Name).x + longer <= room) (h.Note.text, wide) = (both, longer);
            }

            h.Note.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(Mathf.Ceil(wide) + 2, 24));
            HudKit.PlaceTopLeft(h.Name.rectTransform, 12, 5, new Vector2(room - wide, 24));
        }

        /// <summary>The list is as high as its hits, and as high as one where there is none.</summary>
        void Size() => list.sizeDelta = new Vector2(list.sizeDelta.x, 12 + Mathf.Max(1, found.Count) * RowHeight);

        // ------------------------------------------------------------------ opening and closing

        void Begin()
        {
            if (Open) return;
            Open = Listing = true;
            openedFrame = Time.frameCount;
            count = 0;
            found.Clear();
            Gather();
            Shield(true);
        }

        void End()
        {
            if (!Open) return;
            Open = Listing = false;
            closed = Time.unscaledTime;
            field.SetTextWithoutNotify("");
            // the hits stay good: a press on one takes the focus from the field, which ends here, before the hit hears of it
        }

        /// <summary>Opens the box as a click on it would.</summary>
        public void Start()
        {
            field.Select();
            field.ActivateInputField();
        }

        /// <summary>The box opened anew with a name typed in it (for a list of pictures); null closes it.</summary>
        public void Write(string name)
        {
            Close();
            if (name == null) return;
            Start();
            field.text = name;
        }

        void Close()
        {
            if (Open) HudKit.ReleaseSelection();
            End();
        }

        /// <summary>The interface goes: the box closes and the keys are everyone's again.</summary>
        public void Leave()
        {
            Close();
            Shield(false);
            Hear(null);
        }

        /// <summary>
        /// While a name is typed the keys belong to the box: the letters that fly the camera, turn the window or change the view
        /// must not reach their parts. Every key is taken out of the keyboard's events on their way to its state; the box gets
        /// its letters by another way (the event queue of the text field).
        /// </summary>
        void Shield(bool on)
        {
            if (on == shielding) return;
            shielding = on;
            escapeHeld = enterHeld = false;
            if (on) InputSystem.onEvent += Overhear;
            else InputSystem.onEvent -= Overhear;
        }

        void Overhear(InputEventPtr e, InputDevice device)
        {
            if (!(device is Keyboard kb) || !e.IsA<StateEvent>() && !e.IsA<DeltaStateEvent>()) return;
            if (kb.downArrowKey.ReadValueFromEvent(e, out float d))
            {
                if (d > 0.5f && !down) chosen = Mathf.Min(chosen + 1, Mathf.Max(0, count - 1));
                down = d > 0.5f;
            }

            if (kb.upArrowKey.ReadValueFromEvent(e, out float u))
            {
                if (u > 0.5f && !up) chosen = Mathf.Max(0, chosen - 1);
                up = u > 0.5f;
            }

            // these two reach the text field as well; whichever comes first closes the box
            if (kb.escapeKey.ReadValueFromEvent(e, out float esc))
            {
                leave |= esc > 0.5f && !escapeHeld;
                escapeHeld = esc > 0.5f;
            }

            if (kb.enterKey.ReadValueFromEvent(e, out float ent))
            {
                enter |= ent > 0.5f && !enterHeld;
                enterHeld = ent > 0.5f;
            }

            // to everyone else no key is down
            ReadOnlyArray<KeyControl> keys = kb.allKeys;
            for (int i = 0; i < keys.Count; i++) keys[i]?.WriteValueIntoEvent(0f, e);
        }

        /// <summary>The slash as it is typed, wherever the keyboard has it.</summary>
        void Hear(Keyboard kb)
        {
            if (kb == heard) return;
            if (heard != null) heard.onTextInput -= Typed;
            heard = kb;
            if (heard != null) heard.onTextInput += Typed;
        }

        void Typed(char c)
        {
            if (c != '/' || HudKit.TypingInField()) return;
            slash = true;
            // on some keyboards it stands on a figure, and the figures lead to views
            HudKit.TakeKeys();
        }

        /// <summary>Some systems send no text while no field has the focus: there the key counts, unless the keyboard has another sign on it.</summary>
        static bool Slashed(Keyboard kb)
        {
            if (!kb.slashKey.wasPressedThisFrame || kb.shiftKey.isPressed || HudKit.TypingInField()) return false;
            string sign = kb.slashKey.displayName;
            return sign == null || sign.Length != 1 || sign[0] == '/';
        }

        /// <summary>Hears the slash while <paramref name="hears"/>, and keeps the box.</summary>
        public void Tick(float dt, bool hears)
        {
            Keyboard kb = hears ? Keyboard.current : null;
            Hear(kb);
            if (kb != null && !Open && Slashed(kb)) slash = true;
            if (slash && Usable)
            {
                slash = false;
                if (!Open) Start();
            }

            if (Open && enter) Go(chosen);
            else if (Open && (leave || !field.isFocused && Time.frameCount > openedFrame + 2)) Close();
            enter = leave = false;
            // the key that closed the box is let go of first, or it would close the card as well
            if (!Open && shielding && (!escapeHeld && !enterHeld || Time.unscaledTime > closed + 1)) Shield(false);
            bool two = Open && field.text.Trim().Length >= 2;
            listFade.Show(two);
            listFade.Tick(dt);
            for (int i = 0; i < count; i++)
            {
                Color on = i == chosen ? new Color(1, 1, 1, 0.13f) : new Color(1, 1, 1, 0);
                if (hits[i].Fill.color == on) continue;
                hits[i].Fill.color = on;
                hits[i].Note.color = i == chosen ? FrontierUi.Plain : FrontierUi.Quiet;
            }

            Back();
        }

        /// <summary>Whoever was looked up from a past year has been left: back to that year, unless something else was chosen from there.</summary>
        void Back()
        {
            if (float.IsNaN(CameFrom) || PersonState.Self != null) return;
            float year = CameFrom;
            Stay();
            // Escape leaves the crown of their work chosen
            if (FrontierState.Picked != null && FrontierState.Picked.Data != PersonRoot.CrownPick?.Data) return;
            FrontierState.Picked = null;
            if (FrontierRoot.Here && FrontierMode.Now == Mode.Why) FrontierState.Year = year;
        }

        // ------------------------------------------------------------------ names

        /// <summary>All that can be found; asked for each time the box opens, as the parts' lists may grow. The laws stay as they are: they are taken once.</summary>
        void Gather()
        {
            finder.Clock = !FrontierHud.Shown;
            finder.Keep(laws);
            if (laws == 0)
            {
                finder.AddLaws(LawDesk.Book, l => new Target { Law = l });
                laws = finder.Count;
            }

            Bodies();
            FrontierLand land = FrontierRoot.Land;
            if (land != null) Present(land);
            if (CausesLayer.Current?.Web != null)
            {
                // its short name in the file says it in another word ("plague" for the Black Death)
                foreach (TurningPoint p in CausesLayer.Current.Web.Points) finder.Add(p.Name, "moment", Finder.Kind.Moment, new[] { p.Id.Replace('_', ' ') }, new Target { Moment = p });
            }

            Dictionary<string, Target> views = new Dictionary<string, Target>();
            foreach ((string id, string name) in HudViews.Named())
            {
                if (!views.TryGetValue(id, out Target t)) views[id] = t = new Target { View = id };
                finder.Add(name, "view", Finder.Kind.View, null, t);
            }

            if (FigureTracker.Current == null) return;
            foreach (Figure f in FigureTracker.Current.Drawn)
            {
                string born = f.born < 0 ? -f.born + " BCE" : f.born.ToString(CultureInfo.InvariantCulture);
                List<string> homes = new List<string>(FigureTracker.Current.Home(f));
                if (CountryOf.TryGetValue(homes[0], out string country)) homes.Insert(0, country);
                finder.Add(f.name, "a life, " + born, Finder.Kind.Life, homes.ToArray(), new Target { Life = f }).Size = f.prominence;
            }
        }

        /// <summary>What only the graph of causes has: its causes, wants and fears, players, players by name, goods and proposals. Laws are found above.</summary>
        void Bodies()
        {
            CauseGraph.CgBook book = CauseGraph.CgBook.Current;
            if (book == null) return;
            foreach (CauseGraph.CgNode n in book.nodes)
            {
                if (n.IsLaw || n.Kind == CauseGraph.CgKind.Outcome) continue;
                CauseGraph.CgNode of = n.level.Length > 0 ? book.Of(n.level) : null;
                string note = n.Kind == CauseGraph.CgKind.Cause ? "cause" : n.Kind == CauseGraph.CgKind.Drive ? (n.side < 0 ? "a fear" : "a want")
                    : n.Kind == CauseGraph.CgKind.Player ? "in the graph of causes" : n.Kind == CauseGraph.CgKind.Named ? (n.level == "state" ? "a state by name" : "a firm by name")
                    : n.Kind == CauseGraph.CgKind.Good ? "a stream swarms buy" : "a proposal";
                if (of != null && (n.Kind == CauseGraph.CgKind.Cause || n.Kind == CauseGraph.CgKind.Drive)) note += ", " + of.name.ToLowerInvariant();
                finder.Add(Why.Laws.LawUi.Plain(n.name), note, Finder.Kind.Other, null, new Target { Body = n.id });
            }
        }

        /// <summary>Whoever types the country means its people too.</summary>
        static readonly Dictionary<string, string> CountryOf = new Dictionary<string, string> { { "Romans", "Rome" }, { "Greeks", "Greece" }, { "Egyptians", "Egypt" } };

        void Present(FrontierLand land)
        {
            HashSet<string> lands = new HashSet<string>();
            for (int z = 0; z < land.Zones.Count; z++)
            {
                float size = 1 + Mathf.Log10(1000 * (float)land.Population(z, land.Year)); // a step more: whoever types it means the land
                Target t = new Target { Land = z };
                lands.Add(land.Zones[z].name);
                Add(land.Zones[z].name, "land", Finder.Kind.Firm, t, size);
                foreach (string other in Also(land.Zones[z].id)) Add(other, land.Zones[z].name, Finder.Kind.Firm, t, size);
            }

            // the country someone lives in may be a part of a land here
            foreach (string of in Countries)
            {
                int colon = of.IndexOf(':'), zone = land.ZoneOf(of.Substring(0, colon));
                foreach (string country in of.Substring(colon + 1).Split(','))
                {
                    int lat = country.LastIndexOf(' '), lon = country.LastIndexOf(' ', lat - 1);
                    Target t = new Target { Land = zone, Name = country.Substring(0, lon) };
                    t.Lon = float.Parse(country.Substring(lon + 1, lat - lon - 1), CultureInfo.InvariantCulture);
                    t.Lat = float.Parse(country.Substring(lat + 1), CultureInfo.InvariantCulture);
                    lands.Add(t.Name);
                    Add(t.Name, "in " + land.Zones[zone].name, Finder.Kind.Firm, t, 7.3f); // some ten millions, as most of them
                }
            }

            for (int c = 0; c < land.Cities.Count; c++)
                Add(land.Cities[c].name, "city, " + land.Zones[land.Tiles[land.Cities[c].tile].Zone].name, Finder.Kind.Firm, new Target { City = c }, 6 + land.Cities[c].weight);
            foreach (KeyValuePair<string, Func<IEnumerable<Pick>>> list in FrontierSearchables.Lists)
            {
                if (list.Key == "city" || list.Key == "zone") continue;
                Finder.Kind kind = Among(list.Key);
                string note = Said(list.Key);
                foreach (Pick p in list.Value() ?? Array.Empty<Pick>())
                {
                    // a land that steers something is found as the land; an idea of what holds also by the names it is known by
                    if (string.IsNullOrEmpty(p?.Name) || list.Key == "steers" && lands.Contains(p.Name)) continue;
                    string[] others = p.Also?.Split(new[] { " | " }, StringSplitOptions.RemoveEmptyEntries);
                    finder.Add(p.Name, note, kind, others, new Target { Pick = p }).Size = float.IsNaN(p.Steps) ? 0 : p.Steps;
                }
            }
        }

        void Add(string name, string note, Finder.Kind kind, Target t, float size) => finder.Add(name, note, kind, null, t).Size = size;

        /// <summary>What kind of thing a list of the present holds.</summary>
        static Finder.Kind Among(string list)
        {
            switch (list)
            {
                case "people": case "trade": case PersonState.Kind: return Finder.Kind.Person;
                case "goods": case "raw material": return Finder.Kind.Goods;
                case "famous": case "owner": return Finder.Kind.Famous;
                case "firm": case "company": case "steers": case "strait": case "passage": return Finder.Kind.Firm;
                case ChainMoat.Kind: return Finder.Kind.Last;
                default: return Finder.Kind.Other;
            }
        }

        /// <summary>A kind of thing in plain words.</summary>
        static string Said(string kind)
        {
            switch (kind)
            {
                case "event": return "could happen";
                case "path": return "give and take";
                case "strait": case "passage": return "sea passage";
                case "company": return "firm";
                case "famous": return "famous today";
                case "steers": return "who steers";
                case ChainMoat.Kind: return "hard to push out";
                case PersonState.Kind: return "a person today";
                default: return kind;
            }
        }

        /// <summary>Countries that stand inside a larger land: name, longitude and latitude of where its people live.</summary>
        static readonly string[] Countries =
        {
            "EU27:Germany 10.3 51,France 2.5 46.7,Italy 12.2 42.8,Spain -3.6 40.3,Poland 19.3 52,Netherlands 5.5 52.2,Belgium 4.5 50.8,Sweden 15.5 59.5,Austria 14.5 47.5,Greece 22.5 39.3,Portugal -8.2 39.6,Czechia 15.3 49.8,Hungary 19.4 47.1,Romania 25 45.9,Bulgaria 25 42.7,Denmark 9.5 56,Finland 26 62,Ireland -8 53.2,Slovakia 19.5 48.7,Croatia 16 45.5,Lithuania 24 55.3,Slovenia 14.9 46.1,Latvia 25 57,Estonia 25.5 58.7,Cyprus 33.2 35,Luxembourg 6.1 49.7,Malta 14.4 35.9",
            "REU:Turkey 33 39.5,Ukraine 31.3 49,Switzerland 8.2 46.9,Norway 9.8 60.5,Serbia 20.8 44.3,Kazakhstan 72 48,Uzbekistan 66 41,Belarus 28 53.5,Azerbaijan 48 40.4,Georgia 43.7 42,Armenia 44.7 40.3,Moldova 28.6 47.2,Albania 20 41.2,Bosnia and Herzegovina 17.8 44.2,North Macedonia 21.7 41.6,Kosovo 20.9 42.6,Montenegro 19.3 42.6,Iceland -20 64.3,Kyrgyzstan 74.5 42,Tajikistan 69.5 38.5,Turkmenistan 59.5 38.5",
            "AFR:Nigeria 7.5 9,Egypt 31.1 30,South Africa 28 -26.5,Kenya 37 -0.5,Ethiopia 39 9,Ghana -1.1 6.8,Morocco -7 33,Algeria 3 36,Tanzania 36 -5.5,Uganda 32.4 0.9,Democratic Republic of Congo 22 -4,Congo 15.2 -3.5,Sudan 32.5 15,Angola 14.5 -10,Mozambique 36 -17,Ivory Coast -5 6.8,Cameroon 11.5 4.8,Niger 7 13.7,Mali -7 13,Burkina Faso -1.7 12.4,Malawi 34.2 -14,Zambia 28 -14,Zimbabwe 30.5 -18.5,Senegal -16 14.6,Chad 16 12,Somalia 45 3,Guinea -11 10,Rwanda 29.9 -2,Benin 2.4 8,Burundi 29.9 -3.4,Tunisia 9.8 36,South Sudan 31 7,Togo 1 7.5,Sierra Leone -12 8.5,Libya 14 32.2,Central African Republic 19 5.5,Liberia -10 6.5,Mauritania -14 17.5,Eritrea 38.8 15.4,Namibia 17 -20,Gambia -15.9 13.4,Botswana 25.5 -24,Gabon 10.5 0,Lesotho 28 -29.5,Guinea-Bissau -15.2 12,Eswatini 31.4 -26.5,Madagascar 47 -19,Djibouti 42.9 11.6",
            "LAC:Argentina -60 -33,Colombia -74.5 5,Peru -76 -11,Venezuela -67 9.8,Chile -71 -34,Ecuador -79 -1.5,Guatemala -90.7 14.8,Bolivia -65.5 -17.5,Haiti -72.4 18.9,Dominican Republic -70.2 18.8,Cuba -79 22.3,Honduras -87 14.7,Paraguay -57 -25.3,Nicaragua -86 12.4,El Salvador -88.9 13.7,Costa Rica -84.1 9.9,Panama -79.8 8.9,Uruguay -56 -34,Jamaica -77.3 18.1,Puerto Rico -66.4 18.2,Trinidad and Tobago -61.3 10.5,Guyana -58.2 6.6,Suriname -55.4 5.6,Belize -88.6 17.3",
            "MEA:Iran 51.5 35,Iraq 44.4 33,Israel 34.9 32,United Arab Emirates 55 24.9,Yemen 44.5 14.5,Syria 37 35,Jordan 36 31.9,Lebanon 35.7 33.9,Palestine 35.2 32,Oman 58 23.3,Kuwait 47.9 29.3,Qatar 51.4 25.3,Bahrain 50.5 26.1",
            "SAS:Pakistan 72.5 31,Bangladesh 90.2 23.8,Afghanistan 68 34.5,Nepal 85 27.8,Sri Lanka 80.3 7.1,Bhutan 90 27.4",
            "SEA:Indonesia 110 -7.2,Philippines 121 14.8,Vietnam 106 20.8,Thailand 100.6 14.5,Myanmar 96 19,Malaysia 101.8 3.4,Cambodia 104.9 11.8,Laos 103 18,Brunei 114.8 4.8,Timor-Leste 125.7 -8.7",
            "OCE:Australia 149 -34,New Zealand 175 -38,Papua New Guinea 145 -6.5,Fiji 178 -17.9",
            "CHN:Hong Kong 114.1 22.5"
        };

        /// <summary>Goes to a country inside one of the lands as the box would (for a list of pictures); false if it is none of them.</summary>
        internal static bool Visit(string name)
        {
            foreach (string of in Countries)
            {
                int colon = of.IndexOf(':'), zone = FrontierRoot.Land.ZoneOf(of.Substring(0, colon));
                foreach (string country in of.Substring(colon + 1).Split(','))
                {
                    string[] at = country.Split(' ');
                    if (string.Join(" ", at, 0, at.Length - 2) != name || !FrontierPlaces.At(zone, float.Parse(at[at.Length - 2], CultureInfo.InvariantCulture), float.Parse(at[at.Length - 1], CultureInfo.InvariantCulture), out int tile, out Vector2 uv)) continue;
                    Pick pick = FrontierPlaces.Land(zone);
                    pick.Tile = tile;
                    pick.U = uv.x;
                    pick.V = uv.y;
                    FrontierState.Picked = FrontierPlaces.Call(pick, name);
                    FrontierPlaces.Go(pick.World, 1.1f, 1.8f, 38, FrontierView.Yaw);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Other words people use for a land.</summary>
        static string[] Also(string zone)
        {
            switch (zone)
            {
                case "USA": return new[] { "America", "USA", "US" };
                case "GBR": return new[] { "United Kingdom", "England", "UK" };
                case "EU27": return new[] { "Europe", "EU" };
                case "KOR": return new[] { "South Korea" };
                default: return Array.Empty<string>();
            }
        }

        /// <summary>Fills the hits with the names that fit best.</summary>
        void Find()
        {
            found = finder.Find(field.text, MaxHits);
            count = found.Count;
            chosen = 0;
            for (int i = 0; i < MaxHits; i++)
            {
                hits[i].Rect.gameObject.SetActive(i < count);
                if (i < count) Row(i);
            }

            nothing.gameObject.SetActive(count == 0);
            Size();
        }

        void Go(int i)
        {
            Finder.Entry e = i >= 0 && i < count ? found[i] : null;
            Target t = e?.Tag as Target;
            Close();
            count = 0;
            found.Clear();
            if (t == null) return;
            HudViews.Close();
            if (t.Body != null) CauseGraph.CgState.Choose(t.Body);
            else if (t.View != null) HudViews.Lead(t.View, null);
            // a law found while the graph is on the screen: to its stone
            else if (t.Law != null && CauseGraph.CgState.On && CauseGraph.CgBook.Current?.Of(t.Law.id) != null) CauseGraph.CgState.Choose(t.Law.id);
            else if (t.Law != null)
            {
                LawDesk.Show(null);
                LawDesk.Show(t.Law);
            }
            else if (t.Moment != null)
            {
                CausesLayer causes = CausesLayer.Current;
                causes.Select(null);
                causes.Select(t.Moment);
            }
            else if (t.Life != null) FigureTracker.Current.Follow(t.Life);
            else if (FrontierHud.Shown) Visit(t, e.Name);
            else
            {
                // what needs the present leads there first: a person and a trade stand in the Tree, all else on the map
                bool tree = t.Pick != null && (t.Pick.Kind == PersonState.Kind || t.Pick.Stand != null && (t.Pick.Data is ChainNet.Node || t.Pick.Data is ChainNet.Holder));
                HudViews.Lead(tree ? "why" : "where", () => Visit(t, e.Name));
            }
        }

        /// <summary>In the present: to a place, or to a thing, which is picked.</summary>
        void Visit(Target e, string name)
        {
            FrontierState.Placing = false;
            // a city, or a country inside one of the lands, has a place only on the map
            if (e.City >= 0 || e.Land >= 0 && !float.IsNaN(e.Lon)) FrontierMode.Now = Mode.Where;
            if (e.Land >= 0 && !float.IsNaN(e.Lon) && FrontierPlaces.At(e.Land, e.Lon, e.Lat, out int tile, out Vector2 uv))
            {
                Pick pick = FrontierPlaces.Land(e.Land);
                pick.Tile = tile;
                pick.U = uv.x;
                pick.V = uv.y;
                FrontierState.Picked = FrontierPlaces.Call(pick, name);
                FrontierPlaces.Go(pick.World, 1.1f, 1.8f, 38, FrontierView.Yaw);
            }
            else if (e.Land >= 0 && FrontierMode.Now != Mode.Where)
            {
                FrontierPlaces.Meet(FrontierPlaces.Land(e.Land));
            }
            else if (e.Land >= 0)
            {
                FrontierState.Picked = FrontierPlaces.Land(e.Land);
                FrontierPlaces.GoLand(e.Land);
            }
            else if (e.City >= 0)
            {
                FrontierState.Picked = FrontierPlaces.City(e.City);
                FrontierPlaces.GoCity(e.City);
            }
            else
            {
                // one is a person of today: from a past year of the Tree one goes to today, and comes back
                float year = FrontierState.Year;
                bool before = FrontierState.YearOf(year) < FrontierState.YearOf(FrontierState.Today), past = before && e.Pick.Kind == PersonState.Kind && FrontierMode.Now == Mode.Why;
                if (past)
                {
                    CameFrom = year;
                    FrontierState.Year = FrontierState.Today;
                }
                // the map's firms stand in no earlier year, their owners and the famous only near today; one that hangs in the Tree of the year shown is met there
                else if ((before && e.Pick.Kind == "company" || e.Pick.Kind is "owner" or "famous" && !FrontierSky.KnownIn(year)) && !(e.Pick.Data is ChainNet.Node) && (FrontierMode.Now == Mode.Where || FrontierMode.Words[(int)FrontierMode.Now]?.Find?.Invoke(e.Pick) == null))
                {
                    FrontierState.Year = FrontierState.Today;
                }

                if (e.Pick.Clicked != null) e.Pick.Clicked();
                else FrontierPlaces.Meet(e.Pick);
                // nobody came: the year stays, and there is nothing to come back from
                if (!past || PersonState.Self != null) return;
                Stay();
                FrontierState.Year = year;
            }
        }
    }

    /// <summary>Tells of a press on, and the pointer's coming to, a piece of the interface: a press, not a click, as the list is gone by the time the button comes up.</summary>
    internal sealed class FrontierPress : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerEnterHandler
    {
        public Action Pressed, Entered;

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => Pressed?.Invoke();
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => Entered?.Invoke();
    }
}
