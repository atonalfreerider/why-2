using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The land under the focus once the camera is close: its rivers part into single coins round the eye
    /// (<see cref="MoneyCircuit.FromNear"/>). Two meshes take turns: as the camera moves on or comes closer a worker builds what is
    /// to be seen from the new place, and it fades in over the other. Where the camera rests the two rivers get their names.
    /// </summary>
    public sealed class FrontierMoneyNear
    {
        /// <summary>A mesh serves this far from where it was built, and between these zooms, as parts of the distance it was built for.</summary>
        const float Reach = 0.45f, Closer = 0.66f, Further = 1.5f;

        /// <summary>It also serves until the land has risen with the years by this part of the distance: while they pass, and once they stand still.</summary>
        const float Rising = 0.02f, Risen = 0.002f;

        const float FadeSeconds = 0.4f;

        readonly FrontierMoneyMesh build = new FrontierMoneyMesh();
        readonly Mesh[] meshes = new Mesh[2];
        readonly MeshRenderer[] renderers = new MeshRenderer[2];
        readonly Material[] materials = new Material[2];
        readonly MoneyCircuit[] shown = new MoneyCircuit[2];                 // whose money each mesh shows, and how high that land stood when it was built
        readonly float[] stood = new float[2];
        readonly MoneyEye eye = new MoneyEye(), looking = new MoneyEye();   // what the mesh was built for, and where names were looked for
        readonly MoneyRoom room = new MoneyRoom();
        readonly MoneyRest rest = new MoneyRest();
        readonly MoneySign[] signs = new MoneySign[2];
        readonly Action work, names;
        MoneyCircuit circuit;
        Task task;
        int front, tile = -1, asked = -1, version = -1;
        float turned = 1, there, alike, stands;
        bool fromOther;                 // whether the mesh that goes was another land's
        bool naming;                    // whether the task looks for names, not for a mesh

        /// <summary>Raised when the two rivers' names have changed.</summary>
        public int Version { get; private set; }

        /// <summary>The tile they are on.</summary>
        public int Tile => tile;

        /// <summary>Where they stand: toward desire, away from fear.</summary>
        public readonly MoneySign[] Signs = new MoneySign[2];

        /// <param name="add">Makes a renderer of a mesh and a material.</param>
        public FrontierMoneyNear(Func<string, Mesh, Material, MeshRenderer> add)
        {
            work = () => circuit.FromNear(build, eye);
            names = () => circuit.Name(looking, room, signs, alike);
            for (int i = 0; i < 2; i++)
            {
                meshes[i] = new Mesh { name = "MoneyClose" };
                meshes[i].MarkDynamic();
                materials[i] = FrontierMoneyLayer.RiverMaterial("FrontierMoneyClose", 3244);
                renderers[i] = add("MoneyClose", meshes[i], materials[i]);
                renderers[i].enabled = false;
            }
        }

        /// <summary>One frame: asks for a new mesh where the camera has gone, takes it when it is done, and fades. Returns how much of the land under the focus is there.</summary>
        /// <param name="at">What the camera looks at, and <paramref name="from"/> where it is, in the frontier's space.</param>
        public float Tick(MoneyCircuit of, int focusTile, float light, Vector3 at, Vector3 from)
        {
            rest.Tick(at, from);
            if (task != null && task.IsCompleted) Take();
            if (light <= 0)
            {
                if (tile >= 0 && task == null)
                {
                    tile = -1;
                    Rename();
                }

                there = 0;
                renderers[0].enabled = renderers[1].enabled = false;
                return 0;
            }

            turned = Mathf.Min(1, turned + GraphTime.Delta / FadeSeconds);
            if (tile >= 0) there = Mathf.Min(1, there + GraphTime.Delta / FadeSeconds);
            if (task == null && (tile < 0 || turned >= 1) && Moved(focusTile, at, from))
            {
                circuit = of;
                stands = of.Stands;
                asked = focusTile;
                build.Clear();
                task = Task.Run(work);
            }
            else if (task == null && tile == focusTile && rest.Asks)
            {
                alike = rest.Look();
                See(looking, tile, at, from);
                naming = true;
                task = Task.Run(names);
            }

            if (version != FrontierRoot.Version) Rise();
            for (int i = 0; i < 2; i++)
            {
                float a = tile < 0 ? 0 : light * there * (i == front ? turned : 1 - turned);
                if (renderers[i].enabled != a > 0) renderers[i].enabled = a > 0;
                if (a > 0) FrontierFlows.SetAlpha(materials[i], a);
            }

            return tile != focusTile ? 0 : fromOther ? Mathf.Min(there, turned) : there;
        }

        /// <summary>Takes what the worker has made: names, or a mesh, whose rivers may pass elsewhere than the last one's.</summary>
        void Take()
        {
            if (task.Exception != null) Debug.LogException(task.Exception);
            task = null;
            if (naming)
            {
                naming = false;
                if (signs[0].Same(Signs[0]) && signs[1].Same(Signs[1])) return;
                signs.CopyTo(Signs, 0);
                Version++;
                return;
            }

            front = 1 - front;
            turned = tile < 0 ? 1 : 0;
            fromOther = tile != asked;
            if (fromOther) Rename();
            tile = asked;
            build.Fill(meshes[front], circuit.Bounds);
            shown[front] = circuit;
            stood[front] = stands;
            Rise();
            rest.Forget();
        }

        /// <summary>What was built rises with its land as the years pass.</summary>
        void Rise()
        {
            version = FrontierRoot.Version;
            for (int i = 0; i < 2; i++)
                if (shown[i] != null) renderers[i].transform.localPosition = new Vector3(0, (shown[i].Stands - stood[i]) * FrontierLaw.StepHeight * FrontierRoot.Land.Lift, 0);
        }

        /// <summary>Another land: its rivers have no names yet.</summary>
        void Rename()
        {
            Array.Clear(signs, 0, signs.Length);
            Array.Clear(Signs, 0, Signs.Length);
            rest.Forget();
            Version++;
        }

        /// <summary>Whether the camera has left what the last mesh was built for, or looks into another company; notes where it is now.</summary>
        bool Moved(int focusTile, Vector3 at, Vector3 from)
        {
            See(looking, focusTile, at, from);
            if (tile == focusTile && looking.Into == eye.Into && eye.Off(looking.At) < Reach * eye.Distance && looking.Distance > Closer * eye.Distance && looking.Distance < Further * eye.Distance && eye.OffEye(looking.From) < eye.Distance
                && Mathf.Abs(shown[front].Stands - stood[front]) * eye.Step < (FrontierRoot.Year == FrontierRoot.WantYear ? Risen : Rising) * eye.Distance) return false;
            See(eye, focusTile, at, from);
            return true;
        }

        /// <summary>The camera's place as a tile has it: in its size of 2025, heights in steps.</summary>
        static void See(MoneyEye eye, int tile, Vector3 at, Vector3 from)
        {
            FrontierLand land = FrontierRoot.Land;
            float grow = land.Grow(tile);
            Vector2 centre = land.Centre(tile);
            eye.Step = FrontierLaw.StepHeight * land.Lift / grow;
            eye.Distance = Vector3.Distance(at, from) / grow;
            eye.At = new Vector3((at.x - centre.x) / grow, (at.z - centre.y) / grow, at.y / (grow * eye.Step));
            eye.From = new Vector3((from.x - centre.x) / grow, (from.z - centre.y) / grow, from.y / (grow * eye.Step));
            eye.Into = FrontierCompaniesLayer.Into;
        }
    }
}
