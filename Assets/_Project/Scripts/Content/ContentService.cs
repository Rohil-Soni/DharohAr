using DharohAR.Core;

namespace DharohAR.Content
{
    /// <summary>The app's content provider. Track A: bundled sites only.</summary>
    public static class ContentService
    {
        static IContentProvider _provider;

        public static IContentProvider Provider
        {
            get => _provider ??= new LocalContentProvider(AppConfig.Instance.sitesFolder);
            set => _provider = value;
        }
    }
}
