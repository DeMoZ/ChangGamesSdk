using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class LearningVectorTests
    {
        private static readonly string VectorsDir = Path.GetFullPath("Packages/com.kruchaang.games.sdk/Tests/Editor/LearningVectors");

        private static JObject ParseNoDate(string json)
        {
            using (var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
            {
                return JObject.Load(reader);
            }
        }

        private static IEnumerable<TestCaseData> LoadCases(string fileName)
        {
            var path = Path.Combine(VectorsDir, fileName);
            var root = ParseNoDate(File.ReadAllText(path));
            var cases = (JArray)root["cases"];
            foreach (var item in cases)
            {
                var name = (string)item["name"];
                yield return new TestCaseData(item["input"].ToString(), item["expected"].ToString()).SetName(name);
            }
        }

        public static IEnumerable<TestCaseData> MarkUpdateCases() => LoadCases("mark-update.json");
        public static IEnumerable<TestCaseData> LogAppendCases() => LoadCases("log-append.json");
        public static IEnumerable<TestCaseData> SentenceHiddenWordsCases() => LoadCases("sentence-hidden-words.json");
        public static IEnumerable<TestCaseData> SentenceCheckCases() => LoadCases("sentence-check.json");

        [TestCaseSource(nameof(MarkUpdateCases))]
        public void MarkUpdate(string inputJson, string expectedJson)
        {
            var input = JObject.Parse(inputJson);
            var expected = JsonConvert.DeserializeObject<MarkUpdateResult>(expectedJson);
            var kind = ParseQuestionKind((string)input["questionKind"]);

            var actual = LearningRules.UpdateMark(
                kind,
                (int)input["mark"],
                (int)input["successSequence"],
                (bool)input["hintUsed"],
                (bool)input["isCorrect"]);

            Assert.AreEqual(expected.Mark, actual.Mark);
            Assert.AreEqual(expected.SuccessSequence, actual.SuccessSequence);
        }

        [TestCaseSource(nameof(LogAppendCases))]
        public void LogAppend(string inputJson, string expectedJson)
        {
            var input = ParseNoDate(inputJson);
            var answers = input["answers"].ToObject<List<LogAnswer>>();
            var entry = input["entry"].ToObject<LogAnswer>();
            var expected = ParseNoDate(expectedJson)["answers"].ToObject<List<LogAnswer>>();

            var actual = LearningRules.AppendAnswer(answers, entry);

            Assert.AreEqual(expected.Count, actual.Count);
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.AreEqual(expected[i].UtcTime, actual[i].UtcTime, $"Index {i} utcTime");
                Assert.AreEqual(expected[i].IsCorrect, actual[i].IsCorrect, $"Index {i} isCorrect");
            }
        }

        [TestCaseSource(nameof(SentenceHiddenWordsCases))]
        public void SentenceHiddenWords(string inputJson, string expectedJson)
        {
            var input = JObject.Parse(inputJson);
            var displayIndices = input["displayIndices"].ToObject<List<int>>();
            var mark = (int)input["mark"];
            var expected = JObject.Parse(expectedJson)["hiddenIndices"].ToObject<List<int>>();

            var actual = LearningRules.GetHiddenWordIndices(displayIndices, mark);

            CollectionAssert.AreEqual(expected, actual);
        }

        [TestCaseSource(nameof(SentenceCheckCases))]
        public void SentenceCheck(string inputJson, string expectedJson)
        {
            var input = JObject.Parse(inputJson);
            var expectedWords = input["expected"].ToObject<List<SentenceCheckWord>>();
            var placedWords = input["placed"].ToObject<List<SentenceCheckWord>>();
            var expected = JsonConvert.DeserializeObject<SentenceCheckResult>(expectedJson);

            var actual = LearningRules.CheckSentence(expectedWords, placedWords);

            Assert.AreEqual(expected.IsCorrect, actual.IsCorrect);
            CollectionAssert.AreEqual(expected.WrongWordKeys, actual.WrongWordKeys);
        }

        [Test]
        public void PinnedVersion_IsVectorsV1_0_0()
        {
            var version = File.ReadAllText(Path.Combine(VectorsDir, "VERSION.txt")).Trim();
            Assert.AreEqual("vectors-v1.0.0", version);
        }

        [Test]
        public void EveryVectorFile_HasCases()
        {
            var files = new[] { "mark-update.json", "log-append.json", "sentence-hidden-words.json", "sentence-check.json" };
            foreach (var file in files)
            {
                var root = JObject.Parse(File.ReadAllText(Path.Combine(VectorsDir, file)));
                var cases = (JArray)root["cases"];
                Assert.IsNotNull(cases, file);
                Assert.Greater(cases.Count, 0, file);
            }
        }

        private static LearningQuestionKind ParseQuestionKind(string wire)
        {
            switch (wire)
            {
                case "demonstration":
                    return LearningQuestionKind.Demonstration;
                case "selectWord":
                    return LearningQuestionKind.SelectWord;
                case "matchWords":
                    return LearningQuestionKind.MatchWords;
                case "sentenceSelectWord":
                    return LearningQuestionKind.SentenceSelectWord;
                default:
                    throw new ArgumentException($"Unknown questionKind: {wire}");
            }
        }
    }
}
