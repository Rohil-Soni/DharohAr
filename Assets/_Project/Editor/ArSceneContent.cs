using DharohAR.AR;
using UnityEngine;

namespace DharohAR.EditorTools
{
    /// <summary>
    /// App objects in the AR scene (placement, streaming, UI). Grows with each phase.
    /// </summary>
    public static class ArSceneContent
    {
        public static void Build(GameObject origin, Camera camera)
        {
            new GameObject("AR Tour", typeof(ArTourBootstrap));
        }
    }
}
