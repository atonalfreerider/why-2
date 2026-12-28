using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Why.Frontier;

namespace Why.Tests
{
    /// <summary>The lands under the Tree are cut from their coasts: in straight pieces that stay near the coast, and triangles that fill them.</summary>
    public sealed class ChainLandTests
    {
        static float Area(IReadOnlyList<Vector2> p)
        {
            float a = 0;
            for (int i = 0; i < p.Count; i++) a += p[i].x * p[(i + 1) % p.Count].y - p[(i + 1) % p.Count].x * p[i].y;
            return 0.5f * a;
        }

        /// <summary>A star with deep bays, cut finely as a coast is.</summary>
        static List<Vector2> Coast()
        {
            List<Vector2> p = new List<Vector2>();
            for (int i = 0; i < 400; i++)
            {
                float a = 2 * Mathf.PI * i / 400, r = 1 + 0.6f * Mathf.Sin(5 * a) + 0.03f * Mathf.Sin(61 * a);
                p.Add(r * new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
            }

            return p;
        }

        [Test]
        public void ACoastCutInStraightPiecesIsFilledByItsTriangles()
        {
            List<Vector2> coast = Coast(), cut = ChainLandLayer.Simplify(coast, 0.05f);
            Assert.Less(cut.Count, 120);
            Assert.That(Area(cut), Is.EqualTo(Area(coast)).Within(0.04f * Area(coast)));
            List<int> ears = ChainLandLayer.Ears(cut);
            Assert.AreEqual(3 * (cut.Count - 2), ears.Count);
            float filled = 0;
            for (int i = 0; i < ears.Count; i += 3) filled += Area(new[] { cut[ears[i]], cut[ears[i + 1]], cut[ears[i + 2]] });
            Assert.That(filled, Is.EqualTo(Area(cut)).Within(0.001f));
        }
    }
}
