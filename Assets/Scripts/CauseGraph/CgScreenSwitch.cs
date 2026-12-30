using UnityEngine;
using UnityEngine.UI;
using Why.UI;

namespace Why.CauseGraph
{
    /// <summary>The switch at the top: Clock, a track with three stops, Graph. Drag the stone, or press a word.</summary>
    internal sealed class CgScreenSwitch
    {
        public const float TrackWide = 200f, High = 40f;
        const float Pad = 12f, Apart = 16f, Knob = 26f;

        public readonly RectTransform Rect;
        readonly FrontierWord clock, graph;
        readonly RectTransform track;
        readonly CgScreenStone knob;
        readonly CgScreenStone[] stops = new CgScreenStone[3];
        readonly Image lit;
        public readonly UiFade Fade;

        /// <summary>How far a pointer moves before a press is a drag (canvas units).</summary>
        const float Slack = 6f;

        bool pressed, held;
        /// <summary>Where on the track the pointer went down, and where the switch stood then.</summary>
        float down, grip;
        float shown = -1;

        public float Width { get; private set; }

        public CgScreenSwitch(Transform parent)
        {
            Rect = HudSoft.Plate(parent, "Switch");
            clock = new FrontierWord(Rect, "Clock", "Clock", 17, CgPage.Plain, () => CgState.Go(CgState.Clock)) { Reach = 8 };
            graph = new FrontierWord(Rect, "Graph", "Graph", 17, CgPage.Plain, () => CgState.Go(CgState.Graph)) { Reach = 8 };

            track = UiFactory.Rect(Rect, "Track");
            Image hit = track.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            // the knob at either end reaches out of the track, and is gripped there too
            hit.raycastPadding = new Vector4(-Knob * 0.5f, 0, -Knob * 0.5f, 0);
            var drag = track.gameObject.AddComponent<FrontierDrag>();
            drag.Moved = Drag;
            drag.Ended = Let;

            Image line = UiFactory.Panel(track, "Line", new Color(1, 1, 1, 0.22f), false);
            line.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(TrackWide, 3));
            lit = UiFactory.Panel(track, "Lit", new Color(0.92f, 0.94f, 1, 0.9f), false);
            lit.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 3));
            for (int i = 0; i < 3; i++)
            {
                stops[i] = CgScreenStone.Make(track, "Stop", true);
                stops[i].rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f * i * TrackWide, 0), new Vector2(11, 11));
            }

            knob = CgScreenStone.Make(track, "Knob");
            knob.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Knob, Knob));

            float x = Pad;
            x = clock.Place(x, High * 0.5f) + Apart;
            HudKit.PlaceTopLeft(track, x, 0, new Vector2(TrackWide, High));
            x += TrackWide + Apart;
            x = graph.Place(x, High * 0.5f) + Pad;
            Width = Mathf.Ceil(x);
            Rect.sizeDelta = new Vector2(Width, High);
            LabelSystem.KeepClear(Rect);
            Fade = new UiFade(Rect.gameObject, 0, 4f, true);
        }

        void Drag(Vector2 screen, Camera cam)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, screen, cam, out Vector2 at)) return;
            float along = (at.x - track.rect.xMin) / TrackWide;
            if (!pressed)
            {
                (pressed, down, grip) = (true, along, CgState.Blend);
                return;
            }

            if (!held && Mathf.Abs(along - down) * TrackWide < Slack) return;
            // the knob goes as far as the hand has gone, it never jumps to it
            held = true;
            CgState.Hold(Mathf.Clamp01(grip + along - down));
        }

        void Let()
        {
            if (!pressed) return;
            // a press without a drag: fly to the stop that was pressed
            CgState.Go(held ? CgState.Want : Mathf.Clamp01(down));
            pressed = held = false;
        }

        public void Tick(float dt)
        {
            Fade.Tick(dt);
            if (Fade.Alpha <= 0) return;
            clock.Tick(dt);
            graph.Tick(dt);
            float at = CgState.Blend;
            if (Mathf.Abs(at - shown) < 0.0005f) return;
            shown = at;
            knob.rectTransform.anchoredPosition = new Vector2(at * TrackWide, 0);
            lit.rectTransform.sizeDelta = new Vector2(at * TrackWide, 3);
            clock.Rest = at < 0.25f ? Color.white : CgPage.Quiet;
            graph.Rest = at > 0.75f ? Color.white : CgPage.Quiet;
        }
    }
}
