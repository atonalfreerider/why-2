using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// The first visit to "Why": the picture builds itself and says six short lines, one after the other. Everything stands on what
    /// it needs, money runs down it, what stays beyond the usual is gold, the gold rises to those who own, they pour it back; then it
    /// is the viewer's. Nobody has to wait for it: any touch ends it at once. It comes by itself once in a session, and again when
    /// somebody asks (<see cref="Begin"/>). It only turns lights up and down (<see cref="ChainState.BodyLight"/>,
    /// <see cref="ChainState.StreamLight"/>, <see cref="ChainRing.Staged"/>), so what it says is what there is to see.
    /// </summary>
    public sealed class ChainGuide : GraphModule
    {
        /// <summary>Seconds a line stands, and one beside which other words come.</summary>
        const float Each = 4f, Longer = 5.5f;

        /// <summary>Under the frontier's own interface.</summary>
        const int SortingOrder = 41;

        /// <summary>How many names stand in the tree at most while it speaks.</summary>
        const int Names = 6;

        const string Ask = "Show me how";

        sealed class Beat
        {
            public string Says;

            /// <summary>How bright the line from the peak to the ground, the wood and what runs in it, the crowns with most gold, those that are given most, and all others are.</summary>
            public float Stair, Streams, Rich, Fed, Rest;

            public RingStage Ring;
            public Action<List<(int node, string line)>> Name;
        }

        public override int Order => 78;

        /// <summary>It speaks this moment.</summary>
        public static bool Running { get; private set; }

        /// <summary>It has spoken in this session: from now on only when asked.</summary>
        static bool seen;

        static ChainGuide current;

        GraphRoot root;
        ChainNet net;
        Beat[] beats;
        readonly HashSet<int> stair = new HashSet<int>(), rich = new HashSet<int>(), fed = new HashSet<int>();
        readonly List<(int node, string line)> names = new List<(int, string)>();
        FrontierWord ask;
        RectTransform row, dots;
        Image[] marks;
        UiFade askFade, dotsFade;
        float since;
        int at = -1, laid = -1;
        Lens lens;
        bool test;

        /// <summary>Speaks from the first line on; once more: from the start again. Only where the tree of today stands.</summary>
        public static void Begin()
        {
            if (current == null || current.beats == null) return;
            // under "What may come?" it walks through the years ahead and stays in the question
            if (ChainFate.Walk()) return;
            // it speaks of all of it; another lens would light something else
            FrontierState.Lens = Lens.People;
            current.Speak(0);
        }

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            current = this;
            Running = false;
            test = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-frshots" || a.StartsWith("-smoke", StringComparison.Ordinal));
            Canvas canvas = UiFactory.CreateCanvas("Why, the first visit", SortingOrder, transform);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            row = UiFactory.Rect(canvas.transform, "Row");
            ask = new FrontierWord(row, "Ask", Ask, FrontierUi.Small, FrontierUi.Quiet, Begin) { Reach = 10 };
            dots = UiFactory.Rect(canvas.transform, "Lines");
            askFade = new UiFade(row.gameObject, 0, 4, true);
            dotsFade = new UiFade(dots.gameObject, 0, 4, false);
        }

        void OnDestroy()
        {
            if (current != this) return;
            current = null;
            Running = false;
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            net = ChainState.Net;
            if (net == null || ChainForm.Now == null) return;
            beats = Tell();
            marks = new Image[beats.Length];
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i] = FrontierUi.Picture(dots, "Line " + (i + 1), FrontierMark.Disc, FrontierUi.Quiet, 6);
                RectTransform r = marks[i].rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0, 1);
                r.anchoredPosition = new Vector2(3 + 14 * i, -8);
            }

            // before all others: while it speaks nobody else does
            ChainWords.Before.Insert(0, () => Running ? beats[at].Says : null);
            ChainState.BodyLight.Insert(0, n => Running ? Lit(beats[at], n.Index) : null);
            ChainState.StreamLight.Insert(0, l => Running ? beats[at].Streams * ChainForm.Now.Quiet(l) : null);
            FrontierShots.Setting("guide", v =>
            {
                if (v == "none") End();
                else if (v == "first") seen = test = false;   // as for someone who opens it for the first time
                else Speak(int.TryParse(v, out int k) ? Mathf.Clamp(k - 1, 0, beats.Length - 1) : 0);
            });
        }

        float Lit(Beat b, int node)
        {
            float light = b.Rest;
            if (stair.Contains(node)) light = Mathf.Max(light, b.Stair);
            if (rich.Contains(node)) light = Mathf.Max(light, b.Rich);
            return fed.Contains(node) ? Mathf.Max(light, b.Fed) : light;
        }

        /// <summary>One touches here, one does not click.</summary>
        static bool Fingers => Application.isMobilePlatform || ScreenLayout.IsPortrait || Mouse.current == null && Touchscreen.current != null;

        static string Loud(string words) => "<b><cspace=-0.04em><color=#FFFFFF>" + words + "</color></cspace></b>";

        /// <summary>The six lines, and what is lit while each is said.</summary>
        Beat[] Tell()
        {
            // the ring is there from the first line, as faint as what nobody has spoken of yet
            RingStage faint = new RingStage { Closed = 1, Ring = 0.30f };
            List<Beat> told = new List<Beat>
            {
                new Beat { Says = Loud("Everything stands\non what it needs."), Stair = 1, Streams = 0.55f, Rest = 0.55f, Ring = faint, Name = Steps },
                new Beat { Says = Loud("Money runs down it,\nfrom buyer to seller."), Stair = 0.6f, Streams = 1.25f, Rest = 0.30f, Ring = faint, Name = Steps },
                new Beat { Says = Loud("What stays beyond\nthe usual is gold."), Stair = 0.45f, Streams = 0.45f, Rich = 1, Rest = 0.16f, Ring = faint, Name = Rich },
                new Beat
                {
                    Says = Loud("Gold rises to those who own."), Stair = 0.40f, Streams = 0.35f, Rich = 1, Rest = 0.16f, Name = Rich,
                    Ring = new RingStage { Closed = 2, Ring = 1.1f, Rising = 1.15f, Words = true }
                },
                new Beat
                {
                    Says = Loud("They pour it back on the peak."), Stair = 0.40f, Streams = 0.35f, Rich = 0.3f, Fed = 1, Rest = 0.16f, Name = Poured,
                    Ring = new RingStage { Closed = 2, Ring = 1, Hands = 1.15f, Rising = 0.25f, Raining = 1.25f }
                },
                new Beat
                {
                    Says = (Fingers ? "Touch one:\n" : "Click one:\n") + Loud("what made it possible?"), Stair = 1, Streams = 1, Rich = 0.8f, Rest = 0.55f,
                    Ring = new RingStage { Closed = 2, Ring = 1, Hands = 1, Rising = 1, Raining = 1, Words = true }
                }
            };
            // nobody knows who owns: it ends with the gold
            if (ChainRing.Owners == null || !ChainRing.Owners.Known) told.RemoveRange(3, 2);
            return told.ToArray();
        }

        void Steps(List<(int node, string line)> into)
        {
            foreach (int i in stair) into.Add((i, null));
        }

        void Rich(List<(int node, string line)> into)
        {
            foreach (int i in rich) into.Add((i, null));
        }

        /// <summary>The two of whom it is told that most came to them; how much of the rest came to whom nobody says.</summary>
        static void Poured(List<(int node, string line)> into)
        {
            foreach ((int node, double _) in ChainPlumesLayer.Given(ChainState.Net, true, true))
            {
                if (into.Count < 2) into.Add((node, null));
            }
        }

        // ---- when it speaks

        /// <summary>The tree of today, and nobody has touched it yet.</summary>
        bool Free => FrontierHud.Shown && FrontierMode.Now == Mode.Why && net.Today && FrontierState.Picked == null && ChainState.Main == null && ChainState.Land < 0
                     && ChainState.Shock == null && ChainScene.Now == Scene.None && !root.TourActive && !FrontierWalk.Running && !FrontierState.Placing;

        void Speak(int line)
        {
            if (!Free) return;
            seen = true;
            beats = Tell();
            stair.Clear();
            rich.Clear();
            foreach (int i in ChainForm.Now.Steps) stair.Add(i);
            List<ChainNet.Node> gold = new List<ChainNet.Node>();
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (n.Here && n.gold > 0) gold.Add(n);
            }

            gold.Sort((a, b) => b.gold.CompareTo(a.gold));
            for (int k = 0; k < gold.Count && k < Names - 1; k++) rich.Add(gold[k].Index);
            fed.Clear();
            foreach ((int node, double _) in ChainPlumesLayer.Given(net))
            {
                if (fed.Count < Names) fed.Add(node);
            }

            laid = ChainRoot.Version;
            lens = FrontierState.Lens;
            Running = true;
            Go(line);
        }

        void Go(int line)
        {
            at = line;
            since = 0;
            ChainRing.Staged = beats[at].Ring;
            names.Clear();
            beats[at].Name?.Invoke(names);
            if (names.Count > 0) ChainLentNames.Take(this, names);
            else ChainLentNames.GiveBack(this);
        }

        void End()
        {
            if (Running) ChainLentNames.GiveBack(this);
            Running = false;
            ChainRing.Staged = null;
        }

        static bool Touched()
        {
            Mouse m = Mouse.current;
            Touchscreen t = Touchscreen.current;
            Keyboard k = Keyboard.current;
            return PointerInput.PressedThisFrame || k != null && k.anyKey.wasPressedThisFrame || t != null && t.primaryTouch.press.wasPressedThisFrame
                   || m != null && (m.rightButton.wasPressedThisFrame || m.middleButton.wasPressedThisFrame || Mathf.Abs(m.scroll.ReadValue().y) > 0.01f);
        }

        void Update()
        {
            if (beats == null || !ChainRoot.Ready) return;
            float dt = Mathf.Min(0.1f, GraphTime.Delta);
            bool free = Free, there = ChainRoot.Shown > 0.97f && ChainState.Settled01 >= 1;
            if (Running)
            {
                since += dt;
                if (!free || !there || laid != ChainRoot.Version || lens != FrontierState.Lens || since > 0.3f && Touched()) End();
                else if (since >= (beats[at].Ring.Words && at + 1 < beats.Length ? Longer : Each))
                {
                    if (at + 1 < beats.Length) Go(at + 1);
                    else End();
                }
            }
            else if (!seen && !test && free && ChainRoot.Shown > 0.002f)
            {
                // on the way there: the ring waits until its line
                if (Touched() && ChainRoot.Shown > 0.5f) seen = true;
                ChainRing.Staged = seen ? null : (RingStage?)beats[0].Ring;
                if (there && !seen) Speak(0);
            }
            else if (ChainRing.Staged != null && ChainScene.Now == Scene.None) ChainRing.Staged = null;

            Row(dt, free && there && ChainScene.Resting && ChainShift.Why == Pushing.None);
        }

        /// <summary>Under the sentence: while it speaks how far it has come, else the word that asks for it.</summary>
        void Row(float dt, bool here)
        {
            bool placed = FrontierWalk.RowAt != Vector2.zero;
            // it shows all of it: beside the question of another lens it would promise something else
            askFade.Show(here && placed && !Running && !ChainRing.Near && FrontierState.Lens == Lens.People && dotsFade.Alpha <= 0.01f);
            dotsFade.Show(Running && placed);
            askFade.Tick(dt);
            dotsFade.Tick(dt);
            ask.Tick(dt);
            if (!placed) return;
            Vector2 p = FrontierWalk.RowAt;
            row.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(p.x, -p.y), new Vector2(200, 30));
            dots.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(p.x, -p.y), new Vector2(120, 20));
            ask.Place(0, 12);
            for (int i = 0; i < marks.Length; i++)
            {
                Color c = i == at && Running ? FrontierUi.Bright : FrontierUi.Quiet;
                marks[i].color = new Color(c.r, c.g, c.b, i <= at && Running ? 1 : 0.35f);
            }
        }
    }
}
