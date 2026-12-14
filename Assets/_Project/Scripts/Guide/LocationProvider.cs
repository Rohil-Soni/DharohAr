using System;
using DharohAR.Core;
using UnityEngine;

namespace DharohAR.Guide
{
    /// <summary>
    /// Device location through Unity's LocationService: start with a timeout, report accuracy, stop when
    /// the guide closes or the app goes to the background (and restart when it comes back).
    /// </summary>
    public class LocationProvider : MonoBehaviour, ILocationSource
    {
        const float DesiredAccuracyM = 5f;
        const float UpdateDistanceM = 1f;
        const float StartTimeoutSeconds = 20f;

        public LocationStatus Status { get; private set; } = LocationStatus.Stopped;
        public GeoFix? Latest { get; private set; }
        public event Action<GeoFix> Updated;
        public event Action<LocationStatus> StatusChanged;

        bool _wanted;
        float _startedAt;
        double _lastTimestamp;

        public void StartUpdates()
        {
            _wanted = true;
            if (Status == LocationStatus.Running || Status == LocationStatus.Starting) return;
            if (!AppPermissions.Has(AppPermission.FineLocation))
            {
                SetStatus(LocationStatus.Denied);
                return;
            }
            if (!Input.location.isEnabledByUser)
            {
                SetStatus(LocationStatus.Disabled);
                return;
            }
            Input.location.Start(DesiredAccuracyM, UpdateDistanceM);
            _startedAt = Time.unscaledTime;
            SetStatus(LocationStatus.Starting);
        }

        public void StopUpdates()
        {
            _wanted = false;
            Halt();
            SetStatus(LocationStatus.Stopped);
        }

        void Halt()
        {
            if (Input.location.status != LocationServiceStatus.Stopped) Input.location.Stop();
        }

        void Update()
        {
            if (Status != LocationStatus.Starting && Status != LocationStatus.Running) return;
            switch (Input.location.status)
            {
                case LocationServiceStatus.Initializing:
                    if (Time.unscaledTime - _startedAt > StartTimeoutSeconds)
                    {
                        Halt();
                        SetStatus(LocationStatus.TimedOut);
                    }
                    return;
                case LocationServiceStatus.Failed:
                    SetStatus(LocationStatus.Failed);
                    return;
                case LocationServiceStatus.Running:
                    if (Status != LocationStatus.Running) SetStatus(LocationStatus.Running);
                    var d = Input.location.lastData;
                    if (d.timestamp <= _lastTimestamp) return;
                    _lastTimestamp = d.timestamp;
                    var fix = new GeoFix(d.latitude, d.longitude, d.horizontalAccuracy, d.timestamp);
                    Latest = fix;
                    Updated?.Invoke(fix);
                    return;
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (!_wanted) return;
            if (paused)
            {
                Halt();
                SetStatus(LocationStatus.Stopped);
                _wanted = true;
            }
            else StartUpdates();
        }

        void OnDestroy() => Halt();

        void SetStatus(LocationStatus status)
        {
            if (Status == status) return;
            Status = status;
            Log.Info("Location", status.ToString());
            StatusChanged?.Invoke(status);
        }
    }
}
