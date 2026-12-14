using UnityEngine;

namespace DharohAR.UI
{
    /// <summary>
    /// A full-screen view managed by <see cref="ScreenRouter"/>. Builds its UI in code in <see cref="Build"/>;
    /// on a language change it is rebuilt and shown again with the same arguments.
    /// </summary>
    public abstract class ScreenBase : MonoBehaviour
    {
        protected ScreenRouter Router { get; private set; }
        public RectTransform Rect => (RectTransform)transform;
        protected object Args { get; private set; }
        bool _built;

        internal void Init(ScreenRouter router) => Router = router;

        internal void Show(object args)
        {
            Args = args;
            if (!_built)
            {
                Build();
                _built = true;
            }
            gameObject.SetActive(true);
            OnShow(args);
        }

        internal void Hide()
        {
            OnHide();
            gameObject.SetActive(false);
        }

        /// <summary>Rebuilds the UI (language change). Visible screens get OnShow again.</summary>
        internal void Rebuild()
        {
            if (!_built) return;
            var visible = gameObject.activeSelf;
            if (visible) OnHide();
            for (var i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            transform.DetachChildren();
            Build();
            if (visible) OnShow(Args);
        }

        protected abstract void Build();
        protected virtual void OnShow(object args) { }
        protected virtual void OnHide() { }

        /// <summary>Return true if the screen handled Back itself.</summary>
        public virtual bool HandleBack() => false;
    }
}
