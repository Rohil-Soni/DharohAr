using DharohAR.AR;
using DharohAR.Content;
using DharohAR.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DharohAR.UI
{
    /// <summary>AR overlay once the model is placed: top bar (back, reset, language) and the tour card
    /// (step, title, text, previous/next). Args: <see cref="ArTourContext"/>.</summary>
    public class TourOverlayScreen : ScreenBase
    {
        ArTourContext Context => Args as ArTourContext;
        TextMeshProUGUI _hint;
        TextMeshProUGUI _step;
        TextMeshProUGUI _title;
        TextMeshProUGUI _text;
        ScrollRect _textScroll;
        Button _prev;
        Button _next;

        protected RectTransform Card { get; private set; }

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

            var card = UiKit.Panel("Card", transform, UiKit.Surface);
            Card = card.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(UiKit.Padding, UiKit.Padding), new Vector2(-UiKit.Padding, UiKit.Padding + 640f));
            var col = UiKit.Column(card.transform, 16f, 32f);
            col.childForceExpandHeight = false;

            _step = UiKit.Text("Step", card.transform, "", UiKit.BodySize * 0.75f, TextAlignmentOptions.Left, UiKit.Accent);
            _title = UiKit.Text("Title", card.transform, "", UiKit.TitleSize * 0.65f);
            _title.fontStyle = FontStyles.Bold;
            var textArea = UiKit.Rect("TextArea", card.transform);
            textArea.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var content = UiKit.ScrollColumn("Scroll", textArea, out _textScroll);
            ((RectTransform)content.parent).Stretch();
            content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            _text = UiKitScreens.Paragraph(content, "", UiKit.BodySize * 0.9f, UiKit.TextSecondary);

            BuildControls(card.transform);

            var nav = UiKit.Rect("Nav", card.transform);
            nav.gameObject.AddComponent<LayoutElement>().preferredHeight = UiKit.TouchTarget;
            UiKit.Row(nav);
            _prev = UiKit.Button("Prev", nav, L.Get("tour.prev"), () => Context?.Tour.Previous(), primary: false);
            _next = UiKit.Button("Next", nav, L.Get("tour.next"), () => Context?.Tour.Next());
        }

        /// <summary>Extra rows between the text and the navigation (narration, era slider).</summary>
        protected virtual void BuildControls(Transform card) { }

        protected override void OnShow(object args)
        {
            if (_hint != null) Destroy(_hint.transform.parent.gameObject, 6f);
            if (Context?.Tour == null) return;
            Context.Tour.PoiChanged += ShowPoi;
            ShowPoi(Context.Tour.CurrentPoi);
        }

        protected override void OnHide()
        {
            if (Context?.Tour != null) Context.Tour.PoiChanged -= ShowPoi;
        }

        protected virtual void ShowPoi(PoiInfo poi)
        {
            var seq = Context.Tour.Sequence;
            _step.text = seq == null ? "" : L.Format("tour.step", seq.Index + 1, seq.Count);
            _title.text = poi == null ? "" : L.Of(poi.Title);
            _text.text = poi == null ? "" : L.Of(poi.Text);
            _textScroll.verticalNormalizedPosition = 1f;
            _prev.interactable = seq != null && seq.HasPrevious;
            _next.interactable = seq != null && seq.HasNext;
        }
    }
}
