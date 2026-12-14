using System.IO;
using System.Linq;
using System.Security.Cryptography;
using DharohAR.Content;
using NUnit.Framework;

namespace DharohAR.Tests
{
    public class ManifestParserTests
    {
        const string Minimal = @"{
  ""id"": ""s"", ""version"": 1, ""name"": { ""en"": ""S"" },
  ""location"": { ""lat"": 1.5, ""lng"": 2.5, ""radius_m"": 80 },
  ""model"": { ""scale"": 0.1, ""defaultEra"": ""today"",
    ""eras"": [ { ""id"": ""today"", ""label"": { ""en"": ""Today"" },
      ""chunks"": [ { ""id"": ""base"", ""path"": ""chunks/b.glb"", ""priority"": 0, ""loadDistance"": -1 } ] } ] },
  ""pois"": [ { ""id"": ""p"", ""title"": { ""en"": ""P"" }, ""text"": { ""en"": ""T"" }, ""arriveRadius_m"": 9,
    ""quiz"": [ { ""q"": { ""en"": ""Q"" }, ""options"": { ""en"": [""a"",""b"",""c"",""d""] }, ""answerIndex"": 2 } ] } ],
  ""trails"": [ { ""id"": ""t"", ""poiIds"": [""p""], ""badge"": ""x"" } ]
}";

        [Test]
        public void Parses_Minimal_WithSnakeCaseFields()
        {
            var m = ManifestParser.Parse(Minimal);
            Assert.AreEqual("s", m.Id);
            Assert.AreEqual(80f, m.Location.RadiusM);
            Assert.AreEqual(1.5, m.Location.Lat);
            Assert.AreEqual(9f, m.Pois[0].ArriveRadiusM);
            Assert.AreEqual(2, m.Pois[0].Quiz[0].AnswerIndex);
            Assert.IsTrue(m.Model.Eras[0].Chunks[0].AlwaysLoaded);
            Assert.IsNull(m.Pois[0].Audio, "audio is optional");
        }

        [Test]
        public void BundledTemple1_HasSevenChunks_WithCorrectHashesAndDistances()
        {
            var m = TestSupport.LoadBundledManifest();
            Assert.AreEqual("temple1", m.Id);
            var today = m.FindEra("today");
            Assert.AreEqual(7, today.Chunks.Count);
            Assert.IsTrue(today.Chunks.Single(c => c.Id == "base").AlwaysLoaded);
            Assert.IsTrue(today.Chunks.Single(c => c.Id == "main").AlwaysLoaded);
            Assert.IsTrue(today.Chunks.Single(c => c.Id == "spire").AlwaysLoaded);
            var details = today.Chunks.Where(c => c.Id.StartsWith("detail_")).ToList();
            Assert.AreEqual(4, details.Count);
            Assert.IsTrue(details.All(c => c.LoadDistance == 12f));

            var folder = TestSupport.SiteFolder("temple1");
            using var sha = SHA256.Create();
            foreach (var c in today.Chunks)
            {
                var bytes = File.ReadAllBytes(Path.Combine(folder, c.Path));
                var hash = System.BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
                Assert.AreEqual(hash, c.Sha256, c.Id);
                Assert.AreEqual(bytes.Length, c.Bytes, c.Id);
            }
        }

        [Test]
        public void BundledTemple1_EveryEraHasASource_AndPlaceholdersAreMarked()
        {
            var m = TestSupport.LoadBundledManifest();
            foreach (var era in m.Model.Eras)
                Assert.IsFalse(string.IsNullOrEmpty(era.Source?.Get("en")), $"era {era.Id} needs a source");
            foreach (var poi in m.Pois)
                StringAssert.Contains("[placeholder]", poi.Text.Get("en"));
        }

        [Test]
        public void MissingDefaultEra_FallsBackToFirstEra()
        {
            var m = ManifestParser.Parse(Minimal.Replace(@"""defaultEra"": ""today"",", ""));
            Assert.AreEqual("today", m.Model.DefaultEra);
        }

        [TestCase("", TestName = "Empty")]
        [TestCase("{ not json", TestName = "InvalidJson")]
        public void Rejects_Garbage(string json)
        {
            Assert.Throws<ManifestException>(() => ManifestParser.Parse(json));
        }

        [Test]
        public void Rejects_MissingId() =>
            Assert.Throws<ManifestException>(() => ManifestParser.Parse(Minimal.Replace(@"""id"": ""s"",", "")));

        [Test]
        public void Rejects_UnknownDefaultEra() =>
            Assert.Throws<ManifestException>(() => ManifestParser.Parse(Minimal.Replace(@"""defaultEra"": ""today""", @"""defaultEra"": ""nope""")));

        [Test]
        public void Rejects_DuplicateChunkIds() =>
            Assert.Throws<ManifestException>(() => ManifestParser.Parse(Minimal.Replace(
                @"""chunks"": [ {", @"""chunks"": [ { ""id"": ""base"", ""path"": ""x.glb"" }, {")));

        [Test]
        public void Rejects_QuizAnswerOutOfRange() =>
            Assert.Throws<ManifestException>(() => ManifestParser.Parse(Minimal.Replace(@"""answerIndex"": 2", @"""answerIndex"": 4")));

        [Test]
        public void Rejects_TrailWithUnknownPoi() =>
            Assert.Throws<ManifestException>(() => ManifestParser.Parse(Minimal.Replace(@"""poiIds"": [""p""]", @"""poiIds"": [""zz""]")));
    }
}
