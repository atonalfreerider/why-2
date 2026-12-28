using NUnit.Framework;

namespace Why.Tests
{
    /// <summary>A head that stands for a person is blue; a forebear's face turns from green to blue as its brain grows.</summary>
    public sealed class HeadTests
    {
        [Test]
        public void AForebearTurnsBlueWithTheSizeOfItsBrain()
        {
            Assert.AreEqual(1, Head.LifeOf(0.3f), 1e-4f, "a small brain: the face is living matter");
            Assert.AreEqual(0, Head.LifeOf(1.35f), 1e-4f, "from 1.35 litres on it is all blue");
            Assert.AreEqual(0, Head.LifeOf(1.47f), 1e-4f, "our own species is all blue");
            float last = 1;
            foreach (float litres in new[] { 0.46f, 0.61f, 0.95f, 1.28f })
            {
                float life = Head.LifeOf(litres);
                Assert.Less(life, last, "more brain, less green: " + litres);
                last = life;
            }
        }
    }
}
