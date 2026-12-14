using System;
using System.Collections.Generic;
using DharohAR.AR;
using DharohAR.Content;
using DharohAR.Core;
using UnityEngine;

namespace DharohAR.Tour
{
    /// <summary>
    /// Remote tour: hotspots under the placed monument, the current POI, next/previous.
    /// Taps that hit a hotspot open its POI; every other gesture goes to placement.
    /// </summary>
    public class TourController : MonoBehaviour
    {
        const string HotspotMaterialPath = "HotspotMaterial";

        readonly Dictionary<string, Hotspot> _hotspots = new Dictionary<string, Hotspot>();
        SiteManifest _manifest;
        Camera _camera;

        public TourSequence Sequence { get; private set; }
        public PoiInfo CurrentPoi => _manifest?.FindPoi(Sequence?.Current);
        /// <summary>Raised with the new POI after next/previous or a hotspot tap.</summary>
        public event Action<PoiInfo> PoiChanged;
        /// <summary>Raised when a hotspot is tapped (also counts as "opened" for trails).</summary>
        public event Action<PoiInfo> HotspotOpened;

        public void Init(SiteManifest manifest, PlacementController placement, Camera cam)
        {
            _manifest = manifest;
            _camera = cam;
            var ids = new List<string>();
            var material = Resources.Load<Material>(HotspotMaterialPath);
            foreach (var poi in manifest.Pois)
            {
                ids.Add(poi.Id);
                if (poi.ModelPosition == null) continue;
                var pos = new Vector3(poi.ModelPosition[0], poi.ModelPosition[1], poi.ModelPosition[2]);
                _hotspots[poi.Id] = Hotspot.Create(poi.Id, pos, placement.Root, material);
            }
            Sequence = new TourSequence(ids);
            Sequence.Changed += OnSequenceChanged;
            placement.TapInterceptor = TryTapHotspot;
            OnSequenceChanged(Sequence.Current);
        }

        public void Next() => Sequence?.Next();
        public void Previous() => Sequence?.Previous();

        bool TryTapHotspot(Vector2 screenPosition)
        {
            if (_camera == null) return false;
            var ray = _camera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out var hit, 50f)) return false;
            var hotspot = hit.collider.GetComponent<Hotspot>();
            if (hotspot == null) return false;
            Sequence.GoTo(hotspot.PoiId);
            var poi = _manifest.FindPoi(hotspot.PoiId);
            if (poi != null) HotspotOpened?.Invoke(poi);
            return true;
        }

        void OnSequenceChanged(string poiId)
        {
            foreach (var pair in _hotspots) pair.Value.SetSelected(pair.Key == poiId);
            AppState.SetPoi(poiId);
            PoiChanged?.Invoke(CurrentPoi);
        }
    }
}
