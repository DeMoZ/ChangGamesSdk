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
            var needIncrement = questionKind == LearningQuestionKind.Demonstration
                || (questionKind != LearningQuestionKind.MatchWords && !hintUsed);
            int nextMark;
            int nextSequence;
            if (isCorrect)
            {
                nextMark = needIncrement ? mark + 1 : mark;
                nextSequence = successSequence + 1;
            }
            else
            {
                nextMark = mark - WrongMarkPenalty;
                nextSequence = 0;
            }

            return new MarkUpdateResult
            {
                Mark = Clamp(nextMark, MinMark, MaxMark),
                SuccessSequence = Clamp(nextSequence, 0, MaxSuccessSequence)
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
                if (!string.Equals(expected[i].LearnWord ?? string.Empty, placed[i].LearnWord ?? string.Empty, StringComparison.Ordinal))
                {
                    wrongKeys.Add(expected[i].Key);
                    wrongKeys.Add(placed[i].Key);
                }
            }

            return new SentenceCheckResult
            {
                IsCorrect = string.Equals(ConcatLearnWords(expected), ConcatLearnWords(placed), StringComparison.Ordinal),
                WrongWordKeys = wrongKeys
            };
        }

        private static string ConcatLearnWords(IReadOnlyList<SentenceCheckWord> words)
        {
            if (words == null || words.Count == 0)
            {
                return string.Empty;
            }

            var sb = new System.Text.StringBuilder();
            for (var i = 0; i < words.Count; i++)
            {
                if (!string.IsNullOrEmpty(words[i].LearnWord))
                {
                    sb.Append(words[i].LearnWord);
                }
            }

            return sb.ToString();
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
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
