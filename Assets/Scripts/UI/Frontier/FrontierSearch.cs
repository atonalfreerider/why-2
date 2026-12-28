using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    /// <summary>
    /// The box that finds things by name: lands, cities, and whatever the parts of the frontier have put on
    /// <see cref="FrontierSearchables"/>. A slash or a click opens it, two letters show up to seven hits, Enter goes to the first
    /// (or the one the arrows chose) and picks it, Escape closes it.
    /// </summary>
    internal sealed class FrontierSearch
    {
        const int MaxHits = 7;
        const float Width = 300f, BoxHeight = 36f, RowHeight = 34f;

        sealed class Entry
        {
            public string Name, Folded, Note;

            /// <summary>Its other names; null where it has none.</summary>
            public string[] Others;

            public Pick Pick;
            public int City = -1, Land = -1;

            /// <summary>What could happen or once did: it comes after the places and people of the same name.</summary>
            public bool Late;
            public float Lon = float.NaN, Lat;

            /// <summary>A law's title and whose it is, for the order among laws; null for all else.</summary>
            public string Title, Author;

            /// <summary>
            /// How large it is, in steps of ten as everything here: people of a land or a city, thousands of dollars of an owner or a
            /// company, followers of a star. Among names that fit as well the largest comes first.
            /// </summary>
            public float Size;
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
        readonly List<Entry> entries = new List<Entry>();
        readonly Entry[] found = new Entry[MaxHits];
        readonly float[] fits = new float[MaxHits];
        readonly UiFade listFade;
        int count, chosen, openedFrame;
        float closed;
        bool shielding, slash, down, up, leave, enter, escapeHeld, enterHeld, beside;
        Keyboard heard;

        public bool Open { get; private set; }

        /// <summary>The list of hits is down: what stands in its place steps back.</summary>
        public static bool Listing { get; private set; }

        public FrontierSearch(RectTransform parent)
        {
            Listing = false;
            box = FrontierUi.Glass(parent, "Search");
            RectTransform area = UiFactory.Rect(box, "Text area").Fill(16, 2, 40, 2);
            area.gameObject.AddComponent<RectMask2D>();
            hint = HudKit.Line(area, "Hint", "Find a land, a city, a name", 15, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Left);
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

            nothing = HudKit.Line(list, "Nothing", "Nobody here by that name", 15, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Left);
            listFade = new UiFade(list.gameObject, 0, 8, true);
            // no name peeks out from under them
            LabelSystem.KeepClear(UiFactory.Rect(box, "Clear").Fill(-12, -12, -12, -12));
            LabelSystem.KeepClear(UiFactory.Rect(list, "Clear").Fill(-12, -12, -12, -12));
        }

        /// <summary>It stands left of the help and tour buttons, whose words change.</summary>
        static float Aside => Hud.ButtonsReach + 12;

        /// <summary>Half of what the three ways to see take in the middle of the top, with some air.</summary>
        const float HalfOfWays = 160;

        /// <summary>The narrowest the box gets.</summary>
        const float Least = 110;

        /// <summary>How wide the box may be beside them: on a screen as square as a tablet's it grows short.</summary>
        float Room => Mathf.Clamp(across * 0.5f - HalfOfWays - Aside, Least, Width);

        /// <summary>In a window squarer still the three ways move out of the middle by this much, for the box beside them.</summary>
        internal static float Lack(float across) => Mathf.Max(0, Least - (across * 0.5f - HalfOfWays - Aside));

        string Hint => beside && Room < 210 ? "Find" : "Find a place, a name";
        float across;

        public void Layout(Vector2 size, bool portrait, float safeTop)
        {
            beside = !portrait;
            across = size.x;
            float width = portrait ? size.x - 2 * HudKit.PortraitMargin - 236 : Room;
            if (portrait) HudKit.PlaceTopLeft(box, HudKit.PortraitMargin, HudKit.PortraitMargin + safeTop - 3, new Vector2(width, BoxHeight));
            else box.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Aside, -20), new Vector2(width, BoxHeight));
            FrontierUi.Solid(box, portrait);
            // the list lies over whatever card stands, and a wide one would show through it
            FrontierUi.Solid(list, true);
            hint.text = Hint;
            key.gameObject.SetActive(!portrait);
            float wide = portrait ? size.x - 2 * HudKit.PortraitMargin : Width;
            if (portrait) HudKit.PlaceTopLeft(list, HudKit.PortraitMargin, HudKit.PortraitMargin + safeTop + BoxHeight + 2, new Vector2(wide, 40));
            else list.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Aside, -20 - BoxHeight - 6), new Vector2(wide, 40));
            for (int i = 0; i < MaxHits; i++)
            {
                HudKit.PlaceTopLeft(hits[i].Rect, 6, 6 + i * RowHeight, new Vector2(wide - 12, RowHeight));
                hits[i].Note.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(200, 24));
                HudKit.PlaceTopLeft(hits[i].Name.rectTransform, 12, 5, new Vector2(wide - 190, 24));
            }

            HudKit.PlaceTopLeft(nothing.rectTransform, 18, 10, new Vector2(wide - 36, 24));
            Size();
        }

        /// <summary>The list is as high as its hits.</summary>
        void Size() => list.sizeDelta = new Vector2(list.sizeDelta.x, 12 + Mathf.Max(1, count) * RowHeight + (count == 0 ? 10 : 0));

        // ------------------------------------------------------------------ opening and closing

        void Begin()
        {
            if (Open) return;
            Open = Listing = true;
            openedFrame = Time.frameCount;
            count = 0;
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

        void Typed(char c) => slash |= c == '/' && FrontierHud.Shown && !HudKit.TypingInField();

        /// <summary>Some systems send no text while no field has the focus: there the key counts, unless the keyboard has another sign on it.</summary>
        static bool Slashed(Keyboard kb)
        {
            if (!kb.slashKey.wasPressedThisFrame || kb.shiftKey.isPressed || HudKit.TypingInField()) return false;
            string sign = kb.slashKey.displayName;
            return sign == null || sign.Length != 1 || sign[0] == '/';
        }

        public void Tick(float dt)
        {
            if (beside && box.anchoredPosition.x != -Aside)
            {
                box.anchoredPosition = new Vector2(-Aside, box.anchoredPosition.y);
                box.sizeDelta = new Vector2(Room, BoxHeight);
                hint.text = Hint;
                list.anchoredPosition = new Vector2(-Aside, list.anchoredPosition.y);
            }

            Keyboard kb = FrontierHud.Shown ? Keyboard.current : null;
            Hear(kb);
            if (kb != null && !Open && Slashed(kb)) slash = true;
            if (slash)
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
        }

        // ------------------------------------------------------------------ names

        /// <summary>All that can be found, the most asked-for kinds first; asked for each time the box opens, as the parts' lists may grow.</summary>
        void Gather()
        {
            entries.Clear();
            FrontierLand land = FrontierRoot.Land;
            if (land == null) return;
            for (int z = 0; z < land.Zones.Count; z++)
            {
                float size = 1 + Mathf.Log10(1000 * (float)land.Population(z, land.Year)); // a step more: whoever types it means the land
                Add(land.Zones[z].name, "land", land: z).Size = size;
                foreach (string other in Also(land.Zones[z].id)) Add(other, land.Zones[z].name, land: z).Size = size;
            }

            // the country someone lives in may be a part of a land here
            foreach (string of in Countries)
            {
                int colon = of.IndexOf(':'), zone = land.ZoneOf(of.Substring(0, colon));
                foreach (string country in of.Substring(colon + 1).Split(','))
                {
                    int lat = country.LastIndexOf(' '), lon = country.LastIndexOf(' ', lat - 1);
                    Entry e = Add(country.Substring(0, lon), "in " + land.Zones[zone].name, land: zone);
                    e.Size = 7.3f; // some ten millions, as most of them
                    e.Lon = float.Parse(country.Substring(lon + 1, lat - lon - 1), CultureInfo.InvariantCulture);
                    e.Lat = float.Parse(country.Substring(lat + 1), CultureInfo.InvariantCulture);
                }
            }

            for (int c = 0; c < land.Cities.Count; c++)
                Add(land.Cities[c].name, "city, " + land.Zones[land.Tiles[land.Cities[c].tile].Zone].name, city: c).Size = 6 + land.Cities[c].weight;
            foreach (KeyValuePair<string, Func<IEnumerable<Pick>>> list in FrontierSearchables.Lists)
            {
                if (list.Key == "city" || list.Key == "zone") continue;
                foreach (Pick p in list.Value() ?? Array.Empty<Pick>())
                {
                    if (string.IsNullOrEmpty(p?.Name)) continue;
                    Entry e = Add(p.Name, Said(list.Key), p);
                    e.Late = list.Key == "event" || list.Key == "path";
                    e.Size = float.IsNaN(p.Steps) ? 0 : p.Steps;
                    if (p.Also != null)
                    {
                        e.Folded = Fold(p.Name + " | " + p.Also);
                        e.Others = p.Also.Split(new[] { " | " }, StringSplitOptions.RemoveEmptyEntries);
                    }

                    // a law is found by its name, its title and who found it, and says whose it is
                    if (p.Data is Why.Laws.Law law)
                    {
                        e.Name = Why.Laws.LawUi.Plain(law.name);
                        e.Folded = Fold(e.Name + " | " + Why.Laws.LawUi.Plain(law.title) + " | " + law.who);
                        string whose = Whose(law.who);
                        e.Note = whose.Length > 0 ? "law, " + whose : "law";
                        e.Title = Fold(law.title);
                        e.Author = Fold(whose);
                    }
                }
            }
        }

        /// <summary>Whose a law is, short enough to stand beside its name: all who are named, else the first and the year.</summary>
        static string Whose(string who)
        {
            if (string.IsNullOrEmpty(who) || who.Length <= 26) return who ?? "";
            int end = who.Length;
            foreach (string cut in new[] { ";", ",", " and ", " & " })
            {
                int at = who.IndexOf(cut, StringComparison.Ordinal);
                if (at > 0 && at < end) end = at;
            }

            string first = who.Substring(0, end);
            System.Text.RegularExpressions.Match year = System.Text.RegularExpressions.Regex.Match(who, "1[0-9]{3}|20[0-9]{2}");
            if (year.Success && first.IndexOf(year.Value, StringComparison.Ordinal) < 0) first += " " + year.Value;
            return first.Length <= 26 ? first : "";
        }

        /// <summary>Of two laws that fit as well, the one whose title bears the word, or whose first author it is.</summary>
        static int Bears(Entry e, string q) => e.Title == null ? -1 : (e.Title.Contains(q) ? 1 : 0) + (e.Author.StartsWith(q, StringComparison.Ordinal) ? 1 : 0);

        static bool Before(Entry a, float fitA, Entry b, float fitB, string q) => fitA > fitB || fitA == fitB && b.Title != null && Bears(a, q) > Bears(b, q);

        /// <summary>A kind of thing in plain words.</summary>
        static string Said(string kind)
        {
            switch (kind)
            {
                case "event": return "what if?";
                case "path": return "give and take";
                case "strait": return "sea passage";
                case PersonState.Kind: return "a person";
                default: return kind;
            }
        }

        Entry Add(string name, string note, Pick pick = null, int land = -1, int city = -1)
        {
            Entry e = new Entry { Name = name, Folded = Fold(name), Note = note, Pick = pick, Land = land, City = city };
            entries.Add(e);
            return e;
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
                case "USA": return new[] { "America", "USA" };
                case "GBR": return new[] { "United Kingdom", "England", "UK" };
                case "EU27": return new[] { "Europe", "EU" };
                case "KOR": return new[] { "South Korea" };
                default: return Array.Empty<string>();
            }
        }

        /// <summary>Lower case without accents.</summary>
        static string Fold(string s)
        {
            bool plain = true;
            foreach (char c in s) plain &= c < 128;
            if (plain) return s.ToLowerInvariant();
            StringBuilder b = new StringBuilder(s.Length);
            foreach (char c in s.Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(char.ToLowerInvariant(c));
            return b.ToString();
        }

        /// <summary>
        /// How well a name fits the letters (NaN: not at all). A family name is as good as a first name: what counts is that a word
        /// begins with them, and then how large the thing is. The very beginning is worth one step, letters inside a word come after
        /// all of these, and what could happen after the things and people.
        /// </summary>
        static float Fit(Entry e, string q)
        {
            int at = e.Folded.IndexOf(q, StringComparison.Ordinal);
            if (at < 0) return float.NaN;
            bool word = at == 0 || e.Folded[at - 1] == ' ' || e.Folded[at - 1] == '-' || e.Folded.IndexOf(" " + q, StringComparison.Ordinal) >= 0;
            return e.Size + (at == 0 ? 1 : 0) - (word ? 0 : 20) - (e.Late ? 20 : 0);
        }

        /// <summary>What stands beside a name: what it is; where the letters are only in another name of it, that one, if it is short enough to stand there.</summary>
        static string Beside(Entry e, string q)
        {
            if (e.Others == null || Fold(e.Name).Contains(q)) return e.Note;
            return Array.Find(e.Others, o => o.Length <= 26 && Fold(o).Contains(q)) ?? e.Note;
        }

        /// <summary>Fills the hits with the names that fit best; of two that fit as well, the one gathered first.</summary>
        void Find()
        {
            count = 0;
            chosen = 0;
            string q = Fold(field.text.Trim());
            if (q.Length >= 2)
            {
                foreach (Entry e in entries)
                {
                    float fit = Fit(e, q);
                    if (float.IsNaN(fit) || count == MaxHits && !Before(e, fit, found[MaxHits - 1], fits[MaxHits - 1], q)) continue;
                    int at = Mathf.Min(count, MaxHits - 1);
                    for (; at > 0 && Before(e, fit, found[at - 1], fits[at - 1], q); at--) (fits[at], found[at]) = (fits[at - 1], found[at - 1]);
                    (fits[at], found[at]) = (fit, e);
                    count = Mathf.Min(count + 1, MaxHits);
                }
            }

            for (int i = 0; i < MaxHits; i++)
            {
                hits[i].Rect.gameObject.SetActive(i < count);
                if (i >= count) continue;
                hits[i].Name.text = found[i].Name;
                string note = Beside(found[i], q);
                hits[i].Note.text = note;
                // the name takes all the room its note leaves
                hits[i].Name.rectTransform.sizeDelta = new Vector2(hits[i].Rect.sizeDelta.x - 36 - HudKit.Measure(hits[i].Note, note).x, 24);
            }

            nothing.gameObject.SetActive(count == 0);
            // a law's name and whose it is, a line of the next six months, or an idea of what holds, are longer than a place's: the list grows for them on a wide screen
            bool grows = false;
            for (int i = 0; i < count; i++) grows |= found[i].Pick?.Data is Why.Laws.Law || found[i].Pick?.Kind == Why.Laws.MonthsLayer.Kind || Why.Laws.WinsLayer.Its(found[i].Pick);
            if (beside) Widen(grows ? 440 : Width);
            Size();
        }

        void Widen(float wide)
        {
            if (list.sizeDelta.x == wide) return;
            list.sizeDelta = new Vector2(wide, list.sizeDelta.y);
            for (int i = 0; i < MaxHits; i++)
            {
                hits[i].Rect.sizeDelta = new Vector2(wide - 12, RowHeight);
                hits[i].Note.rectTransform.sizeDelta = new Vector2(Mathf.Max(200, wide - 200), 24);
                if (i < count) hits[i].Name.rectTransform.sizeDelta = new Vector2(wide - 48 - HudKit.Measure(hits[i].Note, hits[i].Note.text).x, 24);
            }
        }

        void Go(int i)
        {
            Entry e = i >= 0 && i < count ? found[i] : null;
            Close();
            count = 0;
            if (e == null) return;
            FrontierState.Placing = false;
            // a city, or a country inside one of the lands, has a place only on the map
            if (e.City >= 0 || e.Land >= 0 && !float.IsNaN(e.Lon)) FrontierMode.Now = Mode.Where;
            if (e.Land >= 0 && !float.IsNaN(e.Lon) && FrontierPlaces.At(e.Land, e.Lon, e.Lat, out int tile, out Vector2 uv))
            {
                Pick pick = FrontierPlaces.Land(e.Land);
                pick.Tile = tile;
                pick.U = uv.x;
                pick.V = uv.y;
                FrontierState.Picked = FrontierPlaces.Call(pick, e.Name);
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
            else if (e.Pick.Clicked != null)
            {
                e.Pick.Clicked(); // a law has no place: its card opens where one is
            }
            else
            {
                FrontierPlaces.Meet(e.Pick);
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
