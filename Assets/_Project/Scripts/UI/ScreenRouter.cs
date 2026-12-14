using System;
using System.Collections.Generic;
using DharohAR.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DharohAR.UI
{
    /// <summary>
    /// One per scene. Owns the canvas and a stack of screens; Android Back (Escape) pops the stack.
    /// </summary>
    public class ScreenRouter : MonoBehaviour
    {
        readonly Dictionary<Type, ScreenBase> _screens = new Dictionary<Type, ScreenBase>();
        readonly Stack<(ScreenBase screen, object args)> _stack = new Stack<(ScreenBase, object)>();
        RectTransform _safe;
        string _language;

        public Canvas Canvas { get; private set; }
        /// <summary>Layer above screens for things like captions and toasts.</summary>
        public RectTransform Overlay { get; private set; }
        /// <summary>Back pressed with only the root screen left.</summary>
        public event Action RootBack;

        public ScreenBase Current => _stack.Count > 0 ? _stack.Peek().screen : null;

        public static ScreenRouter Create(string name)
        {
            var canvas = UiKit.CreateCanvas(name);
            var router = canvas.gameObject.AddComponent<ScreenRouter>();
            router.Canvas = canvas;
            router._safe = UiKit.Rect("Safe", canvas.transform);
            UiKit.FitSafeArea(router._safe);
            router.Overlay = UiKit.Rect("Overlay", canvas.transform);
            UiKit.FitSafeArea(router.Overlay);
            return router;
        }

        void OnEnable()
        {
            _language = AppState.Language;
            AppState.Changed += OnAppStateChanged;
        }

        void OnDisable() => AppState.Changed -= OnAppStateChanged;

        public T Register<T>() where T : ScreenBase
        {
            if (_screens.TryGetValue(typeof(T), out var existing)) return (T)existing;
            var rt = UiKit.Rect(typeof(T).Name, _safe).Stretch();
            var screen = rt.gameObject.AddComponent<T>();
            screen.Init(this);
            rt.gameObject.SetActive(false);
            _screens[typeof(T)] = screen;
            Overlay.SetAsLastSibling();
            return screen;
        }

        public T Get<T>() where T : ScreenBase => Register<T>();

        /// <summary>Shows a screen on top of the stack.</summary>
        public T Push<T>(object args = null) where T : ScreenBase
        {
            var screen = Register<T>();
            if (_stack.Count > 0) _stack.Peek().screen.Hide();
            _stack.Push((screen, args));
            screen.Show(args);
            return screen;
        }

        /// <summary>Replaces the whole stack with one screen.</summary>
        public T SetRoot<T>(object args = null) where T : ScreenBase
        {
            while (_stack.Count > 0) _stack.Pop().screen.Hide();
            return Push<T>(args);
        }

        public void Back()
        {
            var current = Current;
            if (current != null && current.HandleBack()) return;
            if (_stack.Count <= 1)
            {
                RootBack?.Invoke();
                return;
            }
            _stack.Pop().screen.Hide();
            var (screen, args) = _stack.Peek();
            screen.Show(args);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Back();
        }

        /// <summary>Rebuilds every screen (after a setting that changes how screens look).</summary>
        public void Refresh()
        {
            foreach (var screen in _screens.Values) screen.Rebuild();
        }

        void OnAppStateChanged()
        {
            if (_language == AppState.Language) return;
            _language = AppState.Language;
            foreach (var screen in _screens.Values) screen.Rebuild();
        }
    }
}
