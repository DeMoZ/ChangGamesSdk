using System.Linq;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class LocalizationTableTests
    {
        [Test]
        public void QuotedField_WithCommaQuotesAndLineBreak()
        {
            var csv = "Key,English,Russian\r\nGreeting,Hello,\"Привет, \"\"мир\"\"\nвторая строка\"\r\nOther,Bye,Пока\r\n";
            var table = LocalizationTable.Parse(csv);

            Assert.IsTrue(table.TryGet("Greeting", "Russian", out var text));
            Assert.AreEqual("Привет, \"мир\"\nвторая строка", text);
            Assert.IsTrue(table.TryGet("Other", "Russian", out text));
            Assert.AreEqual("Пока", text);
        }

        [Test]
        public void MissingColumnOrEmptyCell_FallsBackToEnglish()
        {
            var table = LocalizationTable.Parse("Key,English,Russian,German\nA,Hello,,\nB,Bye,Пока,\n");

            Assert.IsTrue(table.TryGet("A", "Russian", out var text));
            Assert.AreEqual("Hello", text);
            Assert.IsTrue(table.TryGet("A", "Thai", out text));
            Assert.AreEqual("Hello", text);
            Assert.IsTrue(table.TryGet("B", "German", out text));
            Assert.AreEqual("Bye", text);
        }

        [Test]
        public void MissingKey_ReportsFalse()
        {
            var table = LocalizationTable.Parse("Key,English\nA,Hello\n");

            Assert.IsFalse(table.TryGet("Nope", "English", out var text));
            Assert.IsNull(text);
            Assert.IsFalse(table.TryGet(null, "English", out text));
            Assert.IsNull(text);
            CollectionAssert.AreEqual(new[] { "A" }, table.Keys.ToArray());
        }

        [Test]
        public void EmptyEnglishAndLanguage_ReportsFalse()
        {
            var table = LocalizationTable.Parse("Key,English,Russian\nA,,\n");

            Assert.IsFalse(table.TryGet("A", "Russian", out var text));
            Assert.IsNull(text);
        }

        [Test]
        public void BomAndEmptyInput_AreHandled()
        {
            var table = LocalizationTable.Parse("\uFEFFKey,English\nA,Hello");
            Assert.IsTrue(table.TryGet("A", "English", out var text));
            Assert.AreEqual("Hello", text);
            Assert.IsFalse(LocalizationTable.Parse("").TryGet("A", "English", out _));
            Assert.IsFalse(LocalizationTable.Parse(null).TryGet("A", "English", out _));
        }
    }
}
