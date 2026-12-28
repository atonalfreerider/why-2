namespace Why
{
    /// <summary>
    /// Tells a layer when its view has to be laid out again though nobody chose it anew, so that no <see cref="GraphLayer.OnFocus"/>
    /// comes: at the start, where the first view is simply there, when the screen has changed its shape, and when one has come to the
    /// present by the wheel: the view is still the one left behind, but its things do not stand between the lands or in the Tree.
    /// </summary>
    public struct ViewWatch
    {
        int version, shape;

        /// <summary>The window had been turned when this was last asked.</summary>
        bool reshaped;

        /// <summary>The view one came from by the wheel, while the present has the screen.</summary>
        ViewPreset left;

        /// <summary>The view to lay out again, or null; asked once a frame.</summary>
        public ViewPreset Again()
        {
            // a turned window: at the end of that frame every layer is told the view that was chosen (GraphRoot.Reframe), also while the
            // present stands in its place; so what stands there is said once more in the next frame
            bool turned = version != ScreenLayout.Version || reshaped && left != null; // both start at 0, and the first look at the screen makes it 1
            version = ScreenLayout.Version;
            reshaped = shape != ScreenLayout.OrientationVersion;
            shape = ScreenLayout.OrientationVersion;
            ViewPreset view = GraphRoot.Instance != null ? GraphRoot.Instance.CurrentPreset : null;
            bool came = left != null;
            // another view was chosen there: every layer has been told
            if (came && view != left)
            {
                left = null;
                return turned ? view : null;
            }

            bool here = view != null && view.Id != GraphRoot.Frontier && Frontier.FrontierRoot.Here;
            left = here ? view : null;
            return !turned && here == came ? null : here ? ViewPresets.Get(GraphRoot.Frontier) : view;
        }
    }
}
