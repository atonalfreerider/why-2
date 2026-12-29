using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Laws;
using Why.Matter;
using Why.UI;

namespace Why.Causes
{
    /// <summary>
    /// The law at work at a moment of the chain, as its formula, and under it in words what it says: white, beside its bead on the inner side of the curve
    /// (under the axis where a view unrolls time) and joined to it by a short grey line. Never over a name, a date, a panel, a bead, the curve, an icon of the
    /// sizes or the line of one (<see cref="MatterBodiesLayer.Covers"/>), and rather smaller than not at all, or in one row with its words; three in a view at
    /// most, and where a view has no room for one, it waits until somebody comes nearer. A place found once is taken again the next time. It comes and goes with
    /// its bead; a click opens the law's card.
    /// </summary>
    public sealed partial class CausesLayer
    {
        const int MaxFormulas = 3;

        /// <summary>A letter of a formula on screen, at least and at most, and how high a whole one aims to be (px at 1080p).</summary>
        const float LeastEm = 14f, MostEm = 20f, FormulaHeight = 40f, WidestFormula = 380f;

        /// <summary>So far round a formula and its words reaches their dark ground, soft at its rim (px at 1080p).</summary>
        const float GroundReach = 9f;

        /// <summary>
        /// How far everything else stays from a formula and its words, so that nothing is read as part of it (px at 1080p), how short its line may be seen,
        /// its width, and how far that keeps off what else is written.
        /// </summary>
        const float NameRoom = 24f, LeastStem = 10f, StemWide = 1.6f, StemRoom = 4f;

        /// <summary>How far everything over it and under it stays from one that is written in one row: that is read as a line of its own.</summary>
        const float RowRoom = 14f;

        /// <summary>The words under a formula: their letters, about how broad one is, a line of them, and how far they keep from the signs (px at 1080p).</summary>
        const float WordsPx = 15f, WordsLine = 18f, WordsGap = 5f;

        /// <summary>This near its bead a formula's line may meet the lines that come down to our own there (px at 1080p).</summary>
        const float AtBead = 30f;

        /// <summary>
        /// The ways from the bead a formula is tried: near ones first, and of these the inner side before the turned (degrees); how far from the bead its near edge
        /// stands (px at 1080p), among the blades of space where time runs up the screen past the names, which stand between there.
        /// </summary>
        static readonly float[] Turns = { 0, 30, -30, 55, -55, 78, -78 }, Away = { 40, 58, 78, 100, 126 }, AwayUpright = { 40, 78, 126, 160, 200, 245 };

        /// <summary>The same on the clock, whose face is dark and empty past the dates.</summary>
        static readonly float[] TurnsOnFace = { 0, 15, -15, 30, -30, 45, -45 }, AwayOnFace = { 78, 100, 126, 160, 200, 245 };

        /// <summary>
        /// A formula in one row with its words: how far under its bead its upper edge is tried, from where to where and in what steps, how far aside, and the gap
        /// between the signs and the words (px at 1080p).
        /// </summary>
        const float RowFrom = 56f, RowTo = 136f, RowStep = 8f, RowGap = 18f;

        static readonly float[] RowAside = { 0, 50, -50, 110, -110 };

        /// <summary>The names on screen, asked once a search: a line may end at the name of its own bead.</summary>
        readonly List<(LabelSpec spec, Rect letters, float em)> shownNames = new List<(LabelSpec, Rect, float)>(128);

        /// <summary>The curve on screen, to keep off it (pixels from the bottom left).</summary>
        readonly Vector2[] curveWay = new Vector2[401];

        /// <summary>The lanes of the peoples on screen, piece by piece, where time runs up it: they lie where the formulas and the names would.</summary>
        readonly List<(Vector2 a, Vector2 b)> lanes = new List<(Vector2, Vector2)>(512);

        /// <summary>Time runs up the screen among the blades of space, or among strands of life and of people.</summary>
        bool amongBlades, amongStrands;

        /// <summary>
        /// Where the words of a formula stand: under it; over it where its line comes from below; after it in one row, where there is no room for two between the
        /// names under the axis and the key.
        /// </summary>
        enum Say : byte { Under, Over, After }

        /// <summary>Where a formula stands: half its size and the size of its words, where its middle stands from the bead, and the ends of its line from there (px).</summary>
        struct Spot : IEquatable<Spot>
        {
            public Vector2 Half, Words, Off, Near, Far;
            public Say Say;

            /// <summary>What it takes of the screen, its words with it.</summary>
            public Rect Rect(Vector2 bead)
            {
                Vector2 at = bead + Off;
                if (Say == Say.After)
                {
                    float high = Mathf.Max(Half.y, 0.5f * Words.y);
                    return UnityEngine.Rect.MinMaxRect(at.x - Half.x, at.y - high, at.x + Half.x + Words.x, at.y + high);
                }

                float wide = Mathf.Max(Half.x, 0.5f * Words.x);
                return UnityEngine.Rect.MinMaxRect(at.x - wide, at.y - Half.y - (Say == Say.Under ? Words.y : 0), at.x + wide, at.y + Half.y + (Say == Say.Over ? Words.y : 0));
            }

            public bool Equals(Spot s) => Half == s.Half && Words == s.Words && Off == s.Off && Near == s.Near && Far == s.Far && Say == s.Say;
        }

        sealed class Formula
        {
            public Law Law;
            public TurningPoint At;
            public Spot Spot;
            public float Fade;
            public bool Want;

            /// <summary>The law last pointed at through it.</summary>
            public Law Shows;
            public Mesh Mesh, Stem;
            public MeshRenderer View, StemView;
            public Material Material;

            /// <summary>What it says, in words under it.</summary>
            public TextMeshProUGUI Words;

            /// <summary>What its meshes were last made of: they are uploaded again only when that changes.</summary>
            public (Vector3 at, Spot spot, Color ink) Drawn;
        }

        /// <summary>The places found in the views at rest, by view and bead: taken again as long as they are free. They hold for one size of the screen.</summary>
        readonly Dictionary<(string view, int bead), (Law law, Spot spot)> found = new Dictionary<(string, int), (Law, Spot)>();

        int foundOn = -1;

        readonly Formula[] formulas = new Formula[MostOver];
        readonly Vector3[] quad = new Vector3[4];
        readonly Vector2[] quadUv = new Vector2[4], quadOff = new Vector2[4];
        readonly Color[] quadColor = new Color[4];
        readonly Vector4[] stemA = new Vector4[4], stemB = new Vector4[4];
        float nextSeek;

        /// <summary>What the last search that found nothing more saw, and when: it is not made again while nothing on the screen moves.</summary>
        (int camera, int warp, int names, int standing) searched;
        float searchedAt;
        const float SearchAgain = 4f;

        ViewPreset formulaView;
        Formula pointedFormula, pressedFormula;
        Canvas wordsCanvas;

        static readonly int CutId = Shader.PropertyToID("_Cut");
        static readonly int GroundId = Shader.PropertyToID("_Ground"), RimId = Shader.PropertyToID("_Rim");

        /// <summary>
        /// The law a moment is about: the one that brought it about, on the chain in the step into it, or in the latest step with a law where the beads before stand
        /// for several, beside the chain in one of its causes'; else one that speaks of this moment itself and not of what came of it (<see cref="LawBook.OfCause"/>).
        /// </summary>
        Law LawAt(TurningPoint p)
        {
            LawBook book = LawDesk.Book;
            if (book == null) return null;
            if (p.Step > 0)
            {
                int before = 0;
                foreach (TurningPoint q in kept)
                {
                    if (q.Step < p.Step && q.Step > before) before = q.Step;
                }

                // (what lies beyond the edge of the picture is not this one's to say)
                for (int k = p.Step; k > before && k > 0 && (k == p.Step || dots[Web.Chain[k].Index].InView); k--)
                {
                    Law law = Of(Web.Chain[k - 1], Web.Chain[k], false);
                    if (law != null) return law;
                }
            }

            foreach (CauseLink l in p.Causes)
            {
                Law law = Of(l.From, l.To, false);
                if (law != null) return law;
            }

            foreach (CauseLink l in p.Effects)
            {
                Law law = Of(l.From, l.To, true);
                if (law != null) return law;
            }

            return null;

            Law Of(TurningPoint from, TurningPoint to, bool ofCause) => book.OfCause(from.Id, to.Id) == ofCause ? book.Between(from.Id, to.Id) : null;
        }

        /// <summary>The link of a chosen turning point on which a law is at work; null if none, or no law.</summary>
        static CauseLink Carrier(TurningPoint p, Law law)
        {
            LawBook book = LawDesk.Book;
            if (law == null || book == null) return null;
            foreach (CauseLink l in p.Causes)
            {
                if (book.Between(l.From.Id, l.To.Id) == law) return l;
            }

            foreach (CauseLink l in p.Effects)
            {
                if (book.Between(l.From.Id, l.To.Id) == law) return l;
            }

            return null;
        }

        /// <summary>Whether a law works anywhere along a stretch of the chain: the pointer on its name elsewhere lights it.</summary>
        bool Carries(Stretch s, Law law)
        {
            LawBook book = LawDesk.Book;
            if (book == null) return false;
            if (book.Between(s.From.Id, s.To.Id) == law) return true;
            if (s.From.Step < 0 || s.To.Step <= s.From.Step + 1) return false;
            for (int k = s.To.Step; k > s.From.Step; k--)
            {
                if (book.Between(Web.Chain[k - 1].Id, Web.Chain[k].Id) == law) return true;
            }

            return false;
        }

        void LawPointedChanged(Law law) => dirty = true;

        void MakeFormulas()
        {
            Shader shader = Shader.Find("Why/LwFormula");
            for (int i = 0; i < formulas.Length && shader != null; i++)
            {
                Formula f = new Formula { Mesh = new Mesh { name = "Law formula" }, Material = new Material(shader) };
                f.Mesh.MarkDynamic();
                f.View = AddMesh("Law formula " + i, f.Mesh, f.Material);
                f.View.enabled = false;
                f.Stem = new Mesh { name = "Law formula line" };
                f.Stem.MarkDynamic();
                f.StemView = AddMesh("Law formula line " + i, f.Stem, material);
                f.StemView.enabled = false;
                formulas[i] = f;
            }

            if (material != null) plumb = new Material(material) { renderQueue = PlumbQueue };
            LawDesk.PointedChanged += LawPointedChanged;
            LawDesk.ShownChanged += LawPointedChanged;
        }

        void DropFormulas()
        {
            LawDesk.PointedChanged -= LawPointedChanged;
            LawDesk.ShownChanged -= LawPointedChanged;
            if (plumb != null) Destroy(plumb);
            foreach (Formula f in formulas)
            {
                if (f == null) continue;
                Destroy(f.Mesh);
                Destroy(f.Stem);
                Destroy(f.Material);
            }
        }

        /// <summary>Which formulas stand where, and how bright; nothing while something is touched, or a tour or a film runs.</summary>
        void TickFormulas(CameraRig rig, float dt)
        {
            if (formulas[0] == null) return;
            // only where the picture is at rest: in a flight every name is away, and a formula would ride along alone; a place found
            // in one view is none in another
            if (rig.Flying || root.CurrentPreset != formulaView)
            {
                formulaView = root.CurrentPreset;
                foreach (Formula f in formulas)
                {
                    f.Law = null;
                    f.At = null;
                    Hide(f);
                }

                // names and dates come back one after another after it: looked for once they stand
                nextSeek = GraphTime.Now + 0.9f;
            }

            // (in "Everything" the equations stand round the drawing of the rules, under the Big Bang)
            bool quiet = Shown <= 0 || Touched != null || LawUi.Quiet || rig.Flying || root.CurrentPreset?.Id == "overview";
            if (quiet)
            {
                foreach (Formula f in formulas) f.Want = false;
            }
            else if (GraphTime.Now >= nextSeek)
            {
                nextSeek = GraphTime.Now + 0.3f;
                if (OverHere) SeekOver(rig.Cam);
                else Seek(rig);
            }

            foreach (Formula f in formulas)
            {
                if (f.Law == null) continue;
                // its bead went: so does it
                bool there = dots[f.At.Index].InView && dots[f.At.Index].Alpha > 0.05f;
                float fade = Mathf.MoveTowards(f.Fade, f.Want && there ? 1 : 0, dt * (f.Want && there ? 2.2f : 5f));
                f.Fade = fade;
                if (fade <= 0 && !(f.Want && there))
                {
                    f.Law = null;
                    f.At = null;
                    Hide(f);
                    continue;
                }

                if (there) Draw(f);
                else Hide(f);
            }

            PointFormulas();
        }

        static void Hide(Formula f)
        {
            f.View.enabled = false;
            f.StemView.enabled = false;
            if (f.Words != null && f.Words.enabled) f.Words.enabled = false;
        }

        /// <summary>Gives the formulas their beads: those that stand keep theirs while there is room.</summary>
        void Seek(CameraRig rig)
        {
            Camera cam = rig.Cam;
            int most = SystemInfo.deviceType == DeviceType.Handheld ? 2 : MaxFormulas;
            SeeCurve(cam);
            shownNames.Clear();
            root.Labels.Shown(shownNames);
            if (foundOn != ScreenLayout.Version)
            {
                foundOn = ScreenLayout.Version;
                found.Clear();
            }

            // places are kept only of a view as it opens: nearer, every bead stands elsewhere
            ViewPreset view = root.CurrentPreset;
            bool up = upright && GraphWarp.Current.Unroll > 0.5f;
            amongBlades = up && Array.IndexOf(MatterBodiesLayer.Views, view.Id) >= 0;
            amongStrands = up && !amongBlades;
            SeeLanes();
            CameraPose own = view.Pose(), now = rig.Pose;
            bool rests = (own.Target - now.Target).sqrMagnitude < 1e-3f && Mathf.Abs(own.Distance - now.Distance) < 0.01f * own.Distance;

            for (int i = 0; i < formulas.Length; i++)
            {
                Formula f = formulas[i];
                f.Want = false;
                if (f.Law == null || i >= most) continue;
                Vector2 bead = dots[f.At.Index].Screen;
                // where it stands if that is still free, else another place by its bead
                f.Want = (kept.Contains(f.At) || beside.Contains(f.At)) && LawAt(f.At) == f.Law && dots[f.At.Index].InView && !Covered(bead)
                    && Vector2.Dot(f.Spot.Off.normalized, InsideOnScreen(f.At)) > 0.15f && Free(cam, f.Spot, bead, f) && Stem(f.At, f, ref f.Spot);
                // (one that finds none fades where it stands)
                if (f.Want || f.Fade > 0 || !Place(cam, f.At, f.Law, f, out Spot spot)) continue;
                bool other = f.Spot.Say != spot.Say;
                f.Spot = spot;
                f.Want = true;
                if (other) Write(f);
            }

            int standing = 0;
            foreach (Formula f in formulas) standing += f.Want ? 1 : 0;
            (int, int, int, int) seen = (rig.Version, GraphWarp.Version, root.Labels.Layouts, standing);
            if (standing < most && seen.Equals(searched) && GraphTime.Now < searchedAt + SearchAgain) return;
            while (standing < most)
            {
                // (only among those that may stand: there are more, for the laws over the ages of people, and one of those would go again at once)
                Formula free = null;
                for (int i = 0; i < most; i++)
                {
                    if (formulas[i].Law == null) free = formulas[i];
                }

                if (free == null) return;
                TurningPoint best = null;
                Law bestLaw = null;
                Spot bestSpot = default;
                float score = float.MinValue;
                for (int k = 0; k < kept.Count + beside.Count; k++)
                {
                    TurningPoint p = k < kept.Count ? kept[k] : beside[k - kept.Count];
                    if (!dots[p.Index].InView || dots[p.Index].Alpha < 0.5f || Covered(dots[p.Index].Screen)) continue;
                    // apart from those that stand, and of the turns everyone can name first; but before all, those that stood here the last time
                    bool stood = rests && found.ContainsKey((view.Id, p.Index));
                    float apart = (stood ? 9000 : 900) * ScreenLayout.UiScale;
                    foreach (Formula f in formulas)
                    {
                        if (f.Law != null && f.Want && !stood) apart = Mathf.Min(apart, (dots[f.At.Index].Screen - dots[p.Index].Screen).magnitude);
                    }

                    float s = apart - 6f * p.Rank * ScreenLayout.UiScale;
                    if (s <= score) continue;
                    Law law = LawAt(p);
                    if (law == null || Hung(law)) continue;
                    (Law law, Spot spot) was = stood ? found[(view.Id, p.Index)] : default;
                    Spot spot = was.spot;
                    if ((was.law != law || !Free(cam, spot, dots[p.Index].Screen, null) || !Stem(p, null, ref spot)) && !Place(cam, p, law, null, out spot)) continue;
                    best = p;
                    bestLaw = law;
                    bestSpot = spot;
                    score = s;
                }

                Texture2D picture = best != null ? LawDesk.Picture(bestLaw.formula) : null;
                if (picture == null)
                {
                    searched = (rig.Version, GraphWarp.Version, root.Labels.Layouts, standing);
                    searchedAt = GraphTime.Now;
                    return;
                }

                if (rests) found[(view.Id, best.Index)] = (bestLaw, bestSpot);
                free.At = best;
                free.Law = bestLaw;
                free.Spot = bestSpot;
                free.Want = true;
                free.Fade = 0;
                free.Drawn = default;
                free.Material.mainTexture = picture;
                Write(free);
                standing++;
            }
        }

        /// <summary>The lanes of the peoples as the view shows them, where time runs up the screen.</summary>
        void SeeLanes()
        {
            lanes.Clear();
            if (upright) MigrationLayer.LanesOn(root.Rig.Cam, lanes);
        }

        /// <summary>The curve as the view shows it, in as many points as keep them close.</summary>
        void SeeCurve(Camera cam)
        {
            Matrix4x4 m = cam.projectionMatrix * cam.worldToCameraMatrix;
            WarpState w = GraphWarp.Current;
            float from = 1, to = DeepTime.NowArc;
            if (w.Unroll > 0.5f)
            {
                from = Mathf.Min(from, ArcAt(-w.FadeHalfLength * 1.15, w));
                to = Mathf.Max(to, ArcAt(w.FadeHalfLength * 1.15, w));
            }

            for (int i = 0; i < curveWay.Length; i++)
                Screen(m, GraphWarp.ToWorld(Mathf.Lerp(from, to, i / (curveWay.Length - 1f)), 0, 0), cam.pixelWidth, cam.pixelHeight, out curveWay[i]);
        }

        bool Hung(Law law)
        {
            foreach (Formula f in formulas)
            {
                if (f.Law == law) return true;
            }

            return false;
        }

        static Rect Padded(Rect r)
        {
            float pad = GroundReach * ScreenLayout.LabelScale;
            return Rect.MinMaxRect(r.xMin - pad, r.yMin - pad, r.xMax + pad, r.yMax + pad);
        }

        /// <summary>
        /// The size of a law's formula and a free place for it and its words by its bead, with the line that joins them: on the inner side of the
        /// curve first, then turned from there; the same once more with the least letters, and last in one row with its words. False where nowhere is free.
        /// </summary>
        bool Place(Camera cam, TurningPoint p, Law law, Formula self, out Spot spot)
        {
            LawFormula f = law.formula;
            const float least = LeastEm / LawFormula.Letter;
            float s = Mathf.Clamp(FormulaHeight / Mathf.Max(f.h, 1), least, MostEm / LawFormula.Letter);
            if (f.w * s > WidestFormula) s = Mathf.Max(least, WidestFormula / f.w);
            Vector2 words = SizeOf(WordsOf(p, law));
            bool smaller = s > 1.1f * least;
            if (Place(cam, p, f, s, words, self, out spot) || smaller && Place(cam, p, f, least, words, self, out spot)) return true;
            if (upright || GraphWarp.Current.Unroll < 0.5f) return false;
            words = new Vector2(RowGap + Breadth(law.name), WordsLine) * ScreenLayout.LabelScale;
            return Row(cam, p, f, s, words, self, out spot) || smaller && Row(cam, p, f, least, words, self, out spot);
        }

        /// <summary>One row under the axis: the signs, and after them the words.</summary>
        bool Row(Camera cam, TurningPoint p, LawFormula f, float s, Vector2 words, Formula self, out Spot spot)
        {
            float px = ScreenLayout.LabelScale;
            spot = new Spot { Half = new Vector2(f.w * s, f.h * s) * (0.5f * px), Words = words, Say = Say.After };
            if (2 * spot.Half.x > WidestFormula * px * 1.02f) return false;
            Vector2 bead = dots[p.Index].Screen;
            float high = Mathf.Max(spot.Half.y, 0.5f * words.y);
            for (float down = RowFrom; down <= RowTo; down += RowStep)
            {
                foreach (float aside in RowAside)
                {
                    spot.Off = new Vector2(aside * px, -down * px - high);
                    if (Free(cam, spot, bead, self) && Stem(p, self, ref spot)) return true;
                }
            }

            return false;
        }

        bool Place(Camera cam, TurningPoint p, LawFormula f, float s, Vector2 words, Formula self, out Spot spot)
        {
            float px = ScreenLayout.LabelScale;
            spot = new Spot { Half = new Vector2(f.w * s, f.h * s) * (0.5f * px), Words = words };
            if (2 * spot.Half.x > WidestFormula * px * 1.02f) return false;
            float pad = GroundReach * px;
            Vector2 bead = dots[p.Index].Screen, inside = InsideOnScreen(p);
            Vector2 all = new Vector2(Mathf.Max(spot.Half.x, 0.5f * words.x) + pad, spot.Half.y + 0.5f * words.y + pad);
            bool face = GraphWarp.Current.Unroll < 0.5f;
            foreach (float away in face ? AwayOnFace : amongBlades ? AwayUpright : Away)
            {
                foreach (float turn in face ? TurnsOnFace : Turns)
                {
                    Vector2 way = Quaternion.Euler(0, 0, turn) * inside;
                    spot.Off = way * (away * px + Mathf.Abs(way.x) * all.x + Mathf.Abs(way.y) * all.y);
                    // (its words hang on one side of it: the middle of both stands there)
                    spot.Say = spot.Off.y > 0 && spot.Off.y * all.x > Mathf.Abs(spot.Off.x) * all.y ? Say.Over : Say.Under;
                    spot.Off.y += spot.Say == Say.Over ? -0.5f * words.y : 0.5f * words.y;
                    if (Free(cam, spot, bead, self) && Stem(p, self, ref spot)) return true;
                }
            }

            return false;
        }

        /// <summary>What a law says at a bead, in words: where the beads have no names, the bead's own first.</summary>
        static string WordsOf(TurningPoint p, Law law, int letters = 30) => SaysMoment ? p.Name + "\n" + Wrap(law.name, letters) : Wrap(law.name, letters);

        /// <summary>Whether the words begin with the moment's own name: on the clock, and over the streams of an upright screen, where under our line there is no room for it.</summary>
        static bool SaysMoment => GraphWarp.Current.Unroll <= 0.5f || ScreenLayout.IsPortrait && Current != null && Current.OverHere;

        /// <summary>How much room words take on the screen (px).</summary>
        Vector2 SizeOf(string words)
        {
            int lines = 1;
            foreach (char c in words) lines += c == '\n' ? 1 : 0;
            return new Vector2(Breadth(words), WordsGap + lines * WordsLine + 4) * ScreenLayout.LabelScale;
        }

        /// <summary>How broad words are, their longest line (px at 1080p); each measured once.</summary>
        float Breadth(string words)
        {
            if (breadths.TryGetValue(words, out float known)) return known;
            if (ruler == null)
            {
                ruler = HudKit.Line(WordsCanvas.transform, "Ruler", "", WordsPx, Color.white);
                ruler.enabled = false;
            }

            return breadths[words] = HudKit.Measure(ruler, LawUi.Rich(words)).x;
        }

        readonly Dictionary<string, float> breadths = new Dictionary<string, float>();
        TextMeshProUGUI ruler;

        /// <summary>
        /// The short line from a formula to its bead: from just off its letters to the bead, or to the bead's own name where that
        /// stands between them. It touches no other name, no formula, no icon and no line of one.
        /// </summary>
        bool Stem(TurningPoint p, Formula self, ref Spot spot)
        {
            float px = ScreenLayout.LabelScale;
            Vector2 bead = dots[p.Index].Screen, off = spot.Off, back = -off;
            float out_ = Mathf.Min((spot.Half.x + 5 * px) / Mathf.Max(Mathf.Abs(back.x), 1e-3f), (spot.Half.y + 4 * px) / Mathf.Max(Mathf.Abs(back.y), 1e-3f));
            spot.Far = off + back * Mathf.Min(out_, 1);
            spot.Near = back.normalized * -9f * px;
            float length = (spot.Far - spot.Near).magnitude;
            if (length < LeastStem * px) return false;
            Vector2 step = (spot.Near - spot.Far) / length;
            Rect own = OwnName(p);
            for (float t = 0; t <= length; t += 2 * px)
            {
                Vector2 at = bead + spot.Far + step * t;
                if (own.Contains(at))
                {
                    spot.Near = spot.Far + step * Mathf.Max(t - 3 * px, 0);
                    return t - 3 * px >= LeastStem * px;
                }

                Rect dot = new Rect(at.x - px, at.y - px, 2 * px, 2 * px), wide = new Rect(at.x - StemRoom * px, at.y - StemRoom * px, 2 * StemRoom * px, 2 * StemRoom * px);
                foreach (Formula f in formulas)
                {
                    if (f != self && f.Law != null && f.Want && f.Spot.Rect(dots[f.At.Index].Screen).Overlaps(wide)) return false;
                }

                foreach ((LabelSpec spec, Rect letters, float _) in shownNames)
                {
                    if (spec.Color.a > 0 && spec.Soft != 0 && letters.Overlaps(wide)) return false;
                }

                if ((at - bead).sqrMagnitude > AtBead * AtBead * px * px && MatterBodiesLayer.Covers(dot)) return false;
            }

            return true;
        }

        /// <summary>Where the name of a bead stands on screen, a little wider than its letters; nothing where it says none.</summary>
        Rect OwnName(TurningPoint p)
        {
            Rect all = default;
            float room = 6 * ScreenLayout.LabelScale;
            for (int i = 0; i < labels.Count; i++)
            {
                if (labelPoints[i] != p) continue;
                foreach ((LabelSpec spec, Rect letters, float _) in shownNames)
                {
                    if (spec != labels[i]) continue;
                    Rect r = Rect.MinMaxRect(letters.xMin - room, letters.yMin - room, letters.xMax + room, letters.yMax + room);
                    all = all.width > 0 ? Rect.MinMaxRect(Mathf.Min(all.xMin, r.xMin), Mathf.Min(all.yMin, r.yMin), Mathf.Max(all.xMax, r.xMax), Mathf.Max(all.yMax, r.yMax)) : r;
                }
            }

            return all;
        }

        /// <summary>So far up (px) reach the bar of views and the whole line of the key: what stands in that reads as part of it.</summary>
        static float Foot => Mathf.Max(98f, Director.PanelPlacement.LegendTop + 6) * UiFactory.CanvasScale;

        /// <summary>A bead behind the key, a card or the column: nothing can be joined to it.</summary>
        static bool Covered(Vector2 at)
        {
            Rect r = new Rect(at.x - 2, at.y - 2, 4, 4);
            return at.y < Foot || CausePanel.Current != null && CausePanel.Current.Covers(r) || LawCard.Current != null && LawCard.Current.Open && LawCard.Current.OnScreen.Overlaps(r)
                || LawColumn.Current != null && LawColumn.Current.Covers(r);
        }

        /// <summary>Nothing that says something stands there, and neither a bead nor the curve.</summary>
        bool Free(Camera cam, in Spot spot, Vector2 bead, Formula self)
        {
            Rect r = Padded(spot.Rect(bead));
            float ui = ScreenLayout.UiScale, w = cam.pixelWidth, h = cam.pixelHeight, canvas = UiFactory.CanvasScale;
            if (r.xMin < 8 * ui || r.xMax > w - 8 * ui || r.yMax > h - 8 * ui) return false;
            if (r.yMin < Foot) return false;
            // the title at the top left, and the buttons at the top right
            if (r.yMax > h - 110 * canvas && (r.xMin < 640 * canvas || r.xMax > w - 390 * canvas)) return false;
            Vector2 room = new Vector2(NameRoom, spot.Say == Say.After ? RowRoom : NameRoom) * ScreenLayout.LabelScale;
            Rect wide = new Rect(r.position - room, r.size + 2 * room);
            if (root.Labels.Meets(wide)) return false;
            // what names keep out from under, it does too: the mark where a law began to rule among it
            if (root.Labels.UnderHud(r)) return false;
            if (CausePanel.Current != null && CausePanel.Current.Covers(r)) return false;
            if (LawCard.Current != null && LawCard.Current.Open && LawCard.Current.OnScreen.Overlaps(r)) return false;
            if (LawColumn.Current != null && LawColumn.Current.Covers(r)) return false;
            for (int i = 0; i < dots.Length; i++)
            {
                if (dots[i].InView && dots[i].Want > 0.3f && wide.Contains(dots[i].Screen)) return false;
            }

            for (int i = 1; i < curveWay.Length; i++)
            {
                if (Crosses(wide, curveWay[i - 1], curveWay[i])) return false;
            }

            foreach (Formula f in formulas)
            {
                if (f != self && f.Law != null && f.Want && f.Spot.Rect(dots[f.At.Index].Screen).Overlaps(wide)) return false;
            }

            // beside a line that runs up the screen lie the strands of life, or the peoples: only between or beyond the lanes of the first is room
            if (amongStrands && lanes.Count == 0) return false;
            foreach ((Vector2 a, Vector2 b) in lanes)
            {
                if (Crosses(r, a, b)) return false;
            }

            return !MatterBodiesLayer.Covers(r);
        }

        /// <summary>A formula, its words or the line to it stand somewhere in a part of the screen (pixels from the bottom left).</summary>
        public bool FormulaIn(Rect r)
        {
            foreach (Formula f in formulas)
            {
                if (f == null || f.Law == null || f.Fade <= 0.1f) continue;
                Vector2 bead = dots[f.At.Index].Screen;
                if (f.Spot.Rect(bead).Overlaps(r) || Crosses(r, bead + f.Spot.Near, bead + f.Spot.Far)) return true;
            }

            return false;
        }

        /// <summary>Whether a piece of a line passes through a rect.</summary>
        static bool Crosses(Rect r, Vector2 a, Vector2 b)
        {
            float from = 0, to = 1;
            Vector2 d = b - a;
            return Clip(-d.x, a.x - r.xMin, ref from, ref to) && Clip(d.x, r.xMax - a.x, ref from, ref to)
                && Clip(-d.y, a.y - r.yMin, ref from, ref to) && Clip(d.y, r.yMax - a.y, ref from, ref to);

            static bool Clip(float p, float q, ref float from, ref float to)
            {
                if (Mathf.Approximately(p, 0)) return q >= 0;
                float t = q / p;
                if (p < 0) from = Mathf.Max(from, t);
                else to = Mathf.Min(to, t);
                return from <= to;
            }
        }

        static readonly Color FormulaInk = new Color(0.93f, 0.94f, 0.96f), StemInk = new Color(0.55f, 0.57f, 0.62f);

        /// <summary>One quad about the bead, over the formula, its words and their ground, the line to it, and the words under it.</summary>
        void Draw(Formula f)
        {
            float alpha = f.Fade * Shown * dots[f.At.Index].Fade;
            Color ink = (f == pointedFormula ? Color.white : FormulaInk).linear;
            ink.a = alpha;
            f.View.enabled = f.StemView.enabled = alpha > 0.004f;
            PlaceWords(f, alpha);
            Vector3 world = dots[f.At.Index].World;
            Spot spot = f.Spot;
            (Vector3, Spot, Color) now = (world, spot, ink);
            if (now.Equals(f.Drawn)) return;
            f.Drawn = now;

            LawFormula at = f.Law.formula;
            Rect cut = at.Place, all = spot.Rect(Vector2.zero), ground = Padded(all);
            float perPx = at.h / (2 * spot.Half.y) / LawFormula.Size;
            for (int i = 0; i < 4; i++)
            {
                quad[i] = world;
                quadOff[i] = new Vector2(i == 1 || i == 2 ? ground.xMax : ground.xMin, i >= 2 ? ground.yMax : ground.yMin);
                quadUv[i] = cut.center + (quadOff[i] - spot.Off) * perPx;
                quadColor[i] = ink;
            }

            f.Mesh.SetVertices(quad);
            f.Mesh.SetUVs(0, quadUv);
            f.Mesh.SetUVs(1, quadOff);
            f.Mesh.SetColors(quadColor);
            if (f.Mesh.GetIndexCount(0) == 0) f.Mesh.SetTriangles(Triangles, 0, false);
            f.Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f);
            f.Material.SetVector(CutId, new Vector4(cut.xMin, cut.yMin, cut.xMax, cut.yMax));
            f.Material.SetVector(GroundId, new Vector4(all.xMin, all.yMin, all.xMax, all.yMax));
            f.Material.SetFloat(RimId, GroundReach * ScreenLayout.LabelScale);

            // the line: a narrow quad in pixels about the bead's point
            float half = StemWide * 0.5f * ScreenLayout.UiScale + 1;
            Vector2 along = (spot.Far - spot.Near).normalized, across = new Vector2(-along.y, along.x) * half;
            bool down = OverHere;
            f.StemView.sharedMaterial = down ? plumb : material;
            Color grey = (f == pointedFormula ? Color.white : down ? PlumbInk : StemInk).linear;
            grey.a = alpha;
            for (int i = 0; i < 4; i++)
            {
                float side = i == 0 || i == 3 ? -1 : 1;
                Vector2 offset = (i < 2 ? spot.Near : spot.Far) + across * side;
                stemA[i] = new Vector4(side, StemWide * ScreenLayout.UiScale, 2, 0);
                stemB[i] = new Vector4(offset.x, offset.y, -1, 0);
                quadColor[i] = grey;
            }

            f.Stem.SetVertices(quad);
            f.Stem.SetUVs(0, quad);
            f.Stem.SetUVs(1, quad);
            f.Stem.SetUVs(2, stemA);
            f.Stem.SetUVs(3, stemB);
            f.Stem.SetColors(quadColor);
            if (f.Stem.GetIndexCount(0) == 0) f.Stem.SetTriangles(Triangles, 0, false);
            f.Stem.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f);
        }

        static readonly int[] Triangles = { 0, 2, 1, 0, 3, 2 };

        /// <summary>A finger is broader than a pointer: this much round a formula is still its own (px at 1080p).</summary>
        const float FingerRoom = 10f;

        Formula Under()
        {
            if (!PointerInput.Available || Hovered != null || HudKit.PointerOverUi()) return null;
            float room = ScreenLayout.IsPortrait ? FingerRoom * ScreenLayout.LabelScale : 0;
            foreach (Formula f in formulas)
            {
                if (f == null || f.Law == null || f.Fade <= 0.5f) continue;
                Rect r = f.Spot.Rect(dots[f.At.Index].Screen);
                if (Rect.MinMaxRect(r.xMin - room, r.yMin - room, r.xMax + room, r.yMax + room).Contains(PointerInput.Position)) return f;
            }

            return null;
        }

        /// <summary>The pointer is on a formula: what lies behind it does not answer.</summary>
        public static bool OnFormula => Current != null && Current.Under() != null;

        /// <summary>The pointer on a formula lights it and its words; a click opens the law's card.</summary>
        void PointFormulas()
        {
            Formula under = Under();
            if (under != pointedFormula)
            {
                Law was = pointedFormula?.Shows;
                pointedFormula = under;
                if (was != null) LawDesk.Unpoint(was);
                if (under != null)
                {
                    under.Shows = under.Law;
                    LawDesk.Point(under.Law);
                }
            }

            if (!PointerInput.Available) return;
            if (PointerInput.PressedThisFrame)
            {
                pressedFormula = under;
                pressedAt = PointerInput.Position;
            }

            if (!PointerInput.ReleasedThisFrame || pressedFormula == null) return;
            float slop = 6f * ScreenLayout.UiScale;
            if (under == pressedFormula && under.Law != null && (PointerInput.Position - pressedAt).sqrMagnitude <= slop * slop) LawDesk.Show(under.Law);
            pressedFormula = null;
        }

        static readonly Color WordsInk = new Color(0.78f, 0.80f, 0.84f);

        Canvas WordsCanvas => wordsCanvas != null ? wordsCanvas : wordsCanvas = UiFactory.CreateCanvas("Law names", 39, transform);

        /// <summary>Gives a formula its words.</summary>
        void Write(Formula f)
        {
            if (f.Words == null)
            {
                f.Words = HudKit.Line(WordsCanvas.transform, "Words", "", WordsPx, Color.white);
                f.Words.enabled = false;
            }

            // (one over the streams may have found room only for its name in one line)
            string words = f.Spot.Say == Say.After ? f.Law.name
                : WordsOf(f.At, f.Law, OverHere && f.Spot.Words.y < (WordsGap + (SaysMoment ? 3 : 2) * WordsLine) * ScreenLayout.LabelScale ? OneLine : 30);
            int first = SaysMoment ? words.IndexOf('\n') : -1;
            f.Words.text = first < 0 ? LawUi.Rich(words) : "<color=#FFFFFF>" + words.Substring(0, first) + "</color>" + LawUi.Rich(words.Substring(first));
            f.Words.fontSize = WordsPx * ScreenLayout.LabelScale / UiFactory.CanvasScale;
        }

        /// <summary>The words go with their formula (<see cref="Say"/>).</summary>
        static void PlaceWords(Formula f, float alpha)
        {
            bool shown = alpha > 0.02f;
            if (f.Words.enabled != shown) f.Words.enabled = shown;
            if (!shown) return;
            Color ink = f == Current.pointedFormula ? Color.white : WordsInk;
            ink.a = alpha;
            if (f.Words.color != ink) f.Words.color = ink;
            float px = ScreenLayout.LabelScale, k = 1 / UiFactory.CanvasScale;
            Rect all = f.Spot.Rect(Current.dots[f.At.Index].Screen);
            if (f.Spot.Say == Say.After)
            {
                Vector2 room = new Vector2(f.Spot.Words.x + (40 - RowGap) * px, f.Spot.Words.y), from = new Vector2(all.xMax - f.Spot.Words.x + RowGap * px, all.center.y);
                f.Words.alignment = TextAlignmentOptions.Left;
                f.Words.rectTransform.Place(Vector2.zero, new Vector2(0, 0.5f), from * k, room * k);
                return;
            }

            bool over = f.Spot.Say == Say.Over;
            float high = f.Spot.Words.y - WordsGap * px;
            Vector2 size = new Vector2(f.Spot.Words.x + 40, high) * k, at = new Vector2(all.center.x, over ? all.yMax : all.yMin + high) * k;
            f.Words.alignment = over ? TextAlignmentOptions.Bottom : TextAlignmentOptions.Top;
            f.Words.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 1), at, size);
        }
    }
}
