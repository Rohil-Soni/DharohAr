using System;
using System.Collections.Generic;
using System.Linq;
using DharohAR.Content;
using DharohAR.Core;
using DharohAR.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DharohAR.Guide
{
    /// <summary>
    /// On-site guide (Home scene). POIs sorted by distance with a bearing arrow; a POI's narration plays
    /// once per visit on arrival; pause and skip. Location runs only while this screen is open.
    /// Args: site id.
    /// </summary>
    public class GuideScreen : ScreenBase
    {
        class Row
        {
            public PoiInfo Poi;
            public RectTransform Root;
            public RectTransform Arrow;
            public TextMeshProUGUI Distance;
            public TextMeshProUGUI Title;
        }

        readonly List<Row> _rows = new List<Row>();
        readonly AutoPlayQueue _autoPlay = new AutoPlayQueue();
        RectTransform _body;
        RectTransform _list;
        RectTransform _extras;
        TextMeshProUGUI _title;
        TextMeshProUGUI _status;
        GameObject _nowPlaying;
        TextMeshProUGUI _nowTitle;
        Button _pause;
        SiteManifest _manifest;
        GeofenceMonitor _monitor;
        ILocationSource _source;
        string _siteId;
        float _nextRefresh;
        bool _active;

        /// <summary>Later phases add actions for the open site here (quiz, passport).</summary>
        public static event Action<GuideScreen, RectTransform, SiteManifest> ExtraActions;

        protected override void Build()
        {
            _body = UiKitScreens.Page(transform, "", () => Router.Back(), out var header);
            foreach (var t in header.GetComponentsInChildren<TextMeshProUGUI>())
                if (t.name == "Title") _title = t;
            _status = UiKitScreens.Paragraph(_body, "", UiKit.BodySize * 0.85f, UiKit.TextSecondary);

            var now = UiKit.Panel("NowPlaying", _body, UiKit.Surface);
            _nowPlaying = now.gameObject;
            UiKit.Column(now.transform, 12f, 24f);
            _nowTitle = UiKit.Text("Title", now.transform, "", UiKit.BodySize, TextAlignmentOptions.Left, UiKit.Accent);
            var controls = UiKit.Rect("Controls", now.transform);
            controls.gameObject.AddComponent<LayoutElement>().preferredHeight = UiKit.TouchTarget;
            UiKit.Row(controls);
            _pause = UiKit.Button("Pause", controls, L.Get("tour.pause"), () => NarrationPlayer.Instance.TogglePause(), primary: false);
            UiKit.Button("Skip", controls, L.Get("guide.skip"), Skip, primary: false);
            _nowPlaying.SetActive(false);

            _list = UiKit.Rect("List", _body);
            UiKit.Column(_list, 16f, 0f);
            _list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _extras = UiKit.Rect("Extras", _body);
            UiKit.Column(_extras, 16f, 0f);
            _extras.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _rows.Clear();
        }

        protected override void OnShow(object args)
        {
            _siteId = args as string;
            _ = Open();
        }

        async System.Threading.Tasks.Task Open()
        {
            try
            {
                _manifest = await ContentService.Provider.GetManifestAsync(_siteId, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                Log.Warn("Guide", e.Message);
                if (this != null) _status.text = L.Get("ar.error");
                return;
            }
            if (this == null || !isActiveAndEnabled) return;
            AppState.SetSite(_siteId);
            AppState.SetMode(AppMode.OnSiteGuide);
            _title.text = L.Of(_manifest.Name);
            BuildRows();
            for (var i = _extras.childCount - 1; i >= 0; i--) Destroy(_extras.GetChild(i).gameObject);
            ExtraActions?.Invoke(this, _extras, _manifest);
            FakeLocationPanel.Build(_extras, _manifest);

            PermissionScreen.Ensure(Router, AppPermission.FineLocation, "perm.location.title", "perm.location.body", granted =>
            {
                if (this == null) return;
                if (granted) StartTracking();
                else _status.text = L.Get("guide.noLocation");
            });
        }

        void BuildRows()
        {
            foreach (var r in _rows)
                if (r.Root != null) Destroy(r.Root.gameObject);
            _rows.Clear();
            foreach (var poi in _manifest.Pois)
            {
                var p = poi;
                var btn = UiKit.Button("Poi_" + p.Id, _list, "", () => PlayPoi(p, manual: true), primary: false);
                var le = btn.GetComponent<LayoutElement>();
                le.preferredHeight = le.minHeight = 170f;
                var label = btn.GetComponentInChildren<TextMeshProUGUI>();
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.fontStyle = FontStyles.Normal;
                label.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(150f, 12f), new Vector2(-220f, -12f));

                var arrowGo = UiKit.Rect("Arrow", btn.transform);
                arrowGo.anchorMin = arrowGo.anchorMax = new Vector2(0f, 0.5f);
                arrowGo.anchoredPosition = new Vector2(75f, 0f);
                arrowGo.sizeDelta = new Vector2(70f, 90f);
                var arrow = arrowGo.gameObject.AddComponent<ArrowGraphic>();
                arrow.color = UiKit.Accent;
                arrow.raycastTarget = false;

                var dist = UiKit.Text("Distance", btn.transform, "", UiKit.BodySize * 0.9f, TextAlignmentOptions.MidlineRight);
                dist.rectTransform.Anchor(new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-210f, 0f), new Vector2(-24f, 0f));

                _rows.Add(new Row { Poi = p, Root = (RectTransform)btn.transform, Arrow = arrowGo, Distance = dist, Title = label });
            }
            RefreshRows();
        }

        void StartTracking()
        {
            if (_active) return;
            _monitor = new GeofenceMonitor(_manifest);
            _monitor.SiteEntered += OnSiteEntered;
            _monitor.SiteExited += OnSiteExited;
            _monitor.PoiArrived += OnPoiArrived;
            _source = LocationServices.Source;
            _source.Updated += OnFix;
            _source.StatusChanged += OnStatus;
            NarrationPlayer.Instance.Finished += OnNarrationFinished;
            NarrationPlayer.Instance.StateChanged += RefreshNowPlaying;
            LocationServices.SourceChanged += OnSourceChanged;
            _active = true;
            _source.StartUpdates();
            LocationServices.Compass.StartUpdates();
            OnStatus(_source.Status);
            if (_source.Latest.HasValue) OnFix(_source.Latest.Value);
        }

        void StopTracking()
        {
            if (!_active) return;
            _active = false;
            LocationServices.SourceChanged -= OnSourceChanged;
            if (_source != null)
            {
                _source.Updated -= OnFix;
                _source.StatusChanged -= OnStatus;
                _source.StopUpdates();
            }
            LocationServices.Compass.StopUpdates();
            var player = NarrationPlayer.Existing;
            if (player != null)
            {
                player.Finished -= OnNarrationFinished;
                player.StateChanged -= RefreshNowPlaying;
                player.Stop();
            }
        }

        void OnSourceChanged()
        {
            StopTracking();
            StartTracking();
        }

        protected override void OnHide()
        {
            StopTracking();
            if (AppState.Mode == AppMode.OnSiteGuide) AppState.SetMode(AppMode.Home);
        }

        void OnDestroy() => StopTracking();

        void OnApplicationPause(bool paused)
        {
            // Narration auto-plays in the foreground only.
            if (paused && NarrationPlayer.Existing != null) NarrationPlayer.Existing.Pause();
        }

        void OnFix(GeoFix fix)
        {
            _monitor.Update(fix);
            UpdateStatus();
        }

        void OnStatus(LocationStatus status) => UpdateStatus();

        void UpdateStatus()
        {
            if (_status == null || _source == null) return;
            var status = _source.Status;
            string text;
            if (status == LocationStatus.Running && _monitor.LastFix.HasValue)
            {
                text = _monitor.InsideSite
                    ? L.Format("guide.atSite", L.Of(_manifest.Name))
                    : L.Format("guide.awayFromSite", FormatDistance(_monitor.DistanceToSite ?? 0));
                if (LocationServices.UsingFake) text += " (fake)";
            }
            else
            {
                text = L.Get("guide.status." + status.ToString().ToLowerInvariant());
            }
            _status.text = text;
        }

        void OnSiteEntered()
        {
            GuideEvents.RaiseSiteVisited(_siteId, VisitMethod.Geo);
            UpdateStatus();
        }

        void OnSiteExited()
        {
            _autoPlay.Reset();
            UpdateStatus();
        }

        void OnPoiArrived(PoiInfo poi)
        {
            GuideEvents.RaisePoiArrived(_siteId, poi.Id);
            var busy = NarrationPlayer.Instance.Current != null;
            var play = _autoPlay.OnArrived(poi.Id, busy);
            if (play != null) PlayPoi(poi, manual: false);
        }

        void OnNarrationFinished(NarrationItem item)
        {
            var next = _autoPlay.OnFinished();
            if (next != null) PlayPoi(_manifest.FindPoi(next), manual: false);
        }

        void PlayPoi(PoiInfo poi, bool manual)
        {
            if (poi == null) return;
            if (manual) _autoPlay.MarkPlayed(poi.Id);
            NarrationPlayer.Instance.Play(TourOverlayScreen.NarrationFor(poi, _siteId, showCaption: true));
            AppState.SetPoi(poi.Id);
        }

        void Skip()
        {
            var player = NarrationPlayer.Instance;
            var item = player.Current;
            player.Stop();
            OnNarrationFinished(item);
        }

        void RefreshNowPlaying()
        {
            if (_nowPlaying == null) return;
            var player = NarrationPlayer.Existing;
            var item = player != null ? player.Current : null;
            _nowPlaying.SetActive(item != null);
            if (item == null) return;
            _nowTitle.text = L.Format("guide.nowPlaying", L.Of(_manifest.FindPoi(item.Id)?.Title));
            _pause.SetLabel(L.Get(player.State == NarrationState.Paused ? "tour.resume" : "tour.pause"));
        }

        void Update()
        {
            if (_rows.Count == 0) return;
            var heading = LocationServices.Compass.Heading;
            foreach (var r in _rows)
            {
                var bearing = _monitor?.BearingTo(r.Poi);
                r.Arrow.gameObject.SetActive(bearing.HasValue);
                if (bearing.HasValue) r.Arrow.localRotation = Quaternion.Euler(0, 0, -(float)(bearing.Value - heading));
            }
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 1f;
            RefreshRows();
        }

        void RefreshRows()
        {
            var ordered = _rows.OrderBy(r => _monitor?.DistanceTo(r.Poi) ?? double.MaxValue).ToList();
            for (var i = 0; i < ordered.Count; i++)
            {
                var r = ordered[i];
                r.Root.SetSiblingIndex(i);
                var d = _monitor?.DistanceTo(r.Poi);
                var here = _monitor != null && _monitor.IsAt(r.Poi.Id);
                r.Distance.text = here ? L.Get("guide.here") : d.HasValue ? FormatDistance(d.Value) : "–";
                var check = _autoPlay.HasPlayed(r.Poi.Id) ? $"  <color=#F28C1F>· {L.Get("guide.heard")}</color>" : "";
                r.Title.text = $"<b>{L.Of(r.Poi.Title)}</b>{check}";
            }
        }

        static string FormatDistance(double m) => m < 1000 ? $"{m:F0} m" : $"{m / 1000:F1} km";
    }
}
