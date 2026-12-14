using TMPro;
using UnityEngine;

namespace DharohAR.UI
{
    /// <summary>AR: "scan the floor" until a plane is found, then "tap to place".</summary>
    public class OnboardingScreen : ScreenBase
    {
        TextMeshProUGUI _title;
        TextMeshProUGUI _hint;
        RectTransform _icon;
        bool _planeFound;

        protected override void Build()
        {
            var top = UiKit.Rect("TopBar", transform).Anchor(new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(UiKit.Padding, -UiKit.TouchTarget - UiKit.Padding), new Vector2(-UiKit.Padding, -UiKit.Padding));
            UiKit.Row(top).childForceExpandWidth = false;
            UiKit.Button("Back", top, L.Get("common.back"), () => Router.Back(), primary: false)
                .GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 260f;

            var card = UiKit.Panel("Card", transform, UiKit.Scrim);
            card.raycastTarget = false;
            card.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(UiKit.Padding, UiKit.Padding), new Vector2(-UiKit.Padding, UiKit.Padding + 320f));
            UiKit.Column(card.transform, 12f, 32f);
            _title = UiKit.Text("Title", card.transform, "", UiKit.TitleSize * 0.7f, TextAlignmentOptions.Center);
            _title.fontStyle = FontStyles.Bold;
            _hint = UiKit.Text("Hint", card.transform, "", UiKit.BodySize, TextAlignmentOptions.Center, UiKit.TextSecondary);

            var icon = UiKit.Panel("Phone", transform, new Color(1, 1, 1, 0.85f));
            icon.raycastTarget = false;
            _icon = icon.rectTransform;
            _icon.anchorMin = _icon.anchorMax = new Vector2(0.5f, 0.5f);
            _icon.sizeDelta = new Vector2(120f, 200f);
            Apply();
        }

        public void SetPlaneFound(bool found)
        {
            _planeFound = found;
            Apply();
        }

        void Apply()
        {
            if (_title == null) return;
            _title.text = L.Get(_planeFound ? "ar.tapToPlace" : "ar.scan");
            _hint.text = _planeFound ? "" : L.Get("ar.scanHint");
            _icon.gameObject.SetActive(!_planeFound);
        }

        void Update()
        {
            if (_icon == null || !_icon.gameObject.activeSelf) return;
            var t = Time.unscaledTime;
            _icon.anchoredPosition = new Vector2(Mathf.Sin(t * 1.6f) * 160f, Mathf.Sin(t * 3.2f) * 30f - 100f);
            _icon.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.6f) * 10f);
        }
    }
}
