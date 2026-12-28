using UnityEngine;
using UnityEngine.Rendering;

namespace Why
{
    /// <summary>
    /// A head in the scene (WhyHead.shader): a face, solid and dark with light on its hard sides, a vault of glass, and in it the mind, the
    /// stone of shards, nearly as large as the brain. It lives by itself: the eyes turn toward what is lit and the head follows by a few degrees,
    /// one shard after another lights. Many may stand in a scene; each has its own place, turn, size, light and mind.
    /// <code>
    /// var head = new Head(parent, "woman", PeoplesData.Blue, queue, "Somebody");
    /// head.Place(position, Quaternion.LookRotation(where), worldUnitsPerMetre);   // position: under the chin, on the neck's axis
    /// head.Alpha = 1; head.Shown = true;
    /// head.Tick();                                                              // once a frame while it is seen
    /// head.Light(shard, colour, 1);                                             // what passes through lights a shard, and it fades
    /// </code>
    /// </summary>
    public sealed class Head
    {
        static readonly int TierId = Shader.PropertyToID("_HdTier"), LookId = Shader.PropertyToID("_HdLook"), KeptId = Shader.PropertyToID("_HdKept"),
            GazeId = Shader.PropertyToID("_HdGaze"), ShardsId = Shader.PropertyToID("_HdShards"), IdId = Shader.PropertyToID("_HdId");

        /// <summary>Litres of brain at which a forebear's face is all living matter, and from which on it is all blue.</summary>
        const float SmallBrain = 0.33f, GrownBrain = 1.35f;

        /// <summary>How much of the face of a forebear with so large a brain is still green (<see cref="Life"/>).</summary>
        public static float LifeOf(float litres) => Mathf.Clamp01((GrownBrain - litres) / (GrownBrain - SmallBrain));

        /// <summary>The farthest the head turns by itself, degrees: across and up.</summary>
        const float Across = 7f, Up = 3f;

        public readonly HeadShape Shape;

        /// <summary>Placed by the caller; the head turns a little about its own neck inside it.</summary>
        public readonly Transform Root;

        readonly Transform turns, mind;
        readonly MeshRenderer skin, stone;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector4[] lit = new Vector4[HeadShapes.Shards], asked = new Vector4[HeadShapes.Shards];
        readonly float seed;

        /// <summary>The colour of the tier, the face and the glass: blue for whoever stands for a person.</summary>
        public Color Tier;

        /// <summary>
        /// How much of the face and of the glass is still living matter, green, from the facets farthest from the mind inward: none of a
        /// head of our own kind, much of a forebear with a small brain.
        /// </summary>
        public float Life;

        /// <summary>How much of it is there.</summary>
        public float Alpha = 1;

        /// <summary>The light of the face, and of the mind; 1 as usual.</summary>
        public float Bright = 1, MindBright = 1;

        /// <summary>1 awake; 0 asleep: the eyes are dark and the mind glows slowly.</summary>
        public float Awake = 1;

        /// <summary>How much of its inner lines and of the difference between its facets it shows: less for a small smooth head, a child's.</summary>
        public float Fine = 1;

        /// <summary>The light that climbs over the face from the neck to the crown, 0 none.</summary>
        public float Run = 1;

        /// <summary>For the tour and the highlighter.</summary>
        public float Id;

        /// <summary>Whether it turns a little by itself now and then.</summary>
        public bool Lives = true;

        float nextLook, keptRadius, keptGold, keptMuch;
        Vector2 eyes, turned, rate, want;
        Vector3 glanceAt;
        float glanceFor;
        bool glows, told, shown;
        Vector4 toldLook, toldKept, toldTier, toldGaze;
        float toldId = float.NaN;

        /// <param name="shape">A head of HeadShapes.Get: man, woman, child, old, or a species.</param>
        /// <param name="queue">The render queue of the face; the mind and the glass follow it.</param>
        public Head(Transform parent, string shape, Color tier, int queue = 3000, string name = "Head")
        {
            Shape = HeadShapes.Get(shape);
            Tier = tier;
            seed = Mathf.Repeat(name.Length * 0.381966f + name.GetHashCode() * 0.000013f, 1);
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            turns = new GameObject("turns").transform;
            turns.SetParent(Root, false);
            Material[] m = HeadShapes.Materials(queue);
            GameObject go = turns.gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = Shape?.Mesh;
            skin = Plain(go.AddComponent<MeshRenderer>());
            if (m != null) skin.sharedMaterials = new[] { m[0], m[2] };
            GameObject held = new GameObject("mind");
            mind = held.transform;
            mind.SetParent(turns, false);
            held.AddComponent<MeshFilter>().sharedMesh = HeadShapes.Stone();
            stone = Plain(held.AddComponent<MeshRenderer>());
            if (m != null) stone.sharedMaterial = m[1];
            if (Shape != null)
            {
                mind.localPosition = Shape.MindAt;
                mind.localScale = Shape.MindHalf;
            }

            nextLook = 1 + 5 * seed;
        }

        static MeshRenderer Plain(MeshRenderer r)
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.enabled = false;
            return r;
        }

        public bool Shown
        {
            get => shown;
            set
            {
                if (shown == value) return;
                shown = value;
                skin.enabled = stone.enabled = value;
            }
        }

        /// <summary>Not drawn for now, without giving up whether it is shown.</summary>
        public bool Off
        {
            set => skin.forceRenderingOff = stone.forceRenderingOff = value;
        }

        /// <param name="position">In the parent: the point under the chin on the neck's axis (the file's zero).</param>
        /// <param name="facing">In the parent: where the face looks is +z.</param>
        /// <param name="size">Units of the parent for a metre of head.</param>
        public void Place(Vector3 position, Quaternion facing, float size)
        {
            Root.SetLocalPositionAndRotation(position, facing);
            Root.localScale = new Vector3(size, size, size);
        }

        /// <summary>A place of the shape (metres of the head), as it is turned now, in the world.</summary>
        public Vector3 World(Vector3 local) => turns.TransformPoint(local);

        /// <summary>The top of the skull, the middle of the mind, the brow, in the world.</summary>
        public Vector3 Crown => World(Shape.Crown);

        public Vector3 Mind => World(Shape.MindAt);
        public Vector3 Brow => World(Shape.Brow);

        /// <summary>The middle of a shard, in the world.</summary>
        public Vector3 Shard(int i) => mind.TransformPoint(HeadShapes.Middles[i]);

        /// <summary>One shard takes the colour of what runs through it, as brightly as <paramref name="much"/> (0 to 1); it fades by itself.</summary>
        public void Light(int shard, Color tier, float much)
        {
            if (shard < 0 || shard >= HeadShapes.Shards || much <= asked[shard].w) return;
            asked[shard] = new Vector4(tier.r, tier.g, tier.b, Mathf.Min(1, much));
            glows = true;
        }

        /// <summary>A shard takes a colour at once and keeps it until it is painted again (the mind that decides: rose and ice).</summary>
        public void Paint(int shard, Color tier, float much)
        {
            Vector4 to = new Vector4(tier.r, tier.g, tier.b, much);
            if (lit[shard] == to) return;
            lit[shard] = asked[shard] = to;
            told = false;
        }

        /// <summary>The same for the shard that lies this way from the middle of the mind, a direction of the world.</summary>
        public void Light(Vector3 way, Color tier, float much)
        {
            Vector3 d = mind.InverseTransformDirection(way).normalized;
            int best = -1;
            float most = -2;
            Vector3[] middles = HeadShapes.Middles;
            for (int i = 0; i < HeadShapes.Shards; i++)
            {
                float dot = Vector3.Dot(d, middles[i].normalized);
                if (dot <= most) continue;
                most = dot;
                best = i;
            }

            Light(best, tier, much);
        }

        /// <summary>What stays lights a round of the mind, warm, and gold in its middle beyond what pay brings: radii in units of the mind's ellipsoid.</summary>
        public void Keep(float radius, float gold, float much)
        {
            keptRadius = radius;
            keptGold = gold;
            keptMuch = much;
        }

        /// <summary>The eyes go there and the head follows, for so many seconds (a place in the world).</summary>
        public void Glance(Vector3 world, float seconds = 2)
        {
            glanceAt = world;
            glanceFor = seconds;
        }

        /// <summary>Once a frame while it is seen: its life, the shards, and what has changed goes to the renderers.</summary>
        public void Tick()
        {
            if (Shape == null) return;
            float dt = GraphTime.Delta;
            if (Lives)
            {
                nextLook -= dt;
                if (nextLook <= 0)
                {
                    float a = Mathf.Repeat((float)FlowClock.Seconds * 0.371f + seed * 7.1f, 1), b = Mathf.Repeat((float)FlowClock.Seconds * 0.713f + seed * 3.3f, 1);
                    nextLook = 3.5f + 5 * a;
                    want = new Vector2((2 * b - 1) * Across, (2 * a - 1) * Up);
                }
            }
            else want = Vector2.zero;

            Vector2 goal = want;
            if (glanceFor > 0)
            {
                glanceFor -= dt;
                Vector3 to = Root.InverseTransformPoint(glanceAt) - Shape.MindAt;
                goal = new Vector2(Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -2 * Across, 2 * Across),
                    Mathf.Clamp(Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -2 * Up, 2 * Up));
            }

            // the eyes first, the head after them
            eyes = Vector2.MoveTowards(eyes, goal, dt * 40);
            turned = Vector2.SmoothDamp(turned, goal, ref rate, 0.7f, 40, Mathf.Max(dt, 1e-4f));
            // about its own up and across: up is minus about x
            turns.localRotation = Quaternion.Euler(-turned.y, turned.x, 0);

            if (glows)
            {
                glows = false;
                for (int i = 0; i < HeadShapes.Shards; i++)
                {
                    Vector4 w = asked[i], now = lit[i];
                    if (w.w <= 0 && now.w <= 0) continue;
                    // a facet changes its tone over a third of a second or slower
                    float to = Mathf.MoveTowards(now.w, w.w, dt / 0.35f);
                    lit[i] = new Vector4(w.x, w.y, w.z, to);
                    asked[i].w = Mathf.Max(0, w.w - dt / 0.9f);
                    glows = true;
                    told = false;
                }
            }

            Vector2 ahead = (eyes - turned) * (0.0031f / Across);
            Vector4 look = new Vector4(Alpha, Bright, MindBright, Awake),
                kept = new Vector4(keptRadius, keptGold, keptMuch, Run),
                tier = new Vector4(Tier.r, Tier.g, Tier.b, seed),
                gaze = new Vector4(Mathf.Clamp(ahead.x, -0.004f, 0.004f), Mathf.Clamp(ahead.y, -0.002f, 0.002f), Life, 1 - Fine);
            if (told && look == toldLook && kept == toldKept && tier == toldTier && gaze == toldGaze && Id == toldId) return;
            told = true;
            toldLook = look;
            toldKept = kept;
            toldTier = tier;
            toldGaze = gaze;
            toldId = Id;
            block.SetVector(LookId, look);
            block.SetVector(KeptId, kept);
            block.SetVector(TierId, tier);
            block.SetVector(GazeId, gaze);
            block.SetFloat(IdId, Id);
            block.SetVectorArray(ShardsId, lit);
            skin.SetPropertyBlock(block);
            stone.SetPropertyBlock(block);
        }
    }
}
