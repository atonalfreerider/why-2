using NUnit.Framework;
using Why.Frontier;

namespace Why.Tests
{
    /// <summary>
    /// What a stop leaves is said in five words and no number (<see cref="ChainWords.StopWord"/>), and behind "more" stands how often the
    /// rule told whether something falls on real stops, from the file that Tools/frontier/predict/stops writes.
    /// </summary>
    public sealed class StopWordsTests
    {
        [TestCase(1f, "nearly all")]
        [TestCase(0.85f, "nearly all")]
        [TestCase(0.84f, "most")]
        [TestCase(0.60f, "most")]
        [TestCase(0.59f, "about half")]
        [TestCase(0.40f, "about half")]
        [TestCase(0.39f, "little")]
        [TestCase(0.15f, "little")]
        [TestCase(0.14f, "hardly any")]
        [TestCase(0f, "hardly any")]
        public void TheWordOfAPartOfAWhole(float left, string word) => Assert.AreEqual(word, ChainWords.StopWord(left));

        [Test]
        public void HowTheRuleDidComesFromTheFile() => StringAssert.StartsWith("Tried on 21 real stops: whether, right in 18.", ChainWords.StopsTried());
    }
}
