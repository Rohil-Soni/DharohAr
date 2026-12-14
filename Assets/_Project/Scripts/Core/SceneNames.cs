using UnityEngine.SceneManagement;

namespace DharohAR.Core
{
    public static class SceneNames
    {
        public const string Home = "Home";
        public const string AR = "AR";

        public static void LoadHome()
        {
            AppState.SetMode(AppMode.Home);
            SceneManager.LoadScene(Home);
        }

        public static void LoadRemoteTour(string siteId)
        {
            AppState.SetSite(siteId);
            AppState.SetMode(AppMode.RemoteTour);
            SceneManager.LoadScene(AR);
        }
    }
}
