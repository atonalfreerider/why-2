using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Frontier;
using Why.UI;

namespace Why.Personal
{
    /// <summary>
    /// "How you came here": the solid road behind the one head. One plate for each chapter of the life, whole and closed, as long as it lasted
    /// and as high as it was judged to be well off; only a thin cut parts two chapters, and the last one ends at the nape, so that past and ways
    /// ahead are one road through one mind. On a wide screen the road climbs from the lower left to the head, which stands large in the right
    /// third. A chapter whose level is not told keeps the height of the next one towards today, in steel.
    /// While the ways ahead are open its last plates stand dark behind the head; opened itself they light
    /// up, and on an upright screen they swing down below it. Words of a picture list: <c>chapter=N</c> (from 1, the oldest) or <c>none</c>.
    /// </summary>
    [GraphScenes(GraphScene.Personal)]
    public sealed class CameLayer : GraphLayer, ILifeView, ILifeCard, ILifeChecked
    {
        /// <summary>How long the whole road is: on a wide screen as much as fits it at the left of the head, on a tall one (where it goes
        /// down, in the same proportions) the measure its parts are taken from.</summary>
        const float WideLong = 26, Long = 70, Least = 2.4f, Cut = 0.22f, Rise = 18, InWays = 0.13f;

        sealed class Chapter
        {
            public PersonalProfile.LifeChapter Of;
            /// <summary>How high its plate stands, 0 to 1: its own level, or that of the next one towards today.</summary>
            public float High;
            public Vector3 A, B, DownA, DownB, ShownA, ShownB;
            public TextMeshProUGUI Title, Years;
            public RectTransform Lead;
            public Vector2 Mid;
            public float Glow = -1;
        }

        public override int Order => 46;

        readonly List<Chapter> chapters = new List<Chapter>();
        PersonalProfile of;
        Material material;
        PlateMesh plates;
        MeshRenderer drawn;
        Canvas canvas;
        CanvasGroup arrived;
        LifeCard card;
        bool built, open, upright;
        int hover = -1, picked = -1, layout = -1, seenCamera = -1;
        float came, there, laidCame = -1, laidThere = -1, past = 1, fold, laidFold = -1, above = 1, sheet = -1;
        int sheetLayout = -1;
        Vector3 nape;
        CameraPose home;
        bool dirty = true;

        public bool Ready => LifeDesk.Past != null && LifeDesk.Past.Timeline.Count > 0;

        public string Heading => "How you came here";

        /// <summary>Somewhere it is told how well off they were; without that the road is level and no word says that height means anything.</summary>
        static bool Levels => LifeDesk.Past.Timeline.Exists(c => c.EconomicLevel.HasValue);

        public string Sentence => !Ready ? LifeDesk.Past == null ? "" : "Your chapters: not told."
            : "One plate for each chapter, " + Lasted() +
              (!Levels ? "." : ScreenLayout.IsPortrait ? ", farther right where you were better off." : ", higher where you were better off.");

        /// <summary>A chapter whose end is not told has no length to show.</summary>
        static string Lasted() => LifeDesk.Past.Timeline.Exists(c => c.EndYear == null) ? "as long as is told" : "as long as it lasted";

        public string Small => !Ready ? "" : !Levels ? "How well off you were then is not told."
            : (ScreenLayout.IsPortrait ? "How far right is judged, not counted." : "The heights are judged, not counted.") +
              (LifeDesk.Past.Timeline.Exists(c => c.EconomicLevel == null) ? " Grey: not told." : "");

        public string[] Dates => null;

        public float At => 0;

        public float Aim => 0;

        public void Hold(float at)
        {
        }

        public void Let()
        {
        }

        /// <summary>On an upright screen, in units of its canvas: where the head hangs, counted from the top, and where the words at the foot begin.</summary>
        const float HeadUnder = 210, WordsOver = 116;

        /// <summary>How high the canvas of an upright screen of this shape is.</summary>
        static float High(float shape) => Mathf.Max(UiFactory.PortraitReference.y, UiFactory.PortraitReference.x / shape);

        public CameraPose Pose(float shape)
        {
            // as the road is laid (Arrange), also in a window that is nearly square
            if (ScreenLayout.IsPortrait)
            {
                // ten units of the canvas for one of the world; the head hangs so far under the top edge that the heading stands clear of it
                float high = High(shape);
                return new CameraPose { Target = new Vector3(13, (HeadUnder - high * 0.5f) / 10, 0), Yaw = 0, Pitch = 6, Distance = high / (10 * 0.8284f) };
            }

            // near enough that the head is large, and so far to its left that it stands in the right third with the road before it
            return new CameraPose { Target = new Vector3(-11, -4.8f, 0), Yaw = 6, Pitch = 9, Distance = 29 * Mathf.Max(1, 1.7778f / shape) };
        }

        public void Open()
        {
            open = true;
            dirty = true;
            if (arrived != null) arrived.alpha = 0;
        }

        public void Close()
        {
            open = false;
            picked = hover = -1;
            dirty = true;
            // the words and an open card fade where they stand (Tick)
            if (built) card.Hide();
        }

        public bool CloseCard()
        {
            if (card == null || !card.Open) return false;
            card.Hide();
            picked = -1;
            dirty = true;
            return true;
        }

        public void OpenCard()
        {
            if (built && chapters.Count > 0) Pick(picked < 0 ? chapters.Count - 1 : picked);
        }

        /// <summary>1 the later chapter, -1 the earlier; with none chosen yet the latest.</summary>
        public void Step(int up)
        {
            if (built && chapters.Count > 0) Pick(picked < 0 ? chapters.Count - 1 : Mathf.Clamp(picked + up, 0, chapters.Count - 1));
        }

        public override void Prepare(GraphContext ctx)
        {
        }

        public override void Upload(GraphContext ctx)
        {
            LifeDesk.Stand(LifePicture.Came, this);
            FrontierShots.Setting("chapter", word =>
            {
                if (word == "none") CloseCard();
                else if (built && int.TryParse(word, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n >= 1 && n <= chapters.Count) Pick(n - 1);
                else Debug.LogError("[Why] life shots: there is no chapter " + word);
            });
        }

        public IEnumerable<string> Problems()
        {
            if (Ready && (!built || !drawn.enabled)) yield return "the road that led here is not drawn";
        }

        // ------------------------------------------------------------------ building

        void Build()
        {
            built = true;
            of = LifeDesk.Past;
            var past = new List<PersonalProfile.LifeChapter>(of.Timeline);
            past.Sort((a, b) => a.Year != b.Year ? a.Year.CompareTo(b.Year) : a.Last().CompareTo(b.Last()));
            canvas = UiFactory.CreateCanvas("Came words", 38, transform);
            arrived = canvas.gameObject.AddComponent<CanvasGroup>();
            foreach (PersonalProfile.LifeChapter c in past)
            {
                var chapter = new Chapter { Of = c };
                chapter.Lead = UiFactory.Rect(canvas.transform, "Lead");
                var line = chapter.Lead.gameObject.AddComponent<Image>();
                line.color = new Color(0.55f, 0.66f, 0.9f, 0.45f);
                line.raycastTarget = false;
                chapter.Title = LifeBits.Words(canvas.transform, "Title", 16, FrontierUi.Plain, TextAlignmentOptions.Bottom);
                chapter.Title.textWrappingMode = TextWrappingModes.Normal;
                chapter.Title.overflowMode = TextOverflowModes.Ellipsis;
                chapter.Title.richText = false;
                chapter.Years = LifeBits.Words(canvas.transform, "Years", FrontierUi.Small, LifeBits.Steel, TextAlignmentOptions.Top);
                chapters.Add(chapter);
            }

            card = new LifeCard(canvas.transform, () => CloseCard());
            material = new Material(Shader.Find("Why/LfWayPlate"));
            plates = new PlateMesh(chapters.Count, "came");
            drawn = LifeBits.Stand(transform, "came", plates.Mesh, material);
            drawn.enabled = false;
            // from today backwards: what is not told keeps the height of what came after it; with nothing told the road lies level
            float high = 0.5f;
            for (int i = chapters.Count - 1; i >= 0; i--)
            {
                if (chapters[i].Of.EconomicLevel is float level)
                {
                    high = level;
                    break;
                }
            }
            for (int i = chapters.Count - 1; i >= 0; i--) chapters[i].High = high = chapters[i].Of.EconomicLevel ?? high;
            Arrange();
        }

        /// <summary>Takes the road away, to be built anew for another life (pictures of one of which little is told).</summary>
        void Drop()
        {
            if (canvas != null) Destroy(canvas.gameObject);
            if (drawn != null) Destroy(drawn.gameObject);
            OnDestroy();
            chapters.Clear();
            canvas = null;
            card = null;
            built = false;
            hover = picked = -1;
        }

        static int Years(PersonalProfile.LifeChapter c) => Mathf.Max(1, c.Last() - c.Year + 1);

        static string Span(PersonalProfile.LifeChapter c) => c.Last() > c.Year
            ? c.Year.ToString(CultureInfo.InvariantCulture) + " to " + c.Last().ToString(CultureInfo.InvariantCulture)
            : c.Year.ToString(CultureInfo.InvariantCulture);

        void Arrange()
        {
            layout = ScreenLayout.Version;
            upright = ScreenLayout.IsPortrait;
            Head head = LifeDesk.Head;
            nape = head?.Shape != null ? head.Root.TransformPoint(head.Shape.Nape) : new Vector3(-4.2f, -2.6f, 0);
            float sum = 0;
            foreach (Chapter c in chapters) sum += Years(c.Of);
            // a short chapter keeps a plate that can be seen and pointed at; every other is as long as its years
            float whole = upright ? Long : WideLong, least = Mathf.Min(Least, whole / chapters.Count), rest = whole, years = sum;
            var small = new bool[chapters.Count];
            for (bool more = true; more;)
            {
                more = false;
                for (int i = 0; i < chapters.Count; i++)
                {
                    int of = Years(chapters[i].Of);
                    if (small[i] || rest * of / years >= least) continue;
                    small[i] = more = true;
                    rest -= least;
                    years -= of;
                }
            }
            float last = chapters[chapters.Count - 1].High;
            // the road goes down from the nape itself, so that every year has the same length
            float x = nape.x, y = nape.y;
            // and ends above the words at the foot, on a shorter screen as well
            float down = Mathf.Min(50, (High((float)ScreenLayout.Width / Mathf.Max(1, ScreenLayout.Height)) - HeadUnder - WordsOver) / 10 + y);
            for (int i = chapters.Count - 1; i >= 0; i--)
            {
                Chapter c = chapters[i];
                float length = small[i] ? least : rest * Years(c.Of) / years;
                float high = Mathf.Clamp(nape.y + (c.High - last) * Rise, LifeDesk.Ground + 0.4f, 9);
                c.B = new Vector3(x, high, 0);
                x -= length;
                c.A = new Vector3(x + Cut, high, 0);
                if (i == chapters.Count - 1) c.B = nape;

                // on an upright screen the past goes down below the head; better off stands farther to the right
                float tall = length * down / whole, across = -12.5f + Mathf.Clamp01(c.High) * 11;
                // the latest leaves the nape itself, as it does lying down
                c.DownB = i == chapters.Count - 1 ? nape : new Vector3(across, y, 0);
                y -= tall;
                c.DownA = new Vector3(across, y + Cut * 1.6f, 0);
            }

            // behind the head of the ways ahead it is drawn short, so that the last three chapters are seen to end before the screen does
            float near = 0;
            for (int i = chapters.Count - 1; i >= Mathf.Max(0, chapters.Count - 3); i--) near += (i == chapters.Count - 1 ? nape.x : chapters[i].B.x) - chapters[i].A.x + Cut;
            past = Mathf.Min(1, (upright ? 6.5f : 11.5f) / Mathf.Max(1, near));
            laidCame = -1;
            dirty = true;
            home = Pose((float)ScreenLayout.Width / Mathf.Max(1, ScreenLayout.Height));
            // a sheet on an upright screen, a narrow card on a wide one
            if (card.Open && picked >= 0) Pick(picked);
        }

        // ------------------------------------------------------------------ a frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            LifePicture picture = LifeDesk.Picture;
            if (built && of != LifeDesk.Past) Drop();
            bool here = Ready && (picture == LifePicture.Came || picture == LifePicture.Ways);
            float dt = GraphTime.Delta;
            if (built && !open && canvas.gameObject.activeSelf)
            {
                card.Tick(dt);
                arrived.alpha = Mathf.MoveTowards(arrived.alpha, 0, dt * 4);
                if (arrived.alpha <= 0) canvas.gameObject.SetActive(false);
            }

            if (!here)
            {
                if (!built || !drawn.enabled) return;
                // the road behind draws back into the nape
                there = Mathf.MoveTowards(there, 0, dt / 0.6f);
                if (there > 0) Lay(dt);
                else
                {
                    there = 0;
                    drawn.enabled = false;
                }

                return;
            }

            if (!built) Build();
            if (layout != ScreenLayout.Version)
            {
                // a window drawn narrower or wider: the first view goes with it
                bool atHome = open && LifeBits.Bound(rig, home);
                Arrange();
                if (atHome) rig.FlyTo(home, 0.9f);
            }

            if (!drawn.enabled)
            {
                drawn.enabled = true;
                came = open ? 1 : 0;
                there = 0;
                laidCame = -1;
            }

            there = Mathf.MoveTowards(there, 1, dt / 0.8f);
            came = Mathf.MoveTowards(came, open ? 1 : 0, dt / 1.2f);
            // upright, the road folds up above the sheet of the card
            fold = Mathf.MoveTowards(fold, open && upright && card.Open ? 1 : 0, dt / 0.4f);
            if (open) Input(rig);
            Lay(dt);
            if (!open) return;
            if (!canvas.gameObject.activeSelf)
            {
                canvas.gameObject.SetActive(true);
                dirty = true;
            }

            card.Tick(dt);
            // the titles come when the road lies still
            float seen = Mathf.MoveTowards(arrived.alpha, rig.Flying || came < 0.98f ? 0 : 1, dt * 5);
            if (seen != arrived.alpha) arrived.alpha = seen;
            if (!dirty && rig.Version == seenCamera) return;
            dirty = false;
            seenCamera = rig.Version;
            Place(rig.Cam);
        }

        /// <summary>The plates, anew only while one of them brightens, falls back or swings.</summary>
        void Lay(float dt)
        {
            bool moved = came != laidCame || there != laidThere || fold != laidFold;
            for (int i = 0; i < chapters.Count; i++)
            {
                Chapter c = chapters[i];
                float want = open ? i == picked ? 1.45f : i == hover ? 1.25f : 0.92f : InWays;
                float glow = c.Glow < 0 ? want : Mathf.MoveTowards(c.Glow, want, dt * 1.4f);
                moved |= glow != c.Glow;
                c.Glow = glow;
            }

            // a sheet that has come or changed, a window that was turned: how short the road folds is measured anew
            if (fold > 0 && (sheet != card.Panel.sizeDelta.y || sheetLayout != layout))
            {
                sheet = card.Panel.sizeDelta.y;
                sheetLayout = layout;
                above = Above(GraphRoot.Instance.Rig.Goal);
                moved = true;
            }

            if (!moved) return;
            laidCame = came;
            laidThere = there;
            laidFold = fold;
            float squeeze = fold > 0 ? Mathf.Lerp(1, above, LifeBits.Smooth(fold)) : 1;
            float short_ = Mathf.Lerp(past, 1, LifeBits.Smooth(came));
            float out_ = LifeBits.Smooth(there);
            float swing = upright ? LifeBits.Smooth(came) : 0;
            var side = new Vector3(0, Mathf.Sin(8 * Mathf.Deg2Rad), Mathf.Cos(8 * Mathf.Deg2Rad));
            for (int i = 0; i < chapters.Count; i++)
            {
                Chapter c = chapters[i];
                Vector3 from = c.A, to = c.B, downA = c.DownA, downB = c.DownB;
                from.x = nape.x + (from.x - Cut - nape.x) * short_ + Cut;
                to.x = nape.x + (to.x - nape.x) * short_;
                downA.y = nape.y + (downA.y - nape.y) * squeeze;
                downB.y = nape.y + (downB.y - nape.y) * squeeze;
                c.ShownA = downA;
                c.ShownB = downB;
                Vector3 a = Vector3.Lerp(from, downA, swing), b = Vector3.Lerp(to, downB, swing);
                a = Vector3.LerpUnclamped(nape, a, out_);
                b = Vector3.LerpUnclamped(nape, b, out_);
                // turned to the eye a plate takes less of the light than one seen from above
                Color colour = c.Of.EconomicLevel.HasValue ? new Color(0.10f, 0.30f, 1f) : new Color(0.30f, 0.36f, 0.46f);
                colour.a = c.Glow * Mathf.Lerp(1, 1.5f, swing);
                Vector3 along = (b - a).normalized;
                // flat to the eye where it goes down, a road seen from a little above where it goes along
                Vector3 broad = Vector3.Slerp(side, Vector3.right, swing);
                Vector3 up = Vector3.Cross(broad, along).normalized;
                if (swing > 0.5f && up.z > 0) up = -up;
                // behind the head of the ways ahead a narrow dark road; opened, broad enough to read
                float half = Mathf.Lerp(Mathf.Lerp(1.3f, 2.6f, came), 1.1f, swing);
                // one road: its plates neither drift nor open gaps, no light runs over what has happened
                plates.Lay(i, a, b, half, half, broad, up, Mathf.Lerp(Mathf.Lerp(0.8f, 1.5f, came), 0.8f, swing), 0.22f, colour, new Vector4(0, LifeBits.Chance(i, 7), 0, 0));
            }

            plates.Apply();
            dirty = true;
        }

        /// <summary>
        /// How much of its height the road that goes down may keep so that all of it stands above the card's sheet, seen from where the camera
        /// rests or is flying to, never from a place on its way.
        /// </summary>
        float Above(CameraPose from)
        {
            Vector2 size = UiFactory.CanvasSize;
            float top = Matter.SpaceChain.Project(nape, from, size.x, size.y).y;
            float foot = Matter.SpaceChain.Project(new Vector3(nape.x, chapters[0].DownA.y, 0), from, size.x, size.y).y;
            float room = LifeFrame.SheetFoot + card.Panel.sizeDelta.y + 14;
            return foot >= room ? 1 : Mathf.Clamp((top - room) / Mathf.Max(1, top - foot), 0.12f, 1);
        }

        void Place(Camera cam)
        {
            Vector2 size = ((RectTransform)canvas.transform).rect.size;
            float scale = canvas.scaleFactor;
            for (int i = 0; i < chapters.Count; i++)
            {
                Chapter c = chapters[i];
                c.Mid = LifeBits.OnCanvas(cam, canvas, upright ? (c.ShownA + c.ShownB) * 0.5f : (c.A + c.B) * 0.5f);
                c.Title.alignment = upright ? TextAlignmentOptions.BottomLeft : TextAlignmentOptions.Bottom;
                c.Years.alignment = upright ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Top;
                c.Years.text = Span(c.Of);
                c.Title.text = c.Of.Title;
                bool marked = i == hover || i == picked;
                c.Title.color = marked ? Color.white : FrontierUi.Plain;
                // one size pointed at or not: a title breaks its lines the same way (colour says which is marked)
                c.Title.fontSize = (upright ? 15 : 16) + LifeBits.Extra;
                c.Years.fontSize = FrontierUi.Small + LifeBits.Extra;
                c.Years.color = marked ? FrontierUi.Plain : LifeBits.Steel;
            }

            if (upright) Upright(cam, size);
            else Along(cam, size, scale);
        }

        /// <summary>From the middle of a plate that lies along to where its title stands over it, and to its years under it.</summary>
        static readonly Vector3 Over = new Vector3(0, 0.9f, 1.4f), Below = new Vector3(0, -2.0f, -2.4f);

        /// <summary>Along the road: titles over the plates long enough to carry them, the years under them.</summary>
        void Along(Camera cam, Vector2 size, float scale)
        {
            float taken = float.MinValue, back = BackOfHead(cam);
            // an open card lies over the road: a title it would cut through is left out
            Rect covered = default;
            if (card.Open)
            {
                card.Panel.GetWorldCorners(corners);
                covered = Rect.MinMaxRect(corners[0].x / scale, corners[0].y / scale, corners[2].x / scale, corners[2].y / scale);
            }
            for (int i = 0; i < chapters.Count; i++)
            {
                Chapter c = chapters[i];
                Vector2 a = LifeBits.OnCanvas(cam, canvas, c.A), b = LifeBits.OnCanvas(cam, canvas, c.B);
                float wide = b.x - a.x;
                Vector2 over = LifeBits.OnCanvas(cam, canvas, (c.A + c.B) * 0.5f + Over);
                Vector2 under = LifeBits.OnCanvas(cam, canvas, (c.A + c.B) * 0.5f + Below);
                bool marked = i == hover || i == picked;
                bool titled = wide >= 92 || marked;
                c.Title.enabled = titled;
                c.Lead.gameObject.SetActive(false);
                if (titled)
                {
                    // a title breaks to the breadth of its plate, and is wider only where one word needs it
                    float room = wide - 10;
                    foreach (string word in c.Of.Title.Split(' ')) room = Mathf.Max(room, Mathf.Min(260, HudKit.Measure(c.Title, word).x + 8));
                    Vector2 words = HudKit.Measure(c.Title, c.Title.text, room);
                    float high = Mathf.Min(words.y, c.Title.fontSize * 5);
                    float x = Mathf.Clamp(over.x, room * 0.5f + 8, size.x - room * 0.5f - 8);
                    // the words of the latest stop short of the head: no word on a face
                    if (i == chapters.Count - 1) x = Mathf.Min(x, back - words.x * 0.5f - 6);
                    float y = over.y + 4;
                    // a title wider than its plate that reaches over a neighbour's stands clear above that one
                    for (int j = i - 1; j <= i + 1; j += 2)
                    {
                        if (j < 0 || j >= chapters.Count || wide - 8 >= room) continue;
                        Vector2 from = LifeBits.OnCanvas(cam, canvas, chapters[j].A), to = LifeBits.OnCanvas(cam, canvas, chapters[j].B);
                        if (x - room * 0.5f + 4 > to.x || x + room * 0.5f - 4 < from.x) continue;
                        y = Mathf.Max(y, LifeBits.OnCanvas(cam, canvas, (chapters[j].A + chapters[j].B) * 0.5f + Over).y + 4);
                    }

                    LifeBits.Put(c.Title, new Vector2(0.5f, 0), new Vector2(x, y), new Vector2(room, high));
                    if (card.Open && covered.Overlaps(new Rect(x - words.x * 0.5f, y, words.x, high))) c.Title.enabled = false;
                }

                Vector2 box = HudKit.Measure(c.Years, c.Years.text);
                string years = c.Years.text;
                // where the whole span does not fit under its plate, the year it began
                if (box.x > wide - 4)
                {
                    years = c.Of.Year.ToString(CultureInfo.InvariantCulture);
                    c.Years.text = years;
                    box = HudKit.Measure(c.Years, years);
                }

                bool fits = under.x - box.x * 0.5f > taken + 8;
                c.Years.enabled = fits || marked;
                if (fits) taken = under.x + box.x * 0.5f;
                LifeBits.Put(c.Years, new Vector2(0.5f, 1), under, box);
            }

            // a title that is marked lies over no other
            int top = picked >= 0 ? picked : hover;
            if (top < 0) return;
            for (int i = 0; i < chapters.Count; i++)
            {
                if (i != top && chapters[i].Title.enabled && Meet(chapters[top].Title, chapters[i].Title)) chapters[i].Title.enabled = false;
            }
        }

        readonly Vector3[] corners = new Vector3[4];

        /// <summary>Where the back of the head begins on the canvas; with no head, nowhere.</summary>
        float BackOfHead(Camera cam)
        {
            Head head = LifeDesk.Head;
            if (head?.Shape?.Mesh == null) return float.MaxValue;
            Bounds b = head.Shape.Mesh.bounds;
            float least = float.MaxValue;
            for (int k = 0; k < 4; k++)
            {
                var corner = new Vector3(b.min.x, (k & 1) == 0 ? b.min.y : b.max.y, (k & 2) == 0 ? b.min.z : b.max.z);
                // the skull is round: its outline, not the corner of its box
                least = Mathf.Min(least, LifeBits.OnCanvas(cam, canvas, head.Root.TransformPoint(Vector3.Lerp(corner, new Vector3(b.min.x, b.center.y, b.center.z), 0.5f))).x);
            }

            return least;
        }

        /// <summary>Whether the words of two titles lie over each other: a box is as broad as its plate, its words often far narrower.</summary>
        static bool Meet(TextMeshProUGUI a, TextMeshProUGUI b)
        {
            RectTransform at = a.rectTransform, bt = b.rectTransform;
            Vector2 d = at.anchoredPosition - bt.anchoredPosition;
            float broad = HudKit.Measure(a, a.text, at.sizeDelta.x).x + HudKit.Measure(b, b.text, bt.sizeDelta.x).x;
            return Mathf.Abs(d.x) < broad * 0.5f && d.y < bt.sizeDelta.y && -d.y < at.sizeDelta.y;
        }

        /// <summary>Below the head: beside each plate its years and its title, pushed apart where the plates are short.</summary>
        void Upright(Camera cam, Vector2 size)
        {
            float left = 0;
            foreach (Chapter c in chapters) left = Mathf.Max(left, LifeBits.OnCanvas(cam, canvas, c.DownB + new Vector3(1.5f, 0, 0)).x);
            left += 16;
            float wide = size.x - left - HudKit.PortraitMargin;
            // the list begins under the head, where its neck ends
            float ceiling = LifeBits.OnCanvas(cam, canvas, chapters[chapters.Count - 1].DownB).y;
            Head head = LifeDesk.Head;
            if (head?.Shape?.Mesh != null) ceiling = LifeBits.OnCanvas(cam, canvas, head.Root.TransformPoint(0, head.Shape.Mesh.bounds.min.y, 0)).y - 8;
            float floor = card.Open ? LifeFrame.SheetFoot + card.Panel.sizeDelta.y + 4 : 110;
            float high = Mathf.Min(58, (ceiling - floor) / chapters.Count);
            bool two = high >= 52;
            for (int i = chapters.Count - 1; i >= 0; i--)
            {
                Chapter c = chapters[i];
                float y = Mathf.Min(c.Mid.y, ceiling - high * 0.5f);
                // never below the foot: those below come later and find their room
                y = Mathf.Max(y, floor + high * (i + 0.5f));
                ceiling = y - high * 0.5f;
                float title = two ? 36 : 19;
                c.Title.enabled = high >= 30 || i == hover || i == picked;
                c.Title.textWrappingMode = two ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
                c.Years.enabled = true;
                LifeBits.Put(c.Years, new Vector2(0, 0), new Vector2(left, y + (two ? 8 : 1)), new Vector2(wide, 18));
                c.Years.alignment = TextAlignmentOptions.BottomLeft;
                c.Title.alignment = TextAlignmentOptions.TopLeft;
                LifeBits.Put(c.Title, new Vector2(0, 1), new Vector2(left, y + (two ? 8 : 1)), new Vector2(wide, title));
                c.Lead.gameObject.SetActive(true);
                Vector2 end = LifeBits.OnCanvas(cam, canvas, (c.ShownA + c.ShownB) * 0.5f + new Vector3(1.25f, 0, 0));
                LifeBits.Line(c.Lead, end + new Vector2(2, 0), new Vector2(left - 5, y + (two ? 8 : 1)), 1.5f);
            }
        }

        // ------------------------------------------------------------------ input

        Vector2 pressed, pointed = new Vector2(-1, -1);
        bool pressing;

        void Input(CameraRig rig)
        {
            if (!PointerInput.Available) return;
            Vector2 p = PointerInput.Position;
            if (p != pointed)
            {
                pointed = p;
                int over = HudKit.PointerOverUi() ? -1 : Under(rig.Cam, p);
                if (over != hover)
                {
                    hover = over;
                    dirty = true;
                }
            }

            if (PointerInput.PressedThisFrame)
            {
                pressing = !HudKit.PointerOverUi();
                pressed = p;
            }

            if (!PointerInput.ReleasedThisFrame || !pressing) return;
            pressing = false;
            if ((p - pressed).magnitude > 8 * LabelSystem.UiScale) return;
            int under = Under(rig.Cam, p);
            if (under < 0 || under == picked && card.Open) CloseCard();
            else Pick(under);
        }

        /// <summary>Whether a place of the screen lies on the letters of words that are written there now, with a little room round them.</summary>
        static bool OnWords(TextMeshProUGUI t, Vector2 screen)
        {
            if (!t.enabled) return false;
            Bounds b = t.textBounds;
            // the canvas lies over the screen, so a place of it is a place of the screen
            Vector2 low = t.rectTransform.TransformPoint(b.min), high = t.rectTransform.TransformPoint(b.max);
            float room = 6 * LabelSystem.UiScale;
            return screen.x > low.x - room && screen.x < high.x + room && screen.y > low.y - room && screen.y < high.y + room;
        }

        /// <summary>The chapter under a place of the screen, by its title, its years or its plate, -1 none.</summary>
        int Under(Camera cam, Vector2 screen)
        {
            // words stand on top of everything, so they are asked first
            if (arrived != null && arrived.alpha > 0.5f)
            {
                for (int i = 0; i < chapters.Count; i++)
                {
                    if (OnWords(chapters[i].Title, screen) || OnWords(chapters[i].Years, screen)) return i;
                }
            }

            int best = -1;
            float nearest = float.MaxValue;
            // along, a plate is taken on all of its face, from where its title stands down to its years
            Vector3 middle = upright ? Vector3.zero : (Over + Below) * 0.5f;
            for (int i = 0; i < chapters.Count; i++)
            {
                Chapter c = chapters[i];
                Vector2 a = cam.WorldToScreenPoint(upright ? c.ShownA : c.A + middle), b = cam.WorldToScreenPoint(upright ? c.ShownB : c.B + middle), along = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(screen - a, along) / Mathf.Max(1, along.sqrMagnitude));
                float far = (screen - a - along * t).magnitude, reach = 30 * LabelSystem.UiScale;
                if (!upright)
                {
                    Vector3 mid = (c.A + c.B) * 0.5f;
                    reach = Mathf.Max(reach, 0.4f * Vector2.Distance(cam.WorldToScreenPoint(mid + Over), cam.WorldToScreenPoint(mid + Below)));
                }

                if (far >= reach || far >= nearest) continue;
                nearest = far;
                best = i;
            }

            return best;
        }

        void Pick(int i)
        {
            picked = i;
            dirty = true;
            sheet = -1;
            PersonalProfile.LifeChapter c = chapters[i].Of;
            // a list asks for it in the same frame in which the picture opens
            canvas.gameObject.SetActive(true);
            float extra = LifeBits.Extra;
            card.Clear();
            card.Add(c.Title.Length > 0 ? c.Title : Span(c), LifeCard.TitleSize, Color.white, 0);
            card.Add(string.IsNullOrEmpty(c.Location) ? Span(c) : Span(c) + " · " + c.Location, FrontierUi.Small + 1 + extra, LifeBits.Steel, 6);
            card.Add(c.Summary, LifeCard.TextSize + extra, FrontierUi.Plain, 10);
            if (c.EconomicLevel == null) card.Add("How high you stood then: not told.", LifeCard.TextSize + extra, LifeBits.Steel, 10);
            if (c.CausalEffects.Count > 0) card.Add("What it brought", FrontierUi.Small + 1 + extra, LifeBits.Steel, 14);
            for (int k = 0; k < c.CausalEffects.Count && k < 4; k++) card.Add(c.CausalEffects[k], LifeCard.TextSize + extra, FrontierUi.Plain, k == 0 ? 4 : 6);
            card.Show();
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (plates?.Mesh != null) Destroy(plates.Mesh);
        }
    }
}
