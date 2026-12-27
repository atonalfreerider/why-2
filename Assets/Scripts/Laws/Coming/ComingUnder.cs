using Why.Frontier;

namespace Why.Laws
{
    /// <summary>
    /// The line under what the Tree says of a firm or a land some years ahead. There the Tree speaks of others like it; this is the forecast of
    /// the thing itself, locked today, at the dates it has one.
    /// </summary>
    internal static class ComingUnder
    {
        /// <summary>"" where nothing was locked for this thing and these years.</summary>
        public static string Line(ChainNet.Node node, string name, int years)
        {
            TodayBook book = LawDesk.Today;
            if (book == null || node == null) return "";
            string says = null;
            if (node.kind == "company")
            {
                TodayBook.Firm f = book.FirmOf(node.id == "google" ? "alphabet" : node.id == "eli-lilly" ? "lilly" : node.id);
                if (f == null) return "";
                if (years == 1 && f.sales.Length > 0) says = f.sales[0].text;
                else if (years == 3 && f.sales.Length > 1) says = f.sales[1].text;
                else if (years == 5 && f.ten.Length > 1) says = f.ten[1].text;
            }
            else if (node.kind == "land" && years == 5) says = book.StateOf(node.id)?.growth.text;

            return says == null ? "" : $"\n<size=64%><color=#C9D2E2>{name} itself, locked forecast. {says}</color></size>";
        }
    }
}
