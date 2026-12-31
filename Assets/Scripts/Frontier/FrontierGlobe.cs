using System;
using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Globe-to-flat West-to-East model view state for the economic topology.
    /// At Globe = 0 the map is bit-identical to the flat West-to-East plane; at Globe = 1 it wraps cleanly
    /// onto a 3D sphere centered over the frontier stage (Americas west, Europe center, Asia east), and unwraps
    /// progressively without pinching. Spikes scales vertical wealth peak extrusion smoothly from flat (0) to full (1).
    /// Mirrors FrGlobePos in WhyFrontier.hlsl — keep the math in step.
    /// </summary>
    public static class FrontierGlobe
    {
        public const float DefaultRadius = 2.35f;
        public const float CentreX = 0.35f, CentreZ = 0.05f;
        public const float HalfWidth = 6.2f, HalfHeight = 3.0f;

        static readonly int GlobeId = Shader.PropertyToID("_FrGlobe");

        public static float Globe { get; private set; }
        public static float TargetGlobe { get; private set; }
        public static float Spin { get; private set; }
        public static float TargetSpin { get; private set; }
        public static float Spikes { get; private set; } = 1f;
        public static float TargetSpikes { get; private set; } = 1f;
        /// <summary>0 = economic-power + populated-area cartogram (default), 1 = true geographic Earth proportions &amp; coordinates.</summary>
        public static float GeoScale { get; private set; }
        public static float TargetGeoScale { get; private set; }
        public static bool GeoMoving { get; private set; }

        static float globeFrom, globeT = 1f, globeDur = 1f;
        static float spinFrom;
        static float spikesFrom = 1f, spikesT = 1f, spikesDur = 1f;
        static float geoFrom, geoT = 1f, geoDur = 1f;

        public static void Reset()
        {
            Globe = TargetGlobe = globeFrom = 0f;
            Spin = TargetSpin = spinFrom = 0f;
            Spikes = TargetSpikes = spikesFrom = 1f;
            GeoScale = TargetGeoScale = geoFrom = 0f;
            GeoMoving = false;
            globeT = spikesT = geoT = 1f;
            globeDur = spikesDur = geoDur = 1f;
            Push();
        }

        public static void SetGlobe(float value, float spinDeg = 0f)
        {
            Globe = TargetGlobe = globeFrom = Mathf.Clamp01(value);
            Spin = TargetSpin = spinFrom = spinDeg * Mathf.Deg2Rad;
            globeT = 1f;
            Push();
        }

        public static void FlyGlobe(float target, float seconds, float spinDeg = 0f)
        {
            globeFrom = Globe;
            spinFrom = Spin;
            TargetGlobe = Mathf.Clamp01(target);
            TargetSpin = spinDeg * Mathf.Deg2Rad;
            if (seconds <= 0.001f)
            {
                Globe = TargetGlobe;
                Spin = TargetSpin;
                globeT = 1f;
            }
            else
            {
                globeDur = seconds;
                globeT = 0f;
            }
            Push();
        }

        public static void Toggle() => FlyGlobe(TargetGlobe > 0.5f ? 0f : 1f, 3.2f, 0f);

        public static void SetSpikes(float value)
        {
            Spikes = TargetSpikes = spikesFrom = Mathf.Clamp01(value);
            spikesT = 1f;
            Push();
        }

        public static void FlySpikes(float target, float seconds)
        {
            spikesFrom = Spikes;
            TargetSpikes = Mathf.Clamp01(target);
            if (seconds <= 0.001f)
            {
                Spikes = TargetSpikes;
                spikesT = 1f;
            }
            else
            {
                spikesDur = seconds;
                spikesT = 0f;
            }
            Push();
        }

        public static void SetGeoScale(float value)
        {
            GeoScale = TargetGeoScale = geoFrom = Mathf.Clamp01(value);
            geoT = 1f;
            GeoMoving = true;
        }

        public static void FlyGeoScale(float target, float seconds)
        {
            geoFrom = GeoScale;
            TargetGeoScale = Mathf.Clamp01(target);
            if (seconds <= 0.001f)
            {
                GeoScale = TargetGeoScale;
                geoT = 1f;
            }
            else
            {
                geoDur = seconds;
                geoT = 0f;
            }
            GeoMoving = true;
        }

        public static void Tick(float dt)
        {
            if (globeT < 1f)
            {
                globeT = Mathf.Min(1f, globeT + dt / Mathf.Max(globeDur, 1e-4f));
                float e = Smooth(globeT);
                Globe = Mathf.Lerp(globeFrom, TargetGlobe, e);
                Spin = Mathf.Lerp(spinFrom, TargetSpin, e);
            }

            if (spikesT < 1f)
            {
                spikesT = Mathf.Min(1f, spikesT + dt / Mathf.Max(spikesDur, 1e-4f));
                Spikes = Mathf.Lerp(spikesFrom, TargetSpikes, Smooth(spikesT));
            }

            if (geoT < 1f)
            {
                geoT = Mathf.Min(1f, geoT + dt / Mathf.Max(geoDur, 1e-4f));
                GeoScale = Mathf.Lerp(geoFrom, TargetGeoScale, Smooth(geoT));
                GeoMoving = true;
            }
            else
            {
                GeoMoving = false;
            }

            Push();
        }

        public static void Push() =>
            Shader.SetGlobalVector(GlobeId, new Vector4(Globe, Spin, DefaultRadius, Spikes));

        public static void RegisterShots()
        {
            FrontierShots.Setting("globe", v =>
            {
                string[] p = v.Split(',');
                float g = float.Parse(p[0], CultureInfo.InvariantCulture);
                float spin = p.Length > 1 ? float.Parse(p[1], CultureInfo.InvariantCulture) : 0f;
                SetGlobe(g, spin);
            });
            FrontierShots.Setting("globefly", v =>
            {
                string[] p = v.Split(',');
                float g = float.Parse(p[0], CultureInfo.InvariantCulture);
                float sec = p.Length > 1 ? float.Parse(p[1], CultureInfo.InvariantCulture) : 4f;
                float spin = p.Length > 2 ? float.Parse(p[2], CultureInfo.InvariantCulture) : 0f;
                FlyGlobe(g, sec, spin);
            });
            FrontierShots.Setting("spikes", v => SetSpikes(float.Parse(v, CultureInfo.InvariantCulture)));
            FrontierShots.Setting("spikesfly", v =>
            {
                string[] p = v.Split(',');
                float s = float.Parse(p[0], CultureInfo.InvariantCulture);
                float sec = p.Length > 1 ? float.Parse(p[1], CultureInfo.InvariantCulture) : 3.5f;
                FlySpikes(s, sec);
            });
            FrontierShots.Setting("geoscale", v => SetGeoScale(float.Parse(v, CultureInfo.InvariantCulture)));
            FrontierShots.Setting("geofly", v =>
            {
                string[] p = v.Split(',');
                float g = float.Parse(p[0], CultureInfo.InvariantCulture);
                float sec = p.Length > 1 ? float.Parse(p[1], CultureInfo.InvariantCulture) : 4.5f;
                FlyGeoScale(g, sec);
            });
        }

        /// <summary>
        /// Exact CPU mirror of FrGlobePos in WhyFrontier.hlsl.
        /// At globe01 == 0 returns p unchanged; at globe01 == 1 places p on a sphere of radius <paramref name="radius"/>.
        /// </summary>
        public static Vector3 Wrap(Vector3 p, float globe01, float spinRad = 0f, float radius = DefaultRadius)
        {
            float k = Mathf.Clamp01(globe01);
            if (k <= 0.0001f) return p;

            float spin = spinRad * k;
            float dx = p.x - CentreX, dz = p.z - CentreZ;
            float uLon = Mathf.Clamp(dx / HalfWidth, -1f, 1f) * Mathf.PI;
            float uLat = Mathf.Clamp(dz / HalfHeight, -1f, 1f) * 1.15f;

            // Mid-unwrap curved shell (peels smoothly open left-to-right without pinching)
            float ang = k * uLon + spin;
            float rArc = HalfWidth / Mathf.Max(k * Mathf.PI, 1e-4f);
            float bendZ = (1f - Mathf.Cos(ang)) * Mathf.Min(rArc, radius * 1.8f);
            Vector3 peelP = new Vector3(
                CentreX + Mathf.Sin(ang) * Mathf.Lerp(rArc, radius, k * k),
                p.y + k * 0.35f * Mathf.Sin(uLat) * radius + k * (1f - k) * 0.85f,
                CentreZ + dz * Mathf.Lerp(1f, 0.45f, k) + bendZ * 0.65f);

            // Closed 3D Earth sphere (Americas west / -x, Europe center / -z facing viewer, Asia east / +x)
            float lon = uLon + spin;
            float r = radius + p.y * 0.50f;
            Vector3 center = new Vector3(CentreX, radius * 0.92f, CentreZ - 0.15f);
            Vector3 sphereP = center + r * new Vector3(
                Mathf.Cos(uLat) * Mathf.Sin(lon),
                Mathf.Sin(uLat),
                -Mathf.Cos(uLat) * Mathf.Cos(lon));

            float om = 1f - k;
            return om * om * p + 2f * om * k * peelP + k * k * sphereP;
        }

        /// <summary>Builds a unit UV sphere mesh for the subtle dark ocean globe body and graticule.</summary>
        public static Mesh BuildOceanSphere(int lonSteps = 72, int latSteps = 36)
        {
            int vCount = (lonSteps + 1) * (latSteps + 1);
            Vector3[] verts = new Vector3[vCount];
            Vector2[] uvs = new Vector2[vCount];
            int[] tris = new int[lonSteps * latSteps * 6];
            int vi = 0;
            for (int j = 0; j <= latSteps; j++)
            {
                float v = j / (float)latSteps;
                float lat = (v - 0.5f) * Mathf.PI;
                float cl = Mathf.Cos(lat), sl = Mathf.Sin(lat);
                for (int i = 0; i <= lonSteps; i++, vi++)
                {
                    float u = i / (float)lonSteps;
                    float lon = (u - 0.5f) * 2f * Mathf.PI;
                    verts[vi] = new Vector3(cl * Mathf.Sin(lon), sl, -cl * Mathf.Cos(lon));
                    uvs[vi] = new Vector2(u, v);
                }
            }

            int ti = 0;
            int stride = lonSteps + 1;
            for (int j = 0; j < latSteps; j++)
            {
                for (int i = 0; i < lonSteps; i++)
                {
                    int a = j * stride + i, b = a + 1, c = a + stride, d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }

            Mesh m = new Mesh { name = "FrontierGlobeOcean" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.bounds = new Bounds(new Vector3(CentreX, DefaultRadius, CentreZ), Vector3.one * (DefaultRadius * 4f));
            return m;
        }

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (6f * t - 15f) + 10f);
        }
    }
}
