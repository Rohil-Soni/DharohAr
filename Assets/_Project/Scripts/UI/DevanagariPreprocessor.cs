using System.Text;
using TMPro;

namespace DharohAR.UI
{
    /// <summary>
    /// TextMeshPro draws characters in logical order and has no Indic shaping. The most visible error is the
    /// short-i matra (ि, U+093F), which must appear before its consonant cluster. This moves it there.
    /// Conjuncts still render with a visible halant; that's a known limitation (see HANDOFF.md).
    /// </summary>
    public sealed class DevanagariPreprocessor : ITextPreprocessor
    {
        public static readonly DevanagariPreprocessor Instance = new DevanagariPreprocessor();

        const char IMatra = 'ि';
        const char Halant = '्';
        const char Nukta = '़';

        public string PreprocessText(string text) => Reorder(text);

        public static string Reorder(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf(IMatra) < 0) return text;
            var sb = new StringBuilder(text);
            var inTag = false;
            for (var i = 0; i < sb.Length; i++)
            {
                var c = sb[i];
                if (c == '<') inTag = true;
                else if (c == '>') inTag = false;
                if (inTag || c != IMatra) continue;
                var start = ClusterStart(sb, i);
                if (start == i) continue;
                sb.Remove(i, 1);
                sb.Insert(start, IMatra);
            }
            return sb.ToString();
        }

        static int ClusterStart(StringBuilder sb, int matraIndex)
        {
            var j = matraIndex - 1;
            if (j >= 0 && sb[j] == Nukta) j--;
            if (j < 0 || !IsConsonant(sb[j])) return matraIndex;
            // Extend back over consonant + halant pairs (conjuncts like स्त).
            while (j >= 2 && sb[j - 1] == Halant && IsConsonant(sb[j - 2])) j -= 2;
            return j;
        }

        static bool IsConsonant(char c) => (c >= 'क' && c <= 'ह') || (c >= 'क़' && c <= 'य़');
    }
}
