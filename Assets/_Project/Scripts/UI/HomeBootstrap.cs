using DharohAR.Core;
using UnityEngine;

namespace DharohAR.UI
{
    /// <summary>
    /// Entry point of the Home scene. Phase 1: a single button that opens the AR scene with the fallback site.
    /// </summary>
    public class HomeBootstrap : MonoBehaviour
    {
        void Start()
        {
            AppState.SetMode(AppMode.Home);
            var canvas = UiKit.CreateCanvas("HomeCanvas");
            var bg = UiKit.Panel("Background", canvas.transform, UiKit.Background);
            bg.rectTransform.Stretch();
            var safe = UiKit.Rect("Safe", bg.transform);
            UiKit.FitSafeArea(safe);
            UiKit.Column(safe);
            UiKit.Text("Title", safe, "DharohAR", UiKit.TitleSize, TMPro.TextAlignmentOptions.Center);
            UiKit.Button("OpenAR", safe, "Open AR tour",
                () => SceneNames.LoadRemoteTour(AppConfig.Instance.fallbackSiteId));
        }
    }
}
