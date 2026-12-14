using System;
using System.Collections.Generic;
using DharohAR.Content;
using UnityEngine;

namespace DharohAR.AR
{
    /// <summary>
    /// Time travel: each era's chunks live in their own container under the monument root (hotspots stay
    /// on the root, so they don't move). Switching shows the new era once it's ready, hides the old one
    /// and blends the colour over a short moment.
    /// </summary>
    public class EraSwitcher : MonoBehaviour
    {
        const float BlendSeconds = 0.4f;

        readonly EraSwitch _switch = new EraSwitch();
        readonly Dictionary<ChunkSet, Transform> _containers = new Dictionary<ChunkSet, Transform>();
        SiteManifest _manifest;
        Transform _root;
        ChunkStreamer _streamer;
        Func<ChunkInfo, Uri> _resolve;
        float _blendStart = -1f;
        Color _blendFrom = Color.white;
        Color _blendTo = Color.white;

        public string CurrentEraId => _switch.PendingEra ?? _switch.CurrentEra;
        public EraInfo CurrentEra => _manifest?.FindEra(CurrentEraId);
        public bool Switching => _switch.Pending != null;
        public event Action<EraInfo> EraChanged;

        public void Init(SiteManifest manifest, Transform root, ChunkStreamer streamer, Func<ChunkInfo, Uri> resolve)
        {
            _manifest = manifest;
            _root = root;
            _streamer = streamer;
            _resolve = resolve;
            _switch.Switched += OnSwitched;
            var era = manifest.FindEra(manifest.Model.DefaultEra);
            var set = CreateSet(era, active: true);
            set.Tint = TintOf(era);
            _switch.Start(era.Id, set);
            _streamer.SetActiveSet(set);
            EraChanged?.Invoke(era);
        }

        public void SwitchTo(string eraId)
        {
            var era = _manifest?.FindEra(eraId);
            if (era == null || eraId == CurrentEraId) return;
            _switch.Request(era.Id, CreateSet(era, active: false));
            EraChanged?.Invoke(era);
        }

        ChunkSet CreateSet(EraInfo era, bool active)
        {
            var container = new GameObject("Era_" + era.Id).transform;
            container.SetParent(_root, false);
            container.gameObject.SetActive(active);
            var set = new ChunkSet(era.Chunks, new GltfChunkLoader(container, _resolve));
            _containers[set] = container;
            set.Disposed += () => DestroyContainer(set);
            return set;
        }

        void DestroyContainer(ChunkSet set)
        {
            if (!_containers.TryGetValue(set, out var container)) return;
            _containers.Remove(set);
            if (container != null) Destroy(container.gameObject);
        }

        void OnSwitched(string oldEra, ChunkSet oldSet, string newEra, ChunkSet newSet)
        {
            if (_containers.TryGetValue(newSet, out var container)) container.gameObject.SetActive(true);
            _streamer.SetActiveSet(newSet);
            _blendFrom = TintOf(_manifest.FindEra(oldEra));
            _blendTo = TintOf(_manifest.FindEra(newEra));
            newSet.Tint = _blendFrom;
            _blendStart = Time.unscaledTime;
        }

        void Update()
        {
            _switch.Tick();
            if (_blendStart < 0f || _switch.Current == null) return;
            var t = Mathf.Clamp01((Time.unscaledTime - _blendStart) / BlendSeconds);
            _switch.Current.Tint = Color.Lerp(_blendFrom, _blendTo, Mathf.SmoothStep(0f, 1f, t));
            if (t >= 1f) _blendStart = -1f;
        }

        void OnDestroy()
        {
            _switch.Dispose();
            if (_streamer != null) _streamer.SetActiveSet(null);
        }

        public static Color TintOf(EraInfo era)
        {
            var t = era?.Tint;
            return t != null && t.Length >= 3 ? new Color(t[0], t[1], t[2], 1f) : Color.white;
        }
    }
}
