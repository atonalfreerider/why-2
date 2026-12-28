using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// At rest the tree obeys the laws already, and now and then a cut stone says so, for a law is one, as in the roots under the Big
    /// Bang: it sails in, hangs point down for a while at a thing in which a law can be seen at work, its facets in the colours of what
    /// that thing works on, and sails on; some time later the next one, for the next law and somewhere else. Pointing at it says the
    /// law, a click plays it; on a phone a touch says it and a second one plays it.
    /// </summary>
    public sealed class ChainLawLight : GraphLayer
    {
        public override int Order => 91;

        /// <summary>Seconds it takes to come and to go, for which it hangs there, and until the next one comes; and before the first.</summary>
        const float Sails = 2.2f, Hangs = 7, Until = 16, First = 2.5f;

        const float SpokenFor = 6;

        /// <summary>How far a thing counts as far from another, in units of the chain; how much worse each further thing of a law shows it; how much dark one needs round it.</summary>
        const float Far = 1.6f, Later = 0.10f, Dark = 0.10f;

        /// <summary>How many facets it has, above its girdle and below, as Why/ChLawLight counts them.</summary>
        const int Facets = 12;

        static readonly int WaitId = Shader.PropertyToID("_ClWait"), WayId = Shader.PropertyToID("_ClWaitWay"), OfId = Shader.PropertyToID("_ClWaitOf");

        /// <summary>The law that a finger was told of, where that stands on the screen, and how much of it is there.</summary>
        internal static (string says, Vector2 at, float shown) Told { get; private set; }

        /// <summary>The laws that are seen in some thing; for each of them its things, the best first, and where it hangs at them (w: how much dark there is).</summary>
        readonly List<int> places = new List<int>();

        int[][] things;
        Vector4[][] stands;
        Task<Vector4[][]> looks;

        /// <summary>Where the last three hung.</summary>
        readonly Vector3[] last = new Vector3[3];

        MeshRenderer body;
        LabelSystem labels;

        internal static MeshRenderer Body { get; private set; }

        Vector3 at, stand;
        Vector4 works;
        float since = -First, light, told, lean, side = 1, held;
        int now, laid = -1, hung;
        bool found, chosen, over, tell;

        public override void Prepare(GraphContext ctx)
        {
        }

        public override void Upload(GraphContext ctx)
        {
            Told = default;
            labels = ctx.Labels;
            if (!ChainRoot.Ready || ChainField.Now == null || ChainState.Net == null) return;
            List<int[]> seen = new List<int[]>();
            for (int i = 0; i < ChainField.Now.Laws.Count; i++)
            {
                List<int> of = new List<int>();
                foreach (ChainField.Seen s in ChainField.Now.Laws[i].seen)
                {
                    ChainNet.Node n = ChainState.Net.Of(s.id);
                    if (n != null) of.Add(n.Index);
                }

                if (of.Count == 0) continue;
                places.Add(i);
                seen.Add(of.ToArray());
            }

            if (places.Count == 0) return;
            things = seen.ToArray();
            body = AddMesh("Stone", Shape(), new Material(Shader.Find("Why/ChLawLight")) { name = "Law stone" });
            body.transform.SetParent(ChainRoot.Transform, false);
            body.enabled = false;
            Body = body;
            for (int i = 0; i < places.Count; i++)
            {
                int k = i;
                Pick pick = new Pick { Kind = "law", Name = ChainField.Now.Laws[places[k]].says, Data = places[k], Stand = () => ChainRoot.ToWorld(at), Reach = () => 0 };
                FrontierPicks.Add(this, pick, ScreenLayout.IsPortrait ? 30 : 22, 0, float.PositiveInfinity, () => k == now && light > 0.5f, Mode.Why);
            }

            FrontierShots.Setting("lawlight", v =>
            {
                int k = places.FindIndex(p => ChainField.Now.Laws[p].id == v);
                if (k < 0) Debug.LogError($"[Why] frontier shots: no stone hangs for the law '{v}'");
                // so that a picture can be taken of it, it stays for a while
                else (now, since, chosen, tell, hung, held) = (k, Sails, false, true, 0, 60);
            });
        }

        /// <summary>The breath of light, a square with its corners; then the facets, each a triangle with the numbers of its corners.</summary>
        static Mesh Shape()
        {
            Vector3[] at = new Vector3[4 + 3 * Facets];
            int[] index = new int[6 + 3 * Facets];
            for (int c = 0; c < 4; c++) at[c] = new Vector3(0, c < 2 ? -1 : 1, c % 2 == 0 ? -1 : 1);
            (index[0], index[1], index[2], index[3], index[4], index[5]) = (0, 1, 2, 2, 1, 3);
            for (int k = 0; k < 3 * Facets; k++)
            {
                at[4 + k] = new Vector3(1 + k / 3, k % 3, 0);
                index[6 + k] = 4 + k;
            }

            Mesh mesh = new Mesh { name = "Law stone" };
            mesh.SetVertices(at);
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>Looks for the places anew as soon as the tree has been laid anew; the stone is gone until they are found, and never jumps.</summary>
        void Lay()
        {
            if (looks == null && laid != ChainRoot.Version)
            {
                (laid, found) = (ChainRoot.Version, false);
                looks = Task.Run(new LawSight(things).Stands);
            }

            if (looks == null || !looks.IsCompleted || light > 0) return;
            if (looks.IsFaulted) Debug.LogException(looks.Exception);
            else if (laid == ChainRoot.Version) (stands, found, chosen) = (looks.Result, true, false);
            looks = null;
        }

        /// <summary>Where the next one hangs: at the thing of its law that lies farthest from the last three places, if there is enough dark round it.</summary>
        void Choose()
        {
            chosen = true;
            int best = 0;
            float most = float.NegativeInfinity;
            for (int k = 0; k < stands[now].Length; k++)
            {
                Vector4 p = stands[now][k];
                float far = Far;
                for (int j = 0; j < Mathf.Min(hung, last.Length); j++) far = Mathf.Min(far, ((Vector2)p - (Vector2)last[j]).magnitude);
                far -= Later * k + 9 * Mathf.Max(0, Dark - p.w) + (Named(p) ? 100 : 0);
                if (far > most) (best, most) = (k, far);
            }

            stand = stands[now][best];
            last[hung++ % last.Length] = stand;
            ChainNet.Node node = ChainState.Net.Nodes[things[now][best]];
            works = new Vector4(node.works[0], node.works[1], node.works[2], 0);
            // it comes from the side of the screen that is nearer, and goes there
            Vector3 on = GraphRoot.Instance.Rig.Cam.WorldToViewportPoint(ChainRoot.ToWorld(stand));
            side = on.x < 0.5f ? -1 : 1;
        }

        /// <summary>Whether a name would stand on the stone, or under it, if it hung there.</summary>
        bool Named(Vector3 place)
        {
            Vector2 on = GraphRoot.Instance.Rig.Cam.WorldToScreenPoint(ChainRoot.ToWorld(place));
            // as large as Why/ChLawLight draws it, the point below further than the top above
            float r = (ScreenLayout.IsPortrait ? 29 : 17) * Mathf.Max(1, Mathf.Min(Screen.width, Screen.height) / 1080f);
            return labels.Meets(new Rect(on.x - 1.3f * r, on.y - 1.7f * r, 2.6f * r, 3 * r));
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (body == null) return;
            Waits(rig);
        }

        void Waits(CameraRig rig)
        {
            float dt = GraphTime.Delta;
            if (FrontierState.Picked is Pick p && p.Kind == "law")
            {
                // it is no thing one could stay with: it says its law, or plays it
                FrontierState.Picked = null;
                if (!ScreenLayout.IsPortrait || told > 0) ChainLaws.Open((int)p.Data);
                else told = SpokenFor;
            }

            bool rests = ChainScene.Resting && ChainRoot.Shown > 0.97f && ChainState.Settled01 >= 1 && !ChainGuide.Running && !ChainRing.Near && !FrontierState.Placing && ChainShift.Why == Pushing.None;
            if (rests) Lay();
            rests &= found && laid == ChainRoot.Version;
            over = FrontierPicks.Hovered != null && FrontierPicks.Hovered.Kind == "law" || told > 0;
            told = rests ? Mathf.MoveTowards(told, 0, dt) : 0;
            held = Mathf.MoveTowards(held, 0, dt);
            float stays = Sails + Hangs, gone = stays + Sails;
            if (rests)
            {
                // it waits for whoever points at it
                if (!(over || held > 0) || since < Sails || since > stays) since += dt;
                if (since > gone + Until) (now, since, chosen) = ((now + 1) % places.Count, 0, false);
                if (since >= 0 && !chosen) Choose();
            }

            // a name was there first, or comes to stand there: the stone gives way, and the next law has its turn
            bool crossed = chosen && held <= 0 && Named(stand);
            if (rests && crossed && light <= 0) (now, since, chosen) = ((now + 1) % places.Count, 0, false);

            // it comes out of the dark, and goes into it
            float want = !rests || crossed || since < 0 || since > gone ? 0 : since < Sails ? Mathf.SmoothStep(0, 1, since / (0.6f * Sails)) : since > stays ? 1 - Mathf.SmoothStep(0, 1, (since - stays) / (0.9f * Sails)) : 1;
            light = Mathf.MoveTowards(light, want, 4 * dt);
            if (body.enabled != light > 0) body.enabled = light > 0;
            if (light <= 0)
            {
                Told = default;
                // whoever did something else first looks at the tree again
                if (!rests && held <= 0) (since, chosen) = (Mathf.Min(since < Sails ? -First : since, -First), false);
                return;
            }

            // it slows down as it comes, and is lifted away as it goes
            float comes = Mathf.Pow(1 - Mathf.Clamp01(since / Sails), 2.2f), goes = Mathf.Pow(Mathf.Clamp01((since - stays) / Sails), 2.2f), t = GraphTime.Now, still = over ? 0 : 1;
            lean = Mathf.Lerp(lean, still * 0.105f * Mathf.Sin(1.2566f * t) + 0.35f * side * (goes - comes), 1 - Mathf.Exp(-5 * dt));
            Vector3 sway = still * 0.02f * new Vector3(Mathf.Sin(1.2566f * t), 0.6f * Mathf.Sin(1.9f * t + 1), 0);
            at = stand + sway + comes * new Vector3(1.5f * side, 0.35f, 0) + goes * new Vector3(1.3f * side, 0.9f, 0);
            if (tell && light >= 1 && !rig.Flying)
            {
                // so that a list of shots can point at it
                tell = false;
                Vector2 on = rig.Cam.WorldToViewportPoint(ChainRoot.ToWorld(at));
                Debug.Log($"[Why] frontier shots: the light of '{ChainField.Now.Laws[places[now]].id}' waits at {on.x:0.000},{1 - on.y:0.000}");
            }

            Shader.SetGlobalVector(WaitId, new Vector4(at.x, at.y, at.z, light * ChainRoot.Shown));
            Shader.SetGlobalVector(WayId, new Vector4(lean, over ? 1 : 0, 0, now + 0.3f * hung));
            Shader.SetGlobalVector(OfId, works);
            // while the pointer stays on it, its name stands there already
            if (told > 0 && FrontierPicks.Hovered?.Kind != "law")
            {
                Vector3 screen = rig.Cam.WorldToScreenPoint(ChainRoot.ToWorld(at));
                Told = (ChainField.Now.Laws[places[now]].says, screen, Mathf.Clamp01(2 * told) * Mathf.Clamp01(4 * (SpokenFor - told)));
            }
            else Told = default;
        }
    }
}
