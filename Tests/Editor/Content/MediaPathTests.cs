using System;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class MediaPathTests
    {
        [Test]
        public void Validate_Relative_Ok()
        {
            Assert.IsTrue(MediaPath.IsValid("SoundWords/Thai/Female/Mix/No Not.mp3"));
            Assert.DoesNotThrow(() => MediaPath.Validate("Images/a_b.png"));
        }

        [Test]
        public void Validate_Empty_Fails()
        {
            Assert.IsFalse(MediaPath.IsValid(null));
            Assert.IsFalse(MediaPath.IsValid(string.Empty));
            Assert.IsFalse(MediaPath.IsValid("   "));
            Assert.Throws<ArgumentException>(() => MediaPath.Validate(string.Empty));
        }

        [Test]
        public void Validate_Absolute_Fails()
        {
            Assert.IsFalse(MediaPath.IsValid("/etc/passwd"));
            Assert.Throws<ArgumentException>(() => MediaPath.Validate("/SoundWords/a.mp3"));
        }

        [Test]
        public void Validate_Scheme_Fails()
        {
            Assert.IsFalse(MediaPath.IsValid("https://evil.example/a.mp3"));
            Assert.IsFalse(MediaPath.IsValid("file:///a.mp3"));
            Assert.IsFalse(MediaPath.IsValid("data:audio/mpeg;base64,AA=="));
            Assert.Throws<ArgumentException>(() => MediaPath.Validate("http://example.com/x.mp3"));
        }

        [Test]
        public void Validate_DotDot_Fails()
        {
            Assert.IsFalse(MediaPath.IsValid("../production/manifest.json"));
            Assert.IsFalse(MediaPath.IsValid("SoundWords/../secret.mp3"));
            Assert.Throws<ArgumentException>(() => MediaPath.Validate("../manifest.json"));
        }

        [Test]
        public void Validate_Backslash_Fails()
        {
            Assert.IsFalse(MediaPath.IsValid("SoundWords\\Thai\\a.mp3"));
            Assert.Throws<ArgumentException>(() => MediaPath.Validate("a\\b.mp3"));
        }

        [Test]
        public void Escape_EachSegmentKeepsSlashes()
        {
            var escaped = MediaPath.Escape("SoundWords/Thai/Female/Mix/No Not.mp3");
            Assert.AreEqual("SoundWords/Thai/Female/Mix/No%20Not.mp3", escaped);
        }
    }
}
