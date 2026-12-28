using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Humans.Lives;
using Why.UI;

namespace Why.Figures
{
    /// <summary>
    /// The life that is followed, on the graph: its name and role where it begins, its years at both ends, and one light that lives it
    /// from birth to death, again and again, with the year and the age beside it. What lies ahead of the light is dim until it gets there.
    /// </summary>
    public sealed class FollowedLife
    {
        /// <summary>The light waits at the birth until the lens is open, and rests at the end before it begins again (s).</summary>
        const float OpenSeconds = 2f, RestSeconds = 2.5f;

        /// <summary>Calendar years the light lives through in a second, as every other one does, and the least and most a life takes (s).</summary>
        const float YearsPerSecond = 7f, LeastSeconds = 6f, MostSeconds = 14f;

        /// <summary>How bright the line is ahead of the light, and how long it takes to dim when the life begins again (s).</summary>
        const float Ahead = 0.12f, DimSeconds = 0.8f;

        const float TextSize = 16f, TextHeight = 24f, OverLight = Above + HeadHigh + 12f;

        /// <summary>How high the head is that lives the life, and how far over the light it stands (px at 1080p).</summary>
        const float HeadHigh = 46f, Above = 7f;

        /// <summary>How far from the light the head reaches to its side (px at 1080p).</summary>
        const float HeadWide = 24f;

        /// <summary>Room for the mark of the role before the name, and between the letters and the screen's edge (px at 1080p).</summary>
        const float MarkRoom = 18f, Edge = 8f;

        /// <summary>The label system keeps names this far apart (px at 1080p).</summary>
        const float Apart = 9f;

        /// <summary>How many lines through a name are as bad as another name in its place.</summary>
        const int Taken = 20;

        /// <summary>
        /// Where the name, the year of birth and the last year may stand (px at 1080p from the birth and the end), the first
        /// preferred: each takes the first that no bright line runs through, or the fewest. x below 0: it ends there.
        /// </summary>
        static readonly Vector2[] NamePlaces =
        {
            new Vector2(18, -26), new Vector2(18, -48), new Vector2(-4, -32), new Vector2(18, 28), new Vector2(-4, 32), new Vector2(64, -26), new Vector2(64, -48),
            new Vector2(18, -70)
        };

        static readonly Vector2[] BornPlaces = { new Vector2(-14, 0), new Vector2(-14, 19), new Vector2(-14, -19) };
        static readonly Vector2[] EndPlaces = { new Vector2(8, -19), new Vector2(16, 0), new Vector2(8, 19), new Vector2(-8, -19) };

        /// <summary>The same for the name of a linked life, beside the place where its thread leaves it, or arrives.</summary>
        static readonly Vector2[] LeavingPlaces =
        {
            new Vector2(-4, -17), new Vector2(14, -17), new Vector2(-4, 17), new Vector2(-22, 0), new Vector2(14, 17), new Vector2(36, 0),
            new Vector2(-4, -34), new Vector2(14, -34), new Vector2(-4, 34), new Vector2(14, 34)
        };

        static readonly Vector2[] ArrivingPlaces =
        {
            new Vector2(14, -17), new Vector2(-4, -17), new Vector2(14, 17), new Vector2(36, 0), new Vector2(-4, 17), new Vector2(-22, 0),
            new Vector2(14, -34), new Vector2(-4, -34), new Vector2(14, 34), new Vector2(-4, 34)
        };

        readonly LabelSystem labels;
        readonly FamousLives drawn;
        readonly LabelSpec name, born, end;
        readonly RectTransform plate;
        readonly CanvasGroup group;
        readonly TextMeshProUGUI moment;
        /// <summary>Who lives it: a head where the light is, looking the way time runs.</summary>
        readonly Head head;

        /// <summary>Straight pieces of the bright lines, in the world and on the screen.</summary>
        readonly List<(Vector3 a, Vector3 b)> lines = new List<(Vector3, Vector3)>();

        readonly List<(Vector2 a, Vector2 b)> cuts = new List<(Vector2, Vector2)>();
        readonly List<(LabelSpec name, Vector2[] places)> linked = new List<(LabelSpec, Vector2[])>();

        /// <summary>What names stand in already, and the card (screen px).</summary>
        readonly List<Rect> taken = new List<Rect>();

        readonly Vector3[] corners = new Vector3[4];
        RectTransform card;
        FamousLife life;
        double start;
        int shownYear, camera;
        bool placed;

        public FollowedLife(Transform canvas, LabelSystem labels, FamousLives drawn, Transform world)
        {
            head = new Head(world, HeadShapes.Anyone, PeoplesData.Blue, GraphMaterials.QueueHumans + 30, "Followed life") { Lives = false, Run = 0.5f, Bright = 1.7f };
            this.labels = labels;
            this.drawn = drawn;
            name = new LabelSpec { Text = " ", Priority = 900, SizePx = 20, Color = Color.white, Hidden = true, Undimmed = true,
                Plate = new Color(0.008f, 0.016f, 0.05f, 0.7f) };
            born = Year();
            end = Year();
            labels.Add(name);
            labels.Add(born);
            labels.Add(end);

            Image back = UiFactory.Panel(canvas, "Moment", new Color(0.008f, 0.016f, 0.05f, 0.88f), false);
            back.pixelsPerUnitMultiplier = HudKit.CornerScale;
            plate = back.rectTransform;
            plate.SetAsFirstSibling(); // under the card
            plate.pivot = new Vector2(0.5f, 0);
            group = back.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            moment = HudKit.Line(plate, "Text", "", TextSize, Color.white, FontStyles.Normal, TextAlignmentOptions.Center);
            moment.rectTransform.Fill();
        }

        static LabelSpec Year() => new LabelSpec { Text = " ", Priority = 890, SizePx = 16, Color = GraphStyle.Text, Hidden = true, Undimmed = true };

        /// <summary>The moment of the life the light has reached.</summary>
        public double Moment { get; private set; }

        public void Begin(FamousLife of, bool alive)
        {
            life = of;
            start = FlowClock.Seconds + OpenSeconds;
            shownYear = int.MinValue;
            Moment = of.Born;
            name.Data = born.Data = of.Points[0];
            end.Data = of.Points[of.Points.Length - 1];
            name.Ids = born.Ids = end.Ids = IdRange.Single(of.HighlightId); // lit with the life
            labels.SetText(name, of.Label.Text);
            labels.SetText(born, Text(of.Born));
            labels.SetText(end, alive ? "now" : Text(of.End));
            name.Hidden = born.Hidden = end.Hidden = true; // until the lens is open
            lines.Clear();
            linked.Clear();
            placed = false;
            labels.MarkDirty();
            plate.sizeDelta = new Vector2(HudKit.Measure(moment, of.Born < 0 ? "0000 BCE, age 00" : "0000, age 00").x + 18, TextHeight);
        }

        public void End()
        {
            if (life == null) return;
            life = null;
            head.Shown = false;
            name.Hidden = born.Hidden = end.Hidden = true;
            labels.MarkDirty();
            drawn.Follow(-1, null, 0, 1);
        }

        /// <summary>
        /// What there is round the life once the view is reached: the bright lines, in straight pieces (world space), which all
        /// names keep clear of (the life, those linked to it and their threads), the names of the linked lives, and the card.
        /// </summary>
        public void KeepClearOf(List<(Vector3 a, Vector3 b)> pieces, List<(LabelSpec name, int life, float along)> names, RectTransform card)
        {
            lines.Clear();
            lines.AddRange(pieces);
            linked.Clear();
            foreach ((LabelSpec of, int _, float _) in names) linked.Add((of, of.Align == TextAlignmentOptions.Right ? LeavingPlaces : ArrivingPlaces));
            this.card = card;
            placed = false;
        }

        /// <summary>Stands the names and the years where the lines leave room, each time the view has come to rest.</summary>
        void Stand(CameraRig rig)
        {
            if (rig.Flying || GraphWarp.Animating || rig.Version != camera)
            {
                camera = rig.Version;
                placed = false;
                return;
            }

            // the threads are drawn a moment after the lens is open
            if (placed || lines.Count == 0 && FlowClock.Seconds < start) return;
            placed = true;
            cuts.Clear();
            foreach ((Vector3 a, Vector3 b) in lines)
            {
                Vector3 from = rig.Cam.WorldToScreenPoint(a), to = rig.Cam.WorldToScreenPoint(b);
                if (from.z > 0 && to.z > 0) cuts.Add((from, to));
            }

            taken.Clear();
            if (card != null)
            {
                card.GetWorldCorners(corners);
                taken.Add(Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y));
            }

            Place(name, NamePlaces, MarkRoom, rig.Cam);
            Place(born, BornPlaces, 0, rig.Cam);
            Place(end, EndPlaces, 0, rig.Cam);
            foreach ((LabelSpec of, Vector2[] places) in linked) Place(of, places, MarkRoom, rig.Cam);
            name.Hidden = born.Hidden = end.Hidden = false;
            labels.MarkDirty();
        }

        /// <summary>Stands a label clear of the others, where the fewest lines run through it: where it is, if that is as good as any.</summary>
        void Place(LabelSpec label, Vector2[] places, float before, Camera cam)
        {
            float scale = LabelSystem.UiScale, height = 1.1f * label.SizePx;
            Vector2 point = cam.WorldToScreenPoint(GraphWarp.ToWorld(label.Data)), best = places[0];
            Rect stands = default;
            int fewest = int.MaxValue;
            FamousLives.Fit(label, 0);
            for (int i = label.Hidden ? 0 : -1; i < places.Length && fewest > 0; i++)
            {
                Vector2 at = i < 0 ? label.PixelOffset : places[i];
                float x = (at.x < 0 ? at.x - label.Width : at.x) - before;
                Rect room = new Rect(point + new Vector2(x, at.y - 0.5f * height) * scale, new Vector2(label.Width + before, height) * scale);
                if (room.xMin < Edge * scale || room.xMax > Screen.width - Edge * scale) continue;
                int through = 0;
                foreach (Rect other in taken)
                {
                    if (other.Overlaps(room)) through += Taken;
                }

                foreach ((Vector2 a, Vector2 b) in cuts)
                {
                    if (FamousLives.Cuts(room, a, b)) through++;
                }

                if (through >= fewest) continue;
                fewest = through;
                best = at;
                stands = room;
            }

            label.PixelOffset = best;
            TextAlignmentOptions side = best.x < 0 ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
            if (label.Align != side)
            {
                label.Align = side;
                label.TextVersion++; // one that is shown takes its side only with its text
            }

            FamousLives.Fit(label, best.x < 0 ? before : 0); // the mark before it belongs to its room
            float apart = Apart * scale;
            if (stands.width > 0) taken.Add(new Rect(stands.x - apart, stands.y - apart, stands.width + 2 * apart, stands.height + 2 * apart));
        }

        /// <summary>Moves the light on and keeps the year and the age beside it, but for the birth and the end, whose years stand there.</summary>
        public void Tick(CameraRig rig)
        {
            bool lives = life != null && Moment > life.Born && Moment < life.End;
            group.alpha = Mathf.MoveTowards(group.alpha, lives ? 1 : 0, GraphTime.Delta * 4);
            if (life == null) return;
            Stand(rig);
            float seconds = Mathf.Clamp((float)(life.End - life.Born) / YearsPerSecond, LeastSeconds, MostSeconds);
            float t = (float)Math.Max(0, FlowClock.Seconds - start);
            bool again = t >= seconds + RestSeconds;
            t %= seconds + RestSeconds;
            float along = Mathf.Clamp01(t / seconds), dim = again ? Mathf.Clamp01(t / DimSeconds) : 1;
            drawn.Follow(life.Row, name, along, Mathf.Lerp(1, Ahead, dim));
            Moment = life.Born + (life.End - life.Born) * along;
            if (along < 1) Say();

            float at = along * (life.Points.Length - 1);
            int k = Mathf.Min((int)at, life.Points.Length - 2);
            Vector3 here = GraphWarp.ToWorld(Vector3.Lerp(life.Points[k], life.Points[k + 1], at - k)), screen = rig.Cam.WorldToScreenPoint(here);
            Stand(rig, here, GraphWarp.ToWorld(life.Points[k + 1]) - GraphWarp.ToWorld(life.Points[k]));
            plate.position = screen.z > 0 ? Moments(screen) : new Vector3(0, -1e4f, 0);
        }

        /// <summary>Where the year and the age stand: over the head; or beside it, where a tall card reaches down to there.</summary>
        Vector3 Moments(Vector3 light)
        {
            float scale = UiFactory.CanvasScale, half = 0.5f * plate.sizeDelta.x * scale;
            var over = new Vector3(light.x, light.y + OverLight * scale, 0);
            if (card == null || !card.gameObject.activeInHierarchy) return over;
            card.GetWorldCorners(corners);
            if (over.y + (TextHeight + 4) * scale < corners[0].y || over.x + half < corners[0].x || over.x - half > corners[2].x) return over;
            float aside = HeadWide * scale + half, x = light.x + aside < Screen.width - half - Edge * scale ? light.x + aside : light.x - aside;
            return new Vector3(x, light.y + (Above + 0.5f * HeadHigh - 0.5f * TextHeight) * scale, 0);
        }

        /// <summary>The head over the light: as large on the screen from everywhere, seen from the side, its face the way the life goes.</summary>
        void Stand(CameraRig rig, Vector3 here, Vector3 way)
        {
            Transform eye = rig.Cam.transform;
            float per = rig.PixelsPerUnit(here);
            head.Shown = head.Shape != null && per > 0;
            if (!head.Shown) return;
            float size = HeadHigh * LabelSystem.UiScale / (per * (head.Shape.Top - head.Shape.Foot));
            Vector3 along = Vector3.ProjectOnPlane(way, eye.forward);
            Quaternion facing = Quaternion.LookRotation(along.sqrMagnitude > 1e-12f ? along.normalized : eye.right, eye.up);
            // it stands on the light, so that neither the light nor the line runs through its face
            Vector3 chin = here + eye.up * (Above * LabelSystem.UiScale / per - head.Shape.Foot * size);
            head.Root.SetPositionAndRotation(chin, facing);
            head.Root.localScale = Vector3.one * (size / Mathf.Max(1e-6f, head.Root.parent.lossyScale.x));
            head.Tick();
        }

        void Say()
        {
            int year = (int)Math.Floor(Moment);
            if (year == shownYear) return;
            shownYear = year;
            moment.SetText(year < 1 ? "{0} BCE, age {1}" : "{0}, age {1}", (float)(year < 1 ? Math.Max(1, -year) : year), (float)Math.Floor(Moment - life.Born));
        }

        static string Text(double year)
        {
            double y = Math.Round(year);
            return y < 1 ? Math.Max(1, -y).ToString("0") + " BCE" : y.ToString("0");
        }
    }
}
