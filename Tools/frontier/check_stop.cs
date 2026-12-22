// Runs the app's own stop rule (ChainShock.cs) outside Unity, for check_stop.py: one line for each thing, its id and how much of
// everything all others make is missing in the worst month of the next three years, in hundredths.
using System;
using System.Globalization;
using System.IO;
using Why.Frontier;

public static class CheckStop
{
    public static void Main(string[] a)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string past = Path.Combine(a[0], "chain-past.json");
        ChainNet net = ChainNet.Load(File.ReadAllText(Path.Combine(a[0], "chain.json")), File.Exists(past) ? File.ReadAllText(past) : null, null);
        net.Turn(net.Moments.Count - 1);
        var shock = new ChainShock(net);
        double all = shock.All();
        foreach (ChainNet.Node n in net.Nodes)
        {
            if (!n.Here || n.kind == "state" || n.kind == "person" || n.kind == "class") continue;
            shock.Run(n.name, new[] { n });
            double worst = 0;
            for (float t = 0; t <= ChainShock.Months; t += t < 3 ? .5f : 1.5f) worst = Math.Max(worst, shock.LostAfter(t));
            Console.WriteLine($"{n.id} {100 * worst / all:0.000}");
        }
    }
}
