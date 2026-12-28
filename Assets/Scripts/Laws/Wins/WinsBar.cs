namespace Why.Laws
{
    /// <summary>The words of "What holds" (<see cref="WinsLayer"/>), written in the manner of "Six months".</summary>
    public sealed class WinsBar : MonthsBar
    {
        internal override ITold Told => WinsLayer.Now;
        internal override string Called => "What holds";
    }
}
