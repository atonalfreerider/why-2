using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Why.Humans.Smv;

namespace Why.Tests
{
    /// <summary>
    /// The simulated people of the United States (<see cref="SmvSimulation"/>) are the same whatever day the app is started: what is said about them, in numbers and in
    /// words, must not change because a child has been born since yesterday.
    /// </summary>
    public sealed class SimulatedPeopleTests
    {
        const double PeoplePerLine = 100_000;
        const int Seed = 1950;

        static SmvSimulation On(double day)
        {
            string Text(string path)
            {
                TextAsset text = Resources.Load<TextAsset>(path);
                Assert.IsNotNull(text, path);
                return text.text;
            }

            SmvData data = SmvData.Parse(Text(SmvData.MenPath), Text(SmvData.WomenPath), Text(SmvData.MarriagePath), Text(SmvData.DivorcePath), Text(SmvData.SingleParentPath),
                Text(SmvData.PartnersPath), (int)Math.Floor(day - 0.5));
            Assert.IsTrue(data.IsValid);
            SmvSimulation sim = new SmvSimulation(data, (double _, out float center, out float half) =>
            {
                center = 0.45f;
                half = 0.2f;
            }, PeoplePerLine, day, Seed);
            sim.Run();
            Assert.That(sim.People.Count, Is.GreaterThan(1000));
            return sim;
        }

        [Test]
        public void WhoLivesAndWhoMarriedWhomIsTheSameOnEveryDay()
        {
            SmvSimulation before = null;
            foreach (double day in new[] { 2026.55, 2026.60, 2026.9863, 2026.9890, 2027.0, 2027.30, 2027.49 })
            {
                SmvSimulation now = On(day);
                if (before != null)
                {
                    Assert.That(now.People.Count, Is.GreaterThanOrEqualTo(before.People.Count));
                    for (int i = 0; i < before.People.Count; i++)
                    {
                        SmvPerson a = before.People[i], b = now.People[i];
                        Assert.That((b.Birth, b.Male, b.Enter, b.Death), Is.EqualTo((a.Birth, a.Male, a.Enter, a.Death)), $"person {i} on {day}");
                        Assert.That((b.Base, b.Wealth, b.PartnerQuantile), Is.EqualTo((a.Base, a.Wealth, a.PartnerQuantile)), $"person {i} on {day}");
                    }

                    Assert.That(now.People.Skip(before.People.Count).All(p => p.Birth >= before.NowYear), "only children born since have joined");
                    Assert.That(now.MarriageLog.Count, Is.GreaterThanOrEqualTo(before.MarriageLog.Count));
                    for (int i = 0; i < before.MarriageLog.Count; i++)
                    {
                        SmvMarriage a = before.MarriageLog[i], b = now.MarriageLog[i];
                        Assert.That((b.Wife, b.Husband, b.Start), Is.EqualTo((a.Wife, a.Husband, a.Start)), $"marriage {i} on {day}");
                        if (!double.IsPositiveInfinity(a.End)) Assert.That((b.End, b.Divorced), Is.EqualTo((a.End, a.Divorced)), $"how marriage {i} ended, on {day}");
                    }
                }

                before = now;
            }
        }

        [Test]
        public void ChildrenAreBornAsTheYearGoesOn()
        {
            // about 3.6 million a year: from the middle of 2026 to its end some eighteen lines
            int Since(double day) => On(day).People.Count(p => p.Birth >= 2026.5 && !p.Immigrant);
            Assert.That(Since(2026.51), Is.LessThan(4));
            Assert.That(Since(2026.99), Is.InRange(13, 23));
            Assert.That(Since(2027.49), Is.InRange(30, 42));
        }
    }
}
