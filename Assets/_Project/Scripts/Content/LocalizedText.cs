using System.Collections.Generic;

namespace DharohAR.Content
{
    /// <summary>Language code → text. Falls back to English, then to any language present.</summary>
    public class LocalizedText : Dictionary<string, string>
    {
        public const string Fallback = "en";

        public LocalizedText() { }

        public LocalizedText(string en)
        {
            this[Fallback] = en;
        }

        public string Get(string language)
        {
            if (!string.IsNullOrEmpty(language) && TryGetValue(language, out var v) && !string.IsNullOrEmpty(v)) return v;
            if (TryGetValue(Fallback, out v) && !string.IsNullOrEmpty(v)) return v;
            foreach (var pair in this)
                if (!string.IsNullOrEmpty(pair.Value))
                    return pair.Value;
            return string.Empty;
        }

        public bool Has(string language) => TryGetValue(language, out var v) && !string.IsNullOrEmpty(v);
    }

    /// <summary>Language code → list (quiz options). Same fallback as <see cref="LocalizedText"/>.</summary>
    public class LocalizedList : Dictionary<string, List<string>>
    {
        public List<string> Get(string language)
        {
            if (!string.IsNullOrEmpty(language) && TryGetValue(language, out var v) && v != null && v.Count > 0) return v;
            if (TryGetValue(LocalizedText.Fallback, out v) && v != null && v.Count > 0) return v;
            foreach (var pair in this)
                if (pair.Value != null && pair.Value.Count > 0)
                    return pair.Value;
            return new List<string>();
        }
    }
}
