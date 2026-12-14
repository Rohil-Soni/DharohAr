using System;
using DharohAR.Content;
using DharohAR.Core;
using DharohAR.UI;
using TMPro;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace DharohAR.AR
{
    /// <summary>
    /// Entry point of the AR scene: loads the site manifest, wires placement to the AR rig,
    /// streams the default era's chunks under the placed monument and builds the AR overlay.
    /// </summary>
    public class ArTourBootstrap : MonoBehaviour
    {
        PlacementController _placement;
        ChunkStreamer _streamer;
        TextMeshProUGUI _hint;

        void Awake()
        {
            AppState.SetMode(AppMode.RemoteTour);
            var cam = Camera.main;
            _placement = gameObject.AddComponent<PlacementController>();
            _placement.Configure(FindFirstObjectByType<ARRaycastManager>(), FindFirstObjectByType<ARAnchorManager>(), cam);
            _placement.Placed += _ => SetHint("Drag to move · twist to rotate · pinch to scale");
            _placement.Cleared += () => SetHint("Point at the floor or a table, then tap to place");
            _streamer = gameObject.AddComponent<ChunkStreamer>();
            BuildOverlay();
        }

        async void Start()
        {
            var siteId = string.IsNullOrEmpty(AppState.CurrentSiteId) ? AppConfig.Instance.fallbackSiteId : AppState.CurrentSiteId;
            try
            {
                var folder = AppConfig.Instance.sitesFolder + "/" + siteId;
                var json = await StreamingAssetsReader.ReadTextAsync(StreamingAssetsReader.ToUri(folder + "/manifest.json"),
                    destroyCancellationToken);
                var manifest = ManifestParser.Parse(json);
                _placement.SetDefaultScale(manifest.Model.Scale);
                var era = manifest.FindEra(manifest.Model.DefaultEra);
                var loader = new GltfChunkLoader(_placement.Root,
                    c => !string.IsNullOrEmpty(c.Url) ? new Uri(c.Url) : StreamingAssetsReader.ToUri(folder + "/" + c.Path));
                _streamer.Begin(new ChunkSet(era.Chunks, loader), _placement.Root, Camera.main.transform);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Log.Error("ArTour", $"Could not open site {siteId}: {e.Message}");
                SetHint("This site could not be opened.");
            }
        }

        void BuildOverlay()
        {
            var canvas = UiKit.CreateCanvas("ArCanvas");
            var safe = UiKit.Rect("Safe", canvas.transform);
            UiKit.FitSafeArea(safe);

            var top = UiKit.Rect("TopBar", safe).Anchor(new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(UiKit.Padding, -UiKit.TouchTarget - UiKit.Padding), new Vector2(-UiKit.Padding, -UiKit.Padding));
            UiKit.Row(top);
            UiKit.Button("Back", top, "Back", SceneNames.LoadHome, primary: false);
            UiKit.Button("Reset", top, "Reset", () => _placement.ResetPlacement(), primary: false);

            var hintBg = UiKit.Panel("Hint", safe, UiKit.Scrim);
            hintBg.raycastTarget = false;
            hintBg.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(UiKit.Padding, UiKit.Padding), new Vector2(-UiKit.Padding, UiKit.Padding + 140f));
            _hint = UiKit.Text("Text", hintBg.transform, "", UiKit.BodySize, TextAlignmentOptions.Center);
            _hint.rectTransform.Stretch(16f);
            SetHint("Point at the floor or a table, then tap to place");
        }

        void SetHint(string text)
        {
            if (_hint != null) _hint.text = text;
        }
    }
}
