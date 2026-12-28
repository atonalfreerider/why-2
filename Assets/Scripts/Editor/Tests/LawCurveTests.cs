using NUnit.Framework;
using Why.Laws;

namespace Why.Tests
{
    /// <summary>The line of a law's picture, from which its miss is drawn (LawPlot).</summary>
    public class LawCurveTests
    {
        static LawCurve Curve(params float[][] points) => new LawCurve { line = new[] { new[] { 0f, 0.2f }, new[] { 0.5f, 0.4f }, new[] { 1f, 1f } }, points = points };

        [Test]
        public void TheLineIsReadBetweenItsPointsAndHeldBeyondThem()
        {
            LawCurve c = Curve();
            Assert.AreEqual(0.2f, c.At(0), 1e-5f);
            Assert.AreEqual(0.3f, c.At(0.25f), 1e-5f);
            Assert.AreEqual(0.7f, c.At(0.75f), 1e-5f);
            Assert.AreEqual(0.2f, c.At(-1), 1e-5f);
            Assert.AreEqual(1f, c.At(2), 1e-5f);
        }

        [Test]
        public void AMissIsToldOnlyWhereSomethingStandsOffTheLine()
        {
            Assert.IsFalse(Curve().Misses);
            Assert.IsFalse(Curve(new[] { 0.25f, 0.31f }).Misses);
            Assert.IsTrue(Curve(new[] { 0.25f, 0.31f }, new[] { 0.75f, 0.5f }).Misses);
        }

        [Test]
        public void NothingIsMissedWhereThereIsNoLine()
        {
            var late = new LawCurve { line = new[] { new[] { 0.6f, 0.5f }, new[] { 1f, 0.6f } }, points = new[] { new[] { 0.1f, 0.05f }, new[] { 0.6f, 0.5f } } };
            Assert.IsFalse(late.Reaches(0.1f));
            Assert.IsTrue(late.Reaches(0.59f));
            Assert.IsTrue(late.Reaches(1f));
            Assert.IsFalse(late.Misses);
        }
    }
}
