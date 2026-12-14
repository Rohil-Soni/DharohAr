using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DharohAR.UI
{
    /// <summary>
    /// Builds uGUI elements in code with the app's look: high contrast, large touch targets, one accent colour.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Background = new Color(0.07f, 0.07f, 0.09f, 1f);
        public static readonly Color Surface = new Color(0.14f, 0.14f, 0.17f, 0.96f);
        public static readonly Color Accent = new Color(0.95f, 0.55f, 0.12f, 1f);
        public static readonly Color TextPrimary = Color.white;
        public static readonly Color TextSecondary = new Color(0.78f, 0.78f, 0.82f, 1f);
        public static readonly Color Scrim = new Color(0f, 0f, 0f, 0.55f);

        public const float TouchTarget = 132f;
        public const float BodySize = 44f;
        public const float TitleSize = 64f;
        public const float Padding = 40f;

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent != null ? parent.gameObject.layer : 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static RectTransform Anchor(this RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static Image Panel(string name, Transform parent, Color color)
        {
            var img = Rect(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, string text, float size = BodySize,
            TextAlignmentOptions align = TextAlignmentOptions.Left, Color? color = null)
        {
            var tmp = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color ?? TextPrimary;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            tmp.textPreprocessor = DevanagariPreprocessor.Instance;
            return tmp;
        }

        public static Button Button(string name, Transform parent, string label, Action onClick, bool primary = true)
        {
            var img = Panel(name, parent, primary ? Accent : Surface);
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            btn.colors = colors;
            var txt = Text("Label", img.transform, label, BodySize, TextAlignmentOptions.Center,
                primary ? Color.black : TextPrimary);
            txt.fontStyle = FontStyles.Bold;
            txt.rectTransform.Stretch(12f);
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.minHeight = TouchTarget;
            le.preferredHeight = TouchTarget;
            return btn;
        }

        public static void SetLabel(this Button button, string label)
        {
            var tmp = button.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null) tmp.text = label;
        }

        public static VerticalLayoutGroup Column(Transform target, float spacing = 24f, float padding = Padding)
        {
            var v = target.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            var p = Mathf.RoundToInt(padding);
            v.padding = new RectOffset(p, p, p, p);
            v.childControlHeight = true;
            v.childControlWidth = true;
            v.childForceExpandHeight = false;
            v.childForceExpandWidth = true;
            return v;
        }

        public static HorizontalLayoutGroup Row(Transform target, float spacing = 24f)
        {
            var h = target.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childControlHeight = true;
            h.childControlWidth = true;
            h.childForceExpandHeight = true;
            h.childForceExpandWidth = true;
            return h;
        }

        /// <summary>Vertical scroll view; returns the content transform (already a Column with fitter).</summary>
        public static RectTransform ScrollColumn(string name, Transform parent, out ScrollRect scroll)
        {
            var viewport = Rect(name, parent);
            var mask = viewport.gameObject.AddComponent<RectMask2D>();
            mask.enabled = true;
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            Column(content);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        /// <summary>Horizontal slider with a large handle.</summary>
        public static Slider Slider(string name, Transform parent, float min, float max, bool wholeNumbers)
        {
            var root = Rect(name, parent);
            root.gameObject.AddComponent<LayoutElement>().preferredHeight = 96f;
            var track = Panel("Track", root, new Color(1f, 1f, 1f, 0.18f));
            track.rectTransform.Anchor(new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(24, -8), new Vector2(-24, 8));
            var fillArea = Rect("FillArea", root).Anchor(new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(24, -8), new Vector2(-24, 8));
            var fill = Panel("Fill", fillArea, Accent);
            fill.rectTransform.sizeDelta = Vector2.zero;
            var handleArea = Rect("HandleArea", root).Anchor(Vector2.zero, Vector2.one, new Vector2(24, 0), new Vector2(-24, 0));
            var handle = Panel("Handle", handleArea, Color.white);
            handle.rectTransform.sizeDelta = new Vector2(56, 0);
            handle.rectTransform.anchorMin = new Vector2(0, 0.15f);
            handle.rectTransform.anchorMax = new Vector2(0, 0.85f);
            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = wholeNumbers;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            // Make the whole row hittable, not just the thin track.
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            return slider;
        }

        /// <summary>Single-line text field with a placeholder.</summary>
        public static TMP_InputField InputField(string name, Transform parent, string placeholder)
        {
            var bg = Panel(name, parent, Surface);
            bg.gameObject.AddComponent<LayoutElement>().preferredHeight = TouchTarget;
            var area = Rect("TextArea", bg.transform).Stretch(24f);
            area.gameObject.AddComponent<RectMask2D>();
            var ph = Text("Placeholder", area, placeholder, BodySize, TextAlignmentOptions.MidlineLeft, TextSecondary);
            ph.rectTransform.Stretch();
            ph.fontStyle = FontStyles.Italic;
            var text = Text("Text", area, "", BodySize, TextAlignmentOptions.MidlineLeft);
            text.rectTransform.Stretch();
            text.textWrappingMode = TextWrappingModes.NoWrap;
            var field = bg.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = area;
            field.textComponent = text;
            field.placeholder = ph;
            field.targetGraphic = bg;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.characterLimit = 300;
            field.fontAsset = text.font;
            return field;
        }

        /// <summary>Screen-space overlay canvas scaled for phones (1080x1920 reference, portrait).</summary>
        public static Canvas CreateCanvas(string name, int sortOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>Applies the device safe area to a full-screen rect.</summary>
        public static void FitSafeArea(RectTransform rt)
        {
            var safe = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            rt.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            rt.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
