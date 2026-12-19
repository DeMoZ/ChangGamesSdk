using System.Collections.Generic;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class LearningRulesTests
    {
        [Test]
        public void WrongAnswer_MarkClampsAtZero()
        {
            var result = LearningRules.UpdateMark(LearningQuestionKind.SelectWord, 1, 4, false, false);

            Assert.AreEqual(0, result.Mark);
            Assert.AreEqual(0, result.SuccessSequence);
        }

        [Test]
        public void LogAppend_OverLimit_DropsOldest()
        {
            var answers = new List<LogAnswer>();
            for (var i = 1; i <= LearningRules.LogLimit; i++)
            {
                answers.Add(new LogAnswer { UtcTime = $"2026-01-01T00:00:{i:D2}.000Z", IsCorrect = true });
            }

            var updated = LearningRules.AppendAnswer(answers, new LogAnswer { UtcTime = "2026-01-01T00:00:11.000Z", IsCorrect = false });

            Assert.AreEqual(LearningRules.LogLimit, updated.Count);
            Assert.AreEqual("2026-01-01T00:00:02.000Z", updated[0].UtcTime);
            Assert.AreEqual("2026-01-01T00:00:11.000Z", updated[LearningRules.LogLimit - 1].UtcTime);
            Assert.IsFalse(updated[LearningRules.LogLimit - 1].IsCorrect);
        }
    }
}
