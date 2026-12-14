using System;
using System.Collections.Generic;
using DharohAR.Core;
using UnityEngine;

namespace DharohAR.Voice
{
    /// <summary>
    /// C# side of the SpeechBridge Java plugin (Android SpeechRecognizer). Java callbacks arrive on the
    /// Android UI thread, so they're queued and raised from Update on the Unity main thread.
    /// </summary>
    public class AndroidSpeechToText : MonoBehaviour, ISpeechToText
    {
        const string BridgeClass = "com.babyops.dharohar.speech.SpeechBridge";

        readonly Queue<Action> _mainThread = new Queue<Action>();
        readonly object _lock = new object();
        bool? _available;

        public SpeechState State { get; private set; } = SpeechState.Idle;
        public float Level { get; private set; }
        public event Action<string> Partial;
        public event Action<string> Final;
        public event Action<string> Failed;

        public bool IsAvailable
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                if (_available.HasValue) return _available.Value;
                try
                {
                    using var bridge = new AndroidJavaClass(BridgeClass);
                    _available = bridge.CallStatic<bool>("isAvailable", Activity());
                }
                catch (Exception e)
                {
                    Log.Warn("Speech", "Speech recognition unavailable: " + e.Message);
                    _available = false;
                }
                return _available.Value;
#else
                return false;
#endif
            }
        }

        public void StartListening(string languageTag)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            State = SpeechState.Listening;
            Level = 0f;
            using var bridge = new AndroidJavaClass(BridgeClass);
            bridge.CallStatic("start", Activity(), languageTag, new Listener(this));
#else
            Fail("voice.err.device");
#endif
        }

        public void StopListening()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var bridge = new AndroidJavaClass(BridgeClass);
            bridge.CallStatic("stop", Activity());
#endif
        }

        public void Cancel()
        {
            State = SpeechState.Idle;
#if UNITY_ANDROID && !UNITY_EDITOR
            using var bridge = new AndroidJavaClass(BridgeClass);
            bridge.CallStatic("cancel", Activity());
#endif
        }

        void Update()
        {
            while (true)
            {
                Action a;
                lock (_lock)
                {
                    if (_mainThread.Count == 0) return;
                    a = _mainThread.Dequeue();
                }
                a();
            }
        }

        void Post(Action a)
        {
            lock (_lock) _mainThread.Enqueue(a);
        }

        void Fail(string message)
        {
            State = SpeechState.Error;
            Failed?.Invoke(message);
        }

        void OnDestroy() => Cancel();

        static AndroidJavaObject Activity()
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            return player.GetStatic<AndroidJavaObject>("currentActivity");
        }

        /// <summary>SpeechRecognizer error codes → message keys (see android.speech.SpeechRecognizer).</summary>
        public static string ErrorKey(int code) => code switch
        {
            7 => "voice.err.noMatch",       // ERROR_NO_MATCH
            6 => "voice.err.noMatch",       // ERROR_SPEECH_TIMEOUT
            9 => "voice.err.permission",    // ERROR_INSUFFICIENT_PERMISSIONS
            2 => "voice.err.network",       // ERROR_NETWORK
            1 => "voice.err.network",       // ERROR_NETWORK_TIMEOUT
            12 => "voice.err.language",     // ERROR_LANGUAGE_NOT_SUPPORTED
            13 => "voice.err.language",     // ERROR_LANGUAGE_UNAVAILABLE
            _ => "voice.err.generic"
        };

        sealed class Listener : AndroidJavaProxy
        {
            readonly AndroidSpeechToText _owner;

            public Listener(AndroidSpeechToText owner) : base(BridgeClass + "$Listener") => _owner = owner;

            void onReady() { }
            void onPartial(string text) => _owner.Post(() => _owner.Partial?.Invoke(text));
            void onLevel(float rmsDb) => _owner.Post(() => _owner.Level = Mathf.Clamp01((rmsDb + 2f) / 12f));
            void onEnd() { }

            void onResult(string text) => _owner.Post(() =>
            {
                if (_owner.State != SpeechState.Listening) return;
                _owner.State = SpeechState.Done;
                _owner.Level = 0f;
                _owner.Final?.Invoke(text);
            });

            void onError(int code) => _owner.Post(() =>
            {
                if (_owner.State != SpeechState.Listening) return;
                _owner.Level = 0f;
                _owner.Fail(ErrorKey(code));
            });
        }
    }
}
