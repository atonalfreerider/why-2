using UnityEngine;
using Why.Laws;
using Why.UI;

namespace Why.Matter
{
    /// <summary>
    /// The card of a moment of matter: a press on its name ("Quarks 10^-12 s") brings it beside the name, with the whole of what happened and, where the book names
    /// one (<see cref="LawBook.OfFirst"/>), a way to the law that was at work. It stays until its cross, Escape, a press elsewhere or another view.
    /// </summary>
    [GraphScenes(GraphScene.Why)]
    public sealed class MomentCard : GraphModule
    {
        /// <summary>Over the HUD's cards of the names, under the card of a law.</summary>
        const int SortingOrder = 45;

        static MomentCard current;

        GraphRoot root;
        HudTooltip card;
        LabelSpec of;
        string moment, view;
        Law law;
        int openedAt;
        bool upright;

        /// <summary>Where the name last stood (canvas units): the card stays there when the name leaves the picture or gives way to others.</summary>
        Rect stood;

        /// <summary>Escape closes this card and nothing that lies behind it.</summary>
        readonly EscapeShield escape = new EscapeShield();

        /// <summary>The card stands.</summary>
        public static bool IsOpen => current != null && current.of != null;

        public override int Order => 63;

        public override void Init(GraphRoot graphRoot)
        {
            current = this;
            root = graphRoot;
            card = new HudTooltip(UiFactory.CreateCanvas("Moment card", SortingOrder, transform).transform);
            Frontier.FrontierShots.Setting("moment", v => Open(v, null));
        }

        void OnDestroy()
        {
            escape.Drop();
            if (current == this) current = null;
        }

        /// <summary>Opens the card of a moment (matter.json's id) beside a name; <paramref name="when"/>: its time in words, where the years ago do not tell it.</summary>
        public static void Open(string id, LabelSpec name, string when = null)
        {
            MomentCard c = current;
            if (c == null || !Anchors.TryGet("epoch:" + id, out Anchor anchor)) return;
            // one card at a time: a law's, or what a tap on a blade holds, goes first
            LawDesk.Show(null);
            SpacePointer.LetGo();
            c.card.Hide();
            c.stood = default;
            c.of = name ?? new LabelSpec();
            c.moment = id;
            c.law = LawDesk.Book?.OfFirst(id);
            c.view = c.root.CurrentPreset?.Id;
            c.openedAt = Time.frameCount;
            c.upright = ScreenLayout.IsPortrait;
            if (when == null) c.card.ShowAnchor(c.of, anchor, anchor.Label);
            else c.card.Show(c.of, anchor.Label, HudKit.LevelName(anchor.Level).ToUpperInvariant() + "    " + when, anchor.Blurb, true);
            c.card.Hold(c.law == null ? null : "The law at work: " + LawUi.Plain(c.law.name) + " \u203a", c.Follow, c.Close);
        }

        /// <summary>Closes the card; false when none stands.</summary>
        public static bool LetGo()
        {
            if (!IsOpen) return false;
            current.Close();
            return true;
        }

        void Follow()
        {
            Law to = law;
            Close();
            LawDesk.Show(to);
        }

        void Close()
        {
            of = null;
            card.Hide();
        }

        void Update()
        {
            if (card == null || root == null || !root.IsLoaded) return;
            escape.Stand(of != null && !HudKit.TypingInField() && !Hud.SheetUp);
            if (escape.Pressed) Close();
            if (of != null)
            {
                bool elsewhere = PointerInput.Available && PointerInput.ReleasedThisFrame && Time.frameCount > openedAt + 1
                    && !HudKit.PointerOverUi() && root.Labels.Hovered != of && !root.Rig.DraggedGround;
                if (root.TourActive || LawDesk.Shown != null || root.CurrentPreset?.Id != view || ScreenLayout.IsPortrait != upright || elsewhere) Close();
            }

            float unit = Mathf.Max(UiFactory.CanvasScale, 1e-4f);
            Rect thing = of == null ? default : root.Labels.Where(of);
            if (thing.width > 0) stood = new Rect(thing.position / unit, thing.size / unit);
            Vector2 at = PointerInput.Available ? PointerInput.Position : Vector2.zero;
            card.Tick(at / unit, UiFactory.CanvasSize, GraphTime.Delta, stood);
        }
    }
}
