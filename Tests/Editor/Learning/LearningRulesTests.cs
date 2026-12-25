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

        [Test]
        public void CheckSentence_DifferentTokenBoundariesSameText_IsCorrect()
        {
            var expected = new List<SentenceCheckWord>
            {
                new SentenceCheckWord { Key = "k1", LearnWord = "ไม่" },
                new SentenceCheckWord { Key = "k2", LearnWord = "ใส่" },
                new SentenceCheckWord { Key = "k3", LearnWord = "น้ำตาล" }
            };
            var placed = new List<SentenceCheckWord>
            {
                new SentenceCheckWord { Key = "k12", LearnWord = "ไม่ใส่" },
                new SentenceCheckWord { Key = "k3", LearnWord = "น้ำตาล" }
            };

            var result = LearningRules.CheckSentence(expected, placed);

            Assert.IsTrue(result.IsCorrect);
        }

        [Test]
        public void UpdateMark_DemonstrationWrong_DecrementsAndResetsSequence()
        {
            var result = LearningRules.UpdateMark(LearningQuestionKind.Demonstration, 5, 3, false, false);

            Assert.AreEqual(2, result.Mark);
            Assert.AreEqual(0, result.SuccessSequence);
        }

        [Test]
        public void UpdateMark_OutOfRangeInput_ClampsBothBounds()
        {
            var high = LearningRules.UpdateMark(LearningQuestionKind.MatchWords, 15, 12, false, true);
            Assert.AreEqual(10, high.Mark);
            Assert.AreEqual(10, high.SuccessSequence);

            var low = LearningRules.UpdateMark(LearningQuestionKind.MatchWords, -2, -5, false, true);
            Assert.AreEqual(0, low.Mark);
            Assert.AreEqual(0, low.SuccessSequence);
        }
    }
}
