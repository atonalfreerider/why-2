using NUnit.Framework;
using Why.Frontier;

namespace Why.Tests
{
    /// <summary>
    /// What a stop leaves is said in five words and no number (<see cref="ChainWords.StopLeft"/>), and behind "more" stands how often the
    /// rule told whether something falls on real stops, from the file that Tools/frontier/predict/stops writes.
    /// </summary>
    public sealed class StopWordsTests
    {
        [TestCase(1f, "a little short")]
        [TestCase(0.85f, "a little short")]
        [TestCase(0.84f, "most left")]
        [TestCase(0.60f, "most left")]
        [TestCase(0.59f, "about half left")]
        [TestCase(0.40f, "about half left")]
        [TestCase(0.39f, "little left")]
        [TestCase(0.15f, "little left")]
        [TestCase(0.14f, "hardly any left")]
        [TestCase(0f, "hardly any left")]
        public void TheWordOfAPartOfAWhole(float left, string word) => Assert.AreEqual(word, ChainWords.StopLeft(ChainWords.StopStep(left)));

        [TestCase(1, false, "most income left")]
        [TestCase(2, false, "half its income left")]
        [TestCase(2, true, "half their income left")]
        [TestCase(4, true, "hardly any income left")]
        public void WhereMoneyFailsToComeItIsSaidOfTheIncome(int step, bool many, string words) => Assert.AreEqual(words, ChainWords.StopIncome(step, many));

        [Test]
        public void TheLineUnderTheGroundSpeaksOfWhatIsDrawn() => Assert.AreEqual("Of the work drawn here, little is still done.", ChainWords.StillDone(3, false));

        [Test]
        public void HowTheRuleDidComesFromTheFile() => StringAssert.StartsWith("Tried on 21 real stops: whether, right in 18.", ChainWords.StopsTried());
    }
}
