using System;

namespace DharohAR.Voice
{
    public enum SpeechState
    {
        Idle,
        Listening,
        Done,
        Error
    }

    /// <summary>On-device speech to text. Events are raised on the Unity main thread.</summary>
    public interface ISpeechToText
    {
        bool IsAvailable { get; }
        SpeechState State { get; }
        /// <summary>Input level 0..1 while listening.</summary>
        float Level { get; }
        event Action<string> Partial;
        event Action<string> Final;
        event Action<string> Failed;
        /// <summary>Language tag such as en-IN or hi-IN.</summary>
        void StartListening(string languageTag);
        void StopListening();
        void Cancel();
    }

    public static class SpeechLanguages
    {
        public static string TagFor(string appLanguage) => appLanguage == "hi" ? "hi-IN" : "en-IN";
    }
}
