using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Laws
{
    /// <summary>One equation on a sheet of the rules: a law's or a kind's, and where it stands. A law without room for it stands where the words say how many more there are of
    /// its kind.</summary>
    internal sealed class RootItem
    {
        public string Id = "";
        public Law Law;
        public LawForm Form;
        public LawFormula Formula;
        public int Question, Way = -1;
        public bool Written;

        /// <summary>The middle of the equation, units to a pixel of its picture, its whiteness, how far from E8 along the root.</summary>
        public Vector2 At;

        public float Size, White, Far;

        /// <summary>Its number on the sheet, from 1.</summary>
        public int Number;

        /// <summary>What the shaders know it by: its question and its number in one.</summary>
        public float Mark => Question + 8 * Number;

        /// <summary>From the stem to the equation; null for what stands on the stem itself.</summary>
        public Vector2[] Twig;

        /// <summary>The equation, and its name under it (empty where none is written).</summary>
        public Rect Box, Name;
    }

    /// <summary>Quads on their way into a mesh.</summary>
    internal sealed class RootQuads
    {
        readonly List<Vector3> at = new List<Vector3>();
        readonly List<Vector4> a = new List<Vector4>(), b = new List<Vector4>();
        readonly List<int>[] tris;

        public RootQuads(int parts = 1)
        {
            tris = new List<int>[parts];
            for (int i = 0; i < parts; i++) tris[i] = new List<int>();
        }

        public int Count => at.Count;

        public void Point(Vector2 p, Vector4 one, Vector4 two)
        {
            at.Add(p);
            a.Add(one);
            b.Add(two);
        }

        /// <summary>The last four points, given left and right, below and above in turn, are a quad.</summary>
        public void Close(int first, int part = 0)
        {
            tris[part].Add(first);
            tris[part].Add(first + 1);
            tris[part].Add(first + 2);
            tris[part].Add(first + 2);
            tris[part].Add(first + 1);
            tris[part].Add(first + 3);
        }

        /// <summary>A line through points, as broad and as white as said at both ends.</summary>
        /// <param name="most">Half its breadth at most, in units of the app's words, however near one comes; 0: it grows with the rest.</param>
        public void Line(IReadOnlyList<Vector2> p, Vector2 broad, Vector2 white, float far, float mark, float most = 0)
        {
            float all = 0, run = 0;
            for (int i = 1; i < p.Count; i++) all += (p[i] - p[i - 1]).magnitude;
            for (int i = 0; i < p.Count; i++)
            {
                if (i > 0) run += (p[i] - p[i - 1]).magnitude;
                Vector2 way = (i + 1 < p.Count ? (p[i + 1] - p[i]).normalized : Vector2.zero) + (i > 0 ? (p[i] - p[i - 1]).normalized : Vector2.zero);
                Vector2 across = new Vector2(-way.y, way.x).normalized;
                float k = all > 0 ? run / all : 0;
                int v = at.Count;
                for (int side = -1; side <= 1; side += 2)
                    Point(p[i], new Vector4(across.x, across.y, side, Mathf.Lerp(broad.x, broad.y, k) * 0.5f), new Vector4(far + run, Mathf.Lerp(white.x, white.y, k), mark, most));
                if (i > 0) Close(v - 2);
            }
        }

        public Mesh ToMesh(string name)
        {
            Mesh m = new Mesh { name = name, indexFormat = at.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, subMeshCount = tris.Length };
            m.SetVertices(at);
            m.SetUVs(0, a);
            m.SetUVs(1, b);
            for (int i = 0; i < tris.Length; i++) m.SetTriangles(tris[i], i);
            // (its lines grow broad in the shader, and an equation may come from another place)
            Bounds box = m.bounds;
            box.Expand(4000);
            m.bounds = box;
            return m;
        }
    }

    /// <summary>Sets words into quads with the app's own letters.</summary>
    internal sealed class RootLetters
    {
        readonly TextMeshPro text;

        public RootLetters(Transform parent)
        {
            GameObject go = new GameObject("RootLetters");
            go.transform.SetParent(parent, false);
            text = go.AddComponent<TextMeshPro>();
            text.fontSize = 10; // a letter's height is one unit
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.TopLeft;
            go.GetComponent<MeshRenderer>().enabled = false;
        }

        public Texture Picture => text.font.atlasTexture;

        /// <summary>One line of words: its beginning, middle or end (side 1, 0, -1) at x, its foot at y. Returns how wide it is.</summary>
        public float Set(RootQuads to, string words, Vector2 at, float size, int side, float white, float far, float mark)
        {
            text.text = LawUi.Rich(words);
            text.ForceMeshUpdate(true);
            TMP_TextInfo info = text.textInfo;
            if (info.characterCount == 0) return 0;
            float from = info.characterInfo[0].origin, wide = info.characterInfo[info.characterCount - 1].xAdvance - from, foot = info.characterInfo[0].baseLine;
            Vector2 move = new Vector2(at.x - (side == 0 ? 0.5f : side < 0 ? 1 : 0) * wide * size, at.y);
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo c = info.characterInfo[i];
                if (!c.isVisible || c.materialReferenceIndex != 0) continue;
                int v = to.Count;
                One(c.vertex_BL);
                One(c.vertex_BR);
                One(c.vertex_TL);
                One(c.vertex_TR);
                to.Close(v);
            }

            return wide * size;

            void One(TMP_Vertex p) => to.Point(move + new Vector2(p.position.x - from, p.position.y - foot) * size, new Vector4(p.uv.x, p.uv.y, white, far), new Vector4(0, 0, -1, mark));
        }
    }

    /// <summary>
    /// One picture of the rules, made once from its layout and then only moved, grown and dimmed by a few numbers: the lines of the root, the
    /// equations at the ends of its twigs, and the names under them.
    /// </summary>
    internal sealed class RootsSheet
    {
        static readonly int LookId = Shader.PropertyToID("_LwLook"), HotId = Shader.PropertyToID("_LwHot"), GoId = Shader.PropertyToID("_LwGo"), LitId = Shader.PropertyToID("_LwLit");

        public readonly RootsData.Layout Layout;
        public readonly List<RootItem> Items = new List<RootItem>();

        /// <summary>The lines of the root that belong to a question, for the pointer.</summary>
        public readonly List<(Vector2[] Points, int Question)> Limbs = new List<(Vector2[], int)>();

        /// <summary>The questions, across their branches, and where they stand; and with a kind the words that say how many more of its laws there are.</summary>
        public readonly List<(Rect Box, int Question, string Kind)> Asked = new List<(Rect, int, string)>();

        readonly Dictionary<string, RootItem> byId = new Dictionary<string, RootItem>(StringComparer.Ordinal);

        /// <summary>What its equations take to the left and to the right of E8, counted from its middle in its radius.</summary>
        public readonly Rect[] Beside;

        static Rect[] Sides(RootsData.Layout layout, LawBook book)
        {
            Rect[] sides = new Rect[2];
            foreach (Rect e in Equations(layout, book))
            {
                ref Rect side = ref sides[e.center.x < 0 ? 0 : 1];
                side = side.width <= 0 ? e : Rect.MinMaxRect(Mathf.Min(e.xMin, side.xMin), Mathf.Min(e.yMin, side.yMin), Mathf.Max(e.xMax, side.xMax), Mathf.Max(e.yMax, side.yMax));
            }

            return sides;
        }

        /// <summary>What each equation of a layout takes, counted from the middle of E8 in its radius.</summary>
        public static IEnumerable<Rect> Equations(RootsData.Layout layout, LawBook book)
        {
            foreach (KeyValuePair<string, float[]> e in layout.eqs)
            {
                bool kind = e.Key.StartsWith(RootsData.KindKey, StringComparison.Ordinal);
                LawFormula f = kind ? Array.Find(book.forms, x => x.id == e.Key.Substring(RootsData.KindKey.Length))?.formula : book.Of(e.Key)?.formula;
                if (f == null) continue;
                Vector2 middle = (new Vector2(e.Value[0], e.Value[1]) - layout.Centre) / layout.star[2], size = new Vector2(f.w, f.h) * (e.Value[2] / layout.star[2]);
                yield return new Rect(middle - 0.5f * size, size);
            }
        }

        /// <summary>How far from E8 its last twig is.</summary>
        public readonly float Reach;

        /// <summary>How much of it shows; how far the root has grown; how far its equations have come from where they stood before (1: here);
        /// how much shows of what stood nowhere before.</summary>
        public float Show, Grown, Go = 1, Rest = 1;

        /// <summary>Its equations come from the places of the picture before.</summary>
        public bool Came;

        /// <summary>How much shows of its equations, beside their lines.</summary>
        public float Written = 1;

        /// <summary>How long its root has been growing (seconds; below zero: it waits).</summary>
        public float Since = -1;

        /// <summary>Two equations that shine: the number of each and how much.</summary>
        public Vector4 Lit;

        /// <summary>The question whose equations another sheet shows just now, or -1.</summary>
        public int Hide = -1;

        readonly GameObject whole;
        readonly Mesh[] meshes = new Mesh[3];
        readonly MeshRenderer[] shown = new MeshRenderer[3];
        readonly Material lines, words;
        readonly Material[] signs;
        Vector4 lineLook, lineHot, signLook, signHot, signGo, wordHot, litNow;
        bool on;

        /// <param name="before">The sheet its equations come from; null: none.</param>
        /// <param name="strand">A line of its own from E8 (in "Everything", up to the Big Bang); null: none.</param>
        public RootsSheet(RootsData data, RootsData.Layout layout, RootsSheet before, LawBook book, RootLetters letters, Transform parent, Vector2[] strand)
        {
            Layout = layout;
            foreach (KeyValuePair<string, float[]> e in layout.eqs) Item(data, book, e.Key);
            if (layout.more.Count > 0)
            {
                foreach (string law in data.laws) Item(data, book, law);
            }

            Beside = Sides(layout, book);

            RootQuads draw = new RootQuads();
            foreach (float[] l in layout.lines)
            {
                Vector2[] p = Places(l, 6);
                int question = l[1] > 0 || l[0] > 0 ? Whose(p) : -1;
                draw.Line(p, new Vector2(l[2], l[3]), new Vector2(l[4], l[5]), l[0], question);
                Limbs.Add((p, question));
                Reach = Mathf.Max(Reach, l[1]);
            }

            if (strand != null) draw.Line(strand, new Vector2(1.6f, 2.6f), new Vector2(0.85f, 1), 0, -1, 1.5f);
            foreach (RootItem i in Items)
            {
                if (i.Twig == null) continue;
                float[] t = layout.twigs[i.Id];
                draw.Line(i.Twig, Vector2.one * (0.9f * layout.zoom), new Vector2(t[0], t[1]), t[2], i.Mark);
                Reach = Mathf.Max(Reach, t[2] + 60);
            }

            RootQuads write = new RootQuads(2);
            float same = before == null ? 1 : layout.star[2] / before.Layout.star[2];
            foreach (RootItem i in Items)
            {
                if (!i.Written || i.Formula == null) continue;
                RootItem was = before?.Of(i.Id);
                Vector4 stood = new Vector4(0, 0, -1, i.Mark);
                Vector2 half = new Vector2(i.Formula.w, i.Formula.h) * (0.5f * i.Size), wasHalf = default, wasAt = default;
                if (was != null && was.Written)
                {
                    wasAt = layout.Centre + (was.At - before.Layout.Centre) * same;
                    wasHalf = new Vector2(i.Formula.w, i.Formula.h) * (0.5f * was.Size * same);
                    stood.z = was.White;
                }

                int v = write.Count;
                Rect uv = i.Formula.Place;
                for (int c = 0; c < 4; c++)
                {
                    Vector2 way = new Vector2(c % 2 == 0 ? -1 : 1, c < 2 ? -1 : 1);
                    Vector2 there = wasAt + way * wasHalf;
                    write.Point(i.At + way * half, new Vector4(way.x < 0 ? uv.xMin : uv.xMax, way.y < 0 ? uv.yMin : uv.yMax, i.White, i.Far), new Vector4(there.x, there.y, stood.z, stood.w));
                }

                write.Close(v, Mathf.Clamp(i.Formula.picture, 0, 1));
            }

            RootQuads say = new RootQuads();
            foreach (KeyValuePair<string, float[]> n in layout.names)
            {
                RootItem i = Of(n.Key);
                if (i == null) continue;
                float[] at = n.Value;
                string name = i.Law != null ? i.Law.name : i.Form.name;
                i.Name = Say(letters, say, name, at, i.Law != null ? 0.62f : 0.9f, i.Far + 20, i.Mark, 0.9f);
            }

            for (int q = 0; q < data.questions.Length; q++)
            {
                if (layout.words.TryGetValue(data.questions[q].id, out float[] at)) Asked.Add((Say(letters, say, data.questions[q].text, at, at[5], 40, q, 0.35f), q, null));
            }

            foreach (KeyValuePair<string, float[]> m in layout.more)
            {
                int q = data.QuestionOf(m.Key);
                Asked.Add((Say(letters, say, "+" + (int)m.Value[5] + " more \u203a", m.Value, MoreWhite, m.Value[6], q, 0.35f), q, m.Key));
                Reach = Mathf.Max(Reach, m.Value[6]);
            }

            if (layout.words.TryGetValue("bang", out float[] bang)) Say(letters, say, "Big Bang", bang, bang[5], 0, -1, 0.35f);

            whole = new GameObject("Sheet " + layout.name);
            whole.transform.SetParent(parent, false);
            Shader stroke = Shader.Find("Why/LwRootStroke"), sign = Shader.Find("Why/LwRootSign");
            lines = new Material(stroke);
            signs = new Material[2];
            for (int p = 0; p < 2; p++)
            {
                signs[p] = new Material(sign);
                foreach (RootItem i in Items)
                {
                    if (i.Formula == null || i.Formula.picture != p) continue;
                    signs[p].mainTexture = LawDesk.Picture(i.Formula);
                    break;
                }
            }

            words = new Material(sign) { mainTexture = letters.Picture };
            Add(0, "Lines", draw, lines);
            Add(1, "Equations", write, signs);
            Add(2, "Words", say, words);
        }

        void Add(int k, string name, RootQuads quads, params Material[] materials)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(whole.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = meshes[k] = quads.ToMesh("Root" + name);
            MeshRenderer r = shown[k] = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = materials;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.enabled = false;
        }

        public void Drop()
        {
            foreach (Mesh m in meshes) UnityEngine.Object.Destroy(m);
            foreach (Material m in signs) UnityEngine.Object.Destroy(m);
            UnityEngine.Object.Destroy(lines);
            UnityEngine.Object.Destroy(words);
            UnityEngine.Object.Destroy(whole);
        }

        public RootItem Of(string id) => id != null && byId.TryGetValue(id, out RootItem i) ? i : null;

        const float MoreWhite = 0.6f;

        void Item(RootsData data, LawBook book, string id)
        {
            if (byId.ContainsKey(id)) return;
            RootItem i = new RootItem { Id = id };
            if (id.StartsWith(RootsData.KindKey, StringComparison.Ordinal))
            {
                string kind = id.Substring(RootsData.KindKey.Length);
                i.Form = Array.Find(book.forms, f => f.id == kind);
                i.Question = data.QuestionOf(kind);
                i.Formula = i.Form?.formula;
                if (i.Form == null) return;
            }
            else
            {
                i.Law = book.Of(id);
                if (i.Law == null || i.Law.forms.Length == 0) return;
                i.Question = data.QuestionOf(i.Law.forms[0]);
                i.Formula = i.Law.formula;
            }

            if (Layout.eqs.TryGetValue(id, out float[] e))
            {
                i.Written = true;
                if (Layout.twigs.TryGetValue(id, out float[] t)) i.Twig = Places(t, 4);
                (i.At, i.Size, i.White, i.Far, i.Way) = (new Vector2(e[0], e[1]), e[2], e[3], e[4], (int)e[5]);
                Vector2 size = i.Formula != null ? new Vector2(i.Formula.w, i.Formula.h) * i.Size : Vector2.zero;
                i.Box = new Rect(i.At - size * 0.5f, size);
            }
            else if (i.Law != null && Layout.more.TryGetValue(i.Law.forms[0], out float[] m))
            {
                (i.At, i.White, i.Far, i.Way) = (new Vector2(m[0], m[1]), MoreWhite, m[6], (int)m[7]);
                i.Box = new Rect(i.At, Vector2.zero);
            }
            else return;

            byId[id] = i;
            Items.Add(i);
            i.Number = Items.Count;
        }

        static Vector2[] Places(float[] v, int from)
        {
            Vector2[] p = new Vector2[(v.Length - from) / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(v[from + 2 * i], v[from + 2 * i + 1]);
            return p;
        }

        /// <summary>The question a line of the root belongs to: that of the equation nearest its end.</summary>
        int Whose(Vector2[] line)
        {
            Vector2 end = line[line.Length - 1];
            float best = float.MaxValue;
            int question = -1;
            foreach (RootItem i in Items)
            {
                float d = ((i.Twig != null ? i.Twig[0] : new Vector2(i.At.x, i.Box.yMax)) - end).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                question = i.Question;
            }

            return question;
        }

        /// <summary>A name on one line or two; returns the box it takes.</summary>
        static Rect Say(RootLetters letters, RootQuads to, string name, float[] at, float white, float far, float mark, float foot)
        {
            float size = at[2];
            int side = (int)at[3], cut = (int)at[4];
            string first = name, second = null;
            if (cut > 0)
            {
                int space = -1;
                for (int k = 0; k < cut; k++) space = name.IndexOf(' ', space + 1);
                if (space > 0) (first, second) = (name.Substring(0, space), name.Substring(space + 1));
            }

            float wide = letters.Set(to, first, new Vector2(at[0], at[1] - foot * size), size, side, white, far, mark);
            if (second != null) wide = Mathf.Max(wide, letters.Set(to, second, new Vector2(at[0], at[1] - (foot + 1.1f) * size), size, side, white, far, mark));
            float high = size * (second != null ? 2.2f : 1.1f);
            return new Rect(at[0] - (side == 0 ? 0.5f : side < 0 ? 1 : 0) * wide, at[1] - high + (0.9f - foot) * size, wide, high);
        }

        /// <summary>Sets what has changed since the last frame, and nothing else.</summary>
        /// <param name="px">Pixels to a unit where it stands.</param>
        public void Tick(Vector3 at, float size, float px, float alpha, int hot, float dark)
        {
            bool visible = Show * alpha > 0.004f;
            if (visible != on)
            {
                on = visible;
                foreach (MeshRenderer r in shown) r.enabled = visible;
            }

            if (!visible) return;
            Transform t = whole.transform;
            if (t.localPosition != at) t.localPosition = at;
            if (t.localScale.x != size) t.localScale = Vector3.one * size;
            float show = Show * alpha;
            Vector4 look = new Vector4(px, show * Rest, Grown, 0), hotNow = new Vector4(hot, dark, 0, 0);
            if (look != lineLook) lines.SetVector(LookId, lineLook = look);
            if (hotNow != lineHot) lines.SetVector(HotId, lineHot = hotNow);
            if (Lit != litNow)
            {
                litNow = Lit;
                lines.SetVector(LitId, Lit);
                foreach (Material m in signs) m.SetVector(LitId, Lit);
                words.SetVector(LitId, Lit);
            }

            look = new Vector4(show * Written, Grown, Rest, 0);
            if (look != signLook)
            {
                signLook = look;
                foreach (Material m in signs) m.SetVector(LookId, look);
                words.SetVector(LookId, look);
            }

            hotNow = new Vector4(hot, dark, Hide, 0);
            if (hotNow != signHot)
            {
                signHot = hotNow;
                foreach (Material m in signs) m.SetVector(HotId, hotNow);
            }

            hotNow = new Vector4(hot, dark, -1, 1);
            if (hotNow != wordHot) words.SetVector(HotId, wordHot = hotNow);

            Vector4 go = new Vector4(Go, Came ? 1 : 0, 0, 0);
            if (go == signGo) return;
            signGo = go;
            foreach (Material m in signs) m.SetVector(GoId, go);
        }
    }
}
