using NUnit.Framework;
using UnityEngine;
using Why.Frontier;

namespace Why.Tests
{
    /// <summary>The roads ahead of somebody are counted right: every one of the lives is in one lane at every year of the roads, and whoever
    /// leaves a lane arrives in one.</summary>
    public sealed class PersonLanesTests
    {
        PersonNet net;
        LifeRates rates;

        [OneTimeSetUp]
        public void Load()
        {
            string Text(string path) => Resources.Load<TextAsset>(path).text;
            net = PersonNet.Load(Text(PersonNet.Path), Text(PersonNet.WordsPath));
            rates = LifeRates.Load(Text(LifeRates.Path));
        }

        [TestCase("hospital-nurse")]
        [TestCase("giant-founder")]
        public void EveryYearAddsUpAndWhatLeavesALaneArrives(string work)
        {
            string[] ids = new string[net.Outputs.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = net.Outputs[i].id;
            PersonSelf self = new PersonSelf(net, net.Find(work), null, false);
            PersonLives lives = new PersonLives(rates);
            lives.Run(PersonFieldLayer.Ask(net, self), ids);

            const int lanes = PersonLives.Lanes;
            for (int k = 0; k < PersonLives.Knots; k++)
            {
                int all = 0;
                for (int a = 0; a < lanes; a++) all += lives.Count[k * lanes + a];
                Assert.That(all, Is.EqualTo(PersonLives.Lives), $"knot {k}");
                if (k == PersonLives.Knots - 1) continue;
                for (int a = 0; a < lanes; a++)
                {
                    int leaves = 0, comes = 0;
                    for (int b = 0; b < lanes; b++)
                    {
                        leaves += lives.Flow[(k * lanes + a) * lanes + b];
                        comes += lives.Flow[(k * lanes + b) * lanes + a];
                    }

                    Assert.That(leaves, Is.EqualTo(lives.Count[k * lanes + a]), $"knot {k}, leaving lane {a}");
                    Assert.That(comes, Is.EqualTo(lives.Count[(k + 1) * lanes + a]), $"knot {k + 1}, arriving in lane {a}");
                }
            }
        }
    }
}
