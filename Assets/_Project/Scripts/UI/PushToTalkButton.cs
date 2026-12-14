using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DharohAR.UI
{
    /// <summary>Raises Pressed on touch down and Released on lift (or when the finger slides off and lifts).</summary>
    public class PushToTalkButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public event Action Pressed;
        public event Action Released;
        public bool IsHeld { get; private set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsHeld) return;
            IsHeld = true;
            Pressed?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!IsHeld) return;
            IsHeld = false;
            Released?.Invoke();
        }

        void OnDisable()
        {
            if (!IsHeld) return;
            IsHeld = false;
            Released?.Invoke();
        }
    }
}
