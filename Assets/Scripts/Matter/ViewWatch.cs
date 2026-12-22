namespace Why
{
    /// <summary>
    /// Tells a layer when its view has to be laid out again though nobody chose it anew, so that no <see cref="GraphLayer.OnFocus"/>
    /// comes: at the start, where the first view is simply there, and when the screen has changed its shape.
    /// </summary>
    public struct ViewWatch
    {
        int version;

        /// <summary>The view to lay out again, or null; asked once a frame.</summary>
        public ViewPreset Again()
        {
            if (version == ScreenLayout.Version) return null; // both start at 0, and the first look at the screen makes it 1
            version = ScreenLayout.Version;
            return GraphRoot.Instance != null ? GraphRoot.Instance.CurrentPreset : null;
        }
    }
}
