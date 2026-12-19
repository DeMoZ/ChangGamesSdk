using System;
using System.Collections.Generic;
using System.Globalization;

namespace KruChaang.Games
{
    public static class LearningRules
    {
        public const int MinMark = 0;
        public const int MaxMark = 10;
        public const int WrongMarkPenalty = 3;
        public const int MaxSuccessSequence = 10;
        public const int LogLimit = 10;

        public static MarkUpdateResult UpdateMark(
            LearningQuestionKind questionKind,
            int mark,
            int successSequence,
            bool hintUsed,
            bool isCorrect)
        {
            if (questionKind == LearningQuestionKind.Demonstration)
            {
                return new MarkUpdateResult
                {
                    Mark = Math.Min(MaxMark, mark + 1),
                    SuccessSequence = Math.Min(MaxSuccessSequence, successSequence + 1)
                };
            }

            if (isCorrect)
            {
                var nextSequence = Math.Min(MaxSuccessSequence, successSequence + 1);
                var needIncrement = questionKind != LearningQuestionKind.MatchWords && !hintUsed;
                var nextMark = needIncrement ? Math.Min(MaxMark, mark + 1) : mark;
                return new MarkUpdateResult
                {
                    Mark = nextMark,
                    SuccessSequence = nextSequence
                };
            }

            return new MarkUpdateResult
            {
                Mark = Math.Max(MinMark, mark - WrongMarkPenalty),
                SuccessSequence = 0
            };
        }

        public static List<LogAnswer> AppendAnswer(IReadOnlyList<LogAnswer> answers, LogAnswer entry)
        {
            var result = new List<LogAnswer>();
            if (answers != null)
            {
                for (var i = 0; i < answers.Count; i++)
                {
                    result.Add(NormalizeAnswer(answers[i]));
                }
            }

            if (entry != null)
            {
                result.Add(NormalizeAnswer(entry));
            }

            if (result.Count > LogLimit)
            {
                result.RemoveRange(0, result.Count - LogLimit);
            }

            return result;
        }

        public static List<int> GetHiddenWordIndices(IReadOnlyList<int> displayIndices, int mark)
        {
            var hidden = new List<int>();
            if (displayIndices == null)
            {
                return hidden;
            }

            for (var i = 0; i < displayIndices.Count; i++)
            {
                if (displayIndices[i] <= mark)
                {
                    hidden.Add(i);
                }
            }

            return hidden;
        }

        public static SentenceCheckResult CheckSentence(
            IReadOnlyList<SentenceCheckWord> expected,
            IReadOnlyList<SentenceCheckWord> placed)
        {
            var wrongKeys = new List<string>();
            var expectedCount = expected?.Count ?? 0;
            var placedCount = placed?.Count ?? 0;
            var count = Math.Min(expectedCount, placedCount);

            for (var i = 0; i < count; i++)
            {
                if (!string.Equals(expected[i].LearnWord, placed[i].LearnWord, StringComparison.Ordinal))
                {
                    wrongKeys.Add(expected[i].Key);
                    wrongKeys.Add(placed[i].Key);
                }
            }

            return new SentenceCheckResult
            {
                IsCorrect = expectedCount == placedCount && wrongKeys.Count == 0,
                WrongWordKeys = wrongKeys
            };
        }

        public static string NormalizeUtcTime(string utcTime)
        {
            var dto = DateTimeOffset.Parse(utcTime, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToUniversalTime();
            var truncatedTicks = dto.Ticks - (dto.Ticks % TimeSpan.TicksPerMillisecond);
            var truncated = new DateTimeOffset(truncatedTicks, TimeSpan.Zero);
            return truncated.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
        }

        private static LogAnswer NormalizeAnswer(LogAnswer answer)
        {
            return new LogAnswer
            {
                UtcTime = NormalizeUtcTime(answer.UtcTime),
                IsCorrect = answer.IsCorrect
            };
        }
    }
}
