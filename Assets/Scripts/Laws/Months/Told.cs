using System.Collections.Generic;
using UnityEngine;

namespace Why.Laws
{
    /// <summary>
    /// A picture under "What next" that lies flat before the viewer, has a row of words of its own and says things at its places: all that
    /// <see cref="MonthsBar"/> has to know to write them. "Six months" is one, "What holds" the other.
    /// </summary>
    internal interface ITold
    {
        /// <summary>The words of its row, which of them is lit, and what a press on one does.</summary>
        string[] Groups { get; }

        int Lit { get; }

        void Choose(int k);

        /// <summary>It has the stage; how much of it is there, and how much of the page that is shown; seconds since that began to come.</summary>
        bool Open { get; }

        float Appear { get; }
        float Shown { get; }
        float Clock { get; }

        /// <summary>The words, and a number that goes up when they are others or stand elsewhere.</summary>
        List<MonthsLayer.Say> Says { get; }

        int Version { get; }

        /// <summary>The words beside what the pointer is on, and the number that goes up with them.</summary>
        MonthsLayer.Say Tip { get; }

        int Tips { get; }

        /// <summary>What the pointer is on, how much light the others keep meanwhile, and what the pointer rests on by its name.</summary>
        int Hot { get; }

        float Others { get; }

        int Pointed { set; }

        /// <summary>A place of the picture, canvas units from the top left, in the world.</summary>
        Vector3 World(Vector2 at);
    }

    public sealed partial class MonthsLayer : ITold
    {
        string[] ITold.Groups => Groups;
        int ITold.Lit => Lit;
        void ITold.Choose(int k) => Choose(k);
        bool ITold.Open => Open;
        float ITold.Appear => Appear;
        float ITold.Shown => Shown;
        float ITold.Clock => Clock;
        List<Say> ITold.Says => Says;
        int ITold.Version => Version;
        Say ITold.Tip => Tip;
        int ITold.Tips => Tips;
        int ITold.Hot => Hot;
        float ITold.Others => Others;
        int ITold.Pointed { set => Pointed = value; }
        Vector3 ITold.World(Vector2 at) => World(at);
    }
}
