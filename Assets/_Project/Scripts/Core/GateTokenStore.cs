using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace DharohAR.Core
{
    /// <summary>Latest gate QR token per site, kept unverified until the server can check it (Track B).</summary>
    public static class GateTokenStore
    {
        const string Key = "dharohar.gateTokens";
        static Dictionary<string, string> _tokens;

        static Dictionary<string, string> Tokens =>
            _tokens ??= JsonConvert.DeserializeObject<Dictionary<string, string>>(PlayerPrefs.GetString(Key, "{}"))
                        ?? new Dictionary<string, string>();

        public static void Save(string siteId, string token)
        {
            if (string.IsNullOrEmpty(siteId) || string.IsNullOrEmpty(token)) return;
            Tokens[siteId] = token;
            PlayerPrefs.SetString(Key, JsonConvert.SerializeObject(Tokens));
            PlayerPrefs.Save();
        }

        public static string Get(string siteId) => Tokens.TryGetValue(siteId, out var t) ? t : null;
    }
}
