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

        /// <summary>Later phases add top-bar buttons here (the voice guide).</summary>
        public static event System.Action<TourOverlayScreen, RectTransform, ArTourContext> ExtraTopBar;

        protected override void Build()
        {
            var top = UiKit.Rect("TopBar", transform).Anchor(new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(UiKit.Padding, -UiKit.TouchTarget - UiKit.Padding), new Vector2(-UiKit.Padding, -UiKit.Padding));
            UiKit.Row(top);
            UiKit.Button("Back", top, L.Get("common.back"), () => Router.Back(), primary: false);
            UiKit.Button("Reset", top, L.Get("ar.reset"), () => Context?.Placement.ResetPlacement(), primary: false);
            UiKit.Button("Language", top, L.Get("settings.lang." + Preferences.NextLanguage()),
                () => Preferences.SetLanguage(Preferences.NextLanguage()), primary: false);
            ExtraTopBar?.Invoke(this, top, Context);

            var hintBg = UiKit.Panel("Hint", transform, UiKit.Scrim);
            hintBg.raycastTarget = false;
            hintBg.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(UiKit.Padding, -UiKit.TouchTarget - UiKit.Padding - 110f),
                new Vector2(-UiKit.Padding, -UiKit.TouchTarget - UiKit.Padding - 16f));
            _hint = UiKit.Text("Text", hintBg.transform, L.Get("ar.gestures"), UiKit.BodySize * 0.8f, TextAlignmentOptions.Center);
            _hint.rectTransform.Stretch(8f);

            var card = UiKit.Panel("Card", transform, UiKit.Surface);
            Card = card.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(UiKit.Padding, UiKit.Padding), new Vector2(-UiKit.Padding, UiKit.Padding + 900f));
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

        Button _listen;
        Slider _progress;
        bool _settingProgress;

        void BuildControls(Transform card)
        {
            var row = UiKit.Rect("Narration", card);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = UiKit.TouchTarget * 0.8f;
            var h = UiKit.Row(row);
            h.childForceExpandWidth = false;
            _listen = UiKit.Button("Listen", row, L.Get("tour.play"), ToggleNarration, primary: false);
            _listen.GetComponent<LayoutElement>().preferredWidth = 300f;
            _progress = UiKit.Slider("Progress", row, 0f, 1f, false);
            _progress.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _progress.onValueChanged.AddListener(v =>
            {
                if (!_settingProgress) NarrationPlayer.Instance.Seek(v);
            });

            _eraLabel = UiKit.Text("EraLabel", card, "", UiKit.BodySize * 0.8f, TextAlignmentOptions.Left, UiKit.TextPrimary);
            _eraSlider = UiKit.Slider("EraSlider", card, 0f, 1f, true);
            _eraSlider.onValueChanged.AddListener(v =>
            {
                var eras = Context?.Manifest?.Model.Eras;
                if (_settingEra || eras == null) return;
                var i = Mathf.Clamp(Mathf.RoundToInt(v), 0, eras.Count - 1);
                Context.Eras.SwitchTo(eras[i].Id);
            });
            _eraSource = UiKit.Text("EraSource", card, "", UiKit.BodySize * 0.6f, TextAlignmentOptions.Left, UiKit.TextSecondary);
        }

        TextMeshProUGUI _eraLabel;
        TextMeshProUGUI _eraSource;
        Slider _eraSlider;
        bool _settingEra;

        void ShowEra(EraInfo era)
        {
            var eras = Context?.Manifest?.Model.Eras;
            var show = era != null && eras != null && eras.Count > 1;
            _eraLabel.gameObject.SetActive(show);
            _eraSlider.gameObject.SetActive(show);
            _eraSource.gameObject.SetActive(show && era.Source != null);
            if (!show) return;
            var year = era.YearLabel != null ? " · " + L.Of(era.YearLabel) : "";
            _eraLabel.text = $"{L.Get("tour.era")}: <b>{L.Of(era.Label)}</b>{year}";
            _eraSource.text = era.Source != null ? L.Format("tour.source", L.Of(era.Source)) : "";
            _settingEra = true;
            _eraSlider.maxValue = eras.Count - 1;
            _eraSlider.value = eras.IndexOf(era);
            _settingEra = false;
        }

        void ToggleNarration()
        {
            var player = NarrationPlayer.Instance;
            var poi = Context?.Tour?.CurrentPoi;
            if (poi == null) return;
            if (player.Current != null && player.Current.Id == poi.Id) player.TogglePause();
            else player.Play(NarrationFor(poi, Context.SiteId));
        }

        /// <summary>Narration for a POI in the current language. Audio only if recorded in that language.</summary>
        public static NarrationItem NarrationFor(PoiInfo poi, string siteId, bool showCaption = false)
        {
            var lang = AppState.Language;
            var audio = poi.Audio != null && poi.Audio.Has(lang)
                ? ContentService.Provider.ResolveAsset(siteId, poi.Audio[lang])
                : null;
            return new NarrationItem { Id = poi.Id, Text = L.Of(poi.Text), AudioUri = audio, ShowCaption = showCaption };
        }

        void Update()
        {
            if (_listen == null) return;
            var player = NarrationPlayer.Instance;
            var poiId = Context?.Tour?.CurrentPoi?.Id;
            var mine = player.Current != null && player.Current.Id == poiId;
            var key = !mine ? "tour.play" : player.State == NarrationState.Paused ? "tour.resume" : "tour.pause";
            _listen.SetLabel(L.Get(key));
            _settingProgress = true;
            _progress.value = mine ? player.Normalized : 0f;
            _settingProgress = false;
        }

        protected override void OnShow(object args)
        {
            if (_hint != null) Destroy(_hint.transform.parent.gameObject, 6f);
            if (Context?.Tour == null) return;
            Context.Eras.EraChanged += ShowEra;
            ShowEra(Context.Eras.CurrentEra);
            Context.Tour.PoiChanged += ShowPoi;
            ShowPoi(Context.Tour.CurrentPoi);
        }

        protected override void OnHide()
        {
            if (NarrationPlayer.Existing != null) NarrationPlayer.Existing.Stop();
            if (Context?.Tour != null) Context.Tour.PoiChanged -= ShowPoi;
            if (Context?.Eras != null) Context.Eras.EraChanged -= ShowEra;
        }

        void ShowPoi(PoiInfo poi)
        {
            var player = NarrationPlayer.Instance;
            if (player.Current != null && (poi == null || player.Current.Id != poi.Id)) player.Stop();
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
