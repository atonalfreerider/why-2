using System.Collections.Generic;
using System.Threading.Tasks;

namespace Why.Frontier
{
    /// <summary>
    /// Reads those files of the present that need nothing of the land while the land is still being laid out: the book of forecasts and
    /// the facts of power. Draws nothing.
    /// </summary>
    public sealed class FrontierReading : GraphLayer
    {
        public override int Order => 42;

        public override string[] Needs => Nothing;

        public override IEnumerable<string> RequiredTexts => new[] { NextBook.Path, PowerFacts.Path };

        public override void Prepare(GraphContext ctx) => Parallel.Invoke(
            () => PowerFacts.Of(ctx),
            () =>
            {
                if (ctx.Text(NextBook.Path) is { Length: > 0 } text) ctx.Share(NextBook.ReadKey, NextBook.Read(text));
            });

        public override void Upload(GraphContext ctx) { }
    }
}
