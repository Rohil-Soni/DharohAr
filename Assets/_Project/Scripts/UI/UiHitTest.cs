using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DharohAR.UI
{
    /// <summary>
    /// True when a screen point is over a raycastable uGUI element. Works with the Input System UI module.
    /// </summary>
    public static class UiHitTest
    {
        static readonly List<RaycastResult> Results = new List<RaycastResult>();
        static PointerEventData _pointer;
        static EventSystem _pointerOwner;

        public static bool IsOverUi(Vector2 screenPosition)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            if (_pointer == null || _pointerOwner != es)
            {
                _pointer = new PointerEventData(es);
                _pointerOwner = es;
            }
            _pointer.position = screenPosition;
            Results.Clear();
            es.RaycastAll(_pointer, Results);
            return Results.Count > 0;
        }
    }
}
