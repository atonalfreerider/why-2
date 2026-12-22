using UnityEngine;
using UnityEngine.Rendering;

namespace Why
{
    /// <summary>The materials a view's bodies are drawn with: the facets of the body, then of the brain before it.</summary>
    public sealed class FigureMaterials
    {
        public readonly Material[] Skin;
        public readonly Material Brain;

        /// <param name="outline">With <paramref name="points"/>, how brightly they are drawn: more for a body drawn small, and for blue,
        /// which gives the eye less light than green.</param>
        public FigureMaterials(int queue, float outline = 1, float solid = 1, float points = 1)
        {
            float gain = 0.5f * (outline + points);
            Skin = new[] { Make(queue + 1, gain) };
            // a body drawn very solid (the small travellers on the map) has no facet near black, or it is lost in the dark
            Skin[0]?.SetVector("_Edge", new Vector4(1.4f, 0.08f, 0.35f, Mathf.Lerp(0.10f, 0.36f, Mathf.InverseLerp(5, 7, solid))));
            Brain = Make(queue + 3, gain);
            if (Brain != null) Brain.SetVector("_Edge", new Vector4(1.0f, 0.3f, 0.9f, 0.16f));   // a cut stone: its facets differ
        }

        static Material Make(int queue, float gain)
        {
            Material m = FacetMesh.Material(queue);
            if (m == null) return null;
            m.SetColor("_Color", new Color(gain, gain, gain, 1));
            m.SetVector("_At", new Vector4(0, 0, 0, -1));                         // they belong to no moment that hides or fades them
            m.SetVector("_Run", new Vector4(0.22f, 0.5f, 0, 0.45f));              // a light climbs from the feet to the head
            m.SetVector("_Edge", new Vector4(1.4f, 0.08f, 0.35f, 0.10f));
            return m;
        }

        public void SetAlpha(float alpha, float undim)
        {
            foreach (Material m in Skin) Set(m);
            Set(Brain);

            void Set(Material m)
            {
                if (m == null) return;
                GraphMaterials.SetAlpha(m, alpha);
                Undimming.Set(m, undim);
            }
        }
    }

    /// <summary>
    /// A <see cref="HomininBody"/> in the scene: exactly side-on to the viewer and upright on the screen, so that a camera that looks
    /// down on the lines still shows every body in its own proportions and true height.
    /// </summary>
    public sealed class HomininFigure
    {
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        readonly HomininBody body;
        readonly float scale;
        MaterialPropertyBlock block;
        Transform root, brain;
        Transform[] bones;
        Renderer skin, thoughts;

        /// <param name="metresToWorld">World units a metre of body takes.</param>
        public HomininFigure(HomininBody body, float metresToWorld)
        {
            this.body = body;
            scale = metresToWorld;
        }

        public int VertexCount => body.VertexCount;

        /// <summary>Walking cycles a second at which a body of its leg length walks at ease.</summary>
        public float Pace => 0.42f * Mathf.Sqrt(0.87f / body.Hip);

        /// <summary>World units it moves on in one walking cycle.</summary>
        public float Stride => 1.18f * body.Hip * scale;

        /// <summary>Main thread: the figure's objects, hidden, with its brain in its head.</summary>
        public void Raise(string name, Transform parent, FigureMaterials materials)
        {
            Mesh mesh = body.ToMesh(name, out Mesh brainMesh);
            Raise(name, parent, materials, mesh, brainMesh);
        }

        /// <summary>The body's mesh without its brain: figures of one body share it.</summary>
        public Mesh Mesh(string name)
        {
            Mesh mesh = body.ToMesh(name, out Mesh brainMesh);
            Object.Destroy(brainMesh);
            return mesh;
        }

        /// <summary>The figure's objects round a given mesh; no brain shows when its mesh is null.</summary>
        public void Raise(string name, Transform parent, FigureMaterials materials, Mesh mesh, Mesh brainMesh)
        {
            var go = new GameObject(name);
            root = go.transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * scale;
            bones = new Transform[HomininBody.BoneCount];
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i] = new GameObject("b" + i).transform;
                bones[i].SetParent(root, false);
            }

            var skinned = go.AddComponent<SkinnedMeshRenderer>();
            skinned.sharedMesh = mesh;
            skinned.bones = bones;
            skinned.rootBone = root;
            skinned.localBounds = mesh.bounds;
            skinned.sharedMaterials = materials.Skin;
            skinned.quality = SkinQuality.Bone2;
            skin = Plain(skinned);
            if (brainMesh == null) return;

            var held = new GameObject("brain");
            brain = held.transform;
            brain.SetParent(root, false);
            held.AddComponent<MeshFilter>().sharedMesh = brainMesh;
            var r = held.AddComponent<MeshRenderer>();
            r.sharedMaterial = materials.Brain;
            thoughts = Plain(r);
        }

        static Renderer Plain(Renderer r)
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
            get => skin.enabled;
            set
            {
                if (skin.enabled == value) return;
                skin.enabled = value;
                if (thoughts != null) thoughts.enabled = value;
            }
        }

        /// <summary>This figure's own opacity, in place of its materials'.</summary>
        public void Fade(float alpha)
        {
            block ??= new MaterialPropertyBlock();
            block.SetFloat(AlphaId, alpha);
            skin.SetPropertyBlock(block);
        }

        /// <summary>Stands it on a place in one moment of its walk (cycles). Returns the world point over its head.</summary>
        public Vector3 Stand(Vector3 at, float cycle, Vector3 eye, Vector3 up, float grow = 1)
        {
            Quaternion facing = Quaternion.LookRotation(at - eye, up);
            root.SetPositionAndRotation(at, facing);
            root.localScale = Vector3.one * (scale * grow);
            body.Pose(cycle, bones);
            if (brain != null)
            {
                // the brain hangs just in front of the skull, on the line from the eye through its true place
                Transform head = bones[HomininBody.HeadBone];
                Vector3 middle = head.TransformPoint(body.BrainAt), toEye = (eye - middle).normalized;
                brain.SetPositionAndRotation(middle + toEye * ((body.SkullHalf + 0.03f) * scale * grow), Quaternion.LookRotation(-toEye, head.up));
            }

            return at + facing * new Vector3(0, body.Height * scale * grow, 0);
        }
    }
}
