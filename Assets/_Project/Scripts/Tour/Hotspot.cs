using UnityEngine;

namespace DharohAR.Tour
{
    /// <summary>A tappable marker at a POI's model position. Its collider is for tap raycasts only (no physics).</summary>
    public class Hotspot : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color Idle = new Color(1f, 1f, 1f, 1f);
        static readonly Color Selected = new Color(0.95f, 0.55f, 0.12f, 1f);
        const float Size = 0.35f;

        public string PoiId { get; private set; }
        Renderer _renderer;
        MaterialPropertyBlock _block;
        bool _selected;

        public static Hotspot Create(string poiId, Vector3 modelPosition, Transform root, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Hotspot_" + poiId;
            go.transform.SetParent(root, false);
            go.transform.localPosition = modelPosition;
            go.transform.localScale = Vector3.one * Size;
            var hotspot = go.AddComponent<Hotspot>();
            hotspot.PoiId = poiId;
            hotspot._renderer = go.GetComponent<Renderer>();
            hotspot._renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (material != null) hotspot._renderer.sharedMaterial = material;
            hotspot._block = new MaterialPropertyBlock();
            hotspot.SetSelected(false);
            return hotspot;
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
            _block.SetColor(BaseColor, selected ? Selected : Idle);
            _renderer.SetPropertyBlock(_block);
        }

        void Update()
        {
            var pulse = _selected ? 1f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f) : 1f;
            transform.localScale = Vector3.one * (Size * pulse);
        }
    }
}
