using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>What the data file knows about anyone's money and temper (build_person.py). Fields marked assumed there end in "~".</summary>
    internal sealed class PersonFacts
    {
        public sealed class Spending
        {
            public string id;

            /// <summary>The share of it that answers a fear; how each side divides; what one standard deviation of a trait does to it (log).</summary>
            public float fear;

            public float[] wants, fears, tilts;
        }

        public sealed class Fifth
        {
            [JsonProperty("income~")] public float income;
            public float[] shares;
        }

        public sealed class Saving
        {
            public float[] percentile, percent, perTrait, ageFrom, perAge;
        }

        public sealed class Answers
        {
            public float generous, strict, taking, strangers;
            [JsonProperty("slip~")] public float slip;
            [JsonProperty("forgive~")] public float forgive;
        }

        public sealed class Inherited
        {
            public float all, twins, ahead, bold, guard;
        }

        public string[] wants, fears;
        public Spending[] kinds;
        public Fifth[] fifths;
        public float necessitiesPerTenfold;
        [JsonProperty("mostNecessities~")] public float mostNecessities;
        [JsonProperty("needPerTenfold~")] public float needPerTenfold;
        [JsonProperty("fearPerAnxiety~")] public float fearPerAnxiety;
        public Saving saving;
        public Answers answers;
        public Inherited inherited;
    }

    /// <summary>A day of one person's money: how much there is, and where each dollar of it goes.</summary>
    internal sealed class PersonDay
    {
        /// <summary>Dollars a day.</summary>
        public double Dollars;

        /// <summary>Shares of each dollar: towards what they want, away from what they fear, what stays (negative: they go into debt).</summary>
        public float Want, Fear, Stay;

        /// <summary>The same for each of the five wants and fears.</summary>
        public readonly float[] Wants = new float[5], Fears = new float[5];

        /// <summary>The tier most of the money for each want and against each fear is spent on.</summary>
        public readonly Tier[] WantTiers = new Tier[5], FearTiers = new Tier[5];

        /// <summary>They earn nothing themselves: this is what their family spends on them.</summary>
        public bool Family;

        public static PersonDay Of(FrontierPerson p, PersonFacts f, FrontierLand land)
        {
            PersonDay d = new PersonDay { Family = p.Income <= 0 };
            double gdp = land.Zones[p.Zone].gdpPerPerson * land.Income(p.Zone, land.Year);
            float above = Mathf.Clamp(p.Above, 0.01f, 0.99f);
            double year = d.Family ? 0.31 * gdp * Math.Exp(0.4 * FrontierPerson.Normal(above)) : p.Income;
            d.Dollars = year / 365;

            // where that income stands among their own people (FrontierPerson.At draws it)
            float middle = p.Work == Work.Retired ? 0.30f : 0.62f, spread = p.Work == Work.Retired ? 0.5f : 0.72f;
            float place = d.Family ? above : Share(Mathf.Log((float)(year / (middle * gdp))) / spread / 0.81f);

            // what it buys: poorer than the poorest fifth of the US, food and a roof take more of each dollar
            PersonFacts.Fifth[] q = f.fifths;
            float lg = Mathf.Log10(Mathf.Max(50, (float)year)), under = Mathf.Log10(q[0].income) - lg;
            float[] share = new float[f.kinds.Length];
            int i = 0;
            while (i < q.Length - 2 && lg > Mathf.Log10(q[i + 1].income)) i++;
            float k = Mathf.Clamp01(Mathf.InverseLerp(Mathf.Log10(q[i].income), Mathf.Log10(q[i + 1].income), lg)), sum = 0;
            for (int s = 0; s < share.Length; s++) share[s] = Mathf.Lerp(q[i].shares[s], q[i + 1].shares[s], k);
            if (under > 0)
            {
                float need = Mathf.Min(f.mostNecessities, share[0] - f.necessitiesPerTenfold * under), rest = (1 - need) / (1 - share[0]);
                share[0] = need;
                for (int s = 1; s < share.Length; s++) share[s] *= rest;
            }

            for (int s = 0; s < share.Length; s++)
            {
                float tilt = 0;
                for (int t = 0; t < 5 && !p.Child; t++) tilt += f.kinds[s].tilts[t] * p.Traits[t];
                sum += share[s] *= Mathf.Exp(tilt);
            }

            d.Stay = !float.IsNaN(p.Keeps) ? p.Keeps : d.Family ? 0 : Mathf.Clamp(Saved(p, f.saving, 100 * place) / 100, -0.25f, 0.6f);
            float spent = 1 - Mathf.Max(0, d.Stay);
            Vector2[] buys = new Vector2[10];
            for (int s = 0; s < share.Length; s++)
            {
                PersonFacts.Spending b = f.kinds[s];
                float odds = Mathf.Log(b.fear / (1 - b.fear)) + (p.Child ? 0 : f.fearPerAnxiety * p.Traits[4]);
                float fear = 1 / (1 + Mathf.Exp(-odds));
                if (s == 0) fear = Mathf.Min(0.9f, fear + f.needPerTenfold * Mathf.Max(0, under));
                float part = share[s] / sum * spent;
                for (int n = 0; n < 5; n++)
                {
                    float want = part * (1 - fear) * b.wants[n], run = part * fear * b.fears[n];
                    d.Wants[n] += want;
                    d.Fears[n] += run;
                    buys[n] += want * FrontierTiers.Now.Motive(s, n);
                    buys[5 + n] += run * FrontierTiers.Now.Motive(s, 5 + n);
                }
            }

            for (int n = 0; n < 5; n++)
            {
                d.Want += d.Wants[n];
                d.Fear += d.Fears[n];
                d.WantTiers[n] = Mostly(buys[n], d.Wants[n]);
                d.FearTiers[n] = Mostly(buys[5 + n], d.Fears[n]);
            }

            if (float.IsNaN(p.Fears)) return d;
            // the viewer has said what goes which way: the kinds of wants and fears share it as they would have
            float away = p.Fears * spent, toward = spent - away;
            for (int n = 0; n < 5; n++)
            {
                d.Fears[n] *= away / Mathf.Max(1e-4f, d.Fear);
                d.Wants[n] *= toward / Mathf.Max(1e-4f, d.Want);
            }

            d.Fear = away;
            d.Want = toward;
            return d;
        }

        static Tier Mostly(Vector2 of, float all) => FrontierTiers.Most(of.x / Mathf.Max(1e-6f, all), of.y / Mathf.Max(1e-6f, all), 1 - (of.x + of.y) / Mathf.Max(1e-6f, all));

        /// <summary>Which of the five gets most.</summary>
        public static int Largest(float[] money)
        {
            int most = 0;
            for (int n = 1; n < money.Length; n++) most = money[n] > money[most] ? n : most;
            return most;
        }

        /// <summary>The largest of the three tiers of a river, by the money in it.</summary>
        public static Tier Most(float[] money, Tier[] tiers)
        {
            float[] sum = new float[3];
            float all = 1e-6f;
            for (int n = 0; n < 5; n++)
            {
                sum[(int)tiers[n]] += money[n];
                all += money[n];
            }

            return FrontierTiers.Most(sum[0] / all, sum[1] / all, sum[2] / all);
        }

        static float Saved(FrontierPerson p, PersonFacts.Saving s, float percentile)
        {
            int i = 0;
            while (i < s.percentile.Length - 2 && percentile > s.percentile[i + 1]) i++;
            float v = Mathf.Lerp(s.percent[i], s.percent[i + 1], Mathf.InverseLerp(s.percentile[i], s.percentile[i + 1], percentile));
            for (int t = 0; t < 5; t++) v += s.perTrait[t] * p.Traits[t];
            int a = 0;
            while (a < s.ageFrom.Length - 1 && p.Age >= s.ageFrom[a + 1]) a++;
            return v + s.perAge[a];
        }

        /// <summary>The share of a normal spread below a point of it.</summary>
        static float Share(float z)
        {
            float t = 1 / (1 + 0.2316419f * Mathf.Abs(z));
            float tail = 0.3989423f * Mathf.Exp(-0.5f * z * z) * t * (0.31938153f + t * (-0.356563782f + t * (1.781477937f + t * (-1.821255978f + t * 1.330274429f))));
            return z > 0 ? 1 - tail : tail;
        }
    }

    /// <summary>
    /// The ground round one person, in patches from their feet: the land's own heights, smoothed to something a river can run on
    /// and a figure can stand on, just clear of the land itself.
    /// </summary>
    internal sealed class PersonGround
    {
        const int Size = 91;
        const float Cell = 0.8f;
        public const float Reach = 0.5f * (Size - 1) * Cell - 0.01f;

        readonly float[] raw = new float[Size * Size], stage = new float[Size * Size], spare = new float[Size * Size];
        static readonly float[] Bell = { 0.28f, 0.22f, 0.11f, 0.035f, 0.005f };

        /// <summary>The way up over some fifteen patches.</summary>
        public Vector2 Up { get; private set; }

        /// <summary>Height of the land under the person, in frontier units: what the heights here are counted from.</summary>
        public float Zero { get; private set; }

        /// <summary>The same in steps, against what their place in the land's wealth curve says.</summary>
        public float Off { get; private set; }

        /// <summary>The height the person is drawn at, on the stage, in steps.</summary>
        public float Stands => (Zero + At(0, 0) * land.PersonSide) / (FrontierLaw.StepHeight * land.Lift);

        /// <summary>So many patches before the land, toward the eye, everything is drawn: clear of the ground's facets.</summary>
        public const float Before = 1.1f;

        FrontierLand land;
        int tile;
        Vector2 place;

        /// <summary>Something to point at, drawn at a place (in patches) for an eye that looks from there.</summary>
        public Pick Spot(Vector3 at, Vector3 eye)
        {
            float side = land.PersonSide, grow = land.Grow(tile);
            at += eye.normalized * Before;
            return new Pick
            {
                Tile = tile, U = (place.x + at.x * side) / grow, V = (place.y + at.z * side) / grow, Steps = (Zero + at.y * side) / (FrontierLaw.StepHeight * land.Lift)
            };
        }

        /// <summary>The land's height at a place of the tile in the year shown, off the coast the sea floor.</summary>
        public float Drawn(Vector2 m) => land.Height(tile, m) + 0.8f * Mathf.Min(0, land.Rank(tile, m).y) * land.Lift;

        /// <summary>The same at a point of the plane: for those who owe far below the sea, above which FrontierLand.GroundAt stays.</summary>
        public float Under(Vector2 p)
        {
            int at = land.TileAt(p, out Vector2 m, out _);
            return at >= 0 && at != tile ? land.Height(at, m) : Drawn(p - land.Centre(tile));
        }

        /// <summary>Where a ray (frontier space) meets it, null where that is far off.</summary>
        public Vector3? Hit(Ray ray)
        {
            float step = 0.3f * land.PersonSide, last = 0, t = step;
            for (int i = 0; i < 200; i++)
            {
                Vector3 p = ray.GetPoint(t);
                float gap = p.y - Under(new Vector2(p.x, p.z));
                if (gap > 0)
                {
                    last = t;
                    t += Mathf.Max(0.4f * gap, step + 0.004f * t);
                    continue;
                }

                for (int j = 0; j < 14; j++)
                {
                    float mid = 0.5f * (last + t);
                    p = ray.GetPoint(mid);
                    if (p.y > Under(new Vector2(p.x, p.z))) last = mid;
                    else t = mid;
                }

                return ray.GetPoint(t);
            }

            return null;
        }

        public void Sample(FrontierLand land, int tile, Vector2 place)
        {
            this.land = land;
            this.tile = tile;
            this.place = place;
            float side = land.PersonSide, zero = Zero = Drawn(place);
            Off = zero / (FrontierLaw.StepHeight * land.Lift) - FrontierLaw.Shown(land.Steps(land.Tiles[tile].Zone, FrontierLaw.GroundRank(land.Rank(tile, place).x)));
            Parallel.For(0, Size, j =>
            {
                for (int i = 0; i < Size; i++) raw[j * Size + i] = (Drawn(place + new Vector2(i - Size / 2, j - Size / 2) * (Cell * side)) - zero) / side;
            });

            Blur(raw, stage);
            // where the land stands above its smoothed self, the stage has to stand above the land, and above a crest that runs between two places
            for (int n = 0; n < raw.Length; n++)
            {
                int i = n % Size, j = n / Size;
                float crest = Mathf.Max(i == 0 || i == Size - 1 ? 0 : 2 * raw[n] - raw[n - 1] - raw[n + 1], j == 0 || j == Size - 1 ? 0 : 2 * raw[n] - raw[n - Size] - raw[n + Size]);
                spare[n] = Mathf.Max(0, raw[n] + 0.5f * Mathf.Max(0, crest) - stage[n]);
            }

            Widest(spare);
            float[] over = new float[raw.Length];
            Blur(spare, over);
            for (int n = 0; n < raw.Length; n++) stage[n] += over[n] + 0.3f;

            Vector2 up = Vector2.zero;
            float weight = 0;
            for (int j = 1; j < Size - 1; j++)
            {
                for (int i = 1; i < Size - 1; i++)
                {
                    float x = (i - Size / 2) * Cell, z = (j - Size / 2) * Cell, w = Mathf.Exp(-(x * x + z * z) / 220f);
                    up += w * new Vector2(stage[j * Size + i + 1] - stage[j * Size + i - 1], stage[(j + 1) * Size + i] - stage[(j - 1) * Size + i]) / (2 * Cell);
                    weight += w;
                }
            }

            float steep = up.magnitude;
            Up = steep > 1e-4f * weight ? up / steep : Vector2.up;
        }

        static void Blur(float[] from, float[] to)
        {
            float[] mid = new float[from.Length];
            for (int pass = 0; pass < 2; pass++)
            {
                float[] a = pass == 0 ? from : mid, b = pass == 0 ? mid : to;
                int step = pass == 0 ? 1 : Size;
                for (int j = 0; j < Size; j++)
                {
                    for (int i = 0; i < Size; i++)
                    {
                        int at = pass == 0 ? i : j, n = j * Size + i;
                        float sum = 0, weight = 0;
                        for (int k = -4; k <= 4; k++)
                        {
                            if (at + k < 0 || at + k >= Size) continue;
                            float w = Bell[k < 0 ? -k : k];
                            sum += w * a[n + k * step];
                            weight += w;
                        }

                        b[n] = sum / weight;
                    }
                }
            }
        }

        static void Widest(float[] v)
        {
            float[] was = (float[])v.Clone();
            for (int j = 2; j < Size - 2; j++)
            {
                for (int i = 2; i < Size - 2; i++)
                {
                    float most = 0;
                    for (int y = -2; y <= 2; y++)
                    {
                        for (int x = -2; x <= 2; x++) most = Mathf.Max(most, was[(j + y) * Size + i + x]);
                    }

                    v[j * Size + i] = most;
                }
            }
        }

        static float Read(float[] v, float x, float z)
        {
            float a = Mathf.Clamp(x / Cell + Size / 2, 0, Size - 1.001f), b = Mathf.Clamp(z / Cell + Size / 2, 0, Size - 1.001f);
            int i = (int)a, j = (int)b, n = j * Size + i;
            a -= i;
            b -= j;
            return (v[n] * (1 - a) + v[n + 1] * a) * (1 - b) + (v[n + Size] * (1 - a) + v[n + Size + 1] * a) * b;
        }

        /// <summary>Height of the stage at a place, in patches above the land under the person.</summary>
        public float At(float x, float z) => Read(stage, x, z);

        /// <summary>Height of the land itself: past the ground that was sampled, where the stage goes on level, the land is asked.</summary>
        public float Land(float x, float z)
        {
            if (Mathf.Abs(x) < Reach && Mathf.Abs(z) < Reach) return Read(raw, x, z);
            float side = land.PersonSide;
            return (Under(land.Centre(tile) + place + new Vector2(x, z) * side) - Zero) / side;
        }

        public Vector3 On(Vector2 p, float above = 0) => new Vector3(p.x, At(p.x, p.y) + above, p.y);

        /// <summary>Where a way from an eye meets the stage, <paramref name="from"/> to <paramref name="to"/> times its length away: false where there is none near.</summary>
        public bool Meets(Vector3 eye, Vector3 way, float from, float to, out Vector2 at)
        {
            float t = from, last = t;
            at = default;
            for (int i = 0; i < 90 && t < to; i++)
            {
                Vector3 p = eye + way * t;
                float above = p.y - At(p.x, p.z);
                if (above > 0)
                {
                    last = t;
                    // no long leaps: over a valley they would run through the hill behind it
                    t += Mathf.Clamp(0.4f * above, 0.25f, 2.5f);
                    continue;
                }

                for (int j = 0; j < 10; j++)
                {
                    float mid = 0.5f * (last + t);
                    p = eye + way * mid;
                    if (p.y > At(p.x, p.z)) last = mid;
                    else t = mid;
                }

                p = eye + way * t;
                at = new Vector2(p.x, p.z);
                return Mathf.Abs(p.x) < Reach && Mathf.Abs(p.z) < Reach;
            }

            return false;
        }

        public Vector3 Normal(float x, float z)
        {
            const float e = 0.8f;
            return new Vector3(At(x - e, z) - At(x + e, z), 2 * e, At(x, z - e) - At(x, z + e)).normalized;
        }

        readonly float[] far = new float[Size * Size];
        readonly int[] nearest = new int[Size * Size];

        /// <summary>By how many patches the ground stands between the person's feet and an eye, or comes nearer than <paramref name="room"/> below it.</summary>
        public float Blocks(Vector3 eye, float room)
        {
            Vector3 feet = On(Vector2.zero, 0.2f);
            float most = Mathf.Max(0, Land(eye.x, eye.z) + room - eye.y);
            for (int i = 1; i < 24; i++)
            {
                Vector3 p = Vector3.Lerp(feet, eye, i / 24f);
                most = Mathf.Max(most, At(p.x, p.z) - p.y);
            }

            return most;
        }

        /// <summary>
        /// Lifts what a low crest hides from an eye (in patches) into its sight: behind it the stage falls away a little less than the line
        /// of sight does. So points next to each other on the screen show places next to each other on it.
        /// </summary>
        public void Fill(Vector3 eye)
        {
            const float less = 0.16f, most = 3;
            for (int n = 0; n < far.Length; n++)
            {
                nearest[n] = n;
                far[n] = new Vector2((n % Size - Size / 2) * Cell - eye.x, (n / Size - Size / 2) * Cell - eye.z).magnitude;
            }

            Array.Sort(far, nearest);
            for (int k = 0; k < far.Length; k++)
            {
                int n = nearest[k];
                float x = (n % Size - Size / 2) * Cell, z = (n / Size - Size / 2) * Cell, d = far[k], back = d - Cell;
                float a = eye.x + (x - eye.x) * back / d, b = eye.z + (z - eye.z) * back / d;
                if (d < 6 || Mathf.Abs(a) > Reach || Mathf.Abs(b) > Reach) continue;
                float h = Read(stage, a, b), lift = h + ((h - eye.y) / back + less) * Cell - stage[n];
                // the person stays where they stand
                if (lift > 0) stage[n] += Mathf.Min(lift, most * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.5f, 5, Mathf.Sqrt(x * x + z * z))));
            }
        }
    }

    /// <summary>
    /// The view a person is composed for, in patches from their feet: where the eye stands and looks so that they are where the
    /// screen has room for them. What is drawn on its screen can be laid on the ground seen there.
    /// </summary>
    internal sealed class PersonView
    {
        /// <summary>How far the view looks down, in degrees: flat, so that people stand up in it, steeper where a hill is in the way.</summary>
        public float Pitch = Flat;

        public const float Flat = 30, Steeper = 12.5f, Steepest = 55;

        /// <summary>
        /// Where things stand on the screen, in shares of it from the top left: the person, the part free of panels and the height of
        /// the star. Where the wants open, in shares of the room right of and above the person. How far below them the river from fear ends,
        /// in shares of <see cref="Size"/>. And how far away the camera is, as the scene is composed and closer in.
        /// </summary>
        public struct Frame
        {
            public float X, Y, Left, Right, Top, Bottom, Star, Mouth, Far, Near;
            public Vector2[] Fan;

            /// <summary>The height the scene is drawn to, in pixels: what is said of its sizes in shares of the screen is in shares of this.</summary>
            public float Size => Screen.height * Wide.Far / Far;
        }

        // a hand's open fan, and on a phone, where the room is low, a flat one with even gaps
        static readonly Vector2[] Open = { new Vector2(0.98f, 0.19f), new Vector2(0.79f, 0.43f), new Vector2(0.69f, 0.72f), new Vector2(0.40f, 0.81f), new Vector2(0.16f, 0.99f) };
        static readonly Vector2[] Level = { new Vector2(1, 0.09f), new Vector2(0.90f, 0.60f), new Vector2(0.66f, 0.95f), new Vector2(0.40f, 0.80f), new Vector2(0.16f, 1) };

        static readonly Frame Wide = new Frame
        {
            X = 0.44f, Y = 0.65f, Left = 0.145f, Right = 0.757f, Top = 0.125f, Bottom = 0.86f, Star = 0.13f, Mouth = 0.088f, Far = 0.0022f, Near = 0.002f, Fan = Open
        };

        public static bool Upright => Screen.width < Screen.height;

        public static Frame Room => Upright ? Phone() : Wide;

        /// <summary>
        /// On a phone the card slides in from below and the sea's ruler stands at the left: what they and the path above leave free is
        /// no higher than a hand is wide.
        /// </summary>
        static Frame Phone()
        {
            HudKit.SafeInsets(UiFactory.CanvasScale, out float below, out float above);
            float unit = UiFactory.CanvasScale / Screen.height, top = (186 + above) * unit, bottom = 1 - (512 + below) * unit, left = 104 * UiFactory.CanvasScale / Screen.width;
            return new Frame
            {
                X = 0.5f, Y = Mathf.Lerp(top, bottom, 0.57f), Left = left, Right = 0.95f, Top = top, Bottom = bottom, Star = top + 30 * unit, Mouth = 0.055f, Far = 0.0032f, Near = 0.0028f, Fan = Level
            };
        }

        readonly PersonGround ground;

        public PersonView(PersonGround ground) => this.ground = ground;

        /// <summary>The screen's directions on the ground.</summary>
        public Vector2 Right { get; private set; }

        public Vector2 Forward { get; private set; }

        /// <summary>Where the eye stands, and the screen's directions in space.</summary>
        public Vector3 Eye { get; private set; }

        public Vector3 Ahead { get; private set; }
        public Vector3 Across { get; private set; }
        public Vector3 Up { get; private set; }

        /// <summary>How far away it is, the side it looks to in degrees, and where the person's feet are, in pixels from the top left.</summary>
        public float Far { get; private set; }

        public float Yaw { get; private set; }
        public Vector2 Me { get; private set; }

        /// <summary>
        /// Looks along a side: the directions of the screen, and where the eye stands so that the person is where the view wants them,
        /// or <paramref name="left"/> of the screen's width to the left of it. Returns where the middle of the screen meets the land.
        /// </summary>
        public Vector3 Face(float yaw, float far, float left = 0)
        {
            Yaw = yaw;
            Far = far;
            float r = yaw * Mathf.Deg2Rad, p = Pitch * Mathf.Deg2Rad;
            Right = new Vector2(Mathf.Cos(r), -Mathf.Sin(r));
            Forward = new Vector2(Mathf.Sin(r), Mathf.Cos(r));
            Ahead = new Vector3(Forward.x * Mathf.Cos(p), -Mathf.Sin(p), Forward.y * Mathf.Cos(p));
            Across = new Vector3(Right.x, 0, Right.y);
            Up = new Vector3(Forward.x * Mathf.Sin(p), Mathf.Cos(p), Forward.y * Mathf.Sin(p));
            Frame f = Room;
            // on a cliff the stage may stand high above the land: it is on the stage that they stand
            Vector3 toward = Ray(new Vector2((f.X - left) * Screen.width, f.Y * Screen.height)), feet = ground.On(Vector2.zero, 0.05f), target = feet;
            float deep = Far;
            for (int turn = 0; turn < 7; turn++)
            {
                Eye = feet - deep * toward;
                // where the middle of the screen meets the land: the camera's target
                float s = 0.4f * Far;
                for (; s < 2.2f * Far; s += 0.02f * Far)
                {
                    target = Eye + Ahead * s;
                    if (ground.Land(target.x, target.z) >= target.y) break;
                }

                if (s >= 2.2f * Far) s = Far;
                deep += 0.8f * (Far - s);
                target = Eye + Ahead * s;
            }

            Me = OnScreen(feet);
            return target;
        }

        /// <summary>The way a point of the screen (pixels from its top left) looks from the eye, one patch deep.</summary>
        public Vector3 Ray(Vector2 px)
        {
            float k = 1 / Mathf.Max(1, FrontierRoot.PixelsAtOne);
            return Ahead + Across * ((px.x - 0.5f * Screen.width) * k) + Up * ((0.5f * Screen.height - px.y) * k);
        }

        /// <summary>Where a point (in patches) is on the screen of the composed view, in pixels from its top left.</summary>
        public Vector2 OnScreen(Vector3 p)
        {
            Vector3 d = p - Eye;
            float px = Pixels(p);
            return new Vector2(0.5f * Screen.width + Vector3.Dot(d, Across) * px, 0.5f * Screen.height - Vector3.Dot(d, Up) * px);
        }

        /// <summary>How far before the eye a point is.</summary>
        public float Deep(Vector3 p) => Vector3.Dot(p - Eye, Ahead);

        /// <summary>Pixels a patch takes there in the composed view.</summary>
        public float Pixels(Vector3 p) => FrontierRoot.PixelsAtOne / Mathf.Max(0.5f, Deep(p));

        /// <summary>
        /// The place on the ground that looks so far to the right of and above another, in patches there. What is laid out with it looks
        /// the same on every slope.
        /// </summary>
        public Vector2 Beside(Vector2 at, Vector2 look) => Aside(at, new Vector2(look.x, -look.y) * Pixels(ground.On(at)), 5 * look.magnitude + 0.5f);

        /// <summary>
        /// The ground seen so many pixels beside a place, less far out where it is more than <paramref name="most"/> patches away: over
        /// an edge of rock it lies far behind, or deep below.
        /// </summary>
        public Vector2 Aside(Vector2 at, Vector2 px, float most)
        {
            Vector3 from = ground.On(at);
            Vector2 here = OnScreen(from);
            for (float k = 1; k > 0.12f; k *= 0.7f)
            {
                if (Under(here + px * k, out Vector2 to) && (ground.On(to) - from).sqrMagnitude < most * most) return to;
            }

            return at;
        }

        /// <summary>The ground seen at a point of the screen, false where there is none near.</summary>
        public bool Under(Vector2 px, out Vector2 at) => ground.Meets(Eye, Ray(px), 0.3f * Far, 3.2f * Far, out at);

        /// <summary>
        /// The ground seen at a point of the screen, drawn in toward the person until it is near enough to be theirs and at least
        /// <paramref name="deep"/> before the eye.
        /// </summary>
        public Vector2 Near(Vector2 to, float most, float deep, out Vector2 seen)
        {
            for (float k = 1; ; k -= 0.04f)
            {
                seen = Vector2.Lerp(Me, to, k);
                if (Under(seen, out Vector2 at) && at.sqrMagnitude < most * most && Deep(ground.On(at)) > deep || k < 0.25f) return at;
            }
        }
    }

    /// <summary>
    /// One person, close up: whoever is picked stands out of the crowd as a human being. From their feet two rivers run: one
    /// uphill, open and loose, to what they want, one downhill, dense and close, to a wall against what they fear, each as wide as the money that
    /// goes there and in the colours of what it buys (<see cref="FrontierTiers"/>); what stays settles as roots under their feet, gold only
    /// above a million dollars. Round them stand their people (<see cref="FrontierTribe"/>).
    ///
    /// Everything is built in patches of ground round their feet when somebody is picked: placed on the screen as the view that
    /// flies in will see it, then laid on the ground there, so it reads at once and holds when the camera moves on.
    /// </summary>
    public sealed class FrontierPersonLayer : GraphLayer
    {
        public override int Order => 60;

        const string DataPath = "Data/frontier/person";

        /// <summary>The scene is whole closer than this camera distance and gone beyond the other.</summary>
        const float Whole = 0.014f, Gone = 0.03f;

        const float ViewSeconds = 1.3f;

        const int Ground = 2860, Figures = 2880;

        /// <summary>How tall the person stands, in patches.</summary>
        internal const float Tall = 3.6f;

        /// <summary>Points along a river, and how many things a person wants, and fears.</summary>
        const int Steps = 44, Columns = 7, Five = 5;

        /// <summary>How far the close scene has come up (0..1): a part that draws the same person fades its own figure by it.</summary>
        public static float Shown { get; private set; }

        FrontierLand land;
        PersonFacts facts;
        Transform root;
        readonly PersonGround ground = new PersonGround();
        PersonView view;

        FrontierPerson who;
        FrontierPerson origin;   // who was picked: in another year they are older or younger
        float since;             // than in this one

        // what they do in each stage of their life, and the year that was told of: their own in the one they were picked in, else somebody's nearby
        readonly FrontierPerson[] lives = new FrontierPerson[4];
        readonly float[] livesIn = new float[4];

        PersonDay day;
        Pick pick, own;   // own: made here, of somebody else's
        string kind;      // of the pick the scene was built for: it may be let go of meanwhile
        float shown, age, money, people, built, many = 1;
        float calm = 1;          // 0 while the years run: then only the person stays
        float moved;             // when the year last did
        bool closer;   // which of the two views was asked for last
        bool dimmed;   // the card says that the camera is at the closer one
        float launch = -1;   // seconds till the camera sets out
        int step;   // of the building: 0 done, 1 to be drawn, 2 to be peopled
        bool rebuild, fresh, anew, published;   // fresh: somebody who has not been shown yet; anew: the scene begins again
        bool aimed, later;                      // the camera is where we flew it, or on its way; the year has changed
        CameraPose aim;
        float landing;   // seconds till it is there
        Vector3 stood;    // where the pick stood in the year of the last frame
        float stoodYear;
        Vector2Int screen;   // what the scene is composed for
        Vector3 place;    // where they stand, in frontier space

        /// <summary>What a part of the scene shows, and so when: the person, on a dimmer land, at all times, the rest only while the years rest, their money and their people under the lenses that ask for them.</summary>
        enum Belongs { Person, Scene, Money, People }

        LightMesh veil, stage, bed, glow, haze, bonds, grains, wall, things, plates, self, figures, sparks;
        Transform veilPlace;
        readonly List<(Material material, Belongs to)> materials = new List<(Material, Belongs)>();
        readonly List<MeshRenderer> renderers = new List<MeshRenderer>();

        /// <summary>A way on the ground, and at each of its points how much wider it is laid out to look as wide as it is.</summary>
        sealed class Way
        {
            public readonly Vector2[] At = new Vector2[Steps];

            /// <summary>For each of them the ground across it, from <see cref="Span"/> patches to its right to as many to its left.</summary>
            public readonly Vector2[] Across = new Vector2[Steps * Columns];

            public float Span;

            /// <summary>How high over the ground each of its points runs: close to the person it rises to the mind.</summary>
            public readonly float[] Lift = new float[Steps];
        }

        readonly Way trunk = new Way(), lower = new Way(), thread = new Way();
        readonly Way[] strands = new Way[Five];
        readonly Vector2[] ends = new Vector2[Five], tips = new Vector2[Five];
        readonly float[] broad = new float[Five];
        readonly int[] begins = new int[Five + 1];   // where each crown begins in its mesh
        Vector3[] still;                             // and the crowns at rest
        readonly Vector3[] marks = new Vector3[2 * Five];   // where each want and fear can be pointed at
        Vector3 crown;                                      // and over the wall, where the names of the fears stand
        float wallEnd;                                      // where the wall's near end is on the screen
        readonly Crowding room = new Crowding();
        float trunkHalf, lowHalf;
        FrontierTribe tribe;

        public override IEnumerable<string> RequiredTexts => new[] { DataPath };

        public override void Prepare(GraphContext ctx)
        {
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            string text = ctx.Text(DataPath);
            if (text != null) facts = JsonConvert.DeserializeObject<PersonFacts>(text);
        }

        public override void Upload(GraphContext ctx)
        {
            if (land == null || facts == null || !FrontierRoot.Ready) return;
            root = transform;
            if (SystemInfo.deviceType == DeviceType.Handheld) many = 0.35f;
            root.SetParent(FrontierRoot.Transform, false);
            root.localScale = Vector3.one * land.PersonSide;
            for (int i = 0; i < Five; i++) strands[i] = new Way();

            veil = Piece("Veil", LightMesh.Kind.Sheet, 1024, Sheet(Ground - 1, false), Belongs.Person);
            veilPlace = renderers[0].transform;
            Veil();
            stage = Piece("Stage", LightMesh.Kind.Sheet, 4096, Sheet(Ground, false), Belongs.Scene);
            bed = Piece("Beds", LightMesh.Kind.Sheet, 1024, Sheet(Ground + 2, false), Belongs.Money);
            glow = Piece("Glow", LightMesh.Kind.Sheet, 8192, Sheet(Ground + 4, true), Belongs.Scene);
            haze = Piece("Halos", LightMesh.Kind.Sheet, 4096, Sheet(Ground + 4, true), Belongs.Person);
            bonds = Piece("Bonds", LightMesh.Kind.Sheet, 1024, Sheet(Ground + 5, true), Belongs.People);
            grains = Piece("Grains", LightMesh.Kind.Packets, 16384, GraphMaterials.Packets(Color.white, 1, Ground + 6, true), Belongs.Money);
            wall = Piece("Wall", LightMesh.Kind.Sheet, 2048, Sheet(Ground + 8, false), Belongs.Money);
            things = Piece("Edges", LightMesh.Kind.Line, 1024, GraphMaterials.Line(Color.white, 1, Ground + 9), Belongs.Money);
            plates = Piece("Crowns", LightMesh.Kind.Sheet, 4096, Sheet(Ground + 10, false), Belongs.Money);
            figures = Piece("Figures", LightMesh.Kind.Line, 32768, GraphMaterials.Line(Color.white, 1, Figures, false), Belongs.People);
            self = Piece("Self", LightMesh.Kind.Line, 8192, GraphMaterials.Line(Color.white, 1, Figures + 2, false), Belongs.Person);
            sparks = Piece("Sparks", LightMesh.Kind.Line, 2048, GraphMaterials.Line(Color.white, 1, Figures + 4), Belongs.People);
            view = new PersonView(ground);
            tribe = new FrontierTribe(land, facts, ground, view, stage, self, figures, bonds, sparks, glow);

            FrontierState.PickedChanged += OnPicked;
            FrontierState.PlacingChanged += OnPlacing;
            FrontierCards.Register("person", Card);
            FrontierCards.Register("you", Card);
            FrontierShots.Setting("closer", _ => Closer());
            FrontierShots.Setting("someone", _ => Another());
        }

        static Material Sheet(int queue, bool additive)
        {
            Material m = GraphMaterials.Surface(Color.white, 1, queue, additive);
            m.SetFloat("_EdgeSoft", 0);
            return m;
        }

        LightMesh Piece(string name, LightMesh.Kind kind, int room, Material material, Belongs to)
        {
            LightMesh m = new LightMesh("Person" + name, kind, room) { Side = land.PersonSide };
            MeshRenderer r = AddMesh(name, m.Mesh, GraphMaterials.Raw(material));
            r.enabled = false;
            renderers.Add(r);
            materials.Add((material, to));
            return m;
        }

        // ---------------------------------------------------------------- who

        void OnPicked(Pick p)
        {
            // a click on one of their wants or fears, or beside them, is still about them (Tick hands the pick back), and nothing has changed
            if (p != null && (Theirs(p) || ReferenceEquals(p, pick) && ReferenceEquals(p.Data, who))) return;
            FrontierPerson next = p != null && (p.Kind == "person" || p.Kind == "you") ? p.Data as FrontierPerson : null;
            if (next == null)
            {
                pick = null;
                launch = -1;
                return;
            }

            bool same = who != null && next.Tile == who.Tile && next.X == who.X && next.Y == who.Y, another = pick == null || !same;
            // to the viewer only when a button sends the camera there: not while they place themselves for the first time, nor when a dial has moved them
            bool sent = !ReferenceEquals(p, pick) && GraphRoot.Instance.Rig.Flying && (same || !FrontierState.Placing);
            bool comes = FrontierRoot.True <= 0 && (p.Kind == "person" || sent);
            pick = p;
            rebuild = true;
            if (!another)
            {
                // clicked again, or twice: back to them
                if (p.Kind == "person") p.Data = who;
                else who = next;
                if (comes) Fly(closer && p.Kind == "person");
                return;
            }

            who = origin = next;
            since = land.Year;
            Array.Clear(lives, 0, lives.Length);
            lives[Stage(next.Age)] = next;
            livesIn[Stage(next.Age)] = since;
            fresh = true;
            shown = 0;
            aimed = later = false;
            stood = Stand();
            stoodYear = land.Year;
            // the light is on them first, then the camera sets out: till then the second click of two still finds them
            if (comes) Fly(false, 0.4f);
        }

        /// <summary>
        /// While the viewer places themselves that panel stands where the card stood, and nobody asks for a card twice: the same pick, made
        /// anew, brings it back, by now perhaps with other numbers.
        /// </summary>
        void OnPlacing(bool on)
        {
            if (on || pick == null) return;
            FrontierState.Picked = pick = own = Again(pick);
        }

        /// <summary>The same pick, made anew.</summary>
        static Pick Again(Pick p) => new Pick { Kind = p.Kind, Name = p.Name, Zone = p.Zone, Tile = p.Tile, U = p.U, V = p.V, Steps = p.Steps, Data = p.Data };

        Vector3 Stand() => land.Point(pick.Tile, new Vector2(pick.U, pick.V) * land.Grow(pick.Tile));

        /// <summary>Where the person's feet are, on the ground as it is drawn: the lands grow and rise from year to year, and another future moves them as a whole.</summary>
        Vector3 Feet()
        {
            Vector2 at = new Vector2(who.U, who.V) * land.Grow(who.Tile), c = land.Centre(who.Tile);
            return new Vector3(c.x + at.x, ground.Drawn(at), c.y + at.y);
        }

        /// <summary>A small child, a child, grown, old.</summary>
        static int Stage(int age) => age < 6 ? 0 : age < 18 ? 1 : age < 65 ? 2 : 3;

        /// <summary>Whoever was picked, in the year shown: as much older, at the same place of the land and with the same temper. Null when they are not born yet, or gone.</summary>
        FrontierPerson Aged()
        {
            int old = origin.Age + Mathf.RoundToInt(land.Year - since), stage = Stage(old);
            if (old < 0 || old > 95) return null;
            FrontierPerson.Cell(land, origin.Tile, new Vector2(origin.U, origin.V) * land.Grow(origin.Tile), out int x, out int y);
            FrontierPerson p = FrontierPerson.At(land, origin.Tile, x, y);
            for (int k = 0; stage > 1 && k < 200 && lives[stage] == null; k++)
            {
                float r = 0.6f * Mathf.Sqrt(k);
                FrontierPerson near = FrontierPerson.At(land, origin.Tile, x + Mathf.RoundToInt(r * Mathf.Cos(2.4f * k)), y + Mathf.RoundToInt(r * Mathf.Sin(2.4f * k)));
                if (Stage(near.Age) != stage) continue;
                lives[stage] = near;
                livesIn[stage] = land.Year;
            }

            p.U = origin.U;
            p.V = origin.V;
            p.Woman = origin.Woman;
            p.Age = old;
            Array.Copy(origin.Traits, p.Traits, p.Traits.Length);
            p.Work = stage == 0 ? Work.AtHome : stage == 1 ? Work.School : lives[stage]?.Work ?? Work.Retired;
            // children live on their family's money; where nobody near is old enough to ask, the old on what they have at such a place (FrontierPerson.At)
            p.Income = stage < 2 ? 0 : lives[stage] != null ? lives[stage].Income * land.Income(p.Zone, land.Year) / land.Income(p.Zone, livesIn[stage])
                : 0.3 * land.Zones[p.Zone].gdpPerPerson * land.Income(p.Zone, land.Year) * Math.Exp(0.275 * FrontierPerson.Normal(Mathf.Clamp(p.Above, 0.01f, 0.99f)));
            return p;
        }

        /// <summary>1 while the camera looks at the person's surroundings, 0 where it has gone elsewhere.</summary>
        float Here()
        {
            Vector3 off = FrontierRoot.Focus - stood;
            return Mathf.InverseLerp(2, 1, new Vector2(off.x, off.z).magnitude / Mathf.Max(45 * land.PersonSide, 0.8f * FrontierRoot.Distance));
        }

        /// <summary>Whether the camera is still where we had it fly: not once somebody has moved it, or flown it on.</summary>
        bool Stays(CameraRig rig)
        {
            // when a glide begins, the interface lets go of its own flight by a turn of nothing, which looks like the viewer's hand
            if (!aimed || rig.UserActive && (glided >= 1 || glided * glides > 0.1f)) return false;
            if (launch > 0 || step > 0) return true;
            landing -= GraphTime.Delta;
            return landing > 0 || (rig.Pose.Target - aim.Target).magnitude < 0.15f * aim.Distance && Mathf.Abs(Mathf.Log(rig.Pose.Distance / aim.Distance)) < 0.1f;
        }

        /// <summary>The lands grow and drift from year to year: the camera goes along with the ground the person stands on, and once the year rests the scene is built anew there.</summary>
        void Follow(CameraRig rig)
        {
            if (pick == null) return;
            Vector3 now = Stand();
            if (land.Year == stoodYear)
            {
                stood = now;   // the lands draw together and apart round a camera that comes and goes
                return;
            }

            if (pick.Kind == "person" && (aimed || !rig.Flying) && FrontierRoot.Distance < Gone && Here() > 0)
            {
                // a flight of ours ends here, and goes on once the year rests: the land would drift away under it
                CameraPose p = rig.Pose;
                bool rests = p.Target == flownTo;
                p.Target += FrontierRoot.ToWorld(now) - FrontierRoot.ToWorld(stood) - FrontierRoot.Carried;
                rig.SetPose(p);
                glided = 1;
                if (rests) flownTo = p.Target;
                if (aimed) aim = p;
            }

            stood = now;
            stoodYear = land.Year;
            moved = Time.unscaledTime;
            rebuild = later = true;
        }

        /// <summary>
        /// Round the person the camera rests on the land as it is drawn, not on what FrontierRoot tells the rig of it: near the shore the
        /// two are a hundred patches apart, and those who owe stand far below the sea, where it would be held.
        /// </summary>
        void Rest(CameraRig rig)
        {
            rig.Floor = floor ??= world =>
            {
                // where a flight has ended it stays: on a steep slope the middle of the view may look out over the land, or be reckoned by another idea of it
                if (world == rig.Pose.Target && (flying || world == flownTo)) return world.y;
                Vector3 p = FrontierRoot.ToFrontier(world);
                return FrontierRoot.ToWorld(new Vector3(p.x, ground.Under(new Vector2(p.x, p.z)), p.z)).y;
            };
            rig.Ground = meets ??= ray =>
            {
                Vector3? at = ground.Hit(new Ray(FrontierRoot.ToFrontier(ray.origin), FrontierRoot.Transform.InverseTransformDirection(ray.direction)));
                return at.HasValue ? FrontierRoot.ToWorld(at.Value) : (Vector3?)null;
            };
        }

        Func<Vector3, float> floor;
        Func<Ray, Vector3?> meets;
        Vector3 flownTo;   // the camera's target at the end of the last flight, whoever began it
        bool flying;       // in the last frame

        /// <summary>
        /// The ground as it is among people while something is built on it, then as it was: from afar the land stands three times as
        /// steep, and FrontierRoot.Tick settles it as the camera comes down.
        /// </summary>
        void AmongPeople(bool building)
        {
            if (building) steep = new Vector3(land.Lift, FrontierLaw.GroundEnd, FrontierLaw.DebtDepth);
            if (building) FrontierRoot.Pretend(pick != null ? pick.Tile : who.Tile, 0.5f * Whole);
            else FrontierRoot.Restore();
            Vector3 to = building ? new Vector3(0.34f, 4.3f, 1) : steep;
            land.Lift = to.x;
            FrontierLaw.GroundEnd = to.y;
            FrontierLaw.DebtDepth = to.z;
        }

        Vector3 steep;

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (root == null) return;
            if (pick != null && Theirs(FrontierState.Picked)) FrontierState.Picked = pick;
            // the viewer's own is read by others too, for the ground they stand on, and tells us nothing when it is picked twice: ours stands for it
            if (pick != null && pick.Kind == "you" && !ReferenceEquals(pick, own)) FrontierState.Picked = pick = own = Again(pick);
            // a viewer who turns a dial moves: the same pick, another place or other numbers
            if (pick != null && pick.Data is FrontierPerson now && !ReferenceEquals(now, who)) OnPicked(pick);
            bool still = Mathf.Abs(FrontierRoot.Year - FrontierRoot.WantYear) < 0.01f, you = pick != null && pick.Kind == "you";
            float near = Mathf.InverseLerp(Mathf.Log(Gone), Mathf.Log(Whole), Mathf.Log(FrontierRoot.Distance));
            aimed = Stays(rig);
            if (dimmed != (closer && aimed))
            {
                dimmed = !dimmed;
                FrontierCards.AskAgain();
            }

            Glide(rig);
            if (flying) flownTo = rig.Pose.Target;
            flying = rig.Flying || glided < 1;
            Follow(rig);
            if (pick != null && step == 0 && !rebuild && (screen.x != Screen.width || screen.y != Screen.height))
            {
                // the window is another one, or a phone has been turned: composed anew for it
                rebuild = true;
                if (aimed) Fly(closer);
            }

            // the viewer's own years are told elsewhere
            float want = pick == null || you && !still || FrontierRoot.True > 0 ? 0 : near * FrontierRoot.Presence * Here();
            // three frames' work: not while the years run, and while a dial turns not on every frame
            bool rests = !later || still && Time.unscaledTime > moved + 0.5f, go = false;
            bool first = pick != null && step == 0 && rebuild && (want > 0 || launch > 0) && (fresh || rests && Time.unscaledTime > built + 0.25f);
            if (!first && step == 0 && !rebuild && launch > 0)
            {
                // somebody else's flight, a double click's, is on its way: ours takes over at once
                launch = rig.Flying ? 0 : launch - GraphTime.Delta;
                go = launch <= 0;
            }

            if (first || step > 0 || go)
            {
                AmongPeople(true);
                if (first) Build(rig);
                else if (step == 1) Draw();
                else if (step == 2) Gather();
                else Go();
                AmongPeople(false);
                // somebody else stands there in this year: everybody is told
                if (pick != null && !ReferenceEquals(FrontierState.Picked, pick)) FrontierState.Picked = pick;
            }

            if (pick != null && day != null && near > 0 && FrontierRoot.True <= 0 && FrontierRoot.Presence > 0.5f && Here() > 0) Rest(rig);
            shown = Mathf.MoveTowards(shown, want, 3.5f * GraphTime.Delta);
            // gone before the land has moved far under it
            calm = later || step > 0 ? Mathf.MoveTowards(calm, 0, 10 * GraphTime.Delta) : Mathf.MoveTowards(calm, 1, 3.5f * GraphTime.Delta);
            Shown = day == null || step > 0 && fresh ? 0 : shown;
            bool on = Shown > 0.002f;
            if (renderers[0].enabled != on)
            {
                foreach (MeshRenderer r in renderers) r.enabled = on;
            }

            if (published != on)
            {
                published = on;
                if (on) ctx.Labels.Replace(this, said.ConvertAll(l => l.Spec));
                else ctx.Labels.Clear(this);
            }

            if (!on || step > 0) return;
            age += GraphTime.Delta;
            place = Feet();
            root.localScale = Vector3.one * land.Side(who.Tile);
            root.localPosition = place + (FrontierRoot.ToFrontier(rig.Cam.transform.position) - place).normalized * (PersonGround.Before * land.PersonSide);
            Lens lens = FrontierState.Lens;
            FrontierState.Ease(ref money, lens == Lens.People || lens == Lens.Money, 0.3f);
            FrontierState.Ease(ref people, lens != Lens.Money && lens != Lens.Future, 0.4f);
            foreach ((Material m, Belongs to) in materials) GraphMaterials.SetAlpha(m, shown * (to == Belongs.Person ? 1 : calm * (to == Belongs.Money ? money : to == Belongs.People ? people : 1)));
            Shade(rig.Cam.transform);
            Transform cam = rig.Cam.transform;
            Vector3 eye = root.InverseTransformPoint(cam.position), ahead = root.InverseTransformDirection(cam.forward);
            Wake();
            Face(eye, ahead, root.InverseTransformDirection(cam.up));
            if (!grains.Growing && !things.Growing && !plates.Growing && !haze.Growing) Thin(eye, ahead);
            Breathe();
            tribe.Tick(age, rig.Pose.Yaw, who.Temper, people * calm, eye, ahead);
            float turned = Mathf.Abs(Mathf.DeltaAngle(rig.Pose.Yaw, view.Yaw));
            facing = turned < 60;
            if (named != (turned < 25 && eye.magnitude + PersonGround.Before < Named * view.Eye.magnitude))
            {
                named = !named;
                for (int i = 0; i < spots.Length; i++) spots[i].Name = Told(i);
            }

            Say(ctx.Labels, cam);
        }

        // ---------------------------------------------------------------- building

        /// <summary>First who it is, the ground, their money and the view; then <see cref="Draw"/>, then <see cref="Gather"/>.</summary>
        void Build(CameraRig rig)
        {
            rebuild = false;
            step = 1;
            built = Time.unscaledTime;
            screen = new Vector2Int(Screen.width, Screen.height);
            kind = pick.Kind;
            bool person = kind == "person", another = person && later;
            if (another)
            {
                // the same place of the land in another year
                who = Aged();
                if (who == null)
                {
                    // not born yet, or gone: whoever stands there then
                    FrontierPerson.Cell(land, origin.Tile, new Vector2(origin.U, origin.V) * land.Grow(origin.Tile), out int x, out int y);
                    who = FrontierPerson.At(land, origin.Tile, x, y);
                    pick = FrontierPointer.Of(who);
                }

                pick.Data = who;
                pick.Name = who.Who;
                if (aimed) Fly(closer);
            }

            later = false;
            anew = fresh || another;
            if (person)
            {
                pick.U = who.U;
                pick.V = who.V;
            }

            stood = Stand();
            day = PersonDay.Of(who, facts, land);
            ground.Sample(land, who.Tile, new Vector2(who.U, who.V) * land.Grow(who.Tile));
            // told at the height the figure is drawn at, on a cliff well above the land: what a card on a phone believes to be under it, it
            // brings out, and would fly away with them
            pick.Steps = Mathf.Max(ground.Stands, land.Steps(who.Zone, who.Rank) + ground.Off);
            if (anew) age = 0;
            bool search = fresh || another && aimed;
            Compose(search ? rig.Pose.Yaw : view.Yaw, search);
        }

        /// <summary>The ground, the rivers and what they end in, the words.</summary>
        void Draw()
        {
            step = 2;
            stage.Clear();
            bed.Clear();
            glow.Clear();
            haze.Clear();
            halos.Clear();
            grains.Clear();
            wall.Clear();
            things.Clear();
            plates.Clear();
            room.Clear();
            parts.Clear();
            Floor();
            Rivers();
            Wall();
            Crowns();
            Rooting();
            Labels();
            bed.Build();
            haze.Build();
            flat = haze.CopyShape();
            facedAlong = Vector3.zero;
            grains.Build();
            wall.Build();
            things.Build();
            plates.Build();
            still = plates.CopyShape();
        }

        /// <summary>Their people, and what these add to the ground.</summary>
        void Gather()
        {
            step = 0;
            PersonView.Frame f = PersonView.Room;
            // the star stands in the sky behind them, on a cliff before the rock
            Vector3 up = view.Ray(new Vector2(Mathf.Lerp(f.Left, f.X, 0.92f) * Screen.width, f.Star * Screen.height));
            float deep = 1.05f * view.Far;
            if (ground.Meets(view.Eye, up, 0.3f * view.Far, deep, out Vector2 rock)) deep = 0.9f * view.Deep(ground.On(rock));
            // nobody stands behind the questions at the foot of the screen
            if (!PersonView.Upright) room.Box(new Vector2(0.35f * Screen.width, f.Bottom * Screen.height), new Vector2(0.73f * Screen.width, Screen.height), Crowding.Scene);
            tribe.Build(who, origin, room, words, view.Eye + up * deep, Fold, anew, () => Open);
            stage.Build();
            glow.Build();
            fresh = false;
        }

        /// <summary>All of the scene is there to be read and pointed at.</summary>
        bool Open => shown * calm > 0.6f;

        /// <summary>
        /// In patches: Why/Line and Why/Packets fold up strokes less than a thousandth of a unit before the eye. The patch is the one among
        /// people: while a scene is composed the root still has the size it had in the land of whoever was looked at before.
        /// </summary>
        float Fold => 0.001f / (land.PersonSide * FrontierRoot.Transform.lossyScale.x);

        /// <summary>So many times as far from the eye things are placed, that they do not fade when the camera comes closer in.</summary>
        internal const float Clear = 1.4f;

        /// <summary>Everything lights up when its moment comes, one half of it a frame.</summary>
        void Wake()
        {
            if (Time.frameCount % 2 == 0)
            {
                grains.Shine(age);
                stage.Shine(age);
                return;
            }

            bed.Shine(age);
            glow.Shine(age);
            haze.Shine(age);
            wall.Shine(age);
            things.Shine(age);
            plates.Shine(age);
        }

        /// <summary>Strokes that belong together, with points along them.</summary>
        sealed class Part
        {
            public LightMesh Mesh;
            public int From, Count;
            public Vector3[] At;
            public float Shown = 1;
        }

        readonly List<Part> parts = new List<Part>();

        /// <summary>What was drawn into a mesh since <paramref name="from"/> fades as a whole when one of these places comes too near the eye.</summary>
        void Together(LightMesh mesh, int from, params Vector3[] at) => parts.Add(new Part { Mesh = mesh, From = from, Count = mesh.Vertices - from, At = at });

        void Thin(Vector3 eye, Vector3 ahead)
        {
            float fold = Fold;
            foreach (Part p in parts)
            {
                float near = float.PositiveInfinity;
                foreach (Vector3 at in p.At) near = Mathf.Min(near, Vector3.Dot(at - eye, ahead));
                float show = Mathf.Clamp01((near - 1.04f * fold) / (0.15f * fold)) * (p.Mesh == haze ? calm * money : 1);
                if (show == p.Shown) continue;
                p.Shown = show;
                p.Mesh.Light(p.From, p.Count, 1, 0, show);
                p.Mesh.SendLight(p.From, p.Count);
            }
        }

        // ---------------------------------------------------------------- the view

        /// <summary>Finds the side to look from: up the slope and to the right, nothing in the way, not turned far from where the camera looks.</summary>
        void Compose(float looking, bool search)
        {
            float uphill = Mathf.Atan2(ground.Up.x, ground.Up.y) * Mathf.Rad2Deg, far = PersonView.Room.Far / land.PersonSide, best = float.NegativeInfinity, bestYaw = looking, bestPitch = view.Pitch;
            // looked at more from above only where no side is good enough
            for (float pitch = PersonView.Flat; search && best < 3 && pitch <= PersonView.Steepest; pitch += PersonView.Steeper)
            {
                view.Pitch = pitch;
                for (int k = -5; k <= 5; k++)
                {
                    view.Face(uphill - 30 + 10 * k, far);
                    float hill = ground.Blocks(view.Eye, 0.13f * far);
                    if (hill > 0.3f && pitch < PersonView.Steepest) continue;
                    Paths(false);
                    float score = Score() - 0.8f * hill - 0.07f * Mathf.Abs(k) - 0.02f * (pitch - PersonView.Flat);
                    if (score <= best) continue;
                    best = score;
                    bestYaw = view.Yaw;
                    bestPitch = pitch;
                }
            }

            view.Pitch = bestPitch;
            view.Face(bestYaw, far);
            ground.Fill(view.Eye);
            view.Face(bestYaw, far);
            Paths(true);

            // the wants high, far apart and clear of rock, the end of the fears low and far off, no leap on the way
            float Score()
            {
                float score = -0.5f * Mathf.Abs(Mathf.DeltaAngle(looking, view.Yaw)) / 180, high = 0.45f * PersonView.Room.Size;
                for (int i = 0; i < Five; i++)
                {
                    score += 0.35f * Mathf.Clamp(ground.At(ends[i].x, ends[i].y) / 10, -1, 1) + 0.5f * Mathf.Min(1, (tips[i] - view.Me).magnitude / high);
                    score -= 0.5f * Mathf.Clamp01((Rock(i) - 2) / 4);
                    for (int j = 1; j < Steps; j++) score -= 0.12f * Mathf.Max(0, (strands[i].At[j] - strands[i].At[j - 1]).magnitude - 2);
                }

                for (int j = 1; j < Steps; j++) score -= 0.2f * Mathf.Max(0, (lower.At[j] - lower.At[j - 1]).magnitude - 2);
                Vector2 last = lower.At[Steps - 1];
                return score - 1.1f * Mathf.Clamp(ground.At(last.x, last.y) / 8, -1, 1) + 0.8f * Mathf.Clamp01((view.Me.x - view.OnScreen(ground.On(last)).x) / (0.2f * Screen.width));
            }
        }

        /// <summary>By how many patches the ground beside a crown comes out toward the eye: on a cliff the rock there would hide half of it.</summary>
        float Rock(int i)
        {
            float deep = view.Deep(ground.On(ends[i])), most = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                if (view.Under(tips[i] + new Vector2(0.04f * side * PersonView.Room.Size, 0), out Vector2 next)) most = Mathf.Max(most, deep - view.Deep(ground.On(next)));
            }

            return most;
        }

        /// <summary>The camera comes to the composed view, or <paramref name="near"/>er, once the scene is built and <paramref name="after"/> so many seconds.</summary>
        void Fly(bool near, float after = 0.03f)
        {
            if (who == null) return;
            closer = near;
            launch = after;
            aimed = true;
        }

        void Closer() => Fly(true);

        /// <summary>Flies in: the scene stays as it was composed, only the camera comes nearer.</summary>
        void Go()
        {
            place = Feet();
            PersonView there = new PersonView(ground) { Pitch = view.Pitch };
            float side = land.PersonSide, to = closer ? PersonView.Room.Near : PersonView.Room.Far, far = to / side, at = 0.85f * far;
            // closer in, the crowns are not to come in under the card
            there.Face(view.Yaw, far, closer && !PersonView.Upright ? 0.012f : 0);
            // the rig holds its target to the land, whose every fold is not in the ground the view was found on: the eye stays, the target gives way
            float Above(float deep)
            {
                Vector3 p = place + (there.Eye + there.Ahead * deep) * side;
                return p.y - ground.Under(new Vector2(p.x, p.z));
            }

            while (at < 1.1f * far && Above(at) > 0) at += 0.005f * far;
            float seconds = ViewSeconds + 0.35f * Mathf.Abs(Mathf.Log(FrontierRoot.Distance / to));
            aim = new CameraPose { Target = FrontierRoot.ToWorld(place + (there.Eye + there.Ahead * at) * side), Distance = at * side, Pitch = view.Pitch, Yaw = view.Yaw };
            landing = seconds + 0.2f;
            aimed = true;
            glided = 1;
            if (kind == "person") FrontierState.FlyTo(aim.Target, aim.Distance, seconds, aim.Pitch, aim.Yaw);
            else
            {
                glided = 0;
                glides = seconds;
                seenTo = (aim.Target - FrontierRoot.ToWorld(place)) / aim.Distance;
            }
        }

        /// <summary>
        /// A flight to the viewer, step by step. The layer that draws them takes the end of any other flight there for one that has come
        /// down short of its own view, and flies on to that.
        /// </summary>
        void Glide(CameraRig rig)
        {
            if (glided >= 1) return;
            if (!aimed)
            {
                glided = 1;
                return;
            }

            Vector3 me = FrontierRoot.ToWorld(Feet());
            if (glided <= 0)
            {
                from = rig.Pose;
                seenFrom = (from.Target - me) / from.Distance;
            }

            glided = Mathf.Min(1, glided + GraphTime.Delta / glides);
            float e = glided * glided * glided * (glided * (glided * 6 - 15) + 10);
            CameraPose p = aim;
            if (glided < 1)
            {
                p.Distance = Mathf.Exp(Mathf.Lerp(Mathf.Log(from.Distance), Mathf.Log(aim.Distance), e));
                p.Pitch = Mathf.Lerp(from.Pitch, aim.Pitch, e);
                p.Yaw = Mathf.LerpAngle(from.Yaw, aim.Yaw, e);
                // they stay in sight all the way, and only come nearer
                p.Target = me + Vector3.Lerp(seenFrom, seenTo, e) * p.Distance;
            }

            rig.SetPose(p);
        }

        CameraPose from;
        Vector3 seenFrom, seenTo;   // from them to the middle of the view when it begins and when it ends, in distances of the camera
        float glided = 1, glides;   // how far it is (0..1), and its seconds

        /// <summary>From one point of a way to the next, in patches: over an edge of rock the ground seen next may lie much further behind.</summary>
        const float Leap = 8;

        /// <summary>For so many points a way stays before such an edge: mostly it goes on by then on this side of it.</summary>
        const int Patience = 3;

        static Vector2 Bend(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float u = 1 - t;
            return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d;
        }

        /// <summary>
        /// The rivers' ways and widths: drawn on the screen of the composed view, laid on the ground seen there.
        /// <paramref name="final"/> also makes them look as wide as they are; to weigh a view it is not needed.
        /// </summary>
        void Paths(bool final)
        {
            // both rivers are drawn to one scale; a richer day is a wider river, gently
            float wide = 0.86f * Mathf.Pow(Mathf.Max(0.5f, (float)day.Dollars) / 50f, 0.2f), all = Mathf.Max(0.05f, day.Want + day.Fear);
            trunkHalf = wide * day.Want / all;
            lowHalf = wide * day.Fear / all;
            PersonView.Frame f = PersonView.Room;
            float h = f.Size, wideRoom = f.Right * Screen.width - view.Me.x - 0.045f * h, highRoom = view.Me.y - f.Top * Screen.height - 0.05f * h;
            Vector2 middle = Vector2.zero;
            for (int i = 0; i < Five; i++)
            {
                ends[i] = view.Near(view.Me + new Vector2(wideRoom * f.Fan[i].x, -highRoom * f.Fan[i].y), 27, Clear * Fold, out tips[i]);
                middle += tips[i] / Five;
            }

            // the bold wander wider
            float sway = Mathf.Lerp(0.004f, 0.017f, who.Temper.Bold) * h;
            Vector2 way = middle - view.Me, fork = view.Me + 0.60f * way;
            float reach = way.magnitude;
            Vector2 b = view.Me + new Vector2(0.40f * reach, 0.05f * reach), c = fork - (way.normalized + 0.55f * Vector2.down).normalized * (0.24f * reach);
            Vector2 side = new Vector2(-way.y, way.x) / Mathf.Max(1, reach);
            Lay(trunk, s => Bend(view.Me, b, c, fork, s) + side * (sway * Mathf.Sin(Mathf.PI * s) * Mathf.Sin(9.5f * s + 0.6f)));
            Widen(trunk, 2.1f * trunkHalf + 0.1f, final);
            Raise(trunk, 0.56f);

            float room = view.Me.x - f.Left * Screen.width;
            Vector2 mouth = view.Me + new Vector2(-0.66f * room, f.Mouth * h);
            view.Near(mouth, 24, Clear * Fold, out Vector2 end);
            Vector2 p = Vector2.Lerp(view.Me, end, 0.36f) + new Vector2(0, -0.012f * h), q = Vector2.Lerp(view.Me, end, 0.70f) + new Vector2(0, 0.004f * h);
            Lay(lower, s => Bend(view.Me, p, q, end, s) + new Vector2(0, 0.0065f * h * Mathf.Sin(Mathf.PI * s) * Mathf.Sin(10.5f * s + 2.1f)));
            Widen(lower, 2.9f * lowHalf + 0.1f, final);
            Raise(lower, 0.44f);

            float edge = -1, sum = Mathf.Max(1e-4f, day.Want);
            for (int i = 0; i < Five; i++)
            {
                float part = day.Wants[i] / sum;
                Strand(i, (edge + part) * trunkHalf);
                Widen(strands[i], 3.2f * part * trunkHalf + 0.25f, final);
                Raise(strands[i], 0.56f);
                edge += 2 * part;
            }
        }

        /// <summary>
        /// What they earn is parted in the mind: close to the person a river runs over the ground, for it leaves them at the nape or at the
        /// brow, <paramref name="high"/> of the height of their head.
        /// </summary>
        static void Raise(Way way, float high)
        {
            for (int i = 0; i < Steps; i++) way.Lift[i] = high * Tall * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0.12f * Tall, 1.5f * Tall, way.At[i].magnitude));
        }

        /// <summary>Lays a way drawn on the screen on the ground.</summary>
        void Lay(Way way, Func<float, Vector2> drawn)
        {
            way.At[0] = Vector2.zero;
            int waits = 0;
            for (int i = 1; i < Steps; i++) way.At[i] = Next(way.At[i - 1], drawn(i / (Steps - 1f)), ref waits);
        }

        /// <summary>The next point of a way: the ground seen there. Where it has to leap, it leaps all the way, and looks unbroken from where it was drawn.</summary>
        Vector2 Next(Vector2 last, Vector2 px, ref int waits)
        {
            if (!view.Under(px, out Vector2 at)) return last;
            if ((ground.On(at) - ground.On(last)).sqrMagnitude > Leap * Leap && waits++ < Patience) return last;
            waits = 0;
            return at;
        }

        readonly Vector2[] seen = new Vector2[Steps];

        /// <summary>
        /// Finds the ground beside a way, <paramref name="span"/> patches to each side of it as it is seen: ground at a flat angle looks
        /// narrow, a river across the view would look half as wide as one that runs away from it, and over a crest it would tear. The
        /// same dollars have to look the same.
        /// </summary>
        void Widen(Way way, float span, bool look)
        {
            const int middle = Columns / 2;
            way.Span = span;
            float one = view.Pixels(ground.On(Vector2.zero));
            for (int i = 0; i < Steps; i++) seen[i] = look ? view.OnScreen(ground.On(way.At[i])) : new Vector2(way.At[i].x, -way.At[i].y);
            for (int i = 0; i < Steps; i++)
            {
                Vector2 from = seen[i] - seen[Mathf.Max(i - 3, 0)], to = seen[Mathf.Min(i + 3, Steps - 1)] - seen[i], t = (from + to).normalized, left = new Vector2(t.y, -t.x);
                float turn = 2 * (from.y * to.x - from.x * to.y) / Mathf.Max(0.01f, from.magnitude * to.magnitude * (from + to).magnitude) * (look ? one : 1);
                for (int k = 0; k < Columns; k++)
                {
                    // on the inside of a bend they lie closer, and never beyond the middle it turns about
                    float off = span * (k - middle) / middle;
                    off /= 1 + Mathf.Max(0, off * turn);
                    way.Across[i * Columns + k] = look && k != middle ? view.Aside(way.At[i], left * (off * one), 5 * Mathf.Abs(off) + 0.3f) : way.At[i] + new Vector2(left.x, -left.y) * off;
                }
            }
        }

        // where along the trunk each strand leaves it
        static readonly float[] Leaves = { 0.6f, 0.84f, 1f, 0.92f, 0.72f };

        /// <summary>The way to one of the wants: along the trunk at its own place in it, then off to its crown.</summary>
        void Strand(int i, float off)
        {
            const float cut = 0.5f;
            int leave = Mathf.RoundToInt(Leaves[i] * (Steps - 1));
            // the trunk's own course: on the inside of a bend its edge may run the other way
            Vector2 from = view.OnScreen(ground.On(Along(trunk, leave, off))), dir = (view.OnScreen(ground.On(trunk.At[leave])) - view.OnScreen(ground.On(trunk.At[leave - 3]))).normalized;
            Vector2 to = tips[i], way = to - from;
            float reach = way.magnitude;
            Vector2 b = from + dir * (0.38f * reach), c = to - ((to - view.Me).normalized * 0.8f + dir * 0.2f).normalized * (0.36f * reach);
            int waits = 0;
            for (int k = 0; k < Steps; k++)
            {
                float s = k / (Steps - 1f);
                if (s < cut)
                {
                    float t = s / cut * leave;
                    int a = Mathf.Min((int)t, leave - 1);
                    float open = off * Spring(s * 1.6f);
                    strands[i].At[k] = Vector2.Lerp(Along(trunk, a, open), Along(trunk, a + 1, open), t - a);
                }
                else strands[i].At[k] = k == Steps - 1 ? ends[i] : Next(strands[i].At[k - 1], Bend(from, b, c, to, (s - cut) / (1 - cut)), ref waits);
            }
        }

        // ---------------------------------------------------------------- the ground

        /// <summary>The calm ground everything stands on: the land's own light and the person's, the crowd hidden close by and let in outside.</summary>
        void Floor()
        {
            const int rings = 46, spokes = 120;
            Color tint = Tint(land.Steps(who.Zone, who.Rank)), own = new Color(0.075f, 0.085f, 0.115f);
            Vector3 sun = new Vector3(-0.62f, 0.52f, -0.38f).normalized, lamp = new Vector3(0, 3.2f, 0);
            for (int j = 0; j <= rings; j++)
            {
                float t = j / (float)rings, r = 35.4f * Mathf.Pow(t, 1.25f);
                float cover = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(12, 24, r));
                for (int i = 0; i <= spokes; i++)
                {
                    float a = 2 * Mathf.PI * i / spokes, x = r * Mathf.Cos(a), z = r * Mathf.Sin(a);
                    Vector3 n = ground.Normal(x, z), p = new Vector3(x, ground.At(x, z), z), to = lamp - p;
                    float lit = 0.16f + 0.30f * (0.5f + 0.5f * n.y) + 1.4f * Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n, sun)), 1.35f);
                    float near = 1 / (1 + to.sqrMagnitude / 40), shine = near * Mathf.Clamp01(0.25f + 0.75f * Vector3.Dot(n, to.normalized));
                    Paint(stage, p, tint * lit + own * shine, cover);
                    if (j > 0 && i > 0) Join(stage, spokes + 1);
                }
            }
        }

        /// <summary>The land's own colour at a height in steps, as it looks among people (FrTint in WhyFrontier.hlsl).</summary>
        static Color Tint(float h)
        {
            float S(float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, h));
            Color c = Color.Lerp(new Color(0.0088f, 0.0090f, 0.0098f), new Color(0.0140f, 0.0145f, 0.0156f), S(-0.2f, 1.2f));
            c = Color.Lerp(c, new Color(0.030f, 0.031f, 0.034f), S(1.2f, 2.9f));
            c = Color.Lerp(c, new Color(0.130f, 0.080f, 0.028f), S(2.95f, 3.35f));
            c = Color.Lerp(c, new Color(0.300f, 0.190f, 0.056f), S(3.5f, 5.0f));
            // quieter than the land itself, and never far from the night: the light belongs to the people and their rivers
            return 0.6f * Color.Lerp(c, new Color(0.012f, 0.015f, 0.026f), 0.5f);
        }

        /// <summary>A corner whose light may be far below or above what eight bits hold.</summary>
        static int Paint(LightMesh m, Vector3 p, Color c, float alpha, float when = 0)
        {
            float most = Mathf.Max(1e-5f, Mathf.Max(c.r, Mathf.Max(c.g, c.b)));
            return m.Corner(p, new Color(c.r / most, c.g / most, c.b / most, Mathf.Clamp01(alpha)), most, when);
        }

        /// <summary>Joins the last corner to its neighbours in a sheet of <paramref name="row"/> corners a row.</summary>
        static void Join(LightMesh m, int row)
        {
            int v = m.Vertices - 1, w = v - row;
            m.Face(w - 1, v - 1, w);
            m.Face(w, v - 1, v);
        }

        /// <summary>Light on the ground round a place, falling off with <paramref name="fall"/> of the distance (0..1).</summary>
        void Pool(Vector2 at, float r, Color c, float above, float when, Func<float, float> fall)
        {
            const int rings = 14, spokes = 40;
            for (int j = 0; j <= rings; j++)
            {
                float t = j / (float)rings;
                for (int i = 0; i <= spokes; i++)
                {
                    float a = 2 * Mathf.PI * i / spokes;
                    Paint(glow, ground.On(view.Beside(at, new Vector2(Mathf.Cos(a), 0.5f * Mathf.Sin(a)) * (r * t)), above), c, fall(t), when);
                    if (j > 0 && i > 0) Join(glow, spokes + 1);
                }
            }
        }

        /// <summary>A soft light in the air that faces the eye.</summary>
        void Halo(Vector3 at, float r, Color c, float when, float tall = 1)
        {
            halos.Add((at, r));
            for (int j = 0; j <= HaloRings; j++)
            {
                float t = j / (float)HaloRings;
                for (int i = 0; i <= HaloSpokes; i++)
                {
                    float a = 2 * Mathf.PI * i / HaloSpokes;
                    Paint(haze, at + (view.Across * (tall * Mathf.Cos(a)) + view.Up * Mathf.Sin(a)) * (r * t), c, (1 - t) * (1 - t), when);
                    if (j > 0 && i > 0) Join(haze, HaloSpokes + 1);
                }
            }
        }

        const int HaloRings = 8, HaloSpokes = 28, HaloVertices = (HaloRings + 1) * (HaloSpokes + 1);

        readonly List<(Vector3 at, float r)> halos = new List<(Vector3, float)>();
        Vector3[] flat;                  // the halos as they were drawn
        Vector3 facedFrom, facedAlong;   // the eye they face

        /// <summary>Turns the halos to the eye, each as far before its place as it is wide: clear of the ground behind and below it.</summary>
        void Face(Vector3 eye, Vector3 ahead, Vector3 up)
        {
            if ((eye - facedFrom).sqrMagnitude < 0.02f && Vector3.Dot(ahead, facedAlong) > 0.99999f) return;
            facedFrom = eye;
            facedAlong = ahead;
            Quaternion turn = Quaternion.LookRotation(ahead, up) * Quaternion.Inverse(Quaternion.LookRotation(view.Ahead, view.Up));
            for (int i = 0; i < halos.Count; i++) haze.Turn(flat, i * HaloVertices, HaloVertices, halos[i].at, turn, 1, (eye - halos[i].at).normalized * halos[i].r);
            haze.SendShape();
        }

        /// <summary>What dims the land and the crowd round the scene: a dark glass before the eye, drawn before the scene itself.</summary>
        void Veil()
        {
            const int rings = 14, spokes = 48;
            for (int j = 0; j <= rings; j++)
            {
                float t = j / (float)rings, r = Mathf.Tan(t * 1.25f);
                for (int i = 0; i <= spokes; i++)
                {
                    float a = 2 * Mathf.PI * i / spokes;
                    Paint(veil, new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), 0), new Color(0.0012f, 0.002f, 0.006f), Mathf.Lerp(0.6f, 0.88f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.1f, 0.36f, t * 1.25f))));
                    if (j > 0 && i > 0) Join(veil, spokes + 1);
                }
            }

            veil.Build();
        }

        /// <summary>Holds the glass a third of the way from the eye to the person.</summary>
        void Shade(Transform cam)
        {
            Vector3 to = FrontierRoot.ToWorld(place) - cam.position;
            float deep = 0.3f * to.magnitude;
            veilPlace.SetPositionAndRotation(cam.position + to.normalized * deep, Quaternion.LookRotation(to, cam.up));
            veilPlace.localScale = Vector3.one * (deep / root.lossyScale.x);
        }

        // ---------------------------------------------------------------- the two rivers

        static readonly float[] Profile = { -1f, -0.7f, -0.38f, 0f, 0.38f, 0.7f, 1f }, Swell = { 0f, 0.14f, 0.6f, 1f, 0.6f, 0.14f, 0f };

        const float TrunkStarts = 0.5f, LowerStarts = 0.45f, RiverSeconds = 1.5f;

        /// <summary>A light with no hue: what is neither matter, life nor mind.</summary>
        static Color Plain(float white = 0) => FrontierTribe.Lit(FrontierLaw.People, white);

        /// <summary>A soft band along a way, or beside its middle: brightest inside, nothing at its edge.</summary>
        void Band(LightMesh m, Way way, Func<float, float> half, Color c, float alpha, float above, Func<float, float> when, Func<float, float> fade, Func<float, float> beside = null)
        {
            for (int i = 0; i < Steps; i++)
            {
                float s = i / (Steps - 1f), middle = beside == null ? 0 : beside(s), lies = m == bed ? 1 - Mathf.Clamp01(2 * way.Lift[i]) : 1;
                for (int k = 0; k < Profile.Length; k++)
                {
                    // a bed only where the river lies on the ground
                    Paint(m, ground.On(Along(way, i, middle + Profile[k] * half(s)), above + way.Lift[i]), c, alpha * Swell[k] * fade(s) * lies, when(s));
                    if (i > 0 && k > 0) Join(m, Profile.Length);
                }
            }
        }

        /// <summary>Keeps people off a place, as it is seen.</summary>
        void Keep(Vector2 at, float r, float above = 0)
        {
            Vector3 p = ground.On(at, above);
            float px = r * view.Pixels(p) + 2;
            room.Disc(view.OnScreen(p), px, px);
        }

        /// <summary>A place beside a way, so many patches to its left.</summary>
        static Vector2 Along(Way way, int i, float off)
        {
            float x = Mathf.Clamp((off / way.Span + 1) * (Columns / 2), 0, Columns - 1.001f);
            int k = (int)x, n = i * Columns + k;
            return Vector2.Lerp(way.Across[n], way.Across[n + 1], x - k);
        }

        /// <summary>A river wells up at the feet and is as wide as it gets a little further on.</summary>
        static float Spring(float s) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(s / 0.09f));

        /// <summary>The light of a river: rises where it leaves the mind, runs out where it ends.</summary>
        static float Run(float s) => Spring(s) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - s) / 0.12f));

        void Rivers()
        {
            const float speed = 2f;
            Color deep = new Color(0.0008f, 0.0012f, 0.0024f);
            Func<float, float> lowWide = s => lowHalf * Mathf.Lerp(0.1f, 1, Spring(s)) * (1 + 0.7f * Mathf.SmoothStep(0, 1, (s - 0.8f) / 0.2f));
            Func<float, float> lowWhen = s => LowerStarts + RiverSeconds * s;
            Band(bed, lower, s => 1.7f * lowWide(s), deep, 0.7f, 0.05f, lowWhen, Run);
            int from = grains.Vertices;
            // away from their fears: one dense body, in it a current for each of the tiers its money buys, as wide as what they spend there
            float edge = -1;
            for (int t = 0; t < 3; t++)
            {
                float part = 0;
                for (int n = 0; n < Five; n++) part += (int)day.FearTiers[n] == t ? day.Fears[n] / Mathf.Max(1e-4f, day.Fear) : 0;
                if (part <= 0) continue;
                float at = edge + part;
                edge += 2 * part;
                Color c = FrontierTribe.Wears((Tier)t);
                Func<float, float> own = s => part * lowWide(s), beside = s => at * lowWide(s);
                Band(glow, lower, s => 1.05f * own(s), c * 0.42f, 1, 0.1f, lowWhen, Run, beside);
                Band(glow, lower, s => 0.42f * own(s), Color.Lerp(c, Color.white, 0.12f) * 0.5f, 1, 0.11f, lowWhen, Run, beside);
                Lanes(lower, s => 0.86f * own(s), Mathf.RoundToInt(part * (26 + 40 * lowHalf)), c, speed, lowWhen, 0x11 + 0x40 * (uint)t, 1, beside);
            }

            Together(grains, from, Points(lower));
            for (int i = 1; i < Steps; i++) Keep(lower.At[i], 1.1f * lowHalf + 0.05f, lower.Lift[i]);

            // toward their wants: strands side by side that part, one to each thing they want
            float sum = Mathf.Max(1e-4f, day.Want);
            Func<float, float> first = s => TrunkStarts + RiverSeconds * 0.55f * s, whole = s => Spring(s) * (1 - Mathf.SmoothStep(0, 1, (s - 0.45f) / 0.55f));
            Band(bed, trunk, s => 1.7f * trunkHalf, deep, 0.7f, 0.05f, first, whole);
            for (int i = 0; i < Five; i++)
            {
                Color c = FrontierTribe.Wears(day.WantTiers[i]);
                float half = trunkHalf * day.Wants[i] / sum, over = 0.004f * i;
                Func<float, float> wide = s => (half * Mathf.Lerp(0.1f, 1, Spring(s)) + 0.045f * Spring(s)) * (1 + 0.3f * Mathf.SmoothStep(0, 1, (s - 0.45f) / 0.4f));
                Func<float, float> when = s => TrunkStarts + RiverSeconds * 1.1f * s, parted = s => Run(s) * Mathf.SmoothStep(0, 1, (s - 0.28f) / 0.24f);
                Band(glow, strands[i], s => 2.4f * wide(s) + 0.1f, c * 0.10f, 1, 0.08f + over, when, parted);
                Band(glow, strands[i], s => 1.05f * wide(s), c * 0.40f, 1, 0.1f + over, when, Run);
                Band(glow, strands[i], s => 0.4f * wide(s), Color.Lerp(c, Color.white, 0.12f) * 0.32f, 1, 0.11f + over, when, Run);
                from = grains.Vertices;
                Lanes(strands[i], wide, Mathf.RoundToInt(4 + 58 * half), c, speed * 0.9f, when, 0x21 + (uint)i);
                Together(grains, from, Points(strands[i]));
                for (int k = 1; k < Steps; k++) Keep(strands[i].At[k], half + 0.12f, strands[i].Lift[k]);
            }
        }

        /// <summary>Every sixth point of a way, and its last.</summary>
        Vector3[] Points(Way way)
        {
            Vector3[] at = new Vector3[Steps / 6 + 2];
            for (int i = 0; i < at.Length; i++) at[i] = ground.On(way.At[Mathf.Min(6 * i, Steps - 1)], way.Lift[Mathf.Min(6 * i, Steps - 1)]);
            return at;
        }

        /// <summary>Grains of money along a way, or beside its middle: many lanes that wander across it, thickest inside.</summary>
        void Lanes(Way way, Func<float, float> half, int count, Color c, float speed, Func<float, float> when, uint seed, float grain = 1, Func<float, float> beside = null)
        {
            count = Mathf.Max(3, Mathf.RoundToInt(count * many));
            for (int l = 0; l < count; l++)
            {
                float H(uint k) => FrontierLand.Hash(l, (int)seed, 500u + k);
                float q = (H(0) + H(1) + H(2)) / 1.5f - 1, swing = 0.16f + 0.2f * H(3), turn = 6.28f * H(4), waves = 5 + 7 * H(5);
                float size = grain * (0.04f + 0.055f * H(6) * H(6)), power = 0.7f + 2f * H(7) * H(7) * H(7), own = speed * (0.85f + 0.3f * H(9));
                Color32 ink = Color.Lerp(c, Color.white, 0.02f + 0.3f * H(8) * H(8) * (1 - Mathf.Abs(q)));
                ink.a = (byte)(255 * Mathf.Lerp(0.95f, 0.4f, Mathf.Abs(q)));
                for (int i = 0; i < Steps; i++)
                {
                    float s = i / (Steps - 1f), off = Mathf.Clamp(q + swing * Mathf.Sin(waves * s + turn), -1.2f, 1.2f) * half(s) + (beside == null ? 0 : beside(s));
                    grains.Point(ground.On(Along(way, i, off), 0.14f + way.Lift[i]), size, 0.6f, ink, power, when(s));
                }

                grains.Lane(PacketKind.Money, own / (0.36f + 0.5f * H(10)), own, H(11));
            }
        }

        // ---------------------------------------------------------------- what they end in

        /// <summary>The first plates of a crown as corners and middle, in lengths of a side: triangles that lie edge to edge, one hexagon round the other, each laid once round.</summary>
        static readonly List<(Vector2 a, Vector2 b, Vector2 c, Vector2 middle)> Lattice = Triangles(6);

        static List<(Vector2 a, Vector2 b, Vector2 c, Vector2 middle)> Triangles(int far)
        {
            List<(Vector2 a, Vector2 b, Vector2 c, Vector2 middle)> all = new List<(Vector2, Vector2, Vector2, Vector2)>();
            Vector2 At(int i, int j) => new Vector2(i + 0.5f * j, 0.8660254f * j);
            void Add(Vector2 a, Vector2 b, Vector2 c) => all.Add((a, b, c, (a + b + c) / 3));
            for (int i = -2 * far; i < 2 * far; i++)
            {
                for (int j = -2 * far; j < 2 * far; j++)
                {
                    Add(At(i, j), At(i + 1, j), At(i, j + 1));
                    Add(At(i + 1, j), At(i + 1, j + 1), At(i, j + 1));
                }
            }

            // a spiral that begins there: any number of them is one piece with the shortest edge that many can have (counted up to 36), and never a star
            int Ring(Vector2 p) => Mathf.CeilToInt(Mathf.Max(Mathf.Abs(p.y), Mathf.Max(Mathf.Abs(0.8660254f * p.x + 0.5f * p.y), Mathf.Abs(0.8660254f * p.x - 0.5f * p.y))) / 0.8660254f - 0.01f);
            float Turn(Vector2 p) => Mathf.Repeat(Mathf.Atan2(p.y, p.x) - 0.235f, 2 * Mathf.PI);
            all.RemoveAll(t => Ring(t.middle) > far);
            all.Sort((p, q) => Ring(p.middle) != Ring(q.middle) ? Ring(p.middle).CompareTo(Ring(q.middle)) : Turn(p.middle).CompareTo(Turn(q.middle)));
            return all;
        }

        /// <summary>
        /// The five crowns the strands end in, cut like those of the Tree: thin plates that lie on three forks, one for each cent of
        /// their dollar that goes there. A want of less than half a cent is one smaller plate.
        /// </summary>
        void Crowns()
        {
            float rich = Mathf.Clamp(Mathf.Pow((float)day.Dollars * day.Want / 50, 0.12f), 0.75f, 1.25f), sum = Mathf.Max(0.02f, day.Want);
            // they lie nearly level, a little open to the view
            Vector3 face = (0.5f * -view.Ahead + 0.86f * Vector3.up).normalized, b = Vector3.Cross(face, view.Across).normalized;
            if (b.y < 0) b = -b;
            Vector3 lamp = (-0.5f * view.Across + 0.75f * Vector3.up - 0.45f * view.Ahead).normalized;
            List<int> order = new List<int>();
            for (int i = 0; i < Five; i++)
            {
                Tier t5 = day.WantTiers[i];
                Color hue = FrontierTribe.Wears(t5), edge = FrontierTribe.Wears(t5, 0.3f);
                float when = TrunkStarts + RiverSeconds * 1.05f + 0.08f * i, cents = 100 * day.Wants[i];
                int count = Mathf.Clamp(Mathf.RoundToInt(cents), 1, Lattice.Count);
                Vector3 foot = ground.On(ends[i], 0.1f);
                // so much nearer to the eye it is clear of the rock beside it
                foot = Vector3.MoveTowards(foot, view.Eye, Mathf.Clamp(1.3f * Rock(i) - 1.5f, 0, 10));
                // the same money is the same area wherever it stands
                float px = view.Pixels(foot), side = 0.0165f * rich * Mathf.Sqrt(0.5f / sum) * Mathf.Sqrt(Mathf.Clamp(cents / count, 0.3f, 1)) * PersonView.Room.Size / px;
                Vector2 middle = Vector2.zero;
                float reach = 0;
                for (int k = 0; k < count; k++) middle += Lattice[k].middle / count;
                for (int k = 0; k < count; k++) reach = Mathf.Max(reach, (Lattice[k].middle - middle).magnitude + 0.5f);
                float size = broad[i] = reach * side;
                Vector3 c = marks[i] = foot + Vector3.up * (0.5f * size + 0.45f * side);
                Halo(c, 1.9f * size + 0.6f * side, hue * 0.13f, when);
                float round = 1.1f * size * view.Pixels(c);
                room.Disc(view.OnScreen(c), round, round);
                // and room for its name
                Vector2 name = new Vector2(3.1f * (facts.wants[i].Length + 11), 9) * LabelSystem.UiScale, over = view.OnScreen(c) - new Vector2(i == 0 ? name.x - round : 0, round + name.y);
                room.Box(over - name, over + name, Crowding.Scene);
                begins[i] = plates.Vertices;

                // the rim stands a little higher than the middle
                Vector3 P(Vector2 at)
                {
                    Vector2 p = (at - middle) * side;
                    return c + view.Across * p.x + b * p.y + face * (0.2f * p.sqrMagnitude / size);
                }

                void Quad(Vector3 p, Vector3 q, Vector3 r, Vector3 s, Color low, Color high, float born)
                {
                    int v = Paint(plates, p, low, 1, born);
                    Paint(plates, q, low, 1, born);
                    Paint(plates, r, high, 1, born);
                    Paint(plates, s, high, 1, born);
                    plates.Face(v, v + 1, v + 2);
                    plates.Face(v, v + 2, v + 3);
                }

                // the forks, each of two facets
                for (int k = 0; k < (count < 3 ? 1 : 3); k++)
                {
                    float turn = (90 + 120 * k) * Mathf.Deg2Rad, half = (0.05f + 0.012f * reach) * side;
                    Vector3 tip = count < 3 ? c : P(middle + 0.52f * reach * new Vector2(Mathf.Cos(turn), Mathf.Sin(turn))), low = foot - Vector3.up * (0.2f * side);
                    Vector3 across = Vector3.Cross(tip - low, view.Ahead).normalized * half;
                    if (Vector3.Dot(across, view.Across) > 0) across = -across;
                    Quad(low + 1.5f * across, low, tip, tip + across, hue * 0.34f, hue * 0.26f, when);
                    Quad(low, low - 1.5f * across, tip - across, tip, hue * 0.10f, hue * 0.07f, when);
                }

                // from the far end to the near one: what is nearer covers what is behind it
                order.Clear();
                for (int k = 0; k < count; k++) order.Add(k);
                order.Sort((p, q) => Lattice[q].middle.y.CompareTo(Lattice[p].middle.y));
                float line = 1.5f / view.Pixels(c), thick = 0.13f * side;
                foreach (int k in order)
                {
                    (Vector2 a0, Vector2 b0, Vector2 c0, Vector2 m) = Lattice[k];
                    Vector2[] corner = { a0, b0, c0 };
                    Vector3[] on = { P(Vector2.Lerp(m, a0, 0.93f)), P(Vector2.Lerp(m, b0, 0.93f)), P(Vector2.Lerp(m, c0, 0.93f)) };
                    Vector3 centre = P(m), up = Vector3.Cross(on[1] - on[0], on[2] - on[0]).normalized;
                    if (Vector3.Dot(up, face) < 0) up = -up;
                    float born = when + 0.5f * k / count, lit = Mathf.Clamp01(Vector3.Dot(up, lamp));
                    // one facet, one colour: how it lies to the light, and a grain of its own
                    Color tone = hue * ((0.10f + 0.50f * lit * lit) * (0.8f + 0.4f * FrontierLand.Hash(k, i, 541u)));
                    for (int e = 0; e < 3; e++)
                    {
                        // its thickness, where one sees it: at the near rim
                        if (Shared(k, corner[e], corner[(e + 1) % 3], count) || Vector2.Dot(0.5f * (corner[e] + corner[(e + 1) % 3]) - m, Vector2.down) < 0.1f) continue;
                        Quad(on[e] - up * thick, on[(e + 1) % 3] - up * thick, on[(e + 1) % 3], on[e], hue * 0.05f, hue * 0.09f, born);
                    }

                    int v = Paint(plates, on[0], tone, 1, born);
                    Paint(plates, on[1], tone, 1, born);
                    Paint(plates, on[2], tone, 1, born);
                    plates.Face(v, v + 1, v + 2);
                    for (int e = 0; e < 3; e++)
                    {
                        // light only where the form turns: along the rim
                        if (Shared(k, corner[e], corner[(e + 1) % 3], count)) continue;
                        Vector3 p = on[e], q = on[(e + 1) % 3], inward = Vector3.ProjectOnPlane(centre - p, q - p).normalized * line;
                        Quad(p + inward, q + inward, q, p, edge * 0.9f, edge * 0.9f, born);
                    }
                }
            }

            begins[Five] = plates.Vertices;
            for (int i = 0; i < Five; i++)
            {
                Vector3[] at = { marks[i] - view.Ahead * broad[i] };
                parts.Add(new Part { Mesh = plates, From = begins[i], Count = begins[i + 1] - begins[i], At = at });
                parts.Add(new Part { Mesh = haze, From = i * HaloVertices, Count = HaloVertices, At = at });
            }
        }

        /// <summary>Whether another of the first plates lies at that edge.</summary>
        static bool Shared(int plate, Vector2 from, Vector2 to, int count)
        {
            Vector2 beyond = from + to - Lattice[plate].middle; // the middle of the plate on its other side
            for (int k = 0; k < count; k++)
            {
                if ((Lattice[k].middle - beyond).sqrMagnitude < 0.01f) return true;
            }

            return false;
        }

        /// <summary>The crowns lean a little on their forks, slowly; one of them a frame.</summary>
        void Breathe()
        {
            int i = Time.frameCount % Five, from = begins[i], length = begins[i + 1] - from;
            float time = (float)(FlowClock.Seconds % 3600);
            Quaternion lean = Quaternion.AngleAxis(2.2f * Mathf.Sin(0.37f * time + i), view.Ahead);
            plates.Turn(still, from, length, marks[i], lean, 1 + 0.012f * Mathf.Sin(0.9f * time + 1.7f * i), view.Across * (0.015f * broad[i] * Mathf.Sin(0.5f * time + 2 * i)));
            plates.SendShape(from, length);
        }

        /// <summary>
        /// The one end of the river that runs from their fears: a low wall round its mouth, five courses of stone, one against each fear, as
        /// thick as what is paid against it and in the colour of what that buys. Its ends are stepped, its inside is lit by the river.
        /// </summary>
        void Wall()
        {
            Vector3 end = ground.On(lower.At[Steps - 1], -0.15f);
            // as large on the screen wherever it stands
            float size = Mathf.Clamp(1.25f * view.Pixels(ground.On(Vector2.zero)) / view.Pixels(end), 0.7f, 1.5f), radius = 2.6f * size, thick = 0.45f * size;
            const float first = -0.42f, last = 1.72f;
            const int halves = 20;   // half stones
            float high = Mathf.Lerp(1.2f, 2.3f, who.Temper.Guard) * size, sum = 0, when = LowerStarts + RiverSeconds;
            Vector2 right = view.Right, forward = 1.35f * view.Forward, way = -(0.87f * right + 0.5f * forward), back = 0.87f * forward - 0.5f * right;
            Vector2 centre = new Vector2(end.x, end.z) - way * (1.1f * size);
            // it stands level, and so much nearer to the eye that it is clear of the land: in the composed view it looks the same on every slope
            float nearer = 1;
            Vector3 P(float a, float off, float y)
            {
                Vector2 on = centre + (way * Mathf.Cos(a) + back * Mathf.Sin(a)) * (radius + off);
                return view.Eye + (new Vector3(on.x, end.y + y, on.y) - view.Eye) * nearer;
            }

            for (bool clear = false; !clear && nearer > 0.8f; nearer -= clear ? 0 : 0.01f)
            {
                clear = true;
                for (int k = 0; k <= 12; k++)
                {
                    Vector3 foot = P(Mathf.Lerp(first, last, k / 2 / 6f), k % 2 * thick, 0.1f);
                    clear &= foot.y > ground.Land(foot.x, foot.z);
                }
            }

            float Turned(int k) => Mathf.Lerp(first, last, k / (float)halves);
            int Courses(int k) => k < 0 || k >= halves ? 0 : Mathf.Min(Five, 2 + Mathf.Min(k, halves - 1 - k));
            float[] tops = new float[Five + 1];
            for (int c = 0; c < Five; c++) sum += Mathf.Max(0.09f, day.Fears[c] / Mathf.Max(1e-4f, day.Fear));
            for (int c = 0; c < Five; c++) tops[c + 1] = tops[c] + high * Mathf.Max(0.09f, day.Fears[c] / Mathf.Max(1e-4f, day.Fear)) / sum;

            Color stone = Plain(), joint = stone * 0.02f;
            Color[] stoneOf = new Color[Five];
            for (int c = 0; c < Five; c++) stoneOf[c] = Color.Lerp(FrontierTribe.Wears(day.FearTiers[c]), stone, 0.16f);
            // the water rests inside, as it is seen: on a steep slope the ground there lies behind the wall
            Vector2 inside = centre + way * (0.95f * size);
            if (!view.Under(view.OnScreen(new Vector3(inside.x, end.y + 0.15f, inside.y)), out Vector2 rests)) rests = inside;
            Pool(rests, radius * 0.9f, FrontierTribe.Wears(PersonDay.Most(day.Fears, day.FearTiers)) * 0.26f, 0.1f, when - 0.3f, t => (1 - t * t) * (1 - t));

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color low, Color top, float born, float foot = 1)
            {
                int v = Paint(wall, a, low, foot, born);
                Paint(wall, b, low, foot, born);
                Paint(wall, c, top, 1, born);
                Paint(wall, d, top, 1, born);
                wall.Face(v, v + 1, v + 2);
                wall.Face(v, v + 2, v + 3);
            }

            // from the far end to the near one, so that what is nearer covers what is behind it
            for (int k = halves - 1; k >= 0; k--)
            {
                float a = Turned(k), b = Turned(k + 1), mid = 0.5f * (a + b), lamp = Mathf.Exp(-(mid - 0.4f) * (mid - 0.4f) / 0.8f);
                Vector2 facing = way * Mathf.Cos(mid) + back * Mathf.Sin(mid);
                bool hollow = Vector3.Dot(new Vector3(facing.x, 0, facing.y), view.Eye - P(mid, 0, 0)) < 0;
                float front = hollow ? 0 : thick;
                int courses = Courses(k);
                // where the land falls away from under it, it fades into the dark
                Quad(P(a, front, -1.1f), P(b, front, -1.1f), P(b, front, 0), P(a, front, 0), stone * 0.02f, stone * 0.08f, when, 0);
                for (int c = 0; c < courses; c++)
                {
                    float low = tops[c], top = tops[c + 1], born = when + 0.13f * c;
                    Color hue = stoneOf[c];
                    // courses lie across each other: every other stone starts half a stone later
                    bool starts = (k + (c & 1)) % 2 == 0;
                    float grain = 0.75f + 0.5f * FrontierLand.Hash((k + (c & 1)) / 2, c, 43u), l = starts ? Mathf.Lerp(a, b, 0.09f) : a, r = starts ? b : Mathf.Lerp(a, b, 0.91f);
                    // light from the water, less the higher up
                    Color near = hue * (grain * (hollow ? 0.09f + 0.66f * lamp * Mathf.Exp(-0.7f * low) : 0.05f)), higher = hue * (grain * (hollow ? 0.09f + 0.66f * lamp * Mathf.Exp(-0.7f * top) : 0.07f));
                    if (Courses(k - 1) <= c) Quad(P(a, 0, low), P(a, thick, low), P(a, thick, top), P(a, 0, top), hue * 0.05f, hue * 0.09f, born);
                    Quad(P(a, front, low), P(b, front, low), P(b, front, top), P(a, front, top), joint, joint, born);
                    Quad(P(l, front, low + 0.035f), P(r, front, low + 0.035f), P(r, front, top - 0.02f), P(l, front, top - 0.02f), near, higher, born);
                    if (k == halves / 2) marks[Five + c] = P(mid, 0, 0.5f * (low + top));
                    if (c < courses - 1) continue;
                    Quad(P(a, 0, top), P(b, 0, top), P(b, thick, top), P(a, thick, top), joint, joint, born);
                    Quad(P(l, 0.02f, top), P(r, 0.02f, top), P(r, thick - 0.05f, top), P(l, thick - 0.05f, top), hue * (0.30f * grain), hue * (0.20f * grain), born);
                }
            }

            // a line of light along its crest, down the steps at its ends
            for (int k = 0; k < halves; k++)
            {
                float mid = 0.5f * (Turned(k) + Turned(k + 1)), power = 0.5f + 0.8f * Mathf.Exp(-(mid - 0.4f) * (mid - 0.4f) / 0.8f);
                things.Point(P(Turned(k), 0, tops[Courses(k)]), 0, 1.3f, Plain(0.15f), power, when + 0.75f);
                things.Point(P(Turned(k + 1), 0, tops[Courses(k)]), 0, 1.3f, Plain(0.15f), power, when + 0.75f);
            }

            things.Stroke();
            Together(things, 0, P(first, 0, 0), P(0, 0, 0), P(0.5f * last, 0, 0), P(last, 0, 0));
            Vector2 least = Vector2.positiveInfinity, most = Vector2.negativeInfinity;
            for (int k = 0; k < halves; k++)
            {
                Vector2 foot = view.OnScreen(P(Turned(k), 0, 0)), top = view.OnScreen(P(Turned(k + 1), thick, tops[Courses(k)]));
                room.Box(Vector2.Min(foot, top) - Vector2.one * 6, Vector2.Max(foot, top) + Vector2.one * 6, Crowding.Scene);
                least = Vector2.Min(least, Vector2.Min(foot, top));
                most = Vector2.Max(most, Vector2.Max(foot, top));
                if (k < halves / 3) wallEnd = Mathf.Max(k == 0 ? foot.x : wallEnd, foot.x);
            }

            // the names of the fears stand one above the other over it
            float line = NameLine * LabelSystem.UiScale;
            Vector2 over = new Vector2(0.5f * (least.x + most.x), least.y - 0.8f * line);
            Vector3 stones = marks[Five + 2];
            Vector2 away = (over - view.OnScreen(stones)) / view.Pixels(stones);
            crown = stones + view.Across * away.x - view.Up * away.y;
            room.Box(over + new Vector2(-4.4f, -4.6f) * line, over + new Vector2(4.4f, 0.6f) * line, Crowding.Scene);
            Keep(rests, 0.9f * radius);
        }

        // the roots of what stays: where each ends below the feet (Frame.Size), and its share of what stays
        static readonly Vector2[] Rootlets = { new Vector2(-0.082f, 0.052f), new Vector2(-0.038f, 0.080f), new Vector2(0.003f, 0.094f), new Vector2(0.044f, 0.077f), new Vector2(0.090f, 0.048f) };
        static readonly float[] Rooted = { 0.15f, 0.22f, 0.26f, 0.22f, 0.15f };

        /// <summary>Whether they own what counts as a spike of wealth.</summary>
        bool Spike => who.Wealth >= FrontierTribe.Million;

        static float Swells(float x) => Mathf.Pow(Mathf.Max(0, 1 - x * x), 2);

        /// <summary>How far the roots reach: the more stays, the deeper.</summary>
        float Depth => Mathf.Lerp(0.55f, 1.2f, Mathf.Sqrt(Mathf.Clamp01(day.Stay / 0.3f)));

        /// <summary>
        /// The light the person stands in, and what stays: it runs down into the ground under their feet like roots, and lights it. It is
        /// gold only for those who own over a million dollars.
        /// </summary>
        void Rooting()
        {
            Color gilt = Spike ? FrontierTribe.Lit(FrontierLaw.Capital) : 0.62f * Plain(0.2f), light = kind == "you" ? Plain(0.4f) : Color.Lerp(FrontierTribe.Wears(who), Plain(), 0.35f);
            Pool(Vector2.zero, 2.9f, light * 0.30f, 0.12f, 0, t => 0.6f * (1 - t) * (1 - t) + 0.6f * Swells((t - 0.62f) / 0.3f));
            Halo(ground.On(Vector2.zero, 0.52f * Tall), 1.05f * Tall, light * 0.36f, 0, 0.62f);
            Halo(ground.On(Vector2.zero, 0.60f * Tall), 0.55f * Tall, Color.Lerp(light, Color.white, 0.4f) * 0.5f, 0, 0.55f);
            if (day.Stay < 0.005f) return;
            float half = trunkHalf / Mathf.Max(0.05f, day.Want) * day.Stay, h = PersonView.Room.Size;
            int from = grains.Vertices;
            for (int r = 0; r < Five; r++)
            {
                Vector2 to = Rootlets[r] * (Depth * h);
                float turn = 2.1f * r;
                Lay(thread, s => view.Me + Bend(Vector2.zero, new Vector2(0.1f * to.x, 0.5f * to.y), new Vector2(0.66f * to.x, 0.5f * to.y), to, s) + new Vector2(0.0035f * h * s * Mathf.Sin(9 * s + turn), 0));
                float own = Mathf.Max(0.05f, half * Rooted[r]);
                Widen(thread, 2.8f * own + 0.1f, true);
                Func<float, float> wide = s => own * (1 - 0.7f * s), when = s => 0.7f + 0.1f * turn + 1.1f * s, sink = s => (1 - s) * (1 + s);
                Band(glow, thread, s => 2.8f * wide(s) + 0.10f, gilt * 0.2f, 1, 0.12f, when, sink);
                Band(glow, thread, s => 1.2f * wide(s) + 0.02f, gilt * 0.95f, 1, 0.13f, when, sink);
                Lanes(thread, wide, Mathf.RoundToInt(2 + 44 * own), gilt, 0.8f, when, 0x31 + (uint)r, 0.6f);
            }

            Together(grains, from, Points(thread));
            room.Box(view.Me + new Vector2(-0.07f, 0.01f) * (Depth * h), view.Me + new Vector2(0.075f, 0.095f) * (Depth * h), Crowding.Scene);
            if (view.Under(view.Me + new Vector2(0, 0.036f * Depth * h), out Vector2 soil)) Pool(soil, 2.4f * Depth, gilt * (0.28f + 0.40f * Mathf.Clamp01(day.Stay / 0.3f)), 0.1f, 1.2f, t => (1 - t) * (1 - t));
        }

        // ---------------------------------------------------------------- words

        /// <summary>Something said at a place of the scene (in patches) while <see cref="When"/> holds.</summary>
        sealed class Said
        {
            public LabelSpec Spec;
            public Vector3 At;
            public Func<bool> When;
        }

        readonly List<Said> said = new List<Said>();
        readonly List<Rect> words = new List<Rect>();   // what the three large ones take on the screen: no line runs through them

        /// <summary>
        /// Labels stand at least this far from the eye. Text set where it belongs, two thousandths of a unit away, has a transform
        /// too small for its shader to turn around, and nothing is drawn: further out on the same line of sight it looks the same.
        /// </summary>
        const float SayFrom = 0.03f;

        /// <summary>Pixels from one name to the next, where several stand together: one and a half lines.</summary>
        const float NameLine = 22;

        /// <summary>The names of all wants and fears show from this share of the composed distance on, from about the side the scene is composed for.</summary>
        const float Named = 0.955f;

        // whether those names show, and whether the camera looks from about the side the words are placed for
        bool named, facing;
        readonly string[] names = new string[2 * Five];
        readonly Pick[] spots = new Pick[2 * Five];   // the wants and fears as things to point at: their names come up like those of everything else

        readonly Pick bare = new Pick();              // and the calm ground round the person
        const float BarePx = 100;

        bool Theirs(Pick p) => p != null && (ReferenceEquals(p, bare) || Array.IndexOf(spots, p) >= 0);

        /// <summary>
        /// Whether the pointer is on the calm ground, where the crowd is hidden: whoever cannot be seen cannot be met. What is pointed at
        /// then stands just inside its reach, so that everybody and everything to be seen there goes before it.
        /// </summary>
        bool Bare()
        {
            Mouse mouse = Mouse.current;
            if (!Open || mouse == null) return false;
            Camera cam = GraphRoot.Instance.Rig.Cam;
            Vector2 at = mouse.position.ReadValue();
            Ray ray = cam.ScreenPointToRay(at);
            Vector3 eye = root.InverseTransformPoint(ray.origin);
            float far = eye.magnitude;
            if (!ground.Meets(eye, root.InverseTransformDirection(ray.direction), 0.3f * far, 3.2f * far, out Vector2 on) || on.magnitude > 16) return false;
            Vector3 p = FrontierRoot.ToFrontier(cam.ScreenPointToRay(at - new Vector2(0, 0.97f * BarePx * LabelSystem.UiScale)).GetPoint(far * land.PersonSide));
            Vector2 m = (new Vector2(p.x, p.z) - land.Centre(who.Tile)) / land.Grow(who.Tile);
            bare.U = m.x;
            bare.V = m.y;
            bare.Steps = p.y / (FrontierLaw.StepHeight * land.Lift);
            return true;
        }

        /// <summary>The name to show at the pointer: none where it is written already.</summary>
        string Told(int i) => named && (i >= Five || !PersonView.Upright) ? "" : names[i];

        /// <summary>An amount as people say it: cents, small change, whole dollars.</summary>
        static string Amount(double dollars) => dollars < 0.095 ? $"{100 * dollars:0}\u00a2" : dollars < 0.995 ? $"{5 * Math.Round(20 * dollars):0}\u00a2" : dollars < 2.95 ? "$" + dollars.ToString("0.0", CultureInfo.InvariantCulture) + "0" : FrontierLaw.Money(Math.Round(dollars), 2);

        void Labels()
        {
            published = false;
            said.Clear();
            words.Clear();
            PersonView.Frame f = PersonView.Room;
            float w = Screen.width, h = f.Size, foot = f.Bottom * Screen.height - 26 * LabelSystem.UiScale;
            bool upright = PersonView.Upright;
            int cents = Mathf.RoundToInt(100 * day.Stay);
            Func<bool> ready = () => facing && Open && age > 1.2f && FrontierRoot.Distance < 0.0045f;
            bool you = kind == "you";
            string wants = $"toward what {(you ? "you" : "they")} want", fears = $"away from what {(you ? "you" : "they")} fear", lifts = $"of each dollar, and lifts {(you ? "you" : "them")}";
            const string none = "nothing stays";
            string plate = upright ? "" : "\na plate: a cent of each dollar"; // under what they want: what one plate of a crown is
            string Small(string s) => $"<size=78%><color=#{ColorUtility.ToHtmlStringRGB(FrontierLaw.People)}>{s}</color></size>";
            string About(double share) => $"\u2248{Amount(day.Dollars * share)} a day\n";
            Word(About(day.Want) + Small(wants + plate), Mathf.Max(wants.Length, plate.Length), view.Me + (upright ? new Vector2(0.13f, 0.045f) * h : new Vector2(Mathf.Max(0.104f * w, 0.09f * h), -0.004f * h)), TextAlignmentOptions.Left, ready);
            Word(About(day.Fear) + Small(fears), fears.Length, new Vector2(Mathf.Clamp(wallEnd + 90 * LabelSystem.UiScale, view.Me.x - 0.146f * w, view.Me.x - 0.118f * w) - (upright ? 14 * LabelSystem.UiScale : 0), Mathf.Min(foot, view.Me.y + 0.114f * h)), TextAlignmentOptions.Center, ready);
            if (cents < 1) Word(Small(none), none.Length, view.Me + new Vector2(upright ? 0.06f * w : 0, 0.056f * h), TextAlignmentOptions.Center, ready, false);
            else Word($"\u2248{cents}\u00a2 stays\n{Small(lifts)}", lifts.Length, new Vector2(view.Me.x + (upright ? 0.16f * w : 0), Mathf.Min(foot, view.Me.y + (0.040f + 0.094f * Depth) * h)), TextAlignmentOptions.Center, ready);

            // the ten names: each at the pointer, or close up all of them, where those of the fears stand over their wall as its courses lie in it
            FrontierPicks.Clear(this);
            bare.Kind = kind;
            bare.Name = "";
            bare.Zone = who.Zone;
            bare.Tile = who.Tile;
            bare.Data = who;
            FrontierPicks.Add(this, bare, BarePx, 0, 0.005f, Bare);
            if (!you)
            {
                // the whole figure is them, not whoever stands behind their head
                Pick self = ground.Spot(ground.On(Vector2.zero, 0.5f * Tall), view.Eye);
                self.Kind = kind;
                self.Name = who.Who;
                self.Zone = who.Zone;
                self.Data = who;
                FrontierPicks.Add(this, self, 44, 0, 0.005f, () => shown > 0.6f);
            }

            string stones = "";
            for (int i = 0; i < 2 * Five; i++)
            {
                bool want = i < Five;
                names[i] = $"{(want ? facts.wants[i] : facts.fears[i - Five])}, \u2248{Amount(day.Dollars * (want ? day.Wants[i] : day.Fears[i - Five]))}";
                spots[i] = ground.Spot(marks[i], view.Eye);
                spots[i].Kind = kind;
                spots[i].Name = Told(i);
                spots[i].Data = who;
                FrontierPicks.Add(this, spots[i], 34, 0, 0.0045f, () => Open && age > 2f);
                string ink = ColorUtility.ToHtmlStringRGB(Color.Lerp(FrontierTiers.Word(want ? day.WantTiers[i] : day.FearTiers[i - Five]), Color.white, 0.35f)), line = $"<color=#{ink}>{names[i]}</color>";
                if (!want)
                {
                    stones = line + (stones.Length > 0 ? "\n" : "") + stones;
                    continue;
                }

                // the lowest crown is the furthest to the right: its name must not run on under the card; on a phone they stand too close
                // to each other for names
                if (!upright) Name(line, i == 0 ? TextAlignmentOptions.Right : TextAlignmentOptions.Center, marks[i] + view.Up * (1.0f * broad[i]) + view.Across * (i == 0 ? 1.1f * broad[i] : 0), 11);
            }

            Name("<line-height=150%>" + stones, TextAlignmentOptions.Center, crown, 2 * NameLine);
        }

        void Name(string text, TextAlignmentOptions align, Vector3 at, float up)
        {
            Add(new LabelSpec
            {
                Text = text, SizePx = 13, Role = LabelRole.Value, Color = Color.white, Align = align,
                PixelOffset = new Vector2(0, up), Priority = 58
            }, at, () => Open && age > 2f && named);
        }

        /// <summary>A label where the composed view shows a point of the screen, <paramref name="letters"/> long, and room for it in the crowd.</summary>
        void Word(string text, int letters, Vector2 px, TextAlignmentOptions align, Func<bool> when, bool dark = true)
        {
            if (!view.Under(px, out Vector2 at)) return;
            var spec = new LabelSpec { Text = text, SizePx = 18, Role = LabelRole.Title, Color = GraphStyle.Text, Align = align, Priority = 60 };
            // a phone has no room beside the rivers and the wall: the words lie on dark there
            if (dark && PersonView.Upright) spec.Plate = new Color(0.008f, 0.016f, 0.05f, 0.75f);
            Add(spec, ground.On(at), when);
            float wide = 7.2f * letters * LabelSystem.UiScale, high = 24 * LabelSystem.UiScale;
            Rect box = new Rect(px - new Vector2(align == TextAlignmentOptions.Left ? 10 : 0.5f * wide, high), new Vector2(wide + 10, 2 * high));
            room.Box(box.min, box.max, Crowding.Scene);
            words.Add(box);
        }

        void Add(LabelSpec spec, Vector3 at, Func<bool> when)
        {
            spec.Fixed = spec.OnTop = spec.Hidden = true;
            said.Add(new Said { Spec = spec, At = at, When = when });
        }

        /// <summary>Shows what is to be said now, each where it belongs on the screen.</summary>
        void Say(LabelSystem labels, Transform cam)
        {
            bool changed = false;
            foreach (Said l in said)
            {
                bool show = l.When();
                if (l.Spec.Hidden == show)
                {
                    l.Spec.Hidden = !show;
                    changed = true;
                }

                if (!show) continue;
                Vector3 way = root.TransformPoint(l.At) - cam.position;
                float deep = Vector3.Dot(way, cam.forward);
                if (deep > 0 && deep < SayFrom) way *= SayFrom / deep;
                Vector3 at = cam.position + way;
                if ((at - l.Spec.Data).sqrMagnitude < 1e-11f) continue;
                l.Spec.Data = at;
                changed = true;
            }

            if (changed) labels.MarkDirty();
        }

        /// <summary>A share as it is told beside the figures on the land: whole percents, and near the top as many digits as it takes not to say all.</summary>
        static string Percent(double share)
        {
            double p = 100 * share, cut = Math.Pow(10, Math.Min(4, Math.Max(1, Math.Ceiling(-Math.Log10(Math.Max(1e-9, 100 - p))))));
            return (p < 99 ? Math.Round(p) : Math.Floor(p * cut) / cut).ToString("0.####", CultureInfo.InvariantCulture) + "%";
        }

        static readonly string[] Does = { "at home", "at school", "works the land", "makes or moves things", "serves people", "works with knowledge", "retired" };

        static readonly string[] TheOnes = { "United States", "European Union", "Middle East" };

        /// <summary>What the panel says about them, in under sixty words.</summary>
        Card Card(Pick p)
        {
            if (!(p.Data is FrontierPerson f)) return null;
            // while the years run it tells how they grow older
            if (later && p.Kind == "person" && ReferenceEquals(f, who)) f = Aged() ?? f;
            PersonDay d = PersonDay.Of(f, facts, land);
            bool you = p.Kind == "you";
            Color quiet = FrontierLaw.People;
            string zone = land.Zones[f.Zone].name, amount = $"\u2248{FrontierLaw.Money(Math.Abs(f.Wealth), 3)}", below = $"{Percent(f.Above)} of adults in {(Array.IndexOf(TheOnes, zone) < 0 ? zone : "the " + zone)}";
            string stands = f.Wealth < 0
                ? $"{(you ? "You owe" : f.Child ? (f.Woman ? "Her" : "His") + " family owes" : "Owes")} {amount} more than {(you ? "you own" : f.Child ? "it owns" : "they own")}. {below} owe more. "
                : $"{(you ? "You own" : f.Child ? (f.Woman ? "On her" : "On his") + " family's" : "Owns")} {amount}, more than {below}. ";
            Card c = new Card
            {
                Title = you ? "You" : char.ToUpperInvariant(f.Who[0]) + f.Who.Substring(1), Subtitle = $"{zone}, {Does[(int)f.Work]}",
                Text = stands + (you ? "You give first, and return what you get." : "They give first, and return what they get."),
                Source = (you ? "" : "Simulated: nobody real. ") + "Temper: \u2248 40 to 47% is inherited (solid), life adds the rest (grain).", Accent = you ? FrontierLaw.Attention : f.Wealth >= FrontierTribe.Million ? FrontierLaw.Capital : FrontierTiers.Color(f.Tier)
            };
            c.Row(d.Family ? "Family spends" : f.Work == Work.Retired ? "Lives on" : "Earns", d.Family ? $"\u2248{Amount(d.Dollars)} a day" : $"\u2248{FrontierLaw.Money(f.Income, 2)} a year");
            bool rests = f.Work == Work.AtHome || f.Work == Work.School || f.Work == Work.Retired;
            c.Row(!rests ? "Lives from" : f.Child ? "Family lives from" : "Household lives from", "\u2248" + FrontierLaw.In(FrontierTiers.Word(f.Tier), f.LivesFrom), float.NaN, FrontierTiers.Color(f.Tier));
            float stays = Mathf.Max(0, d.Stay);
            int want = Mathf.RoundToInt(100 * d.Want), stay = Mathf.RoundToInt(100 * stays);
            // in color they would read as good and bad: what most of the money is for is said in words
            c.Row("Toward wants", $"\u2248{want}\u00a2, most for {facts.wants[PersonDay.Largest(d.Wants)]}", d.Want, quiet);
            c.Row("Away from fears", $"\u2248{100 - want - stay}\u00a2, most against {facts.fears[PersonDay.Largest(d.Fears)]}", d.Fear, quiet);
            c.Row("Stays", $"\u2248{stay}\u00a2", stays, f.Wealth >= FrontierTribe.Million ? FrontierLaw.Capital : quiet);
            Temper t = f.Temper;
            c.Row("Looks ahead", "", t.Ahead, quiet, facts.inherited.ahead).Row("Bold", "", t.Bold, quiet, facts.inherited.bold).Row("On guard", "", t.Guard, quiet, facts.inherited.guard);
            // once there, the button stands dimmed: pressed again it changes nothing
            c.Button(dimmed ? $"<color=#{ColorUtility.ToHtmlStringRGB(Color.Lerp(quiet, Color.black, 0.2f))}>Closer</color>" : "Closer", Closer);
            if (!you) c.Button("Someone else", Another);
            return c.Button(you ? "Follow your money" : "Follow their money", () => FrontierState.Lens = Lens.Money);
        }

        /// <summary>Goes to somebody who lives a few streets on.</summary>
        void Another()
        {
            if (who == null) return;
            for (int tries = 0; tries < 24; tries++)
            {
                float a = UnityEngine.Random.value * 2 * Mathf.PI, r = UnityEngine.Random.Range(14f, 44f);
                int x = who.X + Mathf.RoundToInt(r * Mathf.Cos(a)), y = who.Y + Mathf.RoundToInt(r * Mathf.Sin(a));
                if (land.Rank(who.Tile, FrontierPerson.Place(land, who.Tile, x, y), false).y < 0) continue;
                FrontierState.Picked = FrontierPointer.Of(FrontierPerson.At(land, who.Tile, x, y));
                return;
            }
        }
    }
}
