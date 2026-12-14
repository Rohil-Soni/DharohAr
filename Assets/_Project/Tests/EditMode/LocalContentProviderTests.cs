using System.Collections;
using System.Threading.Tasks;
using DharohAR.Content;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DharohAR.Tests
{
    /// <summary>Reads the bundled catalog through UnityWebRequest, as the app does.</summary>
    public class LocalContentProviderTests
    {
        static IEnumerator Wait(Task task)
        {
            var timeout = Time.realtimeSinceStartup + 10f;
            while (!task.IsCompleted && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.IsTrue(task.IsCompleted, "timed out");
            Assert.IsNull(task.Exception);
        }

        [UnityTest]
        public IEnumerator Catalog_ListsTemple1()
        {
            var provider = new LocalContentProvider("Sites");
            var task = provider.GetCatalogAsync();
            yield return Wait(task);
            Assert.AreEqual(1, task.Result.Count);
            Assert.AreEqual("temple1", task.Result[0].Id);
            Assert.AreEqual("मंदिर 1", task.Result[0].Name.Get("hi"));
        }

        [UnityTest]
        public IEnumerator UnknownSite_Fails()
        {
            var task = new LocalContentProvider("Sites").GetManifestAsync("nope");
            var timeout = Time.realtimeSinceStartup + 10f;
            while (!task.IsCompleted && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.IsTrue(task.IsFaulted);
        }

        [Test]
        public void ResolveAsset_KeepsUrls_AndMapsPaths()
        {
            var p = new LocalContentProvider("Sites");
            Assert.AreEqual("https://x.test/a.glb", p.ResolveAsset("temple1", "https://x.test/a.glb").ToString());
            StringAssert.EndsWith("/Sites/temple1/chunks/a.glb", p.ResolveAsset("temple1", "chunks/a.glb").ToString());
        }
    }
}
