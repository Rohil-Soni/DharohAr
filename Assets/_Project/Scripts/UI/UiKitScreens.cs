using System;
using TMPro;
using UnityEngine;

namespace DharohAR.UI
{
    /// <summary>Common screen layouts built on <see cref="UiKit"/>.</summary>
    public static class UiKitScreens
    {
        /// <summary>Full background, header with optional back button and title, and a scrolling body.</summary>
        public static RectTransform Page(Transform screen, string title, Action onBack, out RectTransform header)
        {
            var bg = UiKit.Panel("Background", screen, UiKit.Background);
            bg.rectTransform.Stretch();
            header = UiKit.Rect("Header", bg.transform).Anchor(new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(UiKit.Padding, -UiKit.TouchTarget - UiKit.Padding), new Vector2(-UiKit.Padding, -UiKit.Padding));
            var row = UiKit.Row(header);
            row.childForceExpandWidth = false;
            if (onBack != null)
            {
                var back = UiKit.Button("Back", header, L.Get("common.back"), onBack, primary: false);
                back.GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 260f;
            }
            var t = UiKit.Text("Title", header, title, UiKit.TitleSize * 0.8f, TextAlignmentOptions.MidlineLeft);
            t.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;

            var body = UiKit.ScrollColumn("Body", bg.transform, out _);
            ((RectTransform)body.parent).Anchor(Vector2.zero, Vector2.one, Vector2.zero,
                new Vector2(0, -UiKit.TouchTarget - UiKit.Padding * 2));
            return body;
        }

        public static TextMeshProUGUI Paragraph(Transform parent, string text, float size = UiKit.BodySize, Color? color = null)
        {
            var t = UiKit.Text("Text", parent, text, size, TextAlignmentOptions.TopLeft, color);
            var fitter = t.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            return t;
        }
    }
}
