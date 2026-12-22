using System.Collections.Generic;
using UnityEngine;
using Why.Director;
using Why.Humans.Lives;

namespace Why.Humans.Bands
{
    /// <summary>
    /// The rings with which the tour marks what a stop speaks of (<see cref="TourStep.HighlightKeys"/>), and its arrow from the
    /// narration's card to a ring of its own, as places on the screen that names keep clear of. Main thread.
    /// </summary>
    public sealed class TourRings
    {
        /// <summary>Letters stay this far from the middle of a ring, of the ring at the arrow's tip, and from the arrow (px at 1080p).</summary>
        const float Clear = 13f, ClearOfTip = 18f, ClearOfArrow = 4f;

        /// <summary>This near the arrow's tip its caption is read with a name, so the same name is not said twice (px at 1080p).</summary>
        static readonly Vector2 CaptionReach = new Vector2(150f, 40f);

        readonly List<Anchor> anchors = new List<Anchor>();
        readonly List<(Vector2 at, float clear, string of)> rings = new List<(Vector2, float, string)>();

        /// <summary>Points along the arrow (screen pixels), while it can be drawn.</summary>
        readonly Vector2[] path = new Vector2[17];
        Anchor target;
        Rect card;
        string stop;
        bool drawn;

        /// <summary>Looks up what the tour marks now. True when that changed, or the card moved.</summary>
        public bool Follow()
        {
            DirectorMode tour = DirectorMode.Current;
            string now = tour != null ? tour.CurrentStepId : null;
            Anchor pointed = tour != null ? tour.AttentionTarget : null;
            Rect place = card;
            if (now != null && !tour.TryGetCardRect(out place)) place = card; // one card makes way for the next
            if (now == stop && pointed == target && place == card) return false;
            stop = now;
            target = pointed;
            card = place;
            anchors.Clear();
            List<string> keys = now != null ? tour.CurrentTourStep?.HighlightKeys : null;
            for (int i = 0; keys != null && i < keys.Count; i++)
            {
                if (Anchors.TryGet(keys[i], out Anchor a) && a != target) anchors.Add(a);
            }

            return true;
        }

        /// <summary>Finds the rings and the arrow on the screen as the camera stands.</summary>
        public void Find(Camera cam)
        {
            rings.Clear();
            drawn = target != null && Trace(cam);
            if (target != null) Add(target, ClearOfTip, cam);
            foreach (Anchor a in anchors) Add(a, Clear, cam);
        }

        void Add(Anchor a, float clear, Camera cam)
        {
            Vector3 at = cam.WorldToScreenPoint(a.World);
            if (at.z > 0 && GraphWarp.FocusFade(a.U, GraphWarp.Current) > 0.05f) rings.Add((at, clear * LabelSystem.UiScale, a.Key));
        }

        /// <summary>The arrow's way from the card to its tip, as <see cref="AttentionArrow"/> bends it. False if there is none.</summary>
        bool Trace(Camera cam)
        {
            Vector3 at = cam.WorldToScreenPoint(target.World);
            float scale = UiFactory.CanvasScale;
            Vector2 tip = new Vector2(at.x, at.y) / scale;
            if (at.z <= 0 || card.width <= 0 || card.Contains(tip)) return false;
            Vector2 from = PanelPlacement.EdgePoint(card, tip, 10f, out Vector2 outward);
            float far = (tip - from).magnitude;
            Vector2 leave = from + outward * (0.4f * far), arrive = tip - (tip - leave).normalized * (0.3f * far);
            for (int i = 0; i < path.Length; i++)
            {
                float t = i / (path.Length - 1f), s = 1 - t;
                path[i] = scale * (s * s * s * from + 3 * s * s * t * leave + 3 * s * t * t * arrive + t * t * t * tip);
            }

            return true;
        }

        /// <summary>
        /// Whether the name of an anchor cannot stand at a place on the screen: the arrow runs through it, a ring other than its
        /// own stands on it or too close to it, or the arrow's caption says the same name right there.
        /// </summary>
        public bool Meet(Rect place, string anchorKey)
        {
            float scale = LabelSystem.UiScale, room = ClearOfArrow * scale;
            foreach ((Vector2 at, float clear, string of) in rings)
            {
                float x = Mathf.Max(place.xMin - at.x, at.x - place.xMax, 0), y = Mathf.Max(place.yMin - at.y, at.y - place.yMax, 0);
                if (of != anchorKey ? x * x + y * y < clear * clear : of == target?.Key && x < CaptionReach.x * scale && y < CaptionReach.y * scale) return true;
            }

            Rect around = Rect.MinMaxRect(place.xMin - room, place.yMin - room, place.xMax + room, place.yMax + room);
            for (int i = 1; drawn && i < path.Length; i++)
            {
                if (FamousLives.Cuts(around, path[i - 1], path[i])) return true;
            }

            return false;
        }

        /// <summary>Whether a ring marks this anchor.</summary>
        public bool Mark(string anchorKey)
        {
            foreach ((Vector2 at, float clear, string of) ring in rings)
            {
                if (ring.of == anchorKey) return true;
            }

            return false;
        }

        /// <summary>How far letters must go sideways for the ring of their own anchor to stand beside them, not on them (screen px).</summary>
        public float Aside(Rect letters, string anchorKey)
        {
            foreach ((Vector2 at, float clear, string of) in rings)
            {
                if (of != anchorKey || at.x <= letters.xMin - clear || at.x >= letters.xMax + clear || at.y <= letters.yMin - clear || at.y >= letters.yMax + clear) continue;
                return at.x > letters.center.x ? at.x - clear - letters.xMax : at.x + clear - letters.xMin;
            }

            return 0;
        }
    }
}
