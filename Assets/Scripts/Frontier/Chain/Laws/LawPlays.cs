namespace Why.Frontier
{
    static class LawPlays
    {
        public static LawPlay Of(string id)
        {
            switch (id)
            {
                case "survive": return new SurvivePlay();
                case "compete": return new CompetePlay();
                case "erode": return new ErodePlay();
                case "big": return new BigPlay();
                case "learn": return new LearnPlay();
                case "replace": return new ReplacePlay();
                case "ground": return new GroundPlay();
                case "return": return new ReturnPlay();
                case "run": return new RunPlay();
                default: return null;
            }
        }

        /// <summary>How many cases a law shows, one after the other.</summary>
        public static int Rounds(string id) => id == "replace" ? 3 : 1;
    }
}
