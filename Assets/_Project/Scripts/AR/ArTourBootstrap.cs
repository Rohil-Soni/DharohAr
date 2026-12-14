using DharohAR.Core;
using DharohAR.UI;
using TMPro;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace DharohAR.AR
{
    /// <summary>
    /// Entry point of the AR scene: wires placement to the AR rig and builds the AR overlay.
    /// </summary>
    public class ArTourBootstrap : MonoBehaviour
    {
        PlacementController _placement;
        TextMeshProUGUI _hint;

        void Awake()
        {
            AppState.SetMode(AppMode.RemoteTour);
            var cam = Camera.main;
            _placement = gameObject.AddComponent<PlacementController>();
            _placement.Configure(FindFirstObjectByType<ARRaycastManager>(), FindFirstObjectByType<ARAnchorManager>(), cam);
            _placement.Placed += _ => SetHint("Drag to move · twist to rotate · pinch to scale");
            _placement.Cleared += () => SetHint("Point at the floor or a table, then tap to place");
            BuildOverlay();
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
