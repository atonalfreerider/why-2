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
            if (current == this) current = null;
        }

        /// <summary>Opens the card of a moment (matter.json's id) beside a name.</summary>
        public static void Open(string id, LabelSpec name)
        {
            MomentCard c = current;
            if (c == null || !Anchors.TryGet("epoch:" + id, out Anchor anchor)) return;
            c.card.Hide();
            c.of = name ?? new LabelSpec();
            c.moment = id;
            c.law = LawDesk.Book?.OfFirst(id);
            c.view = c.root.CurrentPreset?.Id;
            c.openedAt = Time.frameCount;
            c.card.ShowAnchor(c.of, anchor, anchor.Label);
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
            if (of != null)
            {
                bool elsewhere = PointerInput.Available && PointerInput.ReleasedThisFrame && Time.frameCount > openedAt + 1
                    && !HudKit.PointerOverUi() && root.Labels.Hovered != of && !root.Rig.DraggedGround;
                if (root.TourActive || LawDesk.Shown != null || root.CurrentPreset?.Id != view || elsewhere) Close();
            }

            float unit = Mathf.Max(UiFactory.CanvasScale, 1e-4f);
            Rect thing = of == null ? default : root.Labels.Where(of);
            Vector2 at = PointerInput.Available ? PointerInput.Position : Vector2.zero;
            card.Tick(at / unit, UiFactory.CanvasSize, GraphTime.Delta, new Rect(thing.position / unit, thing.size / unit));
        }
    }
}
