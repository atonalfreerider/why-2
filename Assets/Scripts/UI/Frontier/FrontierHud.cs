using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    /// <summary>
    /// The frontier's interface. Top left: what one is looking at, in one sentence, and the way back up. Bottom: five questions,
    /// the year, and the one white button that places the viewer. Right: the card of what is picked. Top: a box to look things up.
    /// It takes the screen while the camera is at the frontier and gives it back to the clock's own HUD when it leaves. The sea's
    /// ruler (left edge) and the panel for placing oneself (right edge) belong to other parts.
    /// </summary>
    public sealed class FrontierHud : GraphModule
    {
        /// <summary>Over the clock's HUD (40), under the tour's panel (50).</summary>
        const int SortingOrder = 42;

        /// <summary>The shade behind bare words lies over the scene's labels and under every panel.</summary>
        const int ShadeOrder = 5;

        /// <summary>What a card or the panel for placing takes from the right of a wide screen.</summary>
        const float RightColumn = 404f;

        /// <summary>The frontier has the screen: the clock's title, legend, bar and readouts step aside.</summary>
        public static bool Shown { get; private set; }

        /// <summary>After the pointer (70), so a click is known before the panels react.</summary>
        public override int Order => 75;

        GraphRoot root;
        Canvas canvas;
        RectTransform canvasRect;
        UiFade fade, shadeFade;
        FrontierReadout readout;
        FrontierLensBar lenses;
        FrontierLeverRow levers;
        float taken;
        FrontierModeBar modes;
        FrontierYearBar years;
        FrontierCardPanel card;
        FrontierSearch search;
        FrontierPointerName pointerName;
        int layoutVersion = -1;
        Vector2 laidOut;
        bool loaded, cardWasOpen;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            Shown = false;
            FrontierUi.Forget();
            canvas = UiFactory.CreateCanvas("Frontier HUD", SortingOrder, transform);
            canvasRect = (RectTransform)canvas.transform;
            RectTransform content = UiFactory.Rect(canvasRect, "Content").Fill();

            // built while active so every text can be measured; the fades come afterwards
            RectTransform shade = UiFactory.Rect(UiFactory.CreateCanvas("Frontier shade", ShadeOrder, transform).transform, "Shade").Fill();
            card = new FrontierCardPanel(content);
            readout = new FrontierReadout(content, shade, root);
            lenses = new FrontierLensBar(content, shade);
            levers = new FrontierLeverRow(content);
            modes = new FrontierModeBar(content);
            years = new FrontierYearBar(content);
            search = new FrontierSearch(content);
            pointerName = new FrontierPointerName(content);
            fade = new UiFade(content.gameObject, 0, 2.2f, true);
            shadeFade = new UiFade(shade.gameObject, 0, 2.2f, false);
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            // the ground layer empties the shared state as it uploads: listen only from here on
            loaded = true;
            FrontierState.Year = FrontierState.Today;
            readout.Listen();
            lenses.Listen();
            card.Listen();
            // laid out before it is wanted, not in the middle of the flight here
            Layout(UiFactory.CanvasSize);
        }

        void OnDestroy()
        {
            Shown = false;
            search?.Leave();
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }

        /// <summary>The camera is at the frontier, or on its way there.</summary>
        static bool Here() => FrontierRoot.Here;

        void Update()
        {
            if (!loaded) return;
            bool here = Here();
            if (here != Shown)
            {
                Shown = here;
                fade.Show(here);
                // in a headset the shade would hang in the room as a film
                shadeFade.Show(here && !PointerInput.IsXr);
                if (!here)
                {
                    search.Leave();
                    FrontierState.Picked = null;
                    FrontierState.Placing = false;
                }
            }

            // the number keys ask the five questions here; a tour keeps them for itself
            if (!root.TourActive) root.AllowPresetKeys = !here;
            Keyboard kb = Keyboard.current;
            if (!here || kb == null || search.Open || HudKit.TypingInField()) return;
            lenses.Keys(kb);
            modes.Keys(kb);
            if (kb.digit0Key.wasPressedThisFrame) FrontierReadout.World();
            // the pointer lets go of the pick by itself; over the field of all work the key closes the field alone. With no card open it stops the
            // placing, and after that, near the ground of the map with nothing picked, it leads back to the whole of it
            if (!kb.escapeKey.wasPressedThisFrame || cardWasOpen || PersonState.Choosing || chose) return;
            if (FrontierState.Placing) FrontierState.Placing = false;
            else if (FrontierMode.Now == Mode.Where && FrontierState.Picked == null && !FrontierWalk.Running && !Hud.SheetUp && root.CurrentPreset?.Id == FrontierRoot.View &&
                     FrontierRoot.Distance < 0.6f * root.CurrentPreset.Pose().Distance)
                FrontierPlaces.GoWorld();
        }

        /// <summary>Whether the field of all work was open when this frame ended: the key that closes it must not reach further.</summary>
        bool chose;

        void LateUpdate()
        {
            chose = PersonState.Choosing;
            float dt = GraphTime.Delta;
            fade.Tick(dt);
            shadeFade.Tick(dt);
            if (!loaded || fade.Alpha <= 0 && !Shown)
            {
                if (loaded) pointerName.Rest();
                return;
            }

            // on the frame the screen changes the canvas still has its old size; its scaler's new one is known
            Vector2 size = canvasRect.rect.size;
            if (layoutVersion != ScreenLayout.Version) Layout(size = UiFactory.CanvasSize);
            else if (size != laidOut || taken != levers.Takes) Layout(size);

            FrontierPlaces.Arrive();
            Camera cam = root.Rig.Cam;
            readout.Tick(dt, card.Title);
            levers.Tick(dt);
            lenses.Tick(dt);
            modes.Tick(dt);
            years.Tick(dt, card.Edge);
            search.Tick(dt);
            card.Tick(dt, root.Rig, canvas.scaleFactor);
            // no name is written over the card or the panel for placing
            float free = ScreenLayout.IsPortrait || !card.Open && !FrontierState.Placing ? size.x : size.x - RightColumn;
            pointerName.Tick(dt, canvas.scaleFactor, free, readout.Reach);
            cardWasOpen = card.Open;
        }

        void Layout(Vector2 size)
        {
            laidOut = size;
            layoutVersion = ScreenLayout.Version;
            bool portrait = ScreenLayout.IsPortrait;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float bottom, out float top);
            taken = levers.Takes;
            readout.Layout(size, portrait, top, bottom + taken);
            lenses.Layout(size, portrait, bottom);
            levers.Layout(size, portrait, bottom);
            modes.Layout(size, portrait, top);
            years.Layout(size, portrait, bottom);
            search.Layout(size, portrait, top);
            card.Layout(size, portrait, bottom + taken);
        }
    }

    /// <summary>Small shapes drawn once, so nothing needs a picture.</summary>
    internal enum FrontierMark
    {
        Disc,
        Ring,

        /// <summary>A loose handful of grains: what has not happened.</summary>
        Grain,

        Play,
        Pause,

        /// <summary>A line with soft sides, to be stretched and turned.</summary>
        Thread,

        /// <summary>The same line seen only near its two ends: it leads from one thing to another without crossing the picture between.</summary>
        Ends,

        /// <summary>A bar from the grey of who owns little to gold, pale grey at its middle (FrontierLaw.Wealth), to be stretched.</summary>
        Ramp
    }

    /// <summary>What the frontier's panels share: greys, glass, shade behind bare words, and the small marks.</summary>
    internal static class FrontierUi
    {
        public static readonly Color Bright = Color.white;
        public static readonly Color Plain = GraphStyle.Text;
        public static readonly Color Quiet = Color.Lerp(GraphStyle.TextDim, GraphStyle.Text, 0.55f);

        /// <summary>The smallest type.</summary>
        public const float Small = 14f;

        const int Cell = 64;

        static readonly Vector3[] grains =
        {
            new Vector3(-0.05f, 0.05f, 0.24f), new Vector3(0.52f, 0.30f, 0.17f), new Vector3(-0.55f, 0.36f, 0.16f), new Vector3(0.28f, -0.48f, 0.19f),
            new Vector3(-0.42f, -0.42f, 0.17f), new Vector3(0.10f, 0.68f, 0.13f), new Vector3(0.74f, -0.16f, 0.12f), new Vector3(-0.80f, -0.06f, 0.11f)
        };

        /// <summary>The last box of every text: a card is laid out again five times a second while the year runs, and few of its words change.</summary>
        static readonly Dictionary<TextMeshProUGUI, (string text, float width, float size, Vector2 box)> boxes = new Dictionary<TextMeshProUGUI, (string, float, float, Vector2)>();

        static Sprite[] marks;
        static Sprite footShade, cornerShade, patch, ramp, footBand, headBand;
        static Material halo;

        /// <summary>How many clickable things of the interface the pointer is over.</summary>
        public static int Pointed;

        /// <summary>The hand shows over a thing one can click; <paramref name="changed"/> hears of it too.</summary>
        public static void Clickable(GameObject thing, Action<bool> changed = null)
        {
            bool over = false;
            thing.AddComponent<HoverRelay>().Changed = on =>
            {
                if (on == over) return;
                over = on;
                Pointed += on ? 1 : -1;
                changed?.Invoke(on);
            };
        }

        /// <summary>Dark glass, opaque enough to read on over gold ground.</summary>
        public static RectTransform Glass(Transform parent, string name) => HudKit.FramedPanel(parent, name, 0.97f, true);

        /// <summary>On a phone the panels lie over the sea's ruler, and white type shines through any glass.</summary>
        public static void Solid(RectTransform glass, bool solid)
        {
            Image fill = glass.Find("Fill").GetComponent<Image>();
            Color c = fill.color;
            c.a = solid ? 1 : 0.97f;
            fill.color = c;
        }

        /// <summary>A sheet of its own for things that move every frame, so the still ones are not built again with them.</summary>
        public static RectTransform Sheet(Transform parent, string name)
        {
            RectTransform sheet = UiFactory.Rect(parent, name).Fill();
            sheet.gameObject.AddComponent<Canvas>();
            return sheet;
        }

        public static Image Picture(Transform parent, string name, FrontierMark mark, Color color, float size)
        {
            Image image = UiFactory.Rect(parent, name).gameObject.AddComponent<Image>();
            image.sprite = Mark(mark);
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = new Vector2(size, size);
            return image;
        }

        /// <summary>Text on the bare scene: a dark edge round every letter keeps it readable over bright ground.</summary>
        public static TextMeshProUGUI Bare(TextMeshProUGUI text)
        {
            if (halo == null)
            {
                halo = new Material(text.fontSharedMaterial) { name = "Frontier HUD halo" };
                // the pair of keywords a build always holds (TextMesh Pro's own drop shadow uses it)
                halo.EnableKeyword("OUTLINE_ON");
                halo.EnableKeyword("UNDERLAY_ON");
                halo.SetFloat(ShaderUtilities.ID_OutlineWidth, 0);
                halo.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, 0.75f));
                halo.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0);
                halo.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0);
                halo.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.55f);
                halo.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
                ShaderUtilities.UpdateShaderRatios(halo);
            }

            text.fontSharedMaterial = halo;
            return text;
        }

        /// <summary>Shade that rises from the foot of the screen and is gone at its top edge.</summary>
        public static Image FootShade(Transform parent) =>
            Shade(parent, "Shade", footShade ??= Gradient("Foot shade", 4, 64, (x, y) => Mathf.Pow(1 - y, 1.5f)));

        /// <summary>A band across the foot or the head of the screen, dense over the larger part of it and then gone: for words over a crowd.</summary>
        public static Image Band(Transform parent, bool head)
        {
            Image image = Shade(parent, "Band", head
                ? headBand ??= Gradient("Head band", 4, 64, (x, y) => Mathf.SmoothStep(1, 0, Mathf.Clamp01((0.7f - y) / 0.7f)))
                : footBand ??= Gradient("Foot band", 4, 64, (x, y) => Mathf.SmoothStep(1, 0, Mathf.Clamp01((y - 0.55f) / 0.45f))));
            image.enabled = false;
            return image;
        }

        /// <summary>Shade that spreads from the top left corner.</summary>
        public static Image CornerShade(Transform parent) => Shade(parent, "Shade", cornerShade ??= Gradient("Corner shade", 64, 64, (x, y) =>
            Mathf.SmoothStep(1, 0, Mathf.Clamp01(new Vector2(Mathf.Max(0, x - 0.3f) / 0.7f, Mathf.Max(0, 0.6f - y) / 0.6f).magnitude))));

        /// <summary>A soft dark patch behind one line of text over the scene: no edge, so it is no panel.</summary>
        public static Image Patch(Transform parent)
        {
            patch ??= Gradient("Patch", 64, 64, (x, y) =>
            {
                float dx = Mathf.Max(0, Mathf.Abs(x - 0.5f) - 0.04f) / 0.46f, dy = Mathf.Max(0, Mathf.Abs(y - 0.5f) - 0.04f) / 0.46f;
                return Mathf.SmoothStep(1, 0, Mathf.Sqrt(dx * dx + dy * dy));
            }, 30);
            Image image = Shade(parent, "Patch", patch);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.5f;
            return image;
        }

        static Image Shade(Transform parent, string name, Sprite sprite)
        {
            Image image = UiFactory.Rect(parent, name).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = new Color(GraphStyle.Background.r, GraphStyle.Background.g, GraphStyle.Background.b, 0.9f);
            image.raycastTarget = false;
            return image;
        }

        static Sprite Gradient(string name, int w, int h, Func<float, float, float> alpha, float border = 0)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++) px[y * w + x] = new Color(1, 1, 1, alpha((x + 0.5f) / w, (y + 0.5f) / h));
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * border);
        }

        /// <summary>The bar of the key: its colour is its own, so it has a texture of its own.</summary>
        static Sprite Ramp()
        {
            const int w = 128;
            Texture2D tex = new Texture2D(w, 1, TextureFormat.RGBA32, false) { name = "Frontier ramp", wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < w; x++)
            {
                float along = x / (w - 1f);
                tex.SetPixel(x, 0, FrontierLaw.Wealth(along < 0.5f ? Mathf.Lerp(0.3f, 2, 2 * along) : Mathf.Lerp(2, 3, 2 * along - 1)));
            }

            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, 1), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        }

        /// <summary>A new scene has texts of its own.</summary>
        public static void Forget() => boxes.Clear();

        /// <summary>The narrowest box that breaks a text into no more lines than the width asks for, so no word is left alone on a line.</summary>
        public static Vector2 Balanced(TextMeshProUGUI t, float width)
        {
            if (boxes.TryGetValue(t, out (string text, float width, float size, Vector2 box) last) && last.text == t.text && last.width == width && last.size == t.fontSize) return last.box;
            Vector2 box = Box(t, width);
            boxes[t] = (t.text, width, t.fontSize, box);
            return box;
        }

        static Vector2 Box(TextMeshProUGUI t, float width)
        {
            Vector2 whole = HudKit.Measure(t, t.text, width);
            float line = HudKit.Measure(t, "Ag").y;
            if (whole.y < line * 1.5f) return whole;
            float low = width * 0.5f, high = width;
            for (int i = 0; i < 7; i++)
            {
                float mid = (low + high) * 0.5f;
                if (HudKit.Measure(t, t.text, mid).y > whole.y + 1) low = mid;
                else high = mid;
            }

            return new Vector2(Mathf.Ceil(high) + 2, whole.y);
        }

        /// <summary>All marks lie in one texture, so a panel of them is one draw.</summary>
        public static Sprite Mark(FrontierMark mark)
        {
            if (mark == FrontierMark.Ramp) return ramp != null ? ramp : ramp = Ramp();
            if (marks != null) return marks[(int)mark];
            int n = (int)FrontierMark.Ends + 1;
            Texture2D tex = new Texture2D(Cell * n, Cell, TextureFormat.RGBA32, true)
            {
                name = "Frontier marks", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
            };
            Color32[] px = new Color32[Cell * n * Cell];
            for (int y = 0; y < Cell; y++)
            {
                for (int x = 0; x < Cell * n; x++)
                {
                    int k = x / Cell;
                    Vector2 p = new Vector2((x - k * Cell + 0.5f) / Cell * 2 - 1, (y + 0.5f) / Cell * 2 - 1);
                    bool thread = (FrontierMark)k >= FrontierMark.Thread;
                    float a = Mathf.Clamp01(0.5f - Outside((FrontierMark)k, p) * (thread ? 1.5f : Cell * 0.5f));
                    // clear at the ends (a thread's cell is cut to its middle half), faint on the way over what lies between
                    float end = Mathf.Clamp01(4 * p.x * p.x);
                    if (thread) a *= (FrontierMark)k == FrontierMark.Ends ? end * end : Mathf.Lerp(0.55f, 1, end);
                    px[y * Cell * n + x] = new Color(1, 1, 1, a);
                }
            }

            tex.SetPixels32(px);
            tex.Apply(true, true);
            marks = new Sprite[n];
            for (int k = 0; k < n; k++)
            {
                // a thread runs through its whole cell: cut it short of its neighbour
                float cut = (FrontierMark)k >= FrontierMark.Thread ? 16 : 0;
                marks[k] = Sprite.Create(tex, new Rect(k * Cell + cut, 0, Cell - 2 * cut, Cell), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            }

            return marks[(int)mark];
        }

        /// <summary>How far a point of the cell (-1..1) lies outside a shape; negative inside.</summary>
        static float Outside(FrontierMark mark, Vector2 p)
        {
            switch (mark)
            {
                case FrontierMark.Disc: return p.magnitude - 0.8f;
                case FrontierMark.Ring: return Mathf.Abs(p.magnitude - 0.74f) - 0.1f;
                case FrontierMark.Grain:
                    float near = 1;
                    foreach (Vector3 g in grains) near = Mathf.Min(near, (p - new Vector2(g.x, g.y)).magnitude - g.z);
                    return near;
                case FrontierMark.Play:
                    // the right-pointing side's normal
                    return Mathf.Max(-0.5f - p.x, Vector2.Dot(p - new Vector2(0.78f, 0), new Vector2(0.5f, Mathf.Sign(p.y) * 0.866f)));
                case FrontierMark.Pause: return Mathf.Max(Mathf.Abs(Mathf.Abs(p.x) - 0.36f) - 0.17f, Mathf.Abs(p.y) - 0.66f);
                default: return Mathf.Abs(p.y);
            }
        }
    }

    /// <summary>A word one can click: no box, it only gets brighter under the pointer.</summary>
    internal sealed class FrontierWord
    {
        const float PadX = 6f, Height = 26f;

        public readonly RectTransform Rect;
        public readonly TextMeshProUGUI Text;

        /// <summary>What a click does; null leaves plain text.</summary>
        public Action Act
        {
            get => act;
            set
            {
                act = value;
                hit.raycastTarget = value != null || shields;
                if (value == null) Hovered = false;
            }
        }

        /// <summary>Even as plain text it keeps the pointer from what lies behind it: a word just clicked often is one.</summary>
        public bool Shields
        {
            set
            {
                shields = value;
                hit.raycastTarget = act != null || value;
            }
        }

        /// <summary>How far beyond its letters a word takes a finger or the pointer, up and down.</summary>
        public float Reach
        {
            set => hit.raycastPadding = new Vector4(0, -value, 0, -value);
        }

        public Color Rest;
        readonly Image hit;
        Action act;
        bool hovered, shields;
        float lit;

        public bool Hovered
        {
            get => hovered;
            private set
            {
                if (hovered == value) return;
                hovered = value;
                FrontierUi.Pointed += value ? 1 : -1;
            }
        }

        public FrontierWord(Transform parent, string name, string text, float size, Color rest, Action click)
        {
            Rest = rest;
            Rect = UiFactory.Rect(parent, name);
            hit = Rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = true;
            Button button = Rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                HudKit.ReleaseSelection();
                act?.Invoke();
            });
            Rect.gameObject.AddComponent<HoverRelay>().Changed = on => Hovered = on && act != null;
            Text = FrontierUi.Bare(HudKit.Line(Rect, "Text", text, size, rest, FontStyles.Normal, TextAlignmentOptions.Center));
            Text.rectTransform.Fill();
            Act = click;
            Fit();
        }

        /// <summary>Sizes the word to its text; returns the width of the letters alone.</summary>
        public float Fit()
        {
            float w = HudKit.Measure(Text, Text.text).x;
            Rect.sizeDelta = new Vector2(w + 2 * PadX, Height);
            return w;
        }

        /// <summary>Puts the word's first letter at x and its middle y below the top left corner of its parent; returns the end of its letters.</summary>
        public float Place(float x, float y)
        {
            float w = Fit();
            HudKit.PlaceTopLeft(Rect, x - PadX, y - Height * 0.5f, Rect.sizeDelta);
            return x + w;
        }

        public void Show(bool show)
        {
            if (Rect.gameObject.activeSelf != show) Rect.gameObject.SetActive(show);
        }

        public void Tick(float dt)
        {
            lit = Mathf.MoveTowards(lit, hovered ? 1 : 0, dt * 9);
            Color c = Color.Lerp(Rest, FrontierUi.Bright, lit);
            c.a = Rest.a;
            if (Text.color != c) Text.color = c;
        }
    }

    /// <summary>The name of what the pointer is over, beside it, and the hand that says it can be picked.</summary>
    internal sealed class FrontierPointerName
    {
        static readonly string[] Hand =
        {
            ".....##.........",
            "....#oo#........",
            "....#oo#........",
            "....#oo#........",
            "....#oo#........",
            "....#oo###......",
            "....#oo#oo###...",
            "....#oo#oo#oo##.",
            ".##.#oo#oo#oo#o#",
            "#oo##oooooooo#o#",
            "#ooo#oooooooooo#",
            ".#oo#oooooooooo#",
            "..#oooooooooooo#",
            "..#oooooooooooo#",
            "...#ooooooooooo#",
            "...#oooooooooo#.",
            "....#ooooooooo#.",
            "....#oooooooo#..",
            ".....#ooooooo#..",
            ".....#########.."
        };

        readonly RectTransform holder;
        readonly TextMeshProUGUI name;
        readonly UiFade fade;
        Texture2D hand;
        string kind, shownName;
        int zone = -2, owned = int.MinValue;
        bool pointing;
        Vector2 size;

        /// <summary>Where the name begins and where it ends below, canvas units: what is said of the thing goes under it.</summary>
        internal static float Left { get; private set; }

        internal static float Foot { get; private set; }

        /// <summary>How broad and high what is said under the name is, set by who says it; zero: nothing.</summary>
        internal static Vector2 Under;

        public FrontierPointerName(Transform parent)
        {
            holder = UiFactory.Rect(FrontierUi.Sheet(parent, "Pointer"), "Name");
            FrontierUi.Patch(holder).rectTransform.Fill(-22, -12, -22, -12);
            name = FrontierUi.Bare(HudKit.Line(holder, "Words", "", 16, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.Left));
            name.rectTransform.Fill();
            name.richText = false;
            fade = new UiFade(holder.gameObject, 0, 9f, false);
        }

        /// <summary>
        /// A few words for a thing: its name; for a person also where. A land seen from afar tells how many people it is, and the ground
        /// of the land one is in what they own there: the two things there are to know about land.
        /// </summary>
        void Name(Pick over, bool ground)
        {
            FrontierLand land = FrontierRoot.Land;
            bool counted = !ground && over.Kind == "zone" && over.Zone >= 0;
            // under the question of power a land's share of it, under the others its people
            bool power = counted && FrontierState.Lens == Why.Frontier.Lens.Power && FrontierRoot.Measure != Measure.People;
            int here = !counted ? int.MinValue : power ? PowerWords.Key(over.Zone, true, false, 0) + 2 * FrontierState.YearOf(FrontierState.Year) : FrontierState.YearOf(FrontierState.Year);
            double dollars = 0;
            if (ground)
            {
                dollars = land.Wealth(over.Zone, FrontierLaw.GroundRank(land.Rank(over.Tile, land.Scaled(over.Tile, over.U, over.V)).x));
                // a new text only for another two figures
                here = Mathf.RoundToInt(FrontierLaw.Money(dollars) * 30);
            }

            if (over.Kind == kind && over.Name == shownName && over.Zone == zone && here == owned) return;
            kind = over.Kind;
            shownName = over.Name;
            zone = over.Zone;
            owned = here;
            if (ground) name.text = (dollars < 0 ? "people here owe \u2248" : "people here own \u2248") + FrontierLaw.Money(Math.Abs(dollars), 2);
            else if (counted) name.text = power ? PowerWords.Pointed(zone) : shownName + ", " + FrontierReadout.Crowd(land, zone, FrontierState.Year);
            else if (kind == "person" && zone >= 0) name.text = shownName + ", " + land.Zones[zone].name;
            else if (over.Data is FrontierSky.Star star) name.text = shownName + " " + FrontierLaw.Short(star.Millions * 1e6, 3);
            else if (over.Data is FrontierSky.Owner owner) name.text = shownName + " " + FrontierLaw.Money(owner.Billions * 1e9, 3);
            else name.text = shownName + ChainMoat.Beside(over);
            size = HudKit.Measure(name, name.text);
        }

        /// <param name="right">How far to the right a name may run.</param>
        public void Tick(float dt, float scale, float right, Reach reach)
        {
            Pick over = FrontierPicks.Hovered;
            Pick picked = FrontierState.Picked;
            int focus = FrontierRoot.FocusTile;
            bool ground = over != null && over.Kind == "zone" && reach >= Reach.Land && focus >= 0 && FrontierRoot.Land.Tiles[focus].Zone == over.Zone;
            // what is picked already has its card
            bool known = over != null && !ground && picked != null && over.Kind == picked.Kind && over.Name == picked.Name && over.Zone == picked.Zone && reach < Reach.City;
            // while one person is open the others keep their names: a tip would stay over their rivers
            bool another = over != null && over.Kind == "person" && FrontierPersonLayer.Shown > 0.5f && over.Data != picked?.Data;
            bool show = over != null && !known && !another && !FrontierSky.Named(over) && over.Named?.Invoke() != true && !string.IsNullOrEmpty(over.Name) && !PointerInput.Pressed && !FrontierPointer.Mute;
            fade.Show(show);
            if (show) Name(over, ground);
            Point(over != null && !PointerInput.Pressed || FrontierUi.Pointed > 0);
            fade.Tick(dt);
            if (fade.Alpha <= 0) return;
            Vector2 at = PointerInput.Position / Mathf.Max(scale, 1e-4f);
            float x = at.x + 20 + size.x > right - HudKit.Gap ? at.x - 14 - size.x : at.x + 20, up = 4;
            if (x < HudKit.Gap)
            {
                // no room on either side (a window held upright): over the pointer, as far to the left as it takes
                x = Mathf.Max(HudKit.Gap, Mathf.Min(at.x + 20, right - HudKit.Gap - size.x));
                up = 26;
            }

            // not on a name of the picture, neither the line nor what may be said under it: beside the pointer as ever, else under it, else
            // further off, else all of it on the other side
            float other = x > at.x ? at.x - 14 - Mathf.Max(size.x, Under.x) : at.x + 20;
            bool free = false;
            foreach (float side in new[] { x, other })
            {
                if (free || side < HudKit.Gap || side + Mathf.Max(size.x, Under.x) > right - HudKit.Gap && side != x) continue;
                foreach (float way in new[] { up, -24, up + 24, -48, Under.y + 24, -72, -96, Under.y + 48 })
                {
                    float foot = at.y + way - (Under.y > 0 ? 11 + Under.y : 0.5f * size.y), high = at.y + way + 0.5f * size.y - foot;
                    if (GraphRoot.Instance.Labels.Meets(new Rect(side * scale, foot * scale, Mathf.Max(size.x, Under.x) * scale, high * scale))) continue;
                    (x, up, free) = (side, way, true);
                    break;
                }
            }

            Left = Mathf.Round(x);

            Foot = Mathf.Round(at.y + up - 11);
            holder.Place(Vector2.zero, new Vector2(0, 0.5f), new Vector2(Left, Mathf.Round(at.y + up)), size);
        }

        /// <summary>The interface is away: the system's own arrow again.</summary>
        public void Rest() => Point(false);

        void Point(bool on)
        {
            if (on == pointing || PointerInput.IsXr) return;
            pointing = on;
            if (on && hand == null) hand = DrawHand();
            Cursor.SetCursor(on ? hand : null, on ? new Vector2(6, 1) : Vector2.zero, CursorMode.Auto);
        }

        static Texture2D DrawHand()
        {
            const int side = 32;
            Texture2D tex = new Texture2D(side, side, TextureFormat.RGBA32, false) { name = "Frontier hand" };
            Color32[] px = new Color32[side * side];
            for (int y = 0; y < Hand.Length; y++)
            {
                for (int x = 0; x < Hand[y].Length; x++)
                {
                    char c = Hand[y][x];
                    if (c != '.') px[(side - 1 - y) * side + x] = c == 'o' ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255);
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
