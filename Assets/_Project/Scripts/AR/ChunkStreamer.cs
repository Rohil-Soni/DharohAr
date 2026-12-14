using DharohAR.Core;
using UnityEngine;

namespace DharohAR.AR
{
    /// <summary>
    /// Drives the active <see cref="ChunkSet"/> from the viewer's position in model space, every
    /// <see cref="AppConfig.chunkCheckInterval"/> seconds, while the monument is placed.
    /// </summary>
    public class ChunkStreamer : MonoBehaviour
    {
        Transform _root;
        Transform _viewer;
        float _nextCheck;

        public ChunkSet Set { get; private set; }

        /// <summary>Sets the monument root and the viewer (AR camera) used for distances.</summary>
        public void Attach(Transform root, Transform viewer)
        {
            _root = root;
            _viewer = viewer;
            _nextCheck = 0f;
        }

        /// <summary>Drives another set without disposing the current one (the era switcher owns both).</summary>
        public void SetActiveSet(ChunkSet set)
        {
            Set = set;
            _nextCheck = 0f;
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
            Set = null;
        }
    }
}
