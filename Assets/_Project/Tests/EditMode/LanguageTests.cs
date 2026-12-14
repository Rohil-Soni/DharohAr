using DharohAR.Content;
using DharohAR.Core;
using DharohAR.UI;
using NUnit.Framework;

namespace DharohAR.Tests
{
    public class LanguageTests
    {
        [TearDown]
        public void TearDown() => AppState.Reset();

        [Test]
        public void MissingHindi_FallsBackToEnglish()
        {
            var text = new LocalizedText { ["en"] = "Gate" };
            Assert.AreEqual("Gate", text.Get("hi"));
        }

        [Test]
        public void EmptyHindi_FallsBackToEnglish()
        {
            var text = new LocalizedText { ["en"] = "Gate", ["hi"] = "" };
            Assert.AreEqual("Gate", text.Get("hi"));
        }

        [Test]
        public void Hindi_IsUsedWhenPresent()
        {
            var text = new LocalizedText { ["en"] = "Gate", ["hi"] = "द्वार" };
            Assert.AreEqual("द्वार", text.Get("hi"));
        }

        [Test]
        public void NoEnglish_FallsBackToAnyLanguage()
        {
            var text = new LocalizedText { ["hi"] = "द्वार" };
            Assert.AreEqual("द्वार", text.Get("en"));
            Assert.AreEqual(string.Empty, new LocalizedText().Get("hi"));
        }

        [Test]
        public void QuizOptions_FallBackToEnglish()
        {
            var options = new LocalizedList { ["en"] = new System.Collections.Generic.List<string> { "a", "b" } };
            CollectionAssert.AreEqual(new[] { "a", "b" }, options.Get("hi"));
        }

        [Test]
        public void UiStrings_FollowAppLanguage()
        {
            AppState.SetLanguage("hi");
            Assert.AreEqual("वापस", L.Get("common.back"));
            AppState.SetLanguage("en");
            Assert.AreEqual("Back", L.Get("common.back"));
            Assert.AreEqual("no.such.key", L.Get("no.such.key"));
        }

        [Test]
        public void BundledTemple1_HasHindiForEveryPoiTitleAndText()
        {
            var m = TestSupport.LoadBundledManifest();
            foreach (var poi in m.Pois)
            {
                Assert.IsTrue(poi.Title.Has("hi"), poi.Id);
                Assert.IsTrue(poi.Text.Has("hi"), poi.Id);
            }
        }

        [TestCase("कि", "िक")]
        [TestCase("हिंदी", "िहंदी")]
        [TestCase("स्थिति", "िस्थित")]
        [TestCase("no matra", "no matra")]
        [TestCase("<b>कि</b>", "<b>िक</b>")]
        public void Devanagari_IMatraMovesBeforeItsCluster(string input, string expected)
        {
            Assert.AreEqual(expected, DevanagariPreprocessor.Reorder(input));
        }

        [Test]
        public void DevanagariFont_CoversHindiGlyphs()
        {
            var font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(
                "Assets/_Project/Art/Fonts/NotoSansDevanagari SDF.asset");
            Assert.IsNotNull(font);
            Assert.IsTrue(font.HasCharacters("मंदिर द्वार", out var missing, false, true),
                "missing: " + (missing == null ? "" : string.Join(",", missing)));
            CollectionAssert.Contains(TMPro.TMP_Settings.fallbackFontAssets, font);
        }
    }
}
