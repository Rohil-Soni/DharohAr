using DharohAR.Core;
using DharohAR.UI;
using UnityEngine;
using UnityEngine.UI;

namespace DharohAR.Voice
{
    /// <summary>
    /// A friendly round face: blinks while idle, the mouth opens with the narration's audio level
    /// (or a gentle rhythm for caption-only answers), and the eyes look up while listening.
    /// </summary>
    public class GuideCharacter : MonoBehaviour
    {
        RectTransform _mouth;
        RectTransform _leftEye;
        RectTransform _rightEye;
        float _nextBlink;
        float _mouthOpen;

        public bool Listening;

        public static GuideCharacter Create(Transform parent, float size)
        {
            var root = UiKit.Rect("GuideCharacter", parent);
            root.sizeDelta = new Vector2(size, size);
            var le = root.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = le.minHeight = size;
            var head = UiKit.Panel("Head", root, UiKit.Accent);
            head.raycastTarget = false;
            head.rectTransform.anchorMin = head.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            head.rectTransform.sizeDelta = new Vector2(size, size);
            head.sprite = Circle();
            var c = root.gameObject.AddComponent<GuideCharacter>();
            c._leftEye = Feature("LeftEye", head.transform, new Vector2(-0.18f, 0.12f), size * 0.12f, size * 0.16f);
            c._rightEye = Feature("RightEye", head.transform, new Vector2(0.18f, 0.12f), size * 0.12f, size * 0.16f);
            c._mouth = Feature("Mouth", head.transform, new Vector2(0f, -0.2f), size * 0.34f, size * 0.05f);
            return c;
        }

        static RectTransform Feature(string name, Transform head, Vector2 at, float w, float h)
        {
            var img = UiKit.Panel(name, head, UiKit.Background);
            img.raycastTarget = false;
            img.sprite = Circle();
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f + at.x, 0.5f + at.y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        static Sprite _circle;

        /// <summary>A white circle sprite generated once (no texture assets needed).</summary>
        static Sprite Circle()
        {
            if (_circle != null) return _circle;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var dx = x - n / 2f + 0.5f;
                var dy = y - n / 2f + 0.5f;
                var a = Mathf.Clamp01(n / 2f - Mathf.Sqrt(dx * dx + dy * dy));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            _circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return _circle;
        }

        void Update()
        {
            var player = NarrationPlayer.Existing;
            var level = player != null ? player.OutputLevel() : 0f;
            _mouthOpen = Mathf.Lerp(_mouthOpen, level, Time.unscaledDeltaTime * 18f);
            var w = _mouth.sizeDelta.x;
            _mouth.sizeDelta = new Vector2(w, Mathf.Lerp(w * 0.15f, w * 0.7f, _mouthOpen));

            var blink = Time.unscaledTime >= _nextBlink && Time.unscaledTime < _nextBlink + 0.12f;
            if (Time.unscaledTime > _nextBlink + 0.12f) _nextBlink = Time.unscaledTime + Random.Range(2.5f, 5f);
            var eyeScale = new Vector3(1f, blink ? 0.1f : 1f, 1f);
            _leftEye.localScale = _rightEye.localScale = eyeScale;
            var look = Listening ? 0.06f : 0f;
            _leftEye.anchoredPosition = _rightEye.anchoredPosition = new Vector2(0f, look * _mouth.sizeDelta.x * 3f);
        }
    }
}
