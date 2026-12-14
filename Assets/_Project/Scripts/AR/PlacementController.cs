using System;
using System.Collections.Generic;
using DharohAR.Core;
using DharohAR.UI;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace DharohAR.AR
{
    /// <summary>
    /// Places one model on a detected plane and lets the visitor move (one-finger drag), rotate (two-finger twist),
    /// scale (pinch) and reset it. The model is held by an ARAnchor; touches that start over UI are ignored.
    /// </summary>
    public class PlacementController : MonoBehaviour
    {
        [SerializeField] ARRaycastManager raycastManager;
        [SerializeField] ARAnchorManager anchorManager;
        [SerializeField] Camera arCamera;

        static readonly List<ARRaycastHit> Hits = new List<ARRaycastHit>();

        /// <summary>Raised when the model is placed for the first time after a reset.</summary>
        public event Action<Transform> Placed;
        /// <summary>Raised when placement is cleared.</summary>
        public event Action Cleared;
        /// <summary>Optional: return true to consume a tap before placement sees it (e.g. a hotspot hit).</summary>
        public Func<Vector2, bool> TapInterceptor;

        public Transform Root { get; private set; }
        public bool IsPlaced => _anchor != null;

        ARAnchor _anchor;
        float _defaultScale = 0.05f;
        bool _gestureOverUi;
        bool _dragging;
        bool _multiTouch;
        float _lastTwistAngle;
        float _lastPinchDistance;
        Vector2 _tapStart;
        double _tapStartTime;

        const float TapMaxMovePixels = 30f;
        const double TapMaxSeconds = 0.35;

        public void Configure(ARRaycastManager raycasts, ARAnchorManager anchors, Camera cam)
        {
            raycastManager = raycasts;
            anchorManager = anchors;
            arCamera = cam;
        }

        /// <summary>Sets the scale used on first placement and on reset (from the site manifest).</summary>
        public void SetDefaultScale(float scale)
        {
            var cfg = AppConfig.Instance;
            _defaultScale = Mathf.Clamp(scale, cfg.minScale, cfg.maxScale);
            if (Root != null && !IsPlaced) Root.localScale = Vector3.one * _defaultScale;
        }

        void Awake()
        {
            Root = new GameObject("Monument").transform;
            Root.localScale = Vector3.one * _defaultScale;
            Root.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            EnhancedTouchSupport.Enable();
        }

        void OnDisable()
        {
            EnhancedTouchSupport.Disable();
        }

        void Update()
        {
            var touches = Touch.activeTouches;
            if (touches.Count == 0)
            {
                _dragging = false;
                _multiTouch = false;
                return;
            }

            var first = touches[0];
            if (first.phase == UnityEngine.InputSystem.TouchPhase.Began && touches.Count == 1)
            {
                _gestureOverUi = UiHitTest.IsOverUi(first.screenPosition);
                _tapStart = first.screenPosition;
                _tapStartTime = first.startTime;
                _dragging = false;
                _multiTouch = false;
            }
            if (_gestureOverUi) return;

            if (touches.Count >= 2)
            {
                HandleTwoFingers(touches[0], touches[1]);
                return;
            }

            if (_multiTouch) return; // wait until all fingers lift after a two-finger gesture

            switch (first.phase)
            {
                case UnityEngine.InputSystem.TouchPhase.Moved:
                    if (IsPlaced && (_dragging || Vector2.Distance(first.screenPosition, _tapStart) > TapMaxMovePixels))
                        Drag(first.screenPosition);
                    break;
                case UnityEngine.InputSystem.TouchPhase.Ended:
                    if (_dragging) EndDrag();
                    else if (first.time - _tapStartTime <= TapMaxSeconds) Tap(first.screenPosition);
                    break;
                case UnityEngine.InputSystem.TouchPhase.Canceled:
                    if (_dragging) EndDrag();
                    break;
            }
        }

        void Tap(Vector2 screenPosition)
        {
            if (TapInterceptor != null && TapInterceptor(screenPosition)) return;
            if (IsPlaced) return;
            if (!TryHitPlane(screenPosition, out var hit)) return;
            var pose = FacingCamera(hit.pose);
            _anchor = CreateAnchor(hit, pose);
            if (_anchor == null) return;
            Root.SetParent(_anchor.transform, false);
            Root.localPosition = Vector3.zero;
            Root.localRotation = Quaternion.identity;
            Root.localScale = Vector3.one * _defaultScale;
            Root.gameObject.SetActive(true);
            Log.Info("Placement", $"Placed at {pose.position}");
            Placed?.Invoke(Root);
        }

        void Drag(Vector2 screenPosition)
        {
            if (!TryHitPlane(screenPosition, out var hit)) return;
            _dragging = true;
            Root.position = hit.pose.position;
        }

        void EndDrag()
        {
            _dragging = false;
            if (!TryHitPlane(arCamera.WorldToScreenPoint(Root.position), out var hit)) return;
            Reanchor(hit, new Pose(Root.position, Root.rotation));
        }

        void HandleTwoFingers(Touch a, Touch b)
        {
            if (!IsPlaced) return;
            var delta = b.screenPosition - a.screenPosition;
            var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            var distance = delta.magnitude;
            if (!_multiTouch || a.phase == UnityEngine.InputSystem.TouchPhase.Began ||
                b.phase == UnityEngine.InputSystem.TouchPhase.Began)
            {
                _multiTouch = true;
                _dragging = false;
                _lastTwistAngle = angle;
                _lastPinchDistance = distance;
                return;
            }

            var twist = Mathf.DeltaAngle(_lastTwistAngle, angle);
            Root.Rotate(Vector3.up, -twist, Space.Self);
            _lastTwistAngle = angle;

            if (_lastPinchDistance > 1f && distance > 1f)
            {
                var cfg = AppConfig.Instance;
                var scale = Mathf.Clamp(Root.localScale.x * (distance / _lastPinchDistance), cfg.minScale, cfg.maxScale);
                Root.localScale = Vector3.one * scale;
            }
            _lastPinchDistance = distance;
        }

        /// <summary>Removes the model from the world so the next tap places it again.</summary>
        public void ResetPlacement()
        {
            Root.SetParent(null, false);
            Root.gameObject.SetActive(false);
            Root.localScale = Vector3.one * _defaultScale;
            Root.rotation = Quaternion.identity;
            if (_anchor != null) Destroy(_anchor.gameObject);
            _anchor = null;
            _dragging = false;
            _multiTouch = false;
            Cleared?.Invoke();
        }

        bool TryHitPlane(Vector2 screenPosition, out ARRaycastHit hit)
        {
            hit = default;
            if (raycastManager == null) return false;
            if (!raycastManager.Raycast(screenPosition, Hits, TrackableType.PlaneWithinPolygon)) return false;
            hit = Hits[0];
            return true;
        }

        Pose FacingCamera(Pose pose)
        {
            if (arCamera == null) return pose;
            var toCamera = arCamera.transform.position - pose.position;
            toCamera.y = 0f;
            if (toCamera.sqrMagnitude < 1e-4f) return pose;
            // The model's front (+Z, where the gate is) faces the visitor.
            return new Pose(pose.position, Quaternion.LookRotation(toCamera.normalized, Vector3.up));
        }

        ARAnchor CreateAnchor(ARRaycastHit hit, Pose pose)
        {
            if (anchorManager == null) return null;
            if (hit.trackable is ARPlane plane)
                return anchorManager.AttachAnchor(plane, pose);
            var go = new GameObject("Anchor");
            go.transform.SetPositionAndRotation(pose.position, pose.rotation);
            return go.AddComponent<ARAnchor>();
        }

        void Reanchor(ARRaycastHit hit, Pose pose)
        {
            var next = CreateAnchor(hit, pose);
            if (next == null) return;
            var old = _anchor;
            _anchor = next;
            Root.SetParent(next.transform, true);
            if (old != null) Destroy(old.gameObject);
        }
    }
}
