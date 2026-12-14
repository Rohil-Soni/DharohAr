using DharohAR.Core;
using TMPro;
using UnityEngine;

namespace DharohAR.UI
{
    /// <summary>Shows the caption of whatever <see cref="NarrationPlayer"/> is playing (when the item asks for it).</summary>
    public class CaptionBar : MonoBehaviour
    {
        TextMeshProUGUI _text;
        GameObject _panel;

        public static CaptionBar Create(RectTransform overlay, float bottomOffset)
        {
            var panel = UiKit.Panel("Captions", overlay, new Color(0, 0, 0, 0.75f));
            panel.raycastTarget = false;
            panel.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(UiKit.Padding, bottomOffset), new Vector2(-UiKit.Padding, bottomOffset + 300f));
            var bar = overlay.gameObject.AddComponent<CaptionBar>();
            bar._panel = panel.gameObject;
            bar._text = UiKit.Text("Text", panel.transform, "", UiKit.BodySize * 0.9f, TextAlignmentOptions.Center);
            bar._text.rectTransform.Stretch(24f);
            bar._text.enableAutoSizing = true;
            bar._text.fontSizeMin = 28f;
            bar._text.fontSizeMax = UiKit.BodySize * 0.9f;
            bar._panel.SetActive(false);
            return bar;
        }

        void OnEnable() => NarrationPlayer.Instance.StateChanged += Refresh;

        void OnDisable()
        {
            var player = NarrationPlayer.Existing;
            if (player != null) player.StateChanged -= Refresh;
        }

        void Refresh()
        {
            var player = NarrationPlayer.Instance;
            var item = player.Current;
            var show = item != null && item.ShowCaption && player.State != NarrationState.Idle;
            _panel.SetActive(show);
            if (show) _text.text = item.Text;
        }
    }
}
