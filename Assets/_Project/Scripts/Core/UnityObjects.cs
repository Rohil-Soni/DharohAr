namespace DharohAR.Core
{
    /// <summary>Small engine helpers.</summary>
    public static class UnityObjects
    {
        /// <summary>Destroy in play mode, DestroyImmediate in edit mode (tests, editor tools).</summary>
        public static void Destroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (UnityEngine.Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
