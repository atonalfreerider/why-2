using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The questions of "Six months" that end with yes or no: each one cut plate over the chance that it comes true, ten of a hundred to a
    /// column, "no" at the left and "yes" at the right. The nearer to the middle, the looser a plate hangs and the farther it drifts; at both
    /// ends they lie tight. A few are named at rest, the others when the pointer comes.
    /// </summary>
    public sealed partial class MonthsLayer
    {
        /// <summary>Those whose words stand in the picture: they need no others beside the pointer.</summary>
        readonly List<Plate> called = new List<Plate>();

        float askLeft, askRight, askTop;

        /// <summary>How far under the top the words over the plates end, on a wide screen.</summary>
        const float AskFoot = 100;

        /// <summary>The words of a question that has no name at rest: so wide, in the empty band over the plates.</summary>
        const float AskWide = 400;

        static int Column(float p) => Mathf.Clamp(Mathf.FloorToInt(p * 10 + 1e-4f), 0, 9);

        void Asks(Vector2 canvas, bool tall, float top, float foot)
        {
            List<Plate> named = Named(tall);
            called.Clear();
            float e = tall ? 0 : carded * carded * (3 - 2 * carded);
            float left = tall ? 14 : 110, right = canvas.x - left - (card.Wide + 12) * e, column = (right - left) / 10, ground = foot - (tall ? 20 : 34);
            bool asked = FrontierState.Picked?.Data is Plate;
            // the words of the named stand over the stacks; upright they give way to the card
            float band = tall ? asked ? 0 : 176 : 146, room = ground - (tall ? 5 : 8) - top - band;

            List<Plate>[] stacks = new List<Plate>[10];
            for (int i = 0; i < 10; i++) stacks[i] = new List<Plate>();
            foreach (Plate p in plates) stacks[Column(p.Data.said)].Add(p);
            int most = 1;
            foreach (List<Plate> s in stacks) most = Mathf.Max(most, s.Count);
            float pitch = Mathf.Min(tall ? 27 : 40, room / (most + 0.6f)), high = pitch * (tall ? 0.78f : 0.80f), wide = column * (tall ? 0.84f : 0.80f);
            (askLeft, askRight, askTop) = (left, right, top);
            ClockMesh.Style line = ClockMesh.Style.Of(ClockMesh.Steel, 0.9f);
            line.Move = ClockMesh.Move.Glint;
            for (int c = 0; c < 10; c++)
            {
                mesh.Plank(new Vector2(left + c * column + 2, ground), new Vector2(left + (c + 1) * column - 2, ground), tall ? 2.4f : 5, line);
                // the surest lie at the foot; those with a name on top, where a hairline reaches them
                // and of two on one side the one whose name stands nearer lies higher, or their hairlines would cross
                int side = c < 5 ? 1 : -1;
                stacks[c].Sort((a, b) =>
                {
                    int x = named.IndexOf(a), y = named.IndexOf(b);
                    return x < 0 != y < 0 ? x < 0 ? -1 : 1 : x >= 0 ? side * y.CompareTo(x) : Mathf.Abs(b.Data.said - 0.5f).CompareTo(Mathf.Abs(a.Data.said - 0.5f));
                });
                float at = ground - (tall ? 5 : 8);
                for (int k = 0; k < stacks[c].Count; k++)
                {
                    Plate p = stacks[c][k];
                    float loose = 1 - Mathf.Abs(2 * p.Data.said - 1), own = Mathf.Repeat(p.Index * 0.618034f, 1) - 0.5f, other = Mathf.Repeat(p.Index * 0.754878f + 0.3f, 1) - 0.5f;
                    loose *= loose;
                    p.Size = new Vector2(wide, high);
                    p.At = new Vector2(left + (c + 0.5f) * column + own * loose * 0.16f * column, at - (k + 0.5f) * pitch - 0.10f * pitch * loose);
                    p.Stands = true;
                    ClockMesh.Style s = ClockMesh.Style.Of(p.Tier, (p.Tier == ClockMesh.White ? 0.62f : p.Tier == ClockMesh.Mind ? 1.15f : 1.05f) * (named.Contains(p) ? 1.25f : 1));
                    s.Id = p.Index;
                    s.Move = loose < 0.12f ? ClockMesh.Move.Grow : ClockMesh.Move.Loose;
                    s.Sway = 5 * loose * pitch / 40;
                    s.At = 0.05f + 0.03f * c + 0.025f * k;
                    s.From = new Vector2(0, 26);
                    s.Near = 2 * loose;
                    bool shown = FrontierState.Picked?.Data == p;
                    if (shown)
                    {
                        s.Edge = 1;
                        s.Near = 12;
                    }

                    // the ends of a loose plate do not lie level
                    Vector2 half = new Vector2(0.5f * wide, other * loose * 0.42f * high);
                    mesh.Plank(p.At - half, p.At + half, high * (shown ? 1.15f : 1), s);
                }
            }

            float words = tall ? 14 : 18, under = ground + (tall ? 14 : 24);
            Word("no", words, FrontierUi.Bright, new Vector2(left + (tall ? 0 : 4), under), FromLeft);
            Word("as likely as not", tall ? 14 : 15, FrontierUi.Quiet, new Vector2(0.5f * (left + right), under), Centred);
            Word("yes", words, FrontierUi.Bright, new Vector2(right - (tall ? 0 : 4), under), FromRight);
            if (!asked) Word("The looser a plate hangs, the nearer to even.", 14, FrontierUi.Quiet, new Vector2(0.5f * (left + right), under + (tall ? 18 : 24)), Centred);
            if (tall) NamesUpright(named, asked, top);
            else
            {
                NamesWide(named, canvas, top, e);
                Leads(top, column);
            }
        }

        /// <summary>From the band over the plates a hairline comes down beside the column to each plate that has no name there, while the pointer is on it.</summary>
        void Leads(float top, float column)
        {
            foreach (Plate p in plates)
            {
                if (called.Contains(p) || FrontierState.Picked?.Data == p) continue;
                float x = Beside(p, column), side = Mathf.Sign(x - p.At.x);
                Vector2 end = new Vector2(p.At.x + side * (0.5f * p.Size.x + 2), p.At.y);
                Hair(new Vector2(x, top + AskFoot + 8), new Vector2(x, end.y), 0.6f, ClockMesh.ComesWith(p.Index), 0, 8);
                Hair(new Vector2(x, end.y), end, 0.6f, ClockMesh.ComesWith(p.Index), 0, 8);
            }
        }

        /// <summary>The gap between the plate's column and the next one toward the middle.</summary>
        float Beside(Plate p, float column)
        {
            int c = Column(p.Data.said);
            return askLeft + (c < 5 ? c + 1 : c) * column;
        }

        /// <summary>The two that are surest on each side and those that matter most, from no to yes; upright only the latter.</summary>
        List<Plate> Named(bool tall)
        {
            List<Plate> found = new List<Plate>();
            foreach (Plate p in plates)
            {
                if (p.Data.matters > 0) found.Add(p);
            }

            if (!tall)
            {
                List<Plate> all = new List<Plate>(plates);
                all.Sort((a, b) => a.Data.said.CompareTo(b.Data.said));
                foreach (int i in new[] { 0, 1, all.Count - 1, all.Count - 2 })
                {
                    if (i >= 0 && i < all.Count && !found.Contains(all[i])) found.Add(all[i]);
                }
            }

            // a squarer screen has room for fewer names side by side: the surest give way, the last first
            float room = UiFactory.CanvasSize.x - 2 * HudKit.Margin + 18;
            while (!tall && found.Count * 224 > room && found.Exists(p => p.Data.matters == 0)) found.RemoveAt(found.FindLastIndex(p => p.Data.matters == 0));

            found.Sort((a, b) => a.Data.said != b.Data.said ? a.Data.said.CompareTo(b.Data.said) : a.Index.CompareTo(b.Index));
            return found;
        }

        void NamesWide(List<Plate> named, Vector2 canvas, float top, float e)
        {
            // with a card open the wall is narrower and the card tells of the one: no names
            if (named.Count == 0 || e > 0.5f) return;
            called.AddRange(named);
            const float Wide = 206, Beside = 224;
            float[] at = new float[named.Count];
            for (int i = 0; i < at.Length; i++) at[i] = named[i].At.x - 0.5f * Wide;
            Apart(at, Mathf.Min(Beside, (canvas.x - 2 * HudKit.Margin + Beside - Wide) / named.Count), HudKit.Margin, canvas.x - HudKit.Margin - Wide);
            for (int i = 0; i < named.Count; i++)
            {
                Plate p = named[i];
                float middle = at[i] + 0.5f * Wide, foot = top + AskFoot;
                Action open = () => FrontierState.Picked = p.Pick;
                // its chance stands over the words, at rest and pointed at
                string says = "<color=#" + UiFactory.Hex(FrontierUi.Quiet) + ">" + MonthsNumbers.Chance(p.Data.said) + "</color>\n" + MonthsNumbers.Raised(p.Data.text);
                Word(says, 15, FrontierUi.Bright, new Vector2(middle, foot), new Vector2(0.5f, 0), p.Index, 3, open, Wide);
                Word(says, 15, FrontierUi.Bright, new Vector2(middle, foot), new Vector2(0.5f, 0), p.Index, 1, open, Wide);
                // to the top of its plate where that lies free, else to the end that is on the way
                float half = 0.5f * p.Size.x;
                bool first = true;
                foreach (Plate q in plates) first &= Column(q.Data.said) != Column(p.Data.said) || q.At.y >= p.At.y;
                Vector2 end = first ? p.At - new Vector2(0, 0.5f * p.Size.y + 2) : p.At + new Vector2(middle < p.At.x ? -half - 3 : half + 3, -0.1f * p.Size.y);
                Vector2 from = new Vector2(middle, foot + 8);
                if (!first)
                {
                    // where the next stack stands in the way it comes down in the gap before it
                    int side = middle < p.At.x ? -1 : 1, next = Column(p.Data.said) + side;
                    float gap = askLeft + (side > 0 ? next : next + 1) * (askRight - askLeft) / 10, high = float.PositiveInfinity;
                    foreach (Plate q in plates)
                    {
                        if (Column(q.Data.said) == next) high = Mathf.Min(high, q.At.y - 0.5f * q.Size.y - 14);
                    }

                    if (side * (middle - gap) > 0 && high < end.y && Mathf.LerpUnclamped(from.y, end.y, (gap - from.x) / (end.x - from.x)) > high)
                    {
                        Vector2 knee = new Vector2(gap, high), low = new Vector2(gap, end.y);
                        Hair(from, knee, 0.42f, ClockMesh.OnlyWith(p.Index), 0.7f, 8);
                        Hair(knee, low, 0.42f, ClockMesh.OnlyWith(p.Index), 0.7f, 8);
                        from = low;
                    }
                }

                Hair(from, end, 0.42f, ClockMesh.OnlyWith(p.Index), 0.7f, 8);
            }
        }

        /// <summary>Upright those that matter stand in a list under the heading, each with its chance.</summary>
        void NamesUpright(List<Plate> named, bool asked, float top)
        {
            if (asked) return;
            called.AddRange(named);
            float at = top;
            foreach (Plate p in named)
            {
                Action open = () => FrontierState.Picked = p.Pick;
                Word(MonthsNumbers.Chance(p.Data.said), 14, FrontierUi.Bright, new Vector2(14, at), Hanging, p.Index, 4, open, 78);
                Word(MonthsNumbers.Raised(p.Data.text), 14, FrontierUi.Plain, new Vector2(98, at), Hanging, p.Index, 4, open, UiFactory.CanvasSize.x - 112);
                at += p.Data.text.Length > 58 ? 42 : p.Data.said < 0.01f || p.Data.said > 0.99f ? 42 : 25;
            }
        }

        /// <summary>The question the pointer is on, in full; with the card open the card says it.</summary>
        void Ask(int of)
        {
            Plate p = of >= 0 && of < plates.Length ? plates[of] : null;
            if (p == null || !p.Stands || FrontierState.Picked?.Data == p || called.Contains(p))
            {
                Tell(default);
                return;
            }

            bool tall = ScreenLayout.IsPortrait;
            string chance = "<color=#" + UiFactory.Hex(FrontierUi.Quiet) + ">" + MonthsNumbers.Chance(p.Data.said) + "</color>", text = MonthsNumbers.Raised(p.Data.text);
            // upright under the heading; on a wide screen where the named ones stand, a hairline leads down to it
            Tell(tall
                ? new Say { Text = text + "\n" + chance, Size = 14, Tone = FrontierUi.Bright, Id = -1, Wrap = UiFactory.CanvasSize.x - 28, At = new Vector2(14, askTop), Pivot = Hanging, Align = TMPro.TextAlignmentOptions.TopLeft }
                : new Say
                {
                    Text = chance + "\n" + text, Size = 17, Tone = FrontierUi.Bright, Id = -1, Wrap = AskWide,
                    At = new Vector2(Mathf.Clamp(Beside(p, (askRight - askLeft) / 10), HudKit.Margin + 0.5f * AskWide, askRight + 60 - 0.5f * AskWide), askTop + AskFoot),
                    Pivot = new Vector2(0.5f, 0), Align = TMPro.TextAlignmentOptions.Top
                });
        }
    }
}
