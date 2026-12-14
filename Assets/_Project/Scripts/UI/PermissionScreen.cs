using System;
using DharohAR.Core;
using TMPro;
using UnityEngine;

namespace DharohAR.UI
{
    /// <summary>Explains why a permission is needed before the system prompt. Args: <see cref="Request"/>.</summary>
    public class PermissionScreen : ScreenBase
    {
        public class Request
        {
            public AppPermission Permission;
            public string TitleKey;
            public string BodyKey;
            public Action<bool> Done;
        }

        Request Req => Args as Request;
        TextMeshProUGUI _title;
        TextMeshProUGUI _body;
        TextMeshProUGUI _status;

        protected override void Build()
        {
            var body = UiKitScreens.Page(transform, "", Cancel, out var header);
            foreach (var t in header.GetComponentsInChildren<TextMeshProUGUI>())
                if (t.name == "Title") _title = t;
            _body = UiKitScreens.Paragraph(body, "");
            UiKit.Button("Allow", body, L.Get("perm.allow"), Ask);
            UiKit.Button("NotNow", body, L.Get("perm.notNow"), Cancel, primary: false);
            _status = UiKitScreens.Paragraph(body, "", UiKit.BodySize * 0.8f, UiKit.TextSecondary);
        }

        protected override void OnShow(object args)
        {
            if (Req == null) return;
            _title.text = L.Get(Req.TitleKey);
            _body.text = L.Get(Req.BodyKey);
            _status.text = "";
        }

        void Ask()
        {
            var req = Req;
            AppPermissions.Request(req.Permission, result =>
            {
                if (result == PermissionResult.Granted)
                {
                    Finish(req, true);
                    return;
                }
                if (this != null && _status != null)
                    _status.text = L.Get(result == PermissionResult.DeniedDontAskAgain ? "perm.blocked" : "perm.denied");
            });
        }

        void Cancel() => Finish(Req, false);

        void Finish(Request req, bool granted)
        {
            if (Router.Current == this) Router.Back();
            req?.Done?.Invoke(granted);
        }

        /// <summary>Runs <paramref name="done"/> right away if granted, else shows the rationale first.</summary>
        public static void Ensure(ScreenRouter router, AppPermission permission, string titleKey, string bodyKey, Action<bool> done)
        {
            if (AppPermissions.Has(permission))
            {
                done(true);
                return;
            }
            router.Push<PermissionScreen>(new Request { Permission = permission, TitleKey = titleKey, BodyKey = bodyKey, Done = done });
        }
    }
}
