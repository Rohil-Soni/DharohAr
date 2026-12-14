using DharohAR.Core;
using DharohAR.UI;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;

namespace DharohAR.EditorTools
{
    /// <summary>
    /// Generates the two scenes from code. The scenes are build outputs of this script:
    /// change the script and re-run setup instead of editing them by hand.
    /// </summary>
    public static class SceneSetup
    {
        public const string ScenesFolder = "Assets/_Project/Scenes";
        public const string HomePath = ScenesFolder + "/" + SceneNames.Home + ".unity";
        public const string ArPath = ScenesFolder + "/" + SceneNames.AR + ".unity";
        const string PrefabsFolder = "Assets/_Project/Prefabs";
        const string ArtFolder = "Assets/_Project/Art";
        const string ConfigFolder = "Assets/_Project/Config/Resources";

        public static void Run()
        {
            XrSetup.EnsureFolder(ScenesFolder);
            XrSetup.EnsureFolder(PrefabsFolder);
            XrSetup.EnsureFolder(ArtFolder);
            XrSetup.EnsureFolder(ConfigFolder);
            EnsureConfig();
            EnsureTmpEssentials();
            EnsureUnlitMaterial(ConfigFolder + "/HotspotMaterial.mat", Color.white);

            BuildHome();
            BuildAr();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(HomePath, true),
                new EditorBuildSettingsScene(ArPath, true)
            };
            Debug.Log("[Setup] Scenes generated.");
        }

        static void EnsureConfig()
        {
            var path = ConfigFolder + "/" + AppConfig.ResourcePath + ".asset";
            if (AssetDatabase.LoadAssetAtPath<AppConfig>(path) != null) return;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<AppConfig>(), path);
        }

        static void EnsureUnlitMaterial(string path, Color color)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(mat, path);
        }

        static void EnsureTmpEssentials()
        {
            // TMP Essential Resources are committed under Assets/TextMesh Pro.
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
                Debug.LogWarning("[Setup] Missing Assets/TextMesh Pro: Window > TextMeshPro > Import TMP Essential Resources.");
        }

        static Scene NewScene()
        {
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static void AddEventSystem()
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetAsLastSibling();
        }

        static void AddLight()
        {
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        static void BuildHome()
        {
            var scene = NewScene();
            var camGo = new GameObject("UI Camera", typeof(Camera));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UiKit.Background;
            cam.cullingMask = 0;
            AddEventSystem();
            new GameObject("Home", typeof(HomeBootstrap));
            EditorSceneManager.SaveScene(scene, HomePath);
        }

        static void BuildAr()
        {
            var scene = NewScene();
            new GameObject("AR Session", typeof(ARSession), typeof(ARInputManager));

            var originGo = new GameObject("XR Origin");
            var origin = originGo.AddComponent<XROrigin>();
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(originGo.transform, false);

            var camGo = new GameObject("Main Camera", typeof(Camera));
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(offset.transform, false);
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 50f;
            camGo.AddComponent<ARCameraManager>();
            camGo.AddComponent<ARCameraBackground>();
            var pose = camGo.AddComponent<TrackedPoseDriver>();
            pose.positionInput = new InputActionProperty(Action("Position", "Vector3",
                "<HandheldARInputDevice>/devicePosition", "<XRHMD>/centerEyePosition"));
            pose.rotationInput = new InputActionProperty(Action("Rotation", "Quaternion",
                "<HandheldARInputDevice>/deviceRotation", "<XRHMD>/centerEyeRotation"));
            pose.trackingStateInput = new InputActionProperty(Action("Tracking State", "Integer",
                "<HandheldARInputDevice>/trackingState", "<XRHMD>/trackingState"));

            origin.Camera = cam;
            origin.CameraFloorOffsetObject = offset;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.NotSpecified;

            var planes = originGo.AddComponent<ARPlaneManager>();
            planes.planePrefab = PlanePrefab();
            originGo.AddComponent<ARRaycastManager>();
            originGo.AddComponent<ARAnchorManager>();

            AddLight();
            AddEventSystem();
            ArSceneHook?.Invoke(originGo, cam);
            EditorSceneManager.SaveScene(scene, ArPath);
        }

        /// <summary>Later steps attach their scene objects here (placement, streaming, UI).</summary>
        public static System.Action<GameObject, Camera> ArSceneHook = ArSceneContent.Build;

        static InputAction Action(string name, string type, params string[] bindings)
        {
            var action = new InputAction(name, InputActionType.Value, expectedControlType: type);
            foreach (var b in bindings) action.AddBinding(b);
            return action;
        }

        static GameObject PlanePrefab()
        {
            var path = PrefabsFolder + "/ARPlane.prefab";
            var go = new GameObject("ARPlane");
            go.AddComponent<ARPlane>();
            go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = PlaneMaterial();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<ARPlaneMeshVisualizer>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static Material PlaneMaterial()
        {
            var path = ArtFolder + "/ARPlane.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetColor("_BaseColor", new Color(1f, 0.65f, 0.2f, 0.25f));
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
