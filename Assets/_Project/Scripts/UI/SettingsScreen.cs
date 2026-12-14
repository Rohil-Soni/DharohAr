using System;
using DharohAR.Core;
using UnityEngine;

namespace DharohAR.UI
{
    /// <summary>Language (and, later, guide level).</summary>
    public class SettingsScreen : ScreenBase
    {
        /// <summary>Later phases add their settings here.</summary>
        public static event Action<SettingsScreen, RectTransform> ExtraSettings;

        protected override void Build()
        {
            var body = UiKitScreens.Page(transform, L.Get("settings.title"), () => Router.Back(), out _);
            UiKitScreens.Paragraph(body, L.Get("settings.language"), UiKit.BodySize, UiKit.TextSecondary);
            var row = UiKit.Rect("Languages", body);
            UiKit.Row(row);
            row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = UiKit.TouchTarget;
            foreach (var lang in Preferences.Languages)
            {
                var code = lang;
                UiKit.Button("Lang_" + code, row, L.Get("settings.lang." + code), () => Preferences.SetLanguage(code),
                    primary: AppState.Language == code);
            }
            ExtraSettings?.Invoke(this, body);
        }
    }
}
