using System;
using System.Collections.Generic;
using DharohAR.Core;
using UnityEngine;

namespace DharohAR.Voice
{
    /// <summary>
    /// Android TextToSpeech (on device, offline) for answers without recorded audio. Not available in the
    /// editor; callers fall back to captions.
    /// </summary>
    public class DeviceTextToSpeech : MonoBehaviour, ITextToSpeech
    {
        const string BridgeClass = "com.babyops.dharohar.speech.TtsBridge";

        readonly Queue<Action> _mainThread = new Queue<Action>();
        readonly object _lock = new object();
        string _utterance;

        public bool Ready { get; private set; }
        public event Action<string> Done;

        void Awake()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var bridge = new AndroidJavaClass(BridgeClass);
                bridge.CallStatic("init", Activity(), new Listener(this));
            }
            catch (Exception e)
            {
                Log.Warn("TTS", "Text to speech unavailable: " + e.Message);
            }
#endif
        }

        public bool Speak(string text, string languageTag, string utteranceId)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Ready || string.IsNullOrWhiteSpace(text)) return false;
            using var bridge = new AndroidJavaClass(BridgeClass);
            _utterance = utteranceId;
            return bridge.CallStatic<bool>("speak", text, languageTag, utteranceId);
#else
            return false;
#endif
        }

        public void Stop()
        {
            _utterance = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            using var bridge = new AndroidJavaClass(BridgeClass);
            bridge.CallStatic("stop");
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

        static AndroidJavaObject Activity()
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            return player.GetStatic<AndroidJavaObject>("currentActivity");
        }

        sealed class Listener : AndroidJavaProxy
        {
            readonly DeviceTextToSpeech _owner;
            public Listener(DeviceTextToSpeech owner) : base(BridgeClass + "$Listener") => _owner = owner;

            void onInit(bool ok) => _owner.Post(() => _owner.Ready = ok);

            void onDone(string id) => _owner.Post(() =>
            {
                if (id == _owner._utterance) _owner.Done?.Invoke(id);
            });

            void onError(string id) => onDone(id);
        }
    }
}
