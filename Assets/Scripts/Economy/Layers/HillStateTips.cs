using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Why.Economy.Land;
using Roles = Why.Economy.EconomyStyle.Roles;

namespace Why.Economy.Layers
{
    /// <summary>
    /// What can be pointed at in the views of the state and of one firm (HillFoundationLayer, HillStrategyLayer,
    /// HillRegimeLayer): a box of the land for each thing and the words it says, shown as one label beside it while the
    /// pointer is over it. The smallest box under the pointer wins, so that a plate on a slab is found before the slab.
    /// </summary>
    public sealed class HillStateTips
    {
        readonly struct Spot
        {
            public readonly Vector3 A, B;
            public readonly string Words;
            public readonly int Id;

            public Spot(Vector3 a, Vector3 b, string words, int id)
            {
                A = a;
                B = b;
                Words = words;
                Id = id;
            }
        }

        readonly List<Spot> spots = new List<Spot>();
        int under = -1;

        /// <summary>The number given to the thing under the pointer (<see cref="Add"/>), or -1.</summary>
        public int Over => under < 0 ? -1 : spots[under].Id;

        public bool Any => under >= 0;

        public void Clear()
        {
            spots.Clear();
            under = -1;
        }

        /// <summary>Nothing is under the pointer (the view is left).</summary>
        public void Leave() => under = -1;

        /// <summary>A thing from one corner to the opposite one (land-local), and what it says; <paramref name="id"/> is for
        /// the caller, who may want to know which it is (<see cref="Over"/>).</summary>
        public void Add(Vector3 a, Vector3 b, string words, int id = -1) => spots.Add(new Spot(a, b, words, id));

        /// <summary>Looks under the pointer; true when another thing is there than before. Allocates nothing.</summary>
        public bool Look(Camera cam, Transform land)
        {
            int found = -1;
            if (PointerInput.Available && !(EventSystem.current && EventSystem.current.IsPointerOverGameObject()))
            {
                Vector2 pointer = PointerInput.Position;
                float best = float.MaxValue, slack = 6 * cam.pixelHeight / 1080f;
                for (int i = 0; i < spots.Count; i++)
                {
                    Spot s = spots[i];
                    Vector2 lo = new Vector2(float.MaxValue, float.MaxValue), hi = -lo;
                    bool seen = true;
                    for (int c = 0; c < 8 && seen; c++)
                    {
                        Vector3 p = cam.WorldToScreenPoint(land.TransformPoint((c & 1) == 0 ? s.A.x : s.B.x, (c & 2) == 0 ? s.A.y : s.B.y, (c & 4) == 0 ? s.A.z : s.B.z));
                        seen = p.z > 0;
                        lo = Vector2.Min(lo, p);
                        hi = Vector2.Max(hi, p);
                    }

                    if (!seen || pointer.x < lo.x - slack || pointer.x > hi.x + slack || pointer.y < lo.y - slack || pointer.y > hi.y + slack) continue;
                    float area = (hi.x - lo.x + 2 * slack) * (hi.y - lo.y + 2 * slack);
                    if (area < best)
                    {
                        best = area;
                        found = i;
                    }
                }
            }

            if (found == under) return false;
            under = found;
            return true;
        }

        /// <summary>The words of what is under the pointer, as a label above its middle, or null.</summary>
        public HillLabel Label()
        {
            if (under < 0 || string.IsNullOrEmpty(spots[under].Words)) return null;
            Spot s = spots[under];
            return new HillLabel
            {
                Text = s.Words,
                At = new Vector3((s.A.x + s.B.x) * .5f, Mathf.Max(s.A.y, s.B.y), Mathf.Max(s.A.z, s.B.z)),
                Role = LabelRole.Title,
                SizePx = 15,
                Rank = 1000,
                PixelOffset = new Vector2(0, 30),
                Plate = Roles.Encoded(Roles.InkBacking),
                OnTop = true,
                Undimmed = true
            };
        }
    }
}
