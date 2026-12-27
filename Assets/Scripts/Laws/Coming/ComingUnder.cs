using Why.Frontier;

namespace Why.Laws
{
    /// <summary>
    /// The line under what the Tree says of a firm or a land some years ahead. There the Tree speaks of others like it; this is the forecast of
    /// the thing itself, locked today, at the dates it has one, with what was counted, in few words: the Tree's path stands under it and has to
    /// stay. A firm's sales are first said as they stand: the Tree shows them at another measure (a yearly pace, or an older year).
    /// </summary>
    internal static class ComingUnder
    {
        /// <summary>What was locked for a firm of the Tree, which calls two of them otherwise; null where nothing was.</summary>
        public static TodayBook.Firm Firm(string id) => LawDesk.Today?.FirmOf(id == "google" ? "alphabet" : id == "eli-lilly" ? "lilly" : id);

        /// <summary>"" where nothing was locked for this thing and these years.</summary>
        public static string Line(ChainNet.Node node, string name, int years)
        {
            TodayBook book = LawDesk.Today;
            if (book == null || node == null) return "";
            string says = null, of = name + " itself, locked forecast.";
            if (node.kind == "company")
            {
                TodayBook.Firm f = Firm(node.id);
                if (f == null) return "";
                int i = years == 1 ? 0 : years == 3 ? 1 : -1;
                if (i >= 0 && f.sales.Length > i)
                {
                    // the forecast's name for it is the shorter one
                    of = f.name + "\u2019s sales, locked forecast.";
                    says = f.sales[i].brief;
                }
                else if (years == 5 && f.ten.Length > 1) says = f.ten[1].brief;
            }
            else if (node.kind == "land" && years == 5 && book.StateOf(node.id) is TodayBook.State s)
            {
                of = name + "\u2019s growth to 2031, locked:";
                says = s.growth.brief;
            }

            return says == null ? "" : $"\n<size=64%><color=#C9D2E2>{of} {says}</color></size>";
        }
    }
}
