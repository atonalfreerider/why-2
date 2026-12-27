using System.Collections.Generic;

namespace Why.Laws
{
    /// <summary>Reads the book of laws and the forecasts locked today and lays them on the desk (<see cref="LawDesk"/>). It shows nothing itself.</summary>
    [GraphScenes(GraphScene.Why)]
    public sealed class LawsLayer : GraphLayer
    {
        LawBook book;
        TodayBook today;

        /// <summary>Before all that show a law; the layers above 29 find the book already on the desk in Upload.</summary>
        public override int Order => 5;

        public override IEnumerable<string> RequiredTexts => new[] { LawBook.Path, TodayBook.Path };

        void Awake() => LawDesk.Clear();

        public override void Prepare(GraphContext ctx)
        {
            string text = ctx.Text(LawBook.Path);
            if (!string.IsNullOrEmpty(text)) book = LawBook.Load(text);
            today = TodayBook.Load(ctx.Text(TodayBook.Path));
        }

        public override void Upload(GraphContext ctx)
        {
            LawDesk.Book = book;
            LawDesk.Today = today;
        }

        void OnDestroy() => LawDesk.Clear();
    }
}
