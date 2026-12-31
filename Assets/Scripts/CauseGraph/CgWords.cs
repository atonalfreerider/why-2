using System;
using System.Globalization;
using UnityEngine;
using Why.Frontier;

namespace Why.CauseGraph
{
    /// <summary>
    /// The words by which a list of pictures and the tests move the graph (Tools/look/lists): graph=0..1 where the switch stands, at once; gfly=0..1 the same with its
    /// flight; gopen=person,firm,... (or none) the groups; gnode=ID (or none) what is chosen; ghot=ID what the pointer is on; gwithout=0|1; gwhen=0|1|2;
    /// gturn=YAW,PITCH how far it was turned; glist=0|1 the list of proposals put away or brought; gcard=0|1 whether the card shows; gpushes=1 what it pushes; gscroll=0..1 how far down the card. (Order S44.)
    /// </summary>
    public sealed class CgWords : ICgPart
    {
        CgLayer graph;

        public void Build(CgLayer of)
        {
            graph = of;
            FrontierShots.Setting("graph", v => { if (Number("graph", v, out float s)) Put(s); });
            FrontierShots.Setting("gfly", v => { if (Number("gfly", v, out float s)) CgState.Go(s); });
            FrontierShots.Setting("gopen", Open);
            FrontierShots.Setting("gnode", v => { if (Body("gnode", v, out int i)) CgState.Choose(i); });
            FrontierShots.Setting("gfocus", Focus);
            FrontierShots.Setting("ghot", v => { if (Body("ghot", v, out int i)) graph.Hold(i); });
            FrontierShots.Setting("gwithout", v => CgState.TakeAway(v == "1"));
            FrontierShots.Setting("gwhen", v => { if (Number("gwhen", v, out float w)) CgState.At(Mathf.RoundToInt(w)); });
            FrontierShots.Setting("gturn", Turn);
            FrontierShots.Setting("glist", v => CgState.ShowList(v == "1"));
            FrontierShots.Setting("gcard", v => CgScreen.Current?.HideCard(v == "0"));
            FrontierShots.Setting("gpushes", v => CgScreen.Current?.ShowPushes(v == "1"));
            FrontierShots.Setting("gscroll", v => { if (Number("gscroll", v, out float s)) CgScreen.Current?.ScrollCard(s); });
        }

        static bool Number(string word, string v, out float n)
        {
            if (float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out n)) return true;
            Debug.LogError($"[Why] {word}={v}: that is no number");
            return false;
        }

        bool Body(string word, string v, out int i)
        {
            i = -1;
            if (v == "none") return true;
            CgNode n = graph.Book.Of(v);
            if (n == null) Debug.LogError($"[Why] {word}={v}: the graph has no such body");
            i = n?.Index ?? -1;
            return n != null;
        }

        void Open(string v)
        {
            for (int g = 0; g < graph.Book.groups.Length; g++) CgState.Ask(g, false);
            if (v == "none") return;
            foreach (string id in v.Split(','))
            {
                int g = graph.Book.GroupOf(id);
                if (g < 0) Debug.LogError($"[Why] gopen={v}: there is no group '{id}'");
                else CgState.Ask(g, true);
            }
        }

        /// <summary>There at once, camera and all.</summary>
        public void Put(float s)
        {
            CgState.Snap(Mathf.Clamp01(s));
            graph.Arrive();
        }

        void Focus(string v)
        {
            string[] p = v.Split(',');
            if (p[0] == "none" || p[0] == "0")
            {
                graph.FocusClose(-1, 1f, 0f);
                return;
            }

            if (!Body("gfocus", p[0], out int idx)) return;
            float scale = p.Length > 1 && Number("gfocus", p[1], out float s) ? s : 0.34f;
            float yaw = p.Length > 2 && Number("gfocus", p[2], out float y) ? y : 14f;
            graph.FocusClose(idx, scale, yaw);
        }

        void Turn(string v)
        {
            string[] two = v.Split(',');
            if (two.Length != 2 || !Number("gturn", two[0], out float yaw) || !Number("gturn", two[1], out float pitch)) return;
            CameraPose p = graph.Root.Rig.Goal;
            (p.Yaw, p.Pitch) = (yaw, pitch);
            graph.Root.Rig.SetPose(p);
        }

        public void Tick(CgLayer of, CameraRig rig, float seconds, bool on) { }

        public void Drop() { }
    }
}
