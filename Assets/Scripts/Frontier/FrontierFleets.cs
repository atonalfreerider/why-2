using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Ships stay at sea. The lands are of another size in every year and by every lever of power, so each fleet keeps its distance to the
    /// coast it cruises off, and is pushed away from the coasts that have come near. One that has been shut off from its place goes
    /// dark and is there again, and one that finds no room at all is not drawn.
    /// </summary>
    sealed class FrontierFleets
    {
        /// <summary>How far off a coast the middle of a fleet's round stays, and how near it at the least.</summary>
        const float Clear = 0.13f, Brink = 0.03f;

        /// <summary>The share of its way home a fleet goes in a step, the most it goes, and how far it may be from where it would find room by itself.</summary>
        const float Pull = 0.15f, Stride = 0.03f, Astray = 0.25f;

        /// <summary>Nearer to the viewer than this the words at the foot of the picture begin.</summary>
        const float Foot = -2.85f;

        const int Rounds = 3, Whole = 60, Most = 32;

        readonly FrontierLand land;
        readonly List<PowerFacts.Fleet> fleets;
        readonly Vector2[] at = new Vector2[Most];
        readonly float[] light = new float[Most];
        readonly bool[] lost = new bool[Most];
        int version = -1, looked, still;

        /// <summary>For the shader: the middle of each fleet's round in its tile (at the 2025 size), and how brightly it is seen.</summary>
        public readonly Vector4[] Shown = new Vector4[Most];

        public FrontierFleets(FrontierLand land, List<PowerFacts.Fleet> fleets)
        {
            this.land = land;
            this.fleets = fleets;
        }

        public void Tick(float dt)
        {
            bool first = version < 0;
            if (version != FrontierRoot.Version) still = 0;
            else if (still > 2 * Most) return;
            version = FrontierRoot.Version;
            still++;
            looked = (looked + 1) % Mathf.Max(1, fleets.Count);
            for (int i = 0; i < fleets.Count && i < Most; i++)
            {
                PowerFacts.Fleet f = fleets[i];
                Vector2 uv = new Vector2(f.u, f.v), centre = land.Centre(f.tile);
                float grow = land.Grow(f.tile), beyond = Mathf.Min(1, land.Tiles[f.tile].half / Mathf.Max(1e-3f, uv.magnitude));
                Vector2 home = centre + uv * (1 + (grow - 1) * beyond);
                home.y = Mathf.Max(home.y, Foot);
                at[i] = Settle(first ? home : at[i], home, first ? Whole : Rounds, out float coast);
                if (looked == i || lost[i])
                {
                    Vector2 fresh = Settle(home, home, Whole, out float there);
                    lost[i] = !first && (fresh - at[i]).sqrMagnitude > Astray * Astray;
                    if (lost[i] && light[i] <= 0)
                    {
                        at[i] = fresh;
                        coast = there;
                        lost[i] = false;
                    }
                }

                float seen = lost[i] ? 0 : Mathf.Clamp01(-coast / Brink);
                light[i] = first ? seen : Mathf.MoveTowards(light[i], seen, 2 * dt);
                if (Mathf.Abs(light[i] - seen) > 1e-3f) still = 0;
                Vector2 m = (at[i] - centre) / grow;
                Shown[i] = new Vector4(m.x, m.y, light[i], 0);
            }
        }

        /// <summary>Homeward, and off the coasts on the way.</summary>
        Vector2 Settle(Vector2 p, Vector2 home, int rounds, out float coast)
        {
            for (int r = 0; r < rounds; r++)
            {
                p += Vector2.ClampMagnitude((home - p) * Pull, Stride);
                float over = land.Coast(p, out Vector2 inland) + Clear;
                if (over > 0) p -= inland.normalized * (0.8f * over);
            }

            coast = land.Coast(p, out _);
            return p;
        }
    }
}
