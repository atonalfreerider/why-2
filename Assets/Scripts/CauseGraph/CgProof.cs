using System.Collections.Generic;
using UnityEngine;
using Why.Frontier;

namespace Why.CauseGraph
{
    /// <summary>
    /// What the app's own round of all views (<see cref="SmokeTest"/>) sees of the graph of causes: eight states of it over "Everything"
    /// (<see cref="ViewVariants"/>), and after every picture of the round the check "graph": inside, every body that should show stands in the picture
    /// and no name on another; outside, the clock has back all that the graph took from it.
    /// </summary>
    [GraphScenes(GraphScene.Why)]
    public sealed class CgProof : GraphModule
    {
        /// <summary>The name of a state, its stop, the groups that are open (by id), the moment of the players by name, what is chosen and whether it is taken away.</summary>
        static readonly (string name, float stop, string open, int when, string chosen, bool without)[] states =
        {
            ("graph-stair", CgState.Both, "", 0, null, false),
            ("graph", CgState.Graph, "", 0, null, false),
            ("graph-people", CgState.Graph, "person", 0, null, false),
            ("graph-firms-and-states", CgState.Graph, "firm,state", 0, null, false),
            ("graph-swarms-and-streams", CgState.Graph, "swarm,streams", 0, null, false),
            ("graph-by-name-2029", CgState.Graph, "names", 2, null, false),
            ("graph-entropy", CgState.Graph, "", 0, "entropy", false),
            ("graph-without-entropy", CgState.Graph, "", 0, "entropy", true)
        };

        /// <summary>At first sight the graph names no more than this.</summary>
        const int Most = 14;

        /// <summary>A body may reach over the edge of the picture by this share of its own radius.</summary>
        const float Over = 0.15f;

        static readonly int BackId = Shader.PropertyToID("_WhyBack");

        public override int Order => 900;

        public override void OnLoaded(GraphRoot root)
        {
            ViewVariants.Register("overview", () => states.Length, Show, k => k >= 0 && k < states.Length ? states[k].name : k.ToString());
            SmokeChecks.Register("graph", Check);
        }

        /// <summary>One of the states, at once and without a flight; -1: the plain clock again.</summary>
        static void Show(int k)
        {
            CgLayer layer = CgLayer.Current;
            if (layer == null) return;
            CgState.ShutAll();
            CgState.At(0);
            if (k >= 0 && k < states.Length)
            {
                (string _, float stop, string open, int when, string chosen, bool without) = states[k];
                foreach (string id in open.Split(',')) CgState.Ask(layer.Book.GroupOf(id), true);
                CgState.At(when);
                if (chosen != null) CgState.Choose(chosen);
                CgState.TakeAway(without);
                CgState.Snap(stop);
            }
            else CgState.Snap(CgState.Clock);

            layer.Arrive();
        }

        // ------------------------------------------------------------------ after every picture

        static readonly List<(LabelSpec spec, Rect letters, float em)> shown = new List<(LabelSpec, Rect, float)>();

        static IEnumerable<string> Check(ViewPreset view)
        {
            CgLayer layer = CgLayer.Current;
            GraphRoot root = GraphRoot.Instance;
            if (layer == null || root == null) return new[] { "there is no graph of causes" };
            var wrong = new List<string>();
            if (!CgState.On) Given(layer, root, wrong);
            else if (CgState.Blend == CgState.Want) Stands(layer, root, wrong);
            return wrong;
        }

        /// <summary>The graph is away: nothing of it draws, and the clock's light, its turning and its names are its own again.</summary>
        static void Given(CgLayer layer, GraphRoot root, List<string> wrong)
        {
            if (layer.Draw.Stones.enabled || layer.Draw.Links.enabled || layer.Draw.Branches.enabled) wrong.Add("it is away and still draws");
            float back = Shader.GetGlobalFloat(BackId);
            if (Mathf.Abs(back - FrontierRoot.Back) > 0.002f) wrong.Add($"it is away and the clock still stands back {back:0.00}, not {FrontierRoot.Back:0.00}");
            if (root.Rig.Turns != null && FrontierRoot.Back <= 0) wrong.Add("it is away and a drag still turns the picture as it turned the graph");
            if (LabelSystem.Silenced?.Method.DeclaringType?.FullName?.Contains("CauseGraph") == true) wrong.Add("it is away and the clock's names are still silent");
        }

        /// <summary>The graph stands: who should show does, in the picture, and no name lies on another.</summary>
        static void Stands(CgLayer layer, GraphRoot root, List<string> wrong)
        {
            var map = new ScreenMap(root.Rig.Cam);
            Rect picture = root.Rig.Cam.pixelRect;
            bool near = CgState.Blend > 0.75f && !System.Array.TrueForAll(CgState.Asked, a => !a) && !(CgState.Chosen >= 0 && layer.Book.nodes[CgState.Chosen].IsLaw);
            int missing = 0, outside = 0;
            string who = null, where = null;
            foreach (CgNode n in layer.Book.nodes)
            {
                // at the stair laws and players show; in the graph the wants and fears too; and of an open group everything, near enough to read it
                bool stair = CgState.Blend < 0.75f, own = n.Group >= 0 && CgState.Asked[n.Group];
                if (!(own || n.IsLaw || n.Kind == CgKind.Player || !stair && n.Group < 0)) continue;
                float r = CgPlaces.Radius[n.Index];
                if (r <= 0.0005f)
                {
                    missing++;
                    who ??= n.id;
                    continue;
                }

                Vector3 p = map.Point(CgPlaces.At[n.Index]);
                float px = r * root.Rig.PixelsPerUnit(CgPlaces.At[n.Index]) * (1 - Over);
                if (near && !own) continue;
                if (p.z > 0 && p.x - px >= picture.xMin && p.x + px <= picture.xMax && p.y - px >= picture.yMin && p.y + px <= picture.yMax) continue;
                outside++;
                where ??= $"{n.id} at {p.x:0}, {p.y:0} of {picture.width:0} by {picture.height:0}";
            }

            if (missing > 0) wrong.Add($"{missing} bodies that should show have no size, the first {who}");
            if (outside > 0) wrong.Add($"{outside} bodies stand outside the picture, the first {where}");

            shown.Clear();
            root.Labels.Shown(shown);
            var names = new List<(string words, Rect box)>();
            foreach ((LabelSpec spec, Rect letters, float _) in shown)
                if (spec.Owner is ICgPart && !string.IsNullOrEmpty(spec.Text) && spec.Color.a > 0) names.Add((spec.Text.Replace('\n', ' '), letters));
            Debug.Log($"[Why] graph: {names.Count} names: {string.Join(" | ", names.ConvertAll(n => n.words))}");
            bool plain = CgState.Blend >= 1 && CgState.Chosen < 0 && System.Array.TrueForAll(CgState.Asked, a => !a);
            if (names.Count == 0) wrong.Add("no name stands");
            if (plain && names.Count > Most) wrong.Add($"{names.Count} names stand at first sight, more than {Most}");
            for (int i = 0; i < names.Count; i++)
                for (int j = i + 1; j < names.Count; j++)
                    if (names[i].box.Overlaps(names[j].box)) wrong.Add($"'{names[i].words}' lies on '{names[j].words}'");
        }
    }
}
