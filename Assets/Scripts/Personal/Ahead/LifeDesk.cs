using System;

namespace Why.Personal
{
    /// <summary>The pictures of "Your life", in the order of their words at the bottom. Before is the drawing of November 2026.</summary>
    public enum LifePicture { Ways, Narrow, Came, Before }

    /// <summary>
    /// A picture of one's own life. It stands round the one head in the middle (<see cref="LifeStage"/>); what the frame needs to know, the
    /// heading, the line of time and the camera, it says here. Its layer builds it in Upload and stands it on the desk.
    /// </summary>
    public interface ILifeView
    {
        /// <summary>There is something to show. Without it the frame says that nothing is worked out yet.</summary>
        bool Ready { get; }

        string Heading { get; }

        /// <summary>One sentence that says how to read it, and a smaller one or an empty one.</summary>
        string Sentence { get; }

        string Small { get; }

        /// <summary>The words along its line of time, from left to right; null where it has none.</summary>
        string[] Dates { get; }

        /// <summary>Where on the line it stands now, 0 to the last date; between two dates while it moves.</summary>
        float At { get; }

        /// <summary>The date it was sent to, or where it stands when it was sent to none: from there a key goes one on.</summary>
        float Aim { get; }

        /// <summary>Somebody took the line of time to a date, or let it go again.</summary>
        void Hold(float at);

        void Let();

        /// <summary>Where the camera stands when it opens, for a screen this many times as wide as high.</summary>
        CameraPose Pose(float aspect);

        /// <summary>It is opened, or closed: after Close it draws nothing and works on nothing.</summary>
        void Open();

        void Close();
    }

    /// <summary>
    /// One's own life as the app has it open: which picture, whose data, the head in the middle. The pictures know this and nothing of each
    /// other. Main thread.
    /// </summary>
    public static class LifeDesk
    {
        /// <summary>
        /// The world of these pictures: the middle of the mind is its zero, the face looks along +x (to the right for a camera that looks
        /// along +z), a head is this high from chin to crown, and the ground on which roots and rings stand lies at this height.
        /// </summary>
        public const float HeadHigh = 10, Ground = -11;

        static readonly ILifeView[] views = new ILifeView[4];

        /// <summary>The coming years; null while there is an own profile and nothing was worked out for it.</summary>
        public static AheadBook Ahead { get; internal set; }

        /// <summary>The chapters behind it.</summary>
        public static PersonalProfile Past { get; internal set; }

        /// <summary>An own book of the years ahead was there and could not be read.</summary>
        public static bool AheadUnreadable { get; internal set; }

        /// <summary>The earlier drawing was given another life since; the three pictures still show the one they started with.</summary>
        public static bool Other { get; internal set; }

        /// <summary>The one head all pictures stand round: its brow, its mind and its neck are places in the world.</summary>
        public static Head Head { get; internal set; }

        public static LifePicture Picture { get; private set; }

        /// <summary>Raised after another picture was opened.</summary>
        public static event Action<LifePicture> Changed;

        public static void Stand(LifePicture which, ILifeView view) => views[(int)which] = view;

        /// <summary>Null for the earlier drawing, and where a picture is not built.</summary>
        public static ILifeView Of(LifePicture which) => views[(int)which];

        public static ILifeView Now => views[(int)Picture];

        /// <summary>Opens a picture: the app goes to its view (<see cref="GraphRoot.Focus(string, float)"/>), as with its key.</summary>
        public static void Open(LifePicture which, float seconds = 2.2f)
        {
            if (GraphRoot.Instance != null) GraphRoot.Instance.Focus(PersonalPresets.IdOf(which), seconds);
        }

        /// <summary>The stage says which picture the app has gone to.</summary>
        internal static void Set(LifePicture which, bool first)
        {
            if (which == Picture && !first) return;
            if (!first) Now?.Close();
            Picture = which;
            Now?.Open();
            Changed?.Invoke(which);
        }

        internal static void Clear()
        {
            Array.Clear(views, 0, views.Length);
            Head = null;
            // nobody's life stays in memory after its scene was left
            Past = null;
            Ahead = null;
            AheadUnreadable = Other = false;
            Picture = LifePicture.Ways;
            Changed = null;
        }
    }
}
