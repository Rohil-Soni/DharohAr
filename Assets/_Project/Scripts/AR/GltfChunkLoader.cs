using System;
using System.Threading;
using System.Threading.Tasks;
using DharohAR.Content;
using DharohAR.Core;
using GLTFast;
using UnityEngine;

namespace DharohAR.AR
{
    /// <summary>Loads GLB chunks at runtime with glTFast from a URI (StreamingAssets, cache or presigned URL).</summary>
    public class GltfChunkLoader : IChunkLoader
    {
        readonly Transform _root;
        readonly Func<ChunkInfo, Uri> _resolve;

        public GltfChunkLoader(Transform root, Func<ChunkInfo, Uri> resolve)
        {
            _root = root;
            _resolve = resolve;
        }

        public async Task<IChunkHandle> LoadAsync(ChunkInfo chunk, CancellationToken ct)
        {
            // The default defer agent is a DontDestroyOnLoad object, which only exists in play mode.
            var gltf = new GltfImport(deferAgent: Application.isPlaying ? null : new UninterruptedDeferAgent());
            GameObject go = null;
            try
            {
                var uri = _resolve(chunk);
                if (!await gltf.Load(uri, new ImportSettings(), ct))
                {
                    ct.ThrowIfCancellationRequested();
                    Log.Warn("Chunks", $"glTFast could not load {uri}");
                    gltf.Dispose();
                    return null;
                }
                ct.ThrowIfCancellationRequested();
                if (_root == null) throw new OperationCanceledException();

                go = new GameObject("Chunk_" + chunk.Id);
                go.transform.SetParent(_root, false);
                if (!await gltf.InstantiateMainSceneAsync(go.transform, ct))
                {
                    ct.ThrowIfCancellationRequested();
                    UnityObjects.Destroy(go);
                    gltf.Dispose();
                    return null;
                }
                ct.ThrowIfCancellationRequested();
                return new GltfChunkHandle(go, gltf, _root);
            }
            catch
            {
                if (go != null) UnityObjects.Destroy(go);
                gltf.Dispose();
                throw;
            }
        }
    }

    sealed class GltfChunkHandle : IChunkHandle
    {
        readonly GameObject _go;
        readonly GltfImport _gltf;

        public Bounds LocalBounds { get; }

        public GltfChunkHandle(GameObject go, GltfImport gltf, Transform root)
        {
            _go = go;
            _gltf = gltf;
            LocalBounds = ComputeLocalBounds(go, root);
        }

        public void SetVisible(bool visible)
        {
            if (_go != null) _go.SetActive(visible);
        }

        static readonly int GltfBaseColor = Shader.PropertyToID("baseColorFactor");
        static readonly int UrpBaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock _block;

        public void SetTint(Color tint)
        {
            if (_go == null) return;
            _block ??= new MaterialPropertyBlock();
            foreach (var r in _go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (var i = 0; i < mats.Length; i++)
                {
                    var mat = mats[i];
                    if (mat == null) continue;
                    var id = mat.HasProperty(GltfBaseColor) ? GltfBaseColor : mat.HasProperty(UrpBaseColor) ? UrpBaseColor : -1;
                    if (id < 0) continue;
                    r.GetPropertyBlock(_block, i);
                    _block.SetColor(id, mat.GetColor(id) * tint);
                    r.SetPropertyBlock(_block, i);
                }
            }
        }

        public void Dispose()
        {
            if (_go != null) UnityObjects.Destroy(_go);
            _gltf.Dispose();
        }

        static Bounds ComputeLocalBounds(GameObject go, Transform root)
        {
            var has = false;
            var bounds = new Bounds();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                var toRoot = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (var i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = toRoot.MultiplyPoint3x4(corner);
                    if (!has)
                    {
                        bounds = new Bounds(p, Vector3.zero);
                        has = true;
                    }
                    else bounds.Encapsulate(p);
                }
            }
            return bounds;
        }
    }
}
