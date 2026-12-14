using DharohAR.AR;
using DharohAR.Core;
using TMPro;
using UnityEngine;

namespace DharohAR.UI
{
    /// <summary>AR overlay once the model is placed: top bar (back, reset, language) and the tour card area.
    /// Args: <see cref="ArTourContext"/>.</summary>
    public class TourOverlayScreen : ScreenBase
    {
        protected ArTourContext Context => Args as ArTourContext;
        protected RectTransform Bottom { get; private set; }
        TextMeshProUGUI _hint;

        protected override void Build()
        {
            var top = UiKit.Rect("TopBar", transform).Anchor(new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(UiKit.Padding, -UiKit.TouchTarget - UiKit.Padding), new Vector2(-UiKit.Padding, -UiKit.Padding));
            UiKit.Row(top);
            UiKit.Button("Back", top, L.Get("common.back"), () => Router.Back(), primary: false);
            UiKit.Button("Reset", top, L.Get("ar.reset"), () => Context?.Placement.ResetPlacement(), primary: false);
            UiKit.Button("Language", top, L.Get("settings.lang." + Preferences.NextLanguage()),
                () => Preferences.SetLanguage(Preferences.NextLanguage()), primary: false);

            var hintBg = UiKit.Panel("Hint", transform, UiKit.Scrim);
            hintBg.raycastTarget = false;
            hintBg.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(UiKit.Padding, -UiKit.TouchTarget - UiKit.Padding - 110f),
                new Vector2(-UiKit.Padding, -UiKit.TouchTarget - UiKit.Padding - 16f));
            _hint = UiKit.Text("Text", hintBg.transform, L.Get("ar.gestures"), UiKit.BodySize * 0.8f, TextAlignmentOptions.Center);
            _hint.rectTransform.Stretch(8f);

            Bottom = UiKit.Rect("Bottom", transform).Anchor(new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(UiKit.Padding, UiKit.Padding), new Vector2(-UiKit.Padding, UiKit.Padding + 760f));
            BuildBottom(Bottom);
        }

        /// <summary>Tour card, narration controls and the era slider.</summary>
        protected virtual void BuildBottom(RectTransform bottom) { }

        protected override void OnShow(object args)
        {
            if (_hint != null) Destroy(_hint.transform.parent.gameObject, 6f);
        }
    }
}
