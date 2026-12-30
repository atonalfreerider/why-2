namespace Why.CauseGraph
{
    /// <summary>The four players as heads: a person, an organisation, a swarm, a state. (Order S42.)</summary>
    public sealed class CgHeads : ICgPart
    {
        public void Build(CgLayer graph) { }
        public void Tick(CgLayer graph, CameraRig rig, float seconds, bool on) { }
        public void Drop() { }
    }
}
