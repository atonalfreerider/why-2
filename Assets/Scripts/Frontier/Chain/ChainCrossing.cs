namespace Why.Frontier
{
    /// <summary>
    /// From America to the whole world, and back, the Tree is another tree, and a viewer who is not told takes the trades of the one
    /// for trades that have come back. So it is said before it happens: the name of the land stands white and half as large again
    /// while the Tree still stands as it was; then the Tree changes, and for a while a line under the name and the first line of the
    /// heading say what has happened. <see cref="ChainLayer"/> asks it each frame; <see cref="ChainTree.Land"/> and
    /// <see cref="ChainWords.Sentence"/> write what it says. Main thread.
    /// </summary>
    internal static class ChainCrossing
    {
        /// <summary>Seconds the name stands large before the Tree changes, the seconds in which it shrinks again, and how long the words stay after that.</summary>
        const float First = 0.8f, Shrinks = 0.3f, Stays = 5;

        static bool on, world;
        static float since;
        static int stage = -1;
        static bool small;
        static string name, usual, heading;

        internal static void Forget()
        {
            on = false;
            stage = -1;
            usual = heading = null;
        }

        static bool World(ChainNet net, int moment) => net.Moments[moment].land != "USA";

        /// <summary>One frame, with the year that is asked for. True: the Tree waits, its new name has to be read first.</summary>
        internal static bool Waits(ChainNet net, int want, float dt)
        {
            bool goes = World(net, want);
            if (want != net.Now && goes != World(net, net.Now))
            {
                if (on && world == goes) since += dt;
                else
                {
                    Forget();
                    on = true;
                    world = goes;
                    // with motion switched off it is a cut
                    since = Passage.Still ? First + Shrinks : 0;
                }

                return since < First;
            }

            if (!on) return false;
            since += dt;
            // one has turned back before the Tree had changed: there is nothing to say
            if (World(net, net.Now) != world || since > First + Stays) Forget();
            return false;
        }

        /// <summary>Something is being said of the land.</summary>
        internal static bool On => on;

        /// <summary>The name of the land while it is being said, with its line under it; null: nothing is, the name stands as ever.</summary>
        internal static string Name
        {
            get
            {
                if (!on) return null;
                // large, then down to its size in three steps, then with its line
                int at = since < First ? 0 : since < First + Shrinks ? 1 + (int)(3 * (since - First) / Shrinks) : 4;
                bool upright = ChainRoot.Upright;
                if (at == stage && upright == small) return name;
                (stage, small) = (at, upright);
                string land = world ? "The world" : upright ? "U.S." : "United States";
                if (at < 4)
                {
                    // large, on a wide screen it is set a little low, so that it stays clear of the words about the leaf beside it
                    string low = (upright ? 0 : 0.08f * (4 - at)).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
                    name = $"<voffset=-{low}em><color=#FFFFFF><size={150 - 12 * at}%>{land}</size></color></voffset>";
                }
                else name = $"<color=#FFFFFF>{land}</color>\n<size={(upright ? 54 : 43)}%><color=#C4C8D2>{(world ? "no longer America alone" : "America alone")}</color></size>";

                return name;
            }
        }

        /// <summary>The heading of the moment: its first line says what has changed, for as long as the line under the name stands.</summary>
        internal static string Heading(string said)
        {
            if (!on || since < First || said == null) return said;
            if (said != usual)
            {
                usual = said;
                int second = said.IndexOf('\n') + 1;
                // the longer one is set a little smaller, or it would take two lines of a wide screen
                heading = (world ? "<size=93%>Now the whole world, not America alone.</size>" : "America alone again.") + "\n" + said.Substring(second);
            }

            return heading;
        }
    }
}
