using DharohAR.Core;
using NUnit.Framework;

namespace DharohAR.Tests
{
    public class DeepLinkTests
    {
        const string Scheme = "dharohar";
        const string Host = "api.example.test";

        static DeepLink Parse(string url)
        {
            Assert.IsTrue(DeepLink.TryParse(url, Scheme, Host, out var link), url);
            return link;
        }

        static void Reject(string url) => Assert.IsFalse(DeepLink.TryParse(url, Scheme, Host, out _), url);

        [Test]
        public void CustomScheme_WithToken()
        {
            var l = Parse("dharohar://site/temple1?t=test");
            Assert.AreEqual("temple1", l.SiteId);
            Assert.AreEqual("test", l.Token);
            Assert.IsFalse(l.FromAppLink);
        }

        [Test]
        public void CustomScheme_WithoutToken_AndUppercase()
        {
            var l = Parse("DHAROHAR://site/Temple1");
            Assert.AreEqual("temple1", l.SiteId);
            Assert.IsNull(l.Token);
        }

        [Test]
        public void AppLink_WithEncodedToken()
        {
            var l = Parse("https://api.example.test/s/temple1?x=1&t=ab%2Bc%3D");
            Assert.AreEqual("temple1", l.SiteId);
            Assert.AreEqual("ab+c=", l.Token);
            Assert.IsTrue(l.FromAppLink);
        }

        [TestCase("")]
        [TestCase("not a url")]
        [TestCase("dharohar://other/temple1")]
        [TestCase("dharohar://site/")]
        [TestCase("dharohar://site/a/b")]
        [TestCase("dharohar://site/bad%20id")]
        [TestCase("dharohar://site/..%2F..")]
        [TestCase("http://api.example.test/s/temple1")]
        [TestCase("https://evil.test/s/temple1")]
        [TestCase("https://api.example.test/x/temple1")]
        [TestCase("https://api.example.test/s/")]
        public void Rejects(string url) => Reject(url);

        [Test]
        public void EmptyOrHugeToken_IsDropped()
        {
            Assert.IsNull(Parse("dharohar://site/temple1?t=").Token);
            Assert.IsNull(Parse("dharohar://site/temple1?t=" + new string('a', DeepLink.MaxTokenLength + 1)).Token);
        }
    }
}
