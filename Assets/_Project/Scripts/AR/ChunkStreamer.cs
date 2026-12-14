using DharohAR.Core;
using UnityEngine;

namespace DharohAR.AR
{
    /// <summary>
    /// Drives a <see cref="ChunkSet"/> from the viewer's position in model space, every
    /// <see cref="AppConfig.chunkCheckInterval"/> seconds, while the monument is placed.
    /// </summary>
    public class ChunkStreamer : MonoBehaviour
    {
        Transform _root;
        Transform _viewer;
        float _nextCheck;

        public ChunkSet Set { get; private set; }

        public void Begin(ChunkSet set, Transform root, Transform viewer)
        {
            Set?.Dispose();
            Set = set;
            _root = root;
            _viewer = viewer;
            _nextCheck = 0f;
            Set.LoadAlwaysLoaded();
        }

        void Update()
        {
            if (Set == null || _root == null || _viewer == null) return;
            if (!_root.gameObject.activeInHierarchy) return;
            if (Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + AppConfig.Instance.chunkCheckInterval;
            Set.UpdateDistances(_root.InverseTransformPoint(_viewer.position), AppConfig.Instance.chunkUnloadHysteresis);
        }

        void OnDestroy()
        {
            Set?.Dispose();
            Set = null;
        }
    }
}
