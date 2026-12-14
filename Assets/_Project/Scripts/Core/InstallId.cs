using System;
using UnityEngine;

namespace DharohAR.Core
{
    /// <summary>
    /// Anonymous per-install id. Random, never derived from the device or user.
    /// </summary>
    public static class InstallId
    {
        const string Key = "dharohar.installId";
        static string _value;

        public static string Value
        {
            get
            {
                if (!string.IsNullOrEmpty(_value)) return _value;
                _value = PlayerPrefs.GetString(Key, null);
                if (string.IsNullOrEmpty(_value))
                {
                    _value = Guid.NewGuid().ToString("N");
                    PlayerPrefs.SetString(Key, _value);
                    PlayerPrefs.Save();
                }
                return _value;
            }
        }
    }
}
