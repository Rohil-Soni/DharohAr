using DharohAR.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DharohAR.Passport
{
    /// <summary>Stamp / badge animation on a router's overlay: the stamp drops in, wobbles, then fades.</summary>
    public class StampCelebration : MonoBehaviour
    {
        const float Duration = 2.6f;

        RectTransform _stamp;
        CanvasGroup _group;
        TextMeshProUGUI _title;
        TextMeshProUGUI _subtitle;
        Image _ring;
        float _start = -1f;

        public static StampCelebration Attach(ScreenRouter router)
        {
            var c = router.Overlay.gameObject.AddComponent<StampCelebration>();
            c.Build(router.Overlay);
            return c;
        }

        void Build(RectTransform overlay)
        {
            var root = UiKit.Rect("Celebration", overlay).Stretch();
            _group = root.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            var scrim = UiKit.Panel("Scrim", root, UiKit.Scrim);
            scrim.rectTransform.Stretch();
            scrim.raycastTarget = false;

            _ring = UiKit.Panel("Stamp", root, UiKit.Accent);
            _ring.raycastTarget = false;
            _stamp = _ring.rectTransform;
            _stamp.anchorMin = _stamp.anchorMax = new Vector2(0.5f, 0.55f);
            _stamp.sizeDelta = new Vector2(720f, 520f);
            var inner = UiKit.Panel("Inner", _stamp, UiKit.Background);
            inner.raycastTarget = false;
            inner.rectTransform.Stretch(18f);
            UiKit.Column(inner.transform, 16f, 40f).childAlignment = TextAnchor.MiddleCenter;
            _title = UiKit.Text("Title", inner.transform, "", UiKit.TitleSize * 0.75f, TextAlignmentOptions.Center, UiKit.Accent);
            _title.fontStyle = FontStyles.Bold;
            _subtitle = UiKit.Text("Subtitle", inner.transform, "", UiKit.BodySize, TextAlignmentOptions.Center);
            root.gameObject.SetActive(false);
        }

        void OnEnable() => PassportService.CelebrationQueued += Next;
        void OnDisable() => PassportService.CelebrationQueued -= Next;
        void Start() => Next();

        void Next()
        {
            if (_start >= 0f || !PassportService.TryTakeCelebration(out var c)) return;
            _title.text = c.Title;
            _subtitle.text = c.Subtitle;
            _ring.color = c.IsBadge ? new Color(0.98f, 0.78f, 0.2f) : UiKit.Accent;
            _group.gameObject.SetActive(true);
            _group.transform.SetAsLastSibling();
            _start = Time.unscaledTime;
        }

        void Update()
        {
            if (_start < 0f) return;
            var t = Time.unscaledTime - _start;
            // Drop in from 1.6x with a slight overshoot, tilt like a rubber stamp.
            var drop = Mathf.Clamp01(t / 0.35f);
            var scale = Mathf.LerpUnclamped(1.6f, 1f, 1f - Mathf.Pow(1f - drop, 3f));
            if (t > 0.35f && t < 0.6f) scale = 1f - 0.06f * Mathf.Sin((t - 0.35f) / 0.25f * Mathf.PI);
            _stamp.localScale = Vector3.one * scale;
            _stamp.localRotation = Quaternion.Euler(0, 0, -8f);
            _group.alpha = t < Duration - 0.4f ? Mathf.Clamp01(t / 0.15f) : Mathf.Clamp01((Duration - t) / 0.4f);
            if (t < Duration) return;
            _group.gameObject.SetActive(false);
            _start = -1f;
            Next();
        }
    }
}
