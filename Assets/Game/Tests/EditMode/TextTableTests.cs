using System;
using NUnit.Framework;
using TankDestroyer.Core;

namespace TankDestroyer.Tests
{
    public class TextTableTests
    {
        [Test]
        public void Returns_czech_text_with_arguments() =>
            Assert.AreEqual("Nepřítel vpravo, 300 metrů",
                TextTable.Parse("key;cs\ncontact;Nepřítel {0}, {1} metrů").Get("contact", "vpravo", 300));

        [Test]
        public void Missing_key_is_visible_not_fatal() =>
            Assert.AreEqual("#nope", TextTable.Parse("key;cs").Get("nope"));

        [Test]
        public void Accepts_bom_crlf_and_blank_lines() =>
            Assert.AreEqual("A", TextTable.Parse("\uFEFFkey;cs\r\n\r\na;A\r\n").Get("a"));

        [Test]
        public void Duplicate_key_throws_with_key_name() =>
            StringAssert.Contains("'a'",
                Assert.Throws<FormatException>(() => TextTable.Parse("key;cs\na;1\na;2")).Message);

        [Test]
        public void Text_may_contain_semicolons() =>
            Assert.AreEqual("x; y", TextTable.Parse("key;cs\na;x; y").Get("a"));
    }
}
