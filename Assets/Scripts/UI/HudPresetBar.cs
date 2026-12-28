using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Why.UI
{
    /// <summary>
    /// The words at the foot of the economy and of the earlier drawing of "Your life" (the universe has the time track,
    /// <see cref="HudTimeTrack"/>): no boxes, a few plain words. In the economy the lower line names five chapters and the ways
    /// to the other scenes, the line over it the views of the chapter one is in; a chapter opens with the view last seen in it.
    /// The word of what is on screen is white, all others are quiet until the pointer is over them. Where a line is too long for
    /// the screen it breaks into rows; the block is always as tall as the chapter with the most rows needs, so that nothing
    /// over it moves from one chapter to the next.
    /// </summary>
    public sealed class HudPresetBar
    {
        const float ChapterSize = 17f, ViewSize = 15f, RowHeight = 27f, Between = 26f, Inset = 8f;

        sealed class Entry
        {
            /// <summary>The view, or null for a chapter or the way to another scene.</summary>
            public ViewPreset Preset;

            /// <summary>The scene it leads to, or null.</summary>
            public string Scene;

            /// <summary>The chapter it names, or for a view the one it is in; -1 for none.</summary>
            public int Chapter = -1;

            public FrontierWord Word;
            public float Width;
        }

        readonly List<Entry> views = new List<Entry>(), foot = new List<Entry>();
        readonly ViewPreset[] last;
        readonly Image line;
        readonly Action<ViewPreset> open;
        float width;
        int chapter = -1;
        string activeId;

        /// <summary>The bar's rect (anchored bottom-left, positioned by <see cref="Place"/>).</summary>
        public RectTransform Rect { get; }

        /// <summary>Width with every line unbroken, in reference pixels.</summary>
        public float Width { get; }

        /// <summary>The view whose word is under the pointer, if any.</summary>
        public ViewPreset HoveredPreset
        {
            get
            {
                foreach (Entry e in views) if (e.Word.Hovered) return e.Preset;
                return null;
            }
        }

        /// <summary>True while the pointer is over the way to another scene.</summary>
        public bool SceneHovered => HoveredSceneTarget != null;

        /// <summary>The scene the word under the pointer leads to, if any.</summary>
        public string HoveredSceneTarget
        {
            get
            {
                foreach (Entry e in foot) if (e.Scene != null && e.Word.Hovered) return e.Scene;
                return null;
            }
        }

        /// <summary>Rows of the last layout, the chapters' line among them.</summary>
        public int Rows { get; private set; }

        public HudPresetBar(Transform parent, Action<ViewPreset> onClick)
        {
            open = onClick;
            Rect = UiFactory.Rect(parent, "PresetBar");
            Rect.Place(Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one);
            HudSoft.Under(Rect, "Plate").rectTransform.Fill(-18, -14, -18, -14);
            bool personal = GraphScene.IsPersonal;
            Scene("‹  Universe", GraphScene.Why);
            if (personal)
            {
                Scene("‹  Economy", GraphScene.Economy);
                foreach (ViewPreset p in ViewPresets.All)
                {
                    // the pictures of "Your life" have their four words at the foot; these are the earlier drawing's own
                    if (Personal.PersonalPresets.PictureOf(p) != Personal.LifePicture.Before) continue;
                    View(foot, p, p.Id == "before" ? "Overview" : Personal.PersonalPresets.ShortTitle(p), -1, ViewSize);
                }

                last = Array.Empty<ViewPreset>();
            }
            else
            {
                (string chapter, string[] ids)[] chapters = Economy.HillPresets.Chapters;
                last = new ViewPreset[chapters.Length];
                var listed = new HashSet<string>();
                for (int c = 0; c < chapters.Length; c++)
                {
                    int which = c;
                    foot.Add(new Entry { Chapter = c, Word = new FrontierWord(Rect, "Chapter " + chapters[c].chapter, chapters[c].chapter, ChapterSize, FrontierUi.Quiet, () => open(last[which])) });
                    foreach (string id in chapters[c].ids)
                        foreach (ViewPreset p in ViewPresets.All)
                            if (p.Id == id && listed.Add(id)) View(views, p, Economy.HillPresets.ShortTitle(p), c, ViewSize);
                }

                // a view no chapter names stands in the last one, so that none is out of reach
                foreach (ViewPreset p in ViewPresets.All)
                    if (listed.Add(p.Id)) View(views, p, Economy.HillPresets.ShortTitle(p), chapters.Length - 1, ViewSize);
                foreach (Entry e in views)
                    if (last[e.Chapter] == null) last[e.Chapter] = e.Preset;
                chapter = 0;
                Scene("Your life  ›", GraphScene.Personal);
            }

            line = UiFactory.Rect(Rect, "Chosen").gameObject.AddComponent<Image>();
            line.color = Color.white;
            line.raycastTarget = false;
            foreach (List<Entry> list in new[] { views, foot })
                foreach (Entry e in list)
                {
                    e.Word.Reach = 1;
                    e.Width = e.Word.Fit();
                }

            Width = LineWidth(foot, -1);
            for (int c = 0; c < last.Length; c++) Width = Mathf.Max(Width, LineWidth(views, c));
            Width += 2 * Inset;
            SingleRow();
        }

        void Scene(string text, string scene) => foot.Add(new Entry
        {
            Scene = scene, Word = new FrontierWord(Rect, "Scene " + scene, text, ViewSize, FrontierUi.Quiet, () => GraphRoot.OpenScene(scene))
        });

        void View(List<Entry> into, ViewPreset p, string text, int of, float size) =>
            into.Add(new Entry { Preset = p, Chapter = of, Word = new FrontierWord(Rect, "Preset " + p.Id, text, size, FrontierUi.Quiet, () => open(p)) });

        /// <summary>The width of a line with nothing broken: the words of one chapter, or all of the list (-1).</summary>
        static float LineWidth(List<Entry> list, int of)
        {
            float w = -Between;
            foreach (Entry e in list)
                if (of < 0 || e.Chapter == of) w += e.Width + Between;
            return Mathf.Max(0, w);
        }

        /// <summary>Lights the word of the active view and opens its chapter (none is lit for a view of no preset).</summary>
        public void SetActive(ViewPreset preset)
        {
            string id = preset?.Id;
            if (id == activeId) return;
            activeId = id;
            foreach (Entry e in views)
                if (e.Preset.Id == id)
                {
                    chapter = e.Chapter;
                    last[e.Chapter] = e.Preset;
                }

            Lay();
        }

        /// <summary>The light on the word under the pointer.</summary>
        public void Tick(float dt)
        {
            foreach (Entry e in foot) e.Word.Tick(dt);
            foreach (Entry e in views)
                if (e.Chapter == chapter) e.Word.Tick(dt);
        }

        /// <summary>Position the bar's bottom-left corner (canvas units) at a uniform scale.</summary>
        public void Place(float left, float bottom, float scale)
        {
            Rect.anchoredPosition = new Vector2(Mathf.Round(left), Mathf.Round(bottom));
            Rect.localScale = new Vector3(scale, scale, 1);
        }

        /// <summary>Every line unbroken.</summary>
        public void SingleRow()
        {
            width = Width;
            Lay();
        }

        /// <summary>Lines broken where they are wider than the given room; returns the block's height.</summary>
        public float Flow(float maxWidth)
        {
            width = maxWidth;
            Lay();
            return Rect.sizeDelta.y;
        }

        void Lay()
        {
            float inner = Mathf.Max(1, width - 2 * Inset);
            int below = Break(foot, -1, inner, -1), over = 0;
            for (int c = 0; c < last.Length; c++) over = Mathf.Max(over, Break(views, c, inner, -1));
            Rows = below + over;
            float height = Rows * RowHeight + 2 * Inset;
            Rect.sizeDelta = new Vector2(width, height);
            // the chapters at the very foot, the views right over them
            Break(foot, -1, inner, over);
            if (last.Length > 0) Break(views, chapter, inner, over - Break(views, chapter, inner, -1));
            foreach (Entry e in views)
            {
                e.Word.Show(e.Chapter == chapter);
                e.Word.Rest = e.Preset.Id == activeId ? Color.white : FrontierUi.Quiet;
            }

            Entry chosen = null;
            foreach (Entry e in foot)
            {
                bool now = last.Length > 0 ? e.Chapter == chapter && e.Chapter >= 0 : e.Preset != null && e.Preset.Id == activeId;
                e.Word.Rest = now ? Color.white : FrontierUi.Quiet;
                if (now) chosen = e;
            }

            line.enabled = chosen != null;
            if (chosen == null) return;
            Vector2 at = chosen.Word.Rect.anchoredPosition;
            float slack = (chosen.Word.Rect.sizeDelta.x - chosen.Width) * 0.5f;
            HudKit.PlaceTopLeft(line.rectTransform, at.x + slack, -at.y + 24, new Vector2(chosen.Width, 2));
        }

        /// <summary>
        /// Breaks a list (one chapter of it, or all of it) into as few rows as the room allows, evenly filled and each centred;
        /// from is the row the first one stands in, -1 to only count them. Returns how many there are.
        /// </summary>
        int Break(List<Entry> list, int of, float inner, int from)
        {
            float total = LineWidth(list, of);
            int rows = Mathf.Max(1, Mathf.CeilToInt(total / inner));
            while (!Fits(list, of, inner, total / rows, rows, -1) && rows < 12) rows++;
            if (from >= 0) Fits(list, of, inner, total / rows, rows, from);
            return rows;
        }

        bool Fits(List<Entry> list, int of, float inner, float even, int rows, int from)
        {
            int row = 0, start = -1;
            float x = -Between;
            for (int i = 0; i <= list.Count; i++)
            {
                bool end = i == list.Count;
                if (!end && of >= 0 && list[i].Chapter != of) continue;
                float next = end ? 0 : x + Between + list[i].Width;
                // a row ends where it is full, or where the word would take it further over an even share than it is short of it now
                if (start >= 0 && (end || next > inner || next - even > even - x && row < rows - 1))
                {
                    if (from >= 0) Set(list, of, start, i, x, from + row);
                    if (end) return true;
                    if (++row >= rows) return false;
                    x = -Between;
                    start = -1;
                    next = list[i].Width;
                }

                if (end) return true;
                if (start < 0) start = i;
                x = next;
            }

            return true;
        }

        void Set(List<Entry> list, int of, int start, int end, float wide, int row)
        {
            float x = (width - wide) * 0.5f, y = Inset + (row + 0.5f) * RowHeight;
            for (int i = start; i < end; i++)
            {
                if (of >= 0 && list[i].Chapter != of) continue;
                list[i].Word.Place(x, y);
                x += list[i].Width + Between;
            }
        }
    }
}
