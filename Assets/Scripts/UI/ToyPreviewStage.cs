using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Faunaria.UI
{
    sealed partial class ToyPreviewStage : IDisposable
    {
        const int PreviewLayer = 31;
        static bool _studioMaterialsReady;
        static readonly Vector3 Origin = new Vector3(0, -24000, 0);
        string _key;
        GameObject _stage, _model;
        Camera _camera;
        RenderTexture _target;
        float _radius;
        int _lastFrame = -1;

        public Texture Render(string modelKey, float yaw, float pitch, float zoom)
        {
            if (!LoadModel(modelKey)) return null;
            RestoreWireBugPresentation();
            LeaveSpatialAssembly();
            UpdateFinishedSticker(modelKey, true);
            ResetWorkbenchParts();
            _camera.orthographic = true;
            float distance = _radius * 3.15f;
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            return RenderView(Origin, rotation, _radius * .94f / zoom, distance, 768, 768);
        }

        bool LoadModel(string modelKey)
        {
            if (modelKey == _key) return _model != null;
            ClearModel();
            _key = modelKey;
            var prefab = Resources.Load<GameObject>("Sunny/ToyModels/" + modelKey);
            if (prefab != null) SetModel(prefab);
            return _model != null;
        }

        void SetModel(GameObject prefab)
        {
            if (_stage == null) CreateStage();
            _model = Object.Instantiate(prefab, _stage.transform, false);
            foreach (Transform node in _model.GetComponentsInChildren<Transform>(true))
                node.gameObject.layer = PreviewLayer;
            foreach (Camera camera in _model.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
            foreach (Light light in _model.GetComponentsInChildren<Light>(true)) light.enabled = false;
            foreach (Rigidbody body in _model.GetComponentsInChildren<Rigidbody>(true)) body.isKinematic = true;
            foreach (Collider collider in _model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;

            Bounds? bounds = null;
            foreach (var renderer in _model.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled) continue;
                if (!bounds.HasValue) bounds = renderer.bounds;
                else
                {
                    Bounds combined = bounds.Value;
                    combined.Encapsulate(renderer.bounds);
                    bounds = combined;
                }
            }
            if (!bounds.HasValue || bounds.Value.extents.sqrMagnitude < 0.000001f)
            {
                ClearModel();
                return;
            }
            _radius = bounds.Value.extents.magnitude;
            _model.transform.position += Origin - bounds.Value.center;
            CacheWorkbenchParts();
            _lastFrame = -1;
        }

        void CreateStage()
        {
            _stage = new GameObject("Toy inspection stage") { hideFlags = HideFlags.HideAndDontSave, layer = PreviewLayer };
            _stage.transform.position = Origin;
            var cameraObject = new GameObject("Toy inspection camera") { layer = PreviewLayer };
            cameraObject.transform.SetParent(_stage.transform, false);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.clear;
            _camera.orthographic = true;
            _camera.allowHDR = false;
            _camera.cullingMask = 1 << PreviewLayer;
            var extra = _camera.GetUniversalAdditionalCameraData();
            extra.SetRenderer(1);
            extra.renderPostProcessing = false;
            extra.renderShadows = false;
            AddLight("Key light", new Vector3(33, -32, 0), new Color(1f, .9f, .77f), 1.65f);
            AddLight("Fill light", new Vector3(27, 139, 0), new Color(.71f, .84f, 1f), .55f);
            AddLight("Bounce light", new Vector3(3, 47, 0), new Color(.81f, .91f, 1f), .42f);
        }

        void AddLight(string name, Vector3 rotation, Color color, float intensity)
        {
            var obj = new GameObject(name) { layer = PreviewLayer };
            obj.transform.SetParent(_stage.transform, false);
            obj.transform.localEulerAngles = rotation;
            var light = obj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.cullingMask = 1 << PreviewLayer;
            light.color = color;
            light.intensity = intensity;
        }

        Texture RenderView(Vector3 center, Quaternion rotation, float halfHeight, float distance, int width, int height)
        {
            if (_target == null || _target.width != width || _target.height != height)
            {
                ReleaseTarget();
                _target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
                {
                    name = "Toy preview",
                    filterMode = FilterMode.Bilinear,
                    antiAliasing = 4
                };
                _lastFrame = -1;
            }
            if (_lastFrame == Time.frameCount && _target.IsCreated()) return _target;
            _camera.transform.SetPositionAndRotation(center - rotation * Vector3.forward * distance, rotation);
            _camera.aspect = width / (float)height;
            _camera.nearClipPlane = Mathf.Max(.002f, distance - _radius * 1.80f);
            _camera.farClipPlane = distance + _radius * 1.65f;
            _camera.orthographicSize = halfHeight;
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = _target };
            if (RenderPipeline.SupportsRenderRequest(_camera, request))
            {
                RenderPipeline.SubmitRenderRequest(_camera, request);
                if (!_studioMaterialsReady)
                {
                    // The first studio draw primes the pipeline before the toy is shown.
                    RenderPipeline.SubmitRenderRequest(_camera, request);
                    _studioMaterialsReady = true;
                }
            }
            else if (GraphicsSettings.currentRenderPipeline == null)
            {
                _camera.targetTexture = _target;
                _camera.Render();
                _camera.targetTexture = null;
            }
            else return null;
            _lastFrame = Time.frameCount;
            return _target;
        }

        void ClearModel()
        {
            if (_model == null) return;
            _model.SetActive(false);
            Release(_model);
            _model = null;
            _workbenchParts = null;
            ClearSpatialRig();
            ClearSpatialTask();
            ClearWireBugRig();
        }

        public void Dispose()
        {
            ClearModel();
            if (_stage != null)
            {
                _stage.SetActive(false);
                Release(_stage);
            }
            ReleaseTarget();
            ReleaseSpatialMaterials();
            ReleaseTaskMaterials();
            if (_wireCopper != null) Release(_wireCopper);
            if (_wireInsulator != null) Release(_wireInsulator);
            _stage = null;
            _key = null;
        }

        void ReleaseTarget()
        {
            if (_target == null) return;
            _target.Release();
            Release(_target);
            _target = null;
        }

        static void Release(Object item)
        {
            if (Application.isPlaying) Object.Destroy(item);
            else Object.DestroyImmediate(item);
        }
    }
}
