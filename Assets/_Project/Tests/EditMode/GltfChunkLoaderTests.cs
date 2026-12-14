using System.Collections;
using System.Threading;
using DharohAR.AR;
using DharohAR.Content;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DharohAR.Tests
{
    /// <summary>Loads a real bundled GLB through glTFast (the same path the app uses).</summary>
    public class GltfChunkLoaderTests
    {
        [UnityTest]
        public IEnumerator LoadsBundledChunk_AndComputesModelSpaceBounds()
        {
            var root = new GameObject("Root").transform;
            root.localScale = Vector3.one * 0.05f;
            var loader = new GltfChunkLoader(root,
                c => StreamingAssetsReader.ToUri("Sites/temple1/" + c.Path));
            var task = loader.LoadAsync(new ChunkInfo { Id = "base", Path = "chunks/Structure_Base.glb" }, CancellationToken.None);
            var timeout = Time.realtimeSinceStartup + 20f;
            while (!task.IsCompleted && Time.realtimeSinceStartup < timeout) yield return null;

            Assert.IsTrue(task.IsCompleted, "timed out");
            Assert.IsNull(task.Exception);
            var handle = task.Result;
            Assert.IsNotNull(handle);
            // Base is a 7 x 0.6 x 7 box resting on y = 0 (model space, independent of root scale).
            Assert.AreEqual(7f, handle.LocalBounds.size.x, 0.01f);
            Assert.AreEqual(0.6f, handle.LocalBounds.size.y, 0.01f);
            Assert.AreEqual(0f, handle.LocalBounds.min.y, 0.01f);
            Assert.AreEqual(1, root.childCount);
            handle.Dispose();
            Object.DestroyImmediate(root.gameObject);
        }
    }
}
