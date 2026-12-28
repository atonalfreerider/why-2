using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The picture "Old clocks" under "What next" (order S25, part B). 39 times the clock was set back and laws spoke with what was known then.
    /// First all of them at once: plates that fall from the bar of the simple guess toward what came, as far as a law got nearer than that guess.
    /// A click on a plate flies into one clock: what was known, the curtain at which the clock stands, what the laws said behind it, and what then
    /// came, and why one law was nearest. Every word and number comes ready from Data/laws/clocks.json.
    /// </summary>
    public sealed partial class ClocksLayer : GraphLayer, INextView
    {
        /// <summary>After the river, whose stage this stands on, and after "Next year".</summary>
        public override int Order => 58;
        public override string[] Needs => Nothing;

        public override IEnumerable<string> RequiredTexts => new[] { ClockBook.Path };

        static readonly CultureInfo plain = CultureInfo.InvariantCulture;

        /// <summary>The picture faces the first view, which looks down a very little; so high is the screen in units of the stage.</summary>
        const float Pitch = 4f, StageHigh = 6.6f;

        static readonly Vector3 Middle = new Vector3(0, 3.7f, 0.6f);

        /// <summary>Seconds of the flight into a clock and out of it.</summary>
        const float FlySeconds = 1.1f;

        /// <summary>The canvas: under the words of the bar, over the picture.</summary>
        const int SortingOrder = 38;

        static readonly Color Bright = Color.white, Plainly = new Color(0.86f, 0.87f, 0.91f), Quietly = new Color(0.70f, 0.72f, 0.79f);

        /// <summary>The names of the tiers in their colours, light enough to be read.</summary>
        static readonly Color[] TierInk = { new Color(1f, 0.40f, 0.32f), new Color(0.34f, 0.84f, 0.42f), new Color(0.45f, 0.62f, 1f) };

        ClockBook book;
        GraphRoot root;
        bool built;

        Transform picture, allRoot, oneRoot;
        Mesh allCut, oneCut;
        MeshRenderer allR, oneR;
        Material allLook, oneLook;
        readonly ClockMesh allMesh = new ClockMesh(), oneMesh = new ClockMesh();

        Canvas canvas;
        CanvasGroup tipFade;
        RectTransform tipGlass;
        ClockWords allWords, tipWords, oneWords;

        /// <summary>The clock that is open, or was last; and whether one is asked for.</summary>
        ClockCase one;

        bool inside;
        int run;

        /// <summary>How far the flight into a clock has come: 0 all of them, 1 one of them.</summary>
        float zoom;

        /// <summary>The clocks of the two pictures, seconds; and where a test holds it (NaN: it runs).</summary>
        float allTime, oneTime, held = float.NaN;

        bool wasOpen, walked, dirtyAll = true, dirtyOne = true;
        int shaped = -1;
        int hot = -1, pointed = -1;
        CameraPose seen;
        bool laid;
        float laidZoom = -1;

        /// <summary>How far the picture of one clock has drawn in to the left, to leave room for a law's card at the right: 0 not, 1 all the way.</summary>
        float aside;

        /// <summary>So much of its width it then keeps: what the card does not take, on a narrow screen as on a broad one.</summary>
        static float Beside => 1 - LawCard.SideRoom / Mathf.Max(2 * LawCard.SideRoom, UiFactory.CanvasSize.x);

        float Aside => 1 - (1 - Beside) * aside * aside * (3 - 2 * aside);

        // ------------------------------------------------------------------ what the frame asks

        bool INextView.Ready => built;

        string INextView.Word => "Old clocks";

        CameraPose INextView.Pose() => Pose();

        string sentence = "", score = "";

        string INextView.Sentence => sentence;

        string INextView.Score => score;

        (int first, int last) INextView.Years => NextYear.Span;

        int INextView.Pace => 1;

        /// <summary>The clocks have a line of time of their own.</summary>
        bool INextView.OwnLine => true;

        CameraPose Pose() => new CameraPose { Target = NextStage.ToWorld(Middle), Yaw = 0, Pitch = Pitch, Distance = StageHigh / (2 * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f)) };

        void Say()
        {
            if (!inside)
            {
                sentence = "<b><cspace=-0.04em><color=#FFFFFF>" + book.Sorted.Count.ToString(plain) + " old clocks.</color></cspace></b>";
                score = "Set the clock back, let the laws speak, see what came.";
                return;
            }

            ClockRun r = Run;
            string title = r != null && !string.IsNullOrEmpty(one.title_for) ? one.title_for.Replace("{clock}", r.clock) : one.title;
            title = Capital(title);
            sentence = "<b><cspace=-0.04em><color=#FFFFFF>" + title + "</color></cspace></b>";
            // the moment says where one stands; where it only asks what the title asks, it is left out
            string moment = one.moment ?? "";
            int ask = title.IndexOf(". ", StringComparison.Ordinal);
            if (moment.EndsWith("?", StringComparison.Ordinal) && moment.EndsWith(ask >= 0 ? title.Substring(ask + 2) : title, StringComparison.Ordinal)) moment = "";
            string stands = r == null ? "" : !string.IsNullOrEmpty(r.stands) ? r.stands : "The clock stands at " + r.clock + ".";
            if (r != null && !string.IsNullOrEmpty(r.line)) stands += " Shown: " + r.line + ".";
            score = moment.Length > 0 && stands.Length > 0 ? moment + "\n" + stands : moment + stands;
        }

        static string Capital(string s) => string.IsNullOrEmpty(s) || !char.IsLower(s[0]) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        ClockRun Run => inside && one?.runs != null && one.runs.Length > 0 ? one.runs[Mathf.Clamp(run, 0, one.runs.Length - 1)] : null;

        // ------------------------------------------------------------------ made once

        public override void Prepare(GraphContext ctx) => book = ClockBook.Load(ctx.Text(ClockBook.Path));

        public override void Upload(GraphContext ctx)
        {
            built = false;
            root = GraphRoot.Instance;
            if (book == null || NextStage.Transform == null || root == null) return;
            Shader shader = Shader.Find("Why/LwClock");
            if (shader == null) return;

            picture = new GameObject("Old clocks").transform;
            picture.SetParent(NextStage.Transform, false);
            picture.localPosition = Middle;
            picture.localRotation = Quaternion.Euler(Pitch, 0, 0);
            allRoot = Under("All clocks", out allCut, out allR, out allLook, shader);
            oneRoot = Under("One clock", out oneCut, out oneR, out oneLook, shader);

            canvas = UiFactory.CreateCanvas("Old clocks", SortingOrder, transform);
            allWords = new ClockWords(canvas.transform, "All");
            tipGlass = FrontierUi.Glass(canvas.transform, "Behind the pointed");
            tipGlass.anchorMin = tipGlass.anchorMax = tipGlass.pivot = Vector2.zero;
            tipFade = tipGlass.gameObject.AddComponent<CanvasGroup>();
            tipFade.blocksRaycasts = false;
            tipGlass.gameObject.SetActive(false);
            tipWords = new ClockWords(canvas.transform, "Pointed");
            oneWords = new ClockWords(canvas.transform, "One");
            MakeFrame();
            canvas.enabled = false;
            allR.enabled = oneR.enabled = false;

            FrontierShots.Setting("clock", v =>
            {
                if (v == "none") Close();
                else if (book.Of(v) is ClockCase c) Open(c);
                else Debug.LogError($"[Why] frontier shots: nobody knows a clock '{v}'");
            });
            FrontierShots.Setting("run", v =>
            {
                Turn(int.Parse(v, plain));
                slide = 1;
            });
            FrontierShots.Setting("ran", v => held = float.Parse(v, plain) < 0 ? float.NaN : float.Parse(v, plain));
            FrontierShots.Setting("unfold", v => Unfold(v == "1"));
            FrontierShots.Setting("point", v => pointed = v == "none" ? -1 : book.Sorted.FindIndex(c => c.id == v));

            NextPictures.Stand(NextPicture.Clocks, this);
            // from a law's card
            LawDesk.OpenClock = id =>
            {
                if (book.Of(id) is ClockCase c) Open(c);
            };
            built = true;
            Say();
        }

        Transform Under(string name, out Mesh mesh, out MeshRenderer renderer, out Material look, Shader shader)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(picture, false);
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            look = new Material(shader) { name = name, renderQueue = 2110 };
            renderer = AddMesh(name, mesh, look);
            renderer.transform.SetParent(t, false);
            return t;
        }

        // ------------------------------------------------------------------ what one can do

        /// <summary>Flies into one clock.</summary>
        void Open(ClockCase c)
        {
            if (c == null) return;
            // the same clock too, where its curtain stands at another moment: picture and words are to be of one and the same
            bool other = one != c || !inside || run != c.FirstRun;
            one = c;
            run = c.FirstRun;
            inside = true;
            if (other)
            {
                oneTime = 0;
                held = float.NaN;
                slide = 1;
                dirtyOne = true;
                Unfold(false);
            }

            dragFrom = float.NaN;
            hot = -1;
            pointed = -1;
            Tip();
            Say();
        }

        /// <summary>Back to all of them. A law's card that stands beside the one clock goes with it.</summary>
        void Close()
        {
            if (!inside) return;
            inside = false;
            dragFrom = float.NaN;
            LawDesk.Show(null);
            held = float.NaN;
            hot = -1;
            pointed = -1;
            Unfold(false);
            Tip();
            Say();
        }

        /// <summary>The neighbour in the order of the overview.</summary>
        void Step(int by)
        {
            if (!inside) return;
            int n = book.Sorted.Count, at = book.Sorted.IndexOf(one);
            // straight on to it: no flight out and in again
            Front();
            Open(book.Sorted[((at + by) % n + n) % n]);
        }

        /// <summary>The curtain moves to another moment.</summary>
        void Turn(int to)
        {
            if (!inside || one.runs == null) return;
            to = Mathf.Clamp(to, 0, one.runs.Length - 1);
            if (to == run) return;
            // on a line of time that all runs share the known line slides under the curtain
            ClockRun from = Run;
            slideFrom = slide < 1 ? sliding : Clock(from);
            run = to;
            Front();
            slide = !one.own && !one.steps && from != null ? 0 : 1;
            sliding = slideFrom;
            oneTime = 0;
            dirtyOne = true;
            Say();
        }

        void Replay() => oneTime = Mathf.Min(oneTime, ReplayFrom);

        /// <summary>A drag turns the flat picture, and the words around it stay where they are: it comes back to face the viewer.</summary>
        void Front()
        {
            CameraRig rig = root.Rig;
            CameraPose now = rig.Pose, front = Pose();
            if (rig.Flying || Mathf.Abs(Mathf.DeltaAngle(now.Yaw, front.Yaw)) < 0.5f && Mathf.Abs(Mathf.DeltaAngle(now.Pitch, front.Pitch)) < 0.5f
                && (now.Target - front.Target).sqrMagnitude < 0.01f) return;
            rig.FlyTo(front, 0.6f);
        }

        /// <summary>How far what stands in the middle of the screen moves to the left while a law's card is open.</summary>
        float Drawn => 0.5f * UiFactory.CanvasSize.x * (1 - Aside);

        /// <summary>The law of the book behind a voice of the clock that is open; null where the book has none.</summary>
        Law Behind(string voice)
        {
            if (one == null || string.IsNullOrEmpty(voice) || LawDesk.Book == null) return null;
            foreach (ClockSpoke s in one.laws)
            {
                if (s.id == voice) return string.IsNullOrEmpty(s.book) ? null : LawDesk.Book.Of(s.book);
            }

            return null;
        }

        /// <summary>Opens a law's card beside the clock it spoke in.</summary>
        void Tell(Law law)
        {
            if (law == null) return;
            Unfold(false);
            LawDesk.Show(law);
        }

        // ------------------------------------------------------------------ a frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (!built || !NextStage.Ready) return;
            bool open = NextState.Picture == NextPicture.Clocks && NextStage.Shown > 0.002f;
            if (!open)
            {
                if (!wasOpen) return;
                wasOpen = false;
                allR.enabled = oneR.enabled = false;
                canvas.enabled = false;
                tipWords.Clear();
                // the next time it opens on all of them, and they fall again
                inside = false;
                zoom = 0;
                allTime = 0;
                held = float.NaN;
                hot = pointed = -1;
                Unfold(false);
                Say();
                return;
            }

            bool here = FrontierMode.Now == Mode.Next && FrontierRoot.Here;
            float dt = GraphTime.Delta;
            if (!wasOpen)
            {
                wasOpen = true;
                if (here) NextStage.Look(rig, Pose());
                laid = false;
            }

            if (shaped != ScreenLayout.Version || walked != FrontierWalk.Running)
            {
                shaped = ScreenLayout.Version;
                walked = FrontierWalk.Running;
                dirtyAll = dirtyOne = true;
                LayFrame();
            }

            // a walk through the present has the names too, but nothing to press
            bool words = here && FrontierHud.Shown && !root.TourActive;
            float room = inside && LawDesk.Shown != null && !ScreenLayout.IsPortrait ? 1 : 0;
            if (aside != room)
            {
                aside = inside || zoom > 0 ? Mathf.MoveTowards(aside, room, dt / 0.35f) : room;
                laid = false;
            }

            if (words && !FrontierWalk.Running) Keys(rig);

            // the flight
            float to = inside ? 1 : 0;
            if (zoom != to) zoom = Mathf.MoveTowards(zoom, to, dt / FlySeconds);

            // time runs once it is seen
            bool seenWell = NextStage.Shown > 0.9f;
            if (seenWell && !inside && zoom <= 0) allTime += dt;
            if (inside && zoom > 0.55f)
            {
                if (slide < 1)
                {
                    slide = Mathf.Min(1, slide + dt / 0.8f);
                    float s = slide * slide * (3 - 2 * slide);
                    sliding = Mathf.Lerp(slideFrom, Clock(Run), s);
                    dirtyOne = true;
                }
                else if (seenWell)
                {
                    oneTime += dt;
                    // ten seconds after its end it runs again, but not while somebody reads what is unfolded over it
                    if (oneTime > End + 10 && !unfolded) oneTime = ReplayFrom;
                }
            }

            bool hold = !float.IsNaN(held);
            float tAll = hold && !inside ? held * FallEnd : allTime;
            float tOne = hold && inside ? Held(held) : oneTime;

            if (dirtyAll) BuildAll();
            // (on the way out it is not built anew: it stands at no moment any more)
            if (dirtyOne && inside && one != null) BuildOne();

            Pointer(rig, words && !FrontierWalk.Running, tAll);
            Flight(tAll, tOne);
            Lay(rig, words, tAll, tOne);
            TickFrame(words, tOne, dt);
        }

        /// <summary>The card of a law stands that has a number to turn: , and . do that.</summary>
        static bool Carded => LawDesk.Shown?.curve?.turn != null;

        void Keys(CameraRig rig)
        {
            Keyboard kb = Keyboard.current;
            // an Escape that closes the help or the sheet of views closes nothing here
            if (kb == null || HudKit.TypingInField() || Hud.SheetUp) return;
            if (!inside)
            {
                // on all of them one more step back leads where one came from
                if (kb.escapeKey.wasPressedThisFrame && FrontierState.Picked == null) root.Back();
                return;
            }

            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (unfolded) Unfold(false);
                else Close();
                return;
            }

            if (kb.leftArrowKey.wasPressedThisFrame) Step(-1);
            else if (kb.rightArrowKey.wasPressedThisFrame) Step(1);
            else if (kb.upArrowKey.wasPressedThisFrame || kb.periodKey.wasPressedThisFrame && !Carded) Turn(run + 1);
            else if (kb.downArrowKey.wasPressedThisFrame || kb.commaKey.wasPressedThisFrame && !Carded) Turn(run - 1);
        }

        Vector2 pressed;
        bool down;

        /// <summary>The pointer: on a plate of the overview, or on the name of a path.</summary>
        void Pointer(CameraRig rig, bool may, float tAll)
        {
            int over = -1;
            // a mouse, a finger or a headset's ray
            bool there = PointerInput.Available;
            // let go after a drag, wherever
            if (down && there && PointerInput.ReleasedThisFrame && (PointerInput.Position - pressed).magnitude > 8 * LabelSystem.UiScale) Front();
            if (may && there && !HudKit.PointerOverUi() && !CameraRig.InputLocked && rig.Cam != null)
            {
                Vector2 at = PointerInput.Position;
                if (!inside && zoom <= 0) over = PlateAt(rig.Cam, at, tAll);
                else if (inside && zoom >= 1) over = PathAt(at);
                if (PointerInput.PressedThisFrame)
                {
                    down = true;
                    pressed = at;
                }

                if (PointerInput.ReleasedThisFrame && down)
                {
                    down = false;
                    if (over >= 0 && (at - pressed).magnitude <= 8 * LabelSystem.UiScale)
                    {
                        if (!inside) Open(book.Sorted[over]);
                        else if (Run != null && over < Run.paths.Length) Tell(Behind(Run.paths[over].law));
                    }
                }
            }
            else if (!there || PointerInput.ReleasedThisFrame) down = false;

            // a test may point by name
            if (over < 0 && !inside) over = pointed;
            if (over == hot) return;
            hot = over;
            if (!inside) Tip();
        }

        /// <summary>The flight between all clocks and one: the plates of all fly apart past the eye from the one that was pressed, and out of
        /// its place grows its clock.</summary>
        void Flight(float tAll, float tOne)
        {
            float e = zoom * zoom * (3 - 2 * zoom);
            Vector2 p = one != null ? PlateEnd(book.Sorted.IndexOf(one)) : Vector2.zero;
            Vector3 pivot = allMesh.Place(p.x, p.y);
            float grow = 1 + 3.5f * e, small = Mathf.Lerp(0.08f, 1, e);
            allRoot.localScale = new Vector3(grow, grow, 1);
            allRoot.localPosition = new Vector3(pivot.x * (1 - grow), pivot.y * (1 - grow), 0);
            oneRoot.localScale = new Vector3(small, small, small);
            oneRoot.localPosition = pivot * (1 - small);
            if (aside > 0)
            {
                // it draws in towards the left edge of the screen
                Vector2 screen = UiFactory.CanvasSize;
                oneRoot.localScale *= Aside;
                oneRoot.localPosition += new Vector3(-0.5f * StageHigh * screen.x / Mathf.Max(1, screen.y) * (1 - Aside), 0, 0);
            }

            float there = NextStage.Shown * NextStage.Shown;
            // the plates of all are gone before they have grown to the heading
            float allShow = there * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.02f, 0.42f, zoom)));
            float oneShow = there * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.2f, 0.7f, zoom));
            bool all = allShow > 0.003f, single = oneShow > 0.003f && one != null;
            if (allR.enabled != all) allR.enabled = all;
            if (oneR.enabled != single) oneR.enabled = single;
            allLook.SetFloat(ShowId, allShow);
            oneLook.SetFloat(ShowId, oneShow);
            allLook.SetFloat(TimeId, tAll);
            oneLook.SetFloat(TimeId, tOne);
            allLook.SetFloat(HotId, inside ? -1 : hot);
            oneLook.SetFloat(HotId, inside ? hot : -1);
            float unit = StageHigh / Mathf.Max(1, UiFactory.CanvasSize.y);
            allLook.SetFloat(UnitId, unit);
            oneLook.SetFloat(UnitId, unit);
        }

        static readonly int ShowId = Shader.PropertyToID("_Show"), TimeId = Shader.PropertyToID("_T"), HotId = Shader.PropertyToID("_Hot"), UnitId = Shader.PropertyToID("_Unit");

        /// <summary>The words over their places, as strong as their moments say.</summary>
        void Lay(CameraRig rig, bool may, float tAll, float tOne)
        {
            float show = may ? Mathf.InverseLerp(0.9f, 1, NextStage.Shown) : 0;
            bool on = show > 0.001f;
            if (canvas.enabled != on) canvas.enabled = on;
            if (!on) return;
            CameraPose now = rig.Pose;
            // also the frame in which the flight arrives, or the words would stay where the frame before had them
            bool moved = !laid || zoom != laidZoom || now.Target != seen.Target || now.Yaw != seen.Yaw || now.Pitch != seen.Pitch || now.Distance != seen.Distance;
            if (moved)
            {
                laid = true;
                seen = now;
                laidZoom = zoom;
                grabStale = true;
                float scale = UiFactory.CanvasScale, high = UiFactory.CanvasSize.y;
                allWords.Place(rig.Cam, allRoot, allMesh, scale, high);
                tipWords.Place(rig.Cam, allRoot, allMesh, scale, high);
                oneWords.Place(rig.Cam, oneRoot, oneMesh, scale, high, Drawn, 1 - 0.6f * (1 - Aside));
                BehindPointed();
                // the camera may still be coming; the words follow it once more when it has arrived
                if (rig.Flying) laid = false;
            }

            // gone early: they ride with the plates, which grow past the tabs
            float all = show * (1 - Mathf.InverseLerp(0, 0.12f, zoom)), single = show * Mathf.InverseLerp(0.75f, 1, zoom);
            allWords.Fade(tAll, all, -1);
            tipWords.Fade(1e3f, inside ? 0 : all, -1);
            float glass = inside || tipWords.Count == 0 ? 0 : all;
            if (tipGlass.gameObject.activeSelf != glass > 0) tipGlass.gameObject.SetActive(glass > 0);
            if (glass > 0 && tipFade.alpha != glass) tipFade.alpha = glass;
            // what is unfolded lies over the words under the picture
            oneWords.Fade(tOne, single, hot, unfolded ? panelAt : default);
        }
    }
}
