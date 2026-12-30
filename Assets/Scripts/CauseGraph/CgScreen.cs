namespace Why.CauseGraph
{
    /// <summary>The frame: the switch between clock and graph, the groups, the years, the card. (Order S41.)</summary>
    public sealed class CgScreen : ICgPart
    {
        public void Build(CgLayer graph) { }
        public void Tick(CgLayer graph, CameraRig rig, float seconds, bool on) { }
        public void Drop() { }
    }
}
