using System;
using DharohAR.Core;
using UnityEngine;

namespace DharohAR.Guide
{
    /// <summary>
    /// Smoothed compass heading in degrees (0 = north, clockwise). True heading when location is running,
    /// otherwise magnetic. In the editor (or with <see cref="FakeHeading"/>) it reports the fake value.
    /// </summary>
    public class CompassProvider : MonoBehaviour
    {
        const float Smoothing = 8f;

        public float Heading { get; private set; }
        public bool Available { get; private set; }
        /// <summary>When set, overrides the sensor (editor / dev builds).</summary>
        public float? FakeHeading;

        bool _started;

        public void StartUpdates()
        {
            if (_started) return;
            _started = true;
            try
            {
                Input.compass.enabled = true;
            }
            catch (Exception e)
            {
                Log.Warn("Compass", "Compass unavailable: " + e.Message);
            }
        }

        public void StopUpdates()
        {
            if (!_started) return;
            _started = false;
            try
            {
                Input.compass.enabled = false;
            }
            catch (Exception)
            {
            }
        }

        void Update()
        {
            if (!_started) return;
            float target;
            if (FakeHeading.HasValue || Application.isEditor)
            {
                target = FakeHeading ?? 0f;
                Available = true;
            }
            else
            {
                try
                {
                    var c = Input.compass;
                    target = c.trueHeading > 0f ? c.trueHeading : c.magneticHeading;
                    Available = c.timestamp > 0;
                }
                catch (Exception)
                {
                    Available = false;
                    return;
                }
            }
            var delta = Mathf.DeltaAngle(Heading, target);
            Heading = Mathf.Repeat(Heading + delta * Mathf.Clamp01(Time.unscaledDeltaTime * Smoothing), 360f);
        }

        void OnDestroy() => StopUpdates();
    }
}
