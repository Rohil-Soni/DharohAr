using System;

namespace DharohAR.Core
{
    /// <summary>Speaks text on the device when there is no recorded audio (guide answers).</summary>
    public interface ITextToSpeech
    {
        bool Ready { get; }
        /// <summary>Raised with the utterance id when speaking finishes (or fails).</summary>
        event Action<string> Done;
        bool Speak(string text, string languageTag, string utteranceId);
        void Stop();
    }
}
