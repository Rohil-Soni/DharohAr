using System;
using DharohAR.Content;
using DharohAR.Core;
using DharohAR.Tour;
using DharohAR.UI;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace DharohAR.AR
{
    /// <summary>
    /// Entry point of the AR scene: loads the site, wires placement and chunk streaming to the AR rig,
    /// and switches between onboarding (before placement) and the tour overlay (after).
    /// </summary>
    public class ArTourBootstrap : MonoBehaviour
    {
        readonly ArTourContext _context = new ArTourContext();
        ScreenRouter _router;
        ARPlaneManager _planes;
        bool _planeFound;

        void Awake()
        {
            AppState.SetMode(AppMode.RemoteTour);
            var cam = Camera.main;
            _planes = FindFirstObjectByType<ARPlaneManager>();
            _context.Placement = gameObject.AddComponent<PlacementController>();
            _context.Placement.Configure(FindFirstObjectByType<ARRaycastManager>(), FindFirstObjectByType<ARAnchorManager>(), cam);
            _context.Streamer = gameObject.AddComponent<ChunkStreamer>();
            _context.Tour = gameObject.AddComponent<TourController>();

            _router = ScreenRouter.Create("ArCanvas");
            _router.RootBack += SceneNames.LoadHome;
            CaptionBar.Create(_router.Overlay, UiKit.Padding + 680f);
            _router.SetRoot<OnboardingScreen>();
            _context.Placement.Placed += _ => _router.SetRoot<TourOverlayScreen>(_context);
            _context.Placement.Cleared += () => _router.SetRoot<OnboardingScreen>().SetPlaneFound(_planeFound);
        }

        async void Start()
        {
            var siteId = string.IsNullOrEmpty(AppState.CurrentSiteId) ? AppConfig.Instance.fallbackSiteId : AppState.CurrentSiteId;
            _context.SiteId = siteId;
            try
            {
                var content = ContentService.Provider;
                var manifest = await content.GetManifestAsync(siteId, destroyCancellationToken);
                _context.Manifest = manifest;
                AppState.SetSite(siteId);
                _context.Placement.SetDefaultScale(manifest.Model.Scale);
                var era = manifest.FindEra(manifest.Model.DefaultEra);
                var loader = new GltfChunkLoader(_context.Placement.Root,
                    c => content.ResolveAsset(siteId, string.IsNullOrEmpty(c.Url) ? c.Path : c.Url));
                _context.Streamer.Begin(new ChunkSet(era.Chunks, loader), _context.Placement.Root, Camera.main.transform);
                _context.Tour.Init(manifest, _context.Placement, Camera.main);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Log.Error("ArTour", $"Could not open site {siteId}: {e.Message}");
                enabled = false;
            }
        }

        void Update()
        {
            if (_planeFound || _planes == null || _planes.trackables.count == 0) return;
            _planeFound = true;
            if (_router.Current is OnboardingScreen onboarding) onboarding.SetPlaneFound(true);
        }
    }
}
