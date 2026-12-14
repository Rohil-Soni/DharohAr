using System;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace DharohAR.Core
{
    public enum AppPermission
    {
        FineLocation,
        Microphone
    }

    public enum PermissionResult
    {
        Granted,
        Denied,
        DeniedDontAskAgain
    }

    /// <summary>Runtime permissions. Always granted in the editor.</summary>
    public static class AppPermissions
    {
        public static bool Has(AppPermission permission)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return Permission.HasUserAuthorizedPermission(Name(permission));
#else
            return true;
#endif
        }

        public static void Request(AppPermission permission, Action<PermissionResult> done)
        {
            if (Has(permission))
            {
                done?.Invoke(PermissionResult.Granted);
                return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => done?.Invoke(PermissionResult.Granted);
            // After a denial, no rationale means the system won't ask again ("don't ask again" or policy).
            callbacks.PermissionDenied += name => done?.Invoke(Permission.ShouldShowRequestPermissionRationale(name)
                ? PermissionResult.Denied
                : PermissionResult.DeniedDontAskAgain);
            Permission.RequestUserPermission(Name(permission), callbacks);
#else
            done?.Invoke(PermissionResult.Granted);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static string Name(AppPermission p) => p == AppPermission.FineLocation ? Permission.FineLocation : Permission.Microphone;
#endif
    }
}
