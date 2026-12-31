using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Director;

namespace Why.Xr
{
    /// <summary>
    /// The headset menu, held just above the left palm while the palm faces your eyes. It is the guided tour's remote:
    ///
    /// * a header with the scene and the stop being narrated,
    /// * the transport: back, play / pause, next, leave,
    /// * one icon per chapter of the tour (its views, in tour order, colored by level: red matter, green life, blue humans)
    ///   - pinch one to play the narrated tour from where it first reaches that view; the view on screen is lit,
    /// * while the present has the view, in place of the chapters: its ways to see, its questions, the years, the walk and the laws
    ///   (<see cref="XrPresent"/>),
    /// * the present and back; in the economy the way to the universe and the replay of the wave (play / pause: the crest
    ///   advancing year by year, <see cref="Economy.EconomyReplay"/>); and recenter.
    ///
    /// Point with the right hand and pinch (<see cref="XrRig"/> does the pointing; this only builds and refreshes).
    /// </summary>
    public sealed class XrMenu : MonoBehaviour
    {
        const float Width = 600f;
        const float Pad = 14f;
        const float IconCell = 108f;
        const int Columns = 5;
        const float MetresPerUnit = 0.0004f;

        GraphRoot root;
        Canvas canvas;
        RectTransform panel;
        TextMeshProUGUI stop;
        Image playIcon, replayIcon;
        TextMeshProUGUI replayCaption;
        readonly List<(Image ring, string preset)> chapterButtons = new List<(Image, string)>();
        int builtChapters = -1, builtPresent = -1;
        bool builtGraph;
        readonly XrPresent present = new XrPresent();

        public bool Hidden => canvas == null || !canvas.gameObject.activeSelf;

        public Canvas Canvas => canvas;

        public void Init(GraphRoot graphRoot, Transform palm)
        {
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("XR Menu", 400);
            Transform t = canvas.transform;
            t.SetParent(palm, false);
            t.localPosition = Vector3.zero;
            t.localScale = Vector3.one * MetresPerUnit;
            ((RectTransform)t).pivot = new Vector2(0.5f, 0f); // stands on the palm
            panel = UiFactory.Panel(t, "Panel", new Color(UiFactory.PanelColor.r, UiFactory.PanelColor.g, UiFactory.PanelColor.b, 0.97f)).rectTransform; // the names of the world would shine through
            panel.Fill();
            canvas.gameObject.SetActive(false);
            if (!GraphScene.IsEconomy) gameObject.AddComponent<XrWords>();
        }

        public void SetShown(bool show)
        {
            if (canvas == null || show != Hidden) return;
            canvas.gameObject.SetActive(show);
            if (show) Refresh(true);
        }

        void LateUpdate()
        {
            if (Hidden) return;
            Camera cam = Camera.main;
            if (cam != null)
            {
                // face the eyes, upright
                Vector3 toMenu = canvas.transform.position - cam.transform.position;
                if (toMenu.sqrMagnitude > 1e-8f) canvas.transform.rotation = Quaternion.LookRotation(toMenu, Vector3.up);
            }

            Refresh(false);
        }

        /// <summary>Rebuilds when the chapters change (the tour loads, the scene changes); otherwise updates the state.</summary>
        void Refresh(bool force)
        {
            DirectorMode director = root.Modules.OfType<DirectorMode>().FirstOrDefault();
            IReadOnlyList<TourChapter> chapters = director != null ? director.Chapters : System.Array.Empty<TourChapter>();
            int key = GraphScene.IsEconomy || GraphScene.IsPersonal ? 0 : XrPresent.Key;
            bool graphOn = GraphScene.Current == GraphScene.Why && CauseGraph.CgState.On;
            if (force || chapters.Count != builtChapters || key != builtPresent || graphOn != builtGraph) Build(director, chapters, key, graphOn);
            if (key != 0) present.Refresh();
            if (director == null) return;

            bool running = director.TourRunning;
            string current = director.CurrentPresetId;
            if (playIcon != null) playIcon.sprite = ChapterIcons.Get(running && !director.Paused ? "pause" : "play");
            if (replayIcon != null)
            {
                bool replaying = Economy.EconomyReplay.Playing;
                replayIcon.sprite = ChapterIcons.Get(replaying ? "pause" : "replay");
                if (replayCaption != null) replayCaption.text = replaying ? "Pause the replay" : "Replay the wave";
            }
            if (key == 0) stop.text = StopText(director);
            foreach ((Image ring, string preset) in chapterButtons)
            {
                ring.color = running && preset == current ? new Color(1, 1, 1, 0.55f) : UiFactory.ButtonColor;
            }
        }

        static string StopText(DirectorMode director)
        {
            if (!director.TourRunning) return "Pinch a chapter to hear it, or play from the start";
            int step = director.CurrentStep;
            if (step < 0) return "The guided tour";
            if (director.AtEndCard) return GraphScene.IsEconomy ? "End of the tour" : "End of the universe: next leads into the present";
            string id = director.CurrentPresetId;
            string chapter = director.Chapters.FirstOrDefault(c => c.PresetId == id).Title ?? "";
            return $"Stop {step + 1}  ·  {chapter}{(director.Paused ? "  ·  paused" : "")}";
        }

        void Build(DirectorMode director, IReadOnlyList<TourChapter> chapters, int key, bool graphOn)
        {
            foreach (Transform c in panel) Destroy(c.gameObject);
            chapterButtons.Clear();
            playIcon = replayIcon = null;
            replayCaption = null;
            builtChapters = chapters.Count;
            builtPresent = key;
            builtGraph = graphOn;

            float y = -Pad;
            string header = GraphScene.IsEconomy ? "The economy"
                : GraphScene.IsPersonal ? "Your life"
                : key != 0 ? "The present"
                : graphOn ? "Graph of causes"
                : "Why: the universe";
            TextMeshProUGUI title = UiFactory.Text(panel, "Title", header, 26f,
                GraphStyle.Text, TextAlignmentOptions.Left, FontStyles.Bold);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(Pad, y), new Vector2(Width - 2 * Pad, 34));
            y -= 34;
            stop = UiFactory.Text(panel, "Stop", "", 17f, GraphStyle.TextDim, TextAlignmentOptions.Left);
            stop.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(Pad, y), new Vector2(Width - 2 * Pad, 24));
            y -= 34;

            if (key != 0) y = present.Build(panel, y + 32, Pad, Width) - 6;

            // Personal scene views (hands-only navigation across all 4 life pictures)
            if (GraphScene.IsPersonal)
            {
                (string id, string label)[] pviews = { ("overview", "Ways ahead"), ("narrow", "Narrow places"), ("came", "How you came here"), ("before", "Earlier drawing") };
                float pw = (Width - 2 * Pad - 10) / 2f;
                for (int i = 0; i < pviews.Length; i++)
                {
                    string pid = pviews[i].id;
                    Vector2 at = new Vector2(Pad + (i % 2) * (pw + 10), y - (i / 2) * 56);
                    Button b = UiFactory.Button(panel, "Personal " + pid, pviews[i].label, 17f, () => root.Focus(pid));
                    ((RectTransform)b.transform).Place(new Vector2(0, 1), new Vector2(0, 1), at, new Vector2(pw, 48));
                }
                y -= 2 * 56 + 8;
            }

            // transport
            if (director != null && key == 0 && !GraphScene.IsPersonal)
            {
                float bw = (Width - 2 * Pad - 3 * 10) / 4f;
                string[] ids = { "back", "play", "next", "stop" };
                System.Action[] actions =
                {
                    () => { if (director.TourRunning) director.PreviousStep(); },
                    director.PlayPause,
                    () => { if (director.TourRunning) director.NextStep(); else director.StartTour(); },
                    director.ExitTour,
                };
                for (int i = 0; i < 4; i++)
                {
                    Image icon = IconButton(panel, ids[i], actions[i], new Vector2(Pad + i * (bw + 10), y), new Vector2(bw, 64), Color.white, null, out _);
                    if (ids[i] == "play") playIcon = icon;
                }

                y -= 64 + 14;
            }

            // chapters
            float cw = (Width - 2 * Pad) / Columns;
            int shown = key != 0 || GraphScene.IsPersonal ? 0 : chapters.Count;
            for (int i = 0; i < shown; i++)
            {
                TourChapter c = chapters[i];
                int first = c.FirstStep;
                Vector2 at = new Vector2(Pad + i % Columns * cw, y - i / Columns * IconCell);
                IconButton(panel, c.PresetId, () => { if (CauseGraph.CgState.On) CauseGraph.CgState.Go(CauseGraph.CgState.Clock); director.PlayFrom(first); }, at, new Vector2(cw - 6, IconCell - 6),
                    ChapterIcons.Tint(c.PresetId), c.Title, out Image ring);
                chapterButtons.Add((ring, c.PresetId));
            }

            if (shown > 0) y -= (shown + Columns - 1) / Columns * IconCell + 8;

            // Hands-only quick navigation row in Why scene: Graph of Causes, The rules, Economy, Your life
            if (GraphScene.Current == GraphScene.Why && key == 0)
            {
                (string label, System.Action act)[] nav =
                {
                    (graphOn ? "Back to clock" : "Cause graph", () =>
                    {
                        if (director != null && director.TourRunning) director.ExitTour();
                        if (!CauseGraph.CgState.On)
                        {
                            if (root.CurrentPreset == null || root.CurrentPreset.Id != "overview") root.Focus("overview", 0.5f);
                            CauseGraph.CgState.Go(CauseGraph.CgState.Graph);
                        }
                        else
                        {
                            CauseGraph.CgState.Go(CauseGraph.CgState.Clock);
                        }
                    }),
                    ("The rules", () =>
                    {
                        if (director != null && director.TourRunning) director.ExitTour();
                        if (CauseGraph.CgState.On) CauseGraph.CgState.Go(CauseGraph.CgState.Clock);
                        root.Focus(Laws.RootsFrame.View);
                    }),
                    ("Economy", () => GraphRoot.OpenScene(GraphScene.Economy)),
                    ("Your life", () => GraphRoot.OpenScene(GraphScene.Personal)),
                };
                float nw = (Width - 2 * Pad - 10 * (nav.Length - 1)) / nav.Length;
                for (int i = 0; i < nav.Length; i++)
                {
                    Button b = UiFactory.Button(panel, "Nav " + nav[i].label, nav[i].label, 16f, nav[i].act);
                    ((RectTransform)b.transform).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(Pad + i * (nw + 10), y), new Vector2(nw, 48));
                }
                y -= 48 + 10;
            }

            // the Industry Tree / World Map / Back, the economy's replay, recenter
            if (GraphScene.Current == GraphScene.Why && key == 0)
            {
                float cell = (Width - 2 * Pad - 20f) / 3f;
                IconButton(panel, "scene", () => OpenPresent(Frontier.Mode.Why), new Vector2(Pad, y), new Vector2(cell, 56), Color.white,
                    "Industry tree", out _);
                IconButton(panel, "scene", () => OpenPresent(Frontier.Mode.Where), new Vector2(Pad + cell + 10, y), new Vector2(cell, 56), Color.white,
                    "World map", out _);
                IconButton(panel, "recenter", () => XrRig.Instance?.Recenter(), new Vector2(Pad + 2 * (cell + 10), y),
                    new Vector2(cell, 56), Color.white, "Recenter", out _);
            }
            else
            {
                int cells = GraphScene.IsEconomy ? 3 : 2;
                float cell = (Width - 2 * Pad - 10 * (cells - 1)) / cells;
                // from the present the same place leads back to the clock
                System.Action other = key != 0 ? () => root.Focus("overview") : (System.Action)GraphRoot.OpenOtherScene;
                IconButton(panel, "scene", other, new Vector2(Pad, y), new Vector2(cell, 56), Color.white,
                    GraphScene.IsEconomy || GraphScene.IsPersonal ? "The universe" : key != 0 ? "Back to the clock" : "The present", out _);
                if (GraphScene.IsEconomy)
                {
                    replayIcon = IconButton(panel, "replay", () => Economy.EconomyReplay.Toggle(), new Vector2(Pad + cell + 10, y),
                        new Vector2(cell, 56), Color.white, "Replay the wave", out _);
                    replayCaption = replayIcon.transform.parent.Find("Caption")?.GetComponent<TextMeshProUGUI>();
                }

                IconButton(panel, "recenter", () => XrRig.Instance?.Recenter(), new Vector2(Pad + (cells - 1) * (cell + 10), y),
                    new Vector2(cell, 56), Color.white, "Recenter", out _);
            }
            y -= 56 + Pad;

            ((RectTransform)canvas.transform).sizeDelta = new Vector2(Width, -y);
        }

        void OpenPresent(Frontier.Mode mode)
        {
            DirectorMode director = root.Modules.OfType<DirectorMode>().FirstOrDefault();
            if (director != null && director.TourRunning) director.ExitTour();
            if (CauseGraph.CgState.On) CauseGraph.CgState.Go(CauseGraph.CgState.Clock);
            Laws.LawDesk.Show(null);
            root.Focus(GraphRoot.Frontier);
            if (Frontier.FrontierMode.Has(mode)) Frontier.FrontierMode.Now = mode;
        }

        /// <summary>A button with an icon (and an optional caption under or beside it); returns the icon image.</summary>
        static Image IconButton(RectTransform parent, string iconId, System.Action onClick, Vector2 topLeft, Vector2 size, Color tint,
            string caption, out Image background)
        {
            Button b = UiFactory.Button(parent, "Button " + iconId, "", 1f, onClick);
            RectTransform rt = (RectTransform)b.transform;
            rt.Place(new Vector2(0, 1), new Vector2(0, 1), topLeft, size);
            background = b.GetComponent<Image>();

            bool tall = caption != null && size.y > 80;
            float iconSize = Mathf.Min(size.y - (tall ? 34 : 14), tall ? 62 : 40);
            RectTransform ir = UiFactory.Rect(rt, "Icon");
            Image icon = ir.gameObject.AddComponent<Image>();
            icon.sprite = ChapterIcons.Get(iconId);
            icon.color = tint;
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            if (caption == null) ir.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(iconSize, iconSize));
            else if (tall) ir.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(iconSize, iconSize));
            else ir.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(iconSize, iconSize));

            if (caption != null)
            {
                TextMeshProUGUI t = UiFactory.Text(rt, "Caption", caption, tall ? 13f : 17f, GraphStyle.Text,
                    tall ? TextAlignmentOptions.Bottom : TextAlignmentOptions.Left);
                t.textWrappingMode = TextWrappingModes.Normal;
                if (tall) t.rectTransform.Fill(4, 4, 4, iconSize + 8);
                else t.rectTransform.Fill(iconSize + 22, 0, 6, 0);
            }

            return icon;
        }
    }
}
