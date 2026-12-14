using System;
using DharohAR.Content;
using UnityEngine;

namespace DharohAR.Voice
{
    /// <summary>The app's guide service and speech recognizer. Track A: offline guide.</summary>
    public static class VoiceServices
    {
        static IGuideService _guide;
        static AndroidSpeechToText _speech;

        public static IGuideService Guide
        {
            get => _guide ??= new OfflineGuideService(ContentService.Provider);
            set => _guide = value;
        }

        public static ISpeechToText Speech
        {
            get
            {
                if (_speech != null) return _speech;
                var go = new GameObject("SpeechToText");
                UnityEngine.Object.DontDestroyOnLoad(go);
                _speech = go.AddComponent<AndroidSpeechToText>();
                return _speech;
            }
        }

        /// <summary>One guide conversation per app run (Track B keeps the last turns per session).</summary>
        public static string SessionId { get; } = Guid.NewGuid().ToString("N");
    }
}
