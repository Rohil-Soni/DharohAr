using UnityEngine;

namespace DharohAR.Guide
{
    /// <summary>
    /// Process-wide location and compass. Builds use the device GPS; the editor uses a fake location,
    /// and development builds can switch to it from the guide's dev panel.
    /// </summary>
    public static class LocationServices
    {
        static GameObject _host;
        static LocationProvider _device;
        static CompassProvider _compass;
        static ILocationSource _source;

        public static FakeLocationSource Fake { get; } = new FakeLocationSource();
        public static bool FakeAllowed => Application.isEditor || Debug.isDebugBuild;
        public static bool UsingFake => _source == Fake;

        public static ILocationSource Source
        {
            get
            {
                EnsureHost();
                return _source ??= Application.isEditor ? Fake : _device;
            }
        }

        public static CompassProvider Compass
        {
            get
            {
                EnsureHost();
                return _compass;
            }
        }

        /// <summary>Switch between device and fake location (editor / dev builds only).</summary>
        public static void UseFake(bool fake)
        {
            if (!FakeAllowed) return;
            EnsureHost();
            var next = fake ? (ILocationSource)Fake : _device;
            if (next == _source) return;
            var running = _source != null && _source.Status != LocationStatus.Stopped;
            _source?.StopUpdates();
            _source = next;
            if (running) _source.StartUpdates();
            SourceChanged?.Invoke();
        }

        public static event System.Action SourceChanged;

        static void EnsureHost()
        {
            if (_host != null) return;
            _host = new GameObject("LocationServices");
            Object.DontDestroyOnLoad(_host);
            _device = _host.AddComponent<LocationProvider>();
            _compass = _host.AddComponent<CompassProvider>();
            if (_source != Fake) _source = null;
        }
    }
}
