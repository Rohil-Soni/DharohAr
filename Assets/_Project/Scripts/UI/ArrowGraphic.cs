using UnityEngine;
using UnityEngine.UI;

namespace DharohAR.UI
{
    /// <summary>An up-pointing arrow drawn as a mesh (no sprite or glyph needed). Rotate it to point.</summary>
    public class ArrowGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            var c = color;
            void V(float x, float y) => vh.AddVert(new Vector3(r.xMin + r.width * x, r.yMin + r.height * y), c, Vector2.zero);
            V(0.5f, 1f);    // 0 tip
            V(0.05f, 0.45f); // 1 left wing
            V(0.95f, 0.45f); // 2 right wing
            V(0.32f, 0.45f); // 3 stem top-left
            V(0.68f, 0.45f); // 4 stem top-right
            V(0.32f, 0f);    // 5 stem bottom-left
            V(0.68f, 0f);    // 6 stem bottom-right
            vh.AddTriangle(0, 2, 1);
            vh.AddTriangle(3, 4, 6);
            vh.AddTriangle(3, 6, 5);
        }
    }
}
