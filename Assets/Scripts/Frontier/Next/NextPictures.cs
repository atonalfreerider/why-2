namespace Why.Frontier
{
    /// <summary>The pictures of "What next": the river of one forecast, or one of those that stand beside the rivers in the row.</summary>
    public enum NextPicture { River, Year, Stays, Clocks, Said, Months, Holds }

    /// <summary>
    /// A picture of "What next" that is no river. It stands on the river's stage (<see cref="NextStage"/>) while it is open
    /// (<see cref="NextState.Picture"/>); what the frame round it needs to know, the row, the heading, the year line and the first view, it
    /// says here.
    /// </summary>
    public interface INextView
    {
        /// <summary>There is something to show: only then it has a word in the row.</summary>
        bool Ready { get; }

        /// <summary>Its word in the row.</summary>
        string Word { get; }

        /// <summary>Where the camera stands when it opens.</summary>
        CameraPose Pose();

        /// <summary>The heading, and the grey words under it.</summary>
        string Sentence { get; }

        string Score { get; }

        /// <summary>The years the year line runs over, and whether a play of it goes one year at a time (1) or as it does for a river (0).</summary>
        (int first, int last) Years { get; }

        int Pace { get; }

        /// <summary>It has a line of time of its own: the year line stays away.</summary>
        bool OwnLine { get; }
    }

    /// <summary>Who shows which picture. Written by the layers in Upload, read each frame. Main thread.</summary>
    public static class NextPictures
    {
        static readonly INextView[] views = new INextView[7];

        /// <summary>In the order of the row: these stand before the rivers, those after them.</summary>
        public static readonly NextPicture[] Before = { NextPicture.Months, NextPicture.Holds, NextPicture.Year }, After = { NextPicture.Stays, NextPicture.Clocks, NextPicture.Said };

        public static void Stand(NextPicture which, INextView view) => views[(int)which] = view;

        public static INextView Of(NextPicture which) => views[(int)which];

        public static bool Ready(NextPicture which) => views[(int)which]?.Ready == true;

        /// <summary>The one that is open; null while the river is.</summary>
        public static INextView Now => views[(int)NextState.Picture];

        internal static void Clear() => System.Array.Clear(views, 0, views.Length);
    }
}
