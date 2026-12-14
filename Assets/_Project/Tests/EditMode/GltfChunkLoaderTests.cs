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
            var task = loader.LoadAsync(new ChunkInfo { Id = "base", Path = "chunks/RamMandir_base.glb" }, CancellationToken.None);
            var timeout = Time.realtimeSinceStartup + 20f;
            while (!task.IsCompleted && Time.realtimeSinceStartup < timeout) yield return null;

            Assert.IsTrue(task.IsCompleted, "timed out");
            Assert.IsNull(task.Exception);
            var handle = task.Result;
            Assert.IsNotNull(handle);
            // The plinth is about 4.77 x 0.33 x 7.38, resting on y = 0 (model space, independent of root scale).
            Assert.AreEqual(4.77f, handle.LocalBounds.size.x, 0.01f);
            Assert.AreEqual(0.325f, handle.LocalBounds.size.y, 0.01f);
            Assert.AreEqual(7.38f, handle.LocalBounds.size.z, 0.01f);
            Assert.AreEqual(0f, handle.LocalBounds.min.y, 0.01f);
            Assert.AreEqual(1, root.childCount);
            handle.Dispose();
            Object.DestroyImmediate(root.gameObject);
        }

        [UnityTest]
        public IEnumerator EveryBundledChunk_Loads()
        {
            var manifest = TestSupport.LoadBundledManifest();
            var root = new GameObject("Root").transform;
            var loader = new GltfChunkLoader(root, c => StreamingAssetsReader.ToUri("Sites/temple1/" + c.Path));
            foreach (var chunk in manifest.FindEra("today").Chunks)
            {
                var task = loader.LoadAsync(chunk, CancellationToken.None);
                var timeout = Time.realtimeSinceStartup + 60f;
                while (!task.IsCompleted && Time.realtimeSinceStartup < timeout) yield return null;
                Assert.IsTrue(task.IsCompleted, chunk.Id + " timed out");
                Assert.IsNull(task.Exception, chunk.Id);
                Assert.IsNotNull(task.Result, chunk.Id);
                Assert.Greater(task.Result.LocalBounds.size.sqrMagnitude, 0f, chunk.Id);
                task.Result.Dispose();
            }
            Object.DestroyImmediate(root.gameObject);
        }
    }
}
