using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Faunaria.UI
{
    sealed class CoinPreviewStage : IDisposable
    {
        const int Layer = 30;
        const int Segments = 96;
        public static readonly Quaternion RestPose = Quaternion.Euler(68, -11, 7);
        public static readonly Quaternion StackedPose = Quaternion.Euler(57, -15, 10);
        readonly GameObject _studio;
        readonly Transform _coin;
        readonly Camera _camera;
        readonly Mesh _mesh, _seal;
        readonly Material _gold, _rim, _relief;
        readonly RenderTexture _moving, _resting, _stacked;
        bool _restingReady, _stackedReady;
        int _movingFrame = -1;

        public CoinPreviewStage()
        {
            _studio = new GameObject("Coin studio") { hideFlags = HideFlags.HideAndDontSave, layer = Layer };
            _studio.transform.position = new Vector3(0, -18000, 0);
            Shader shader = Resources.Load<Shader>("Sunny/CoinGold");
            _gold = Material(shader, "#F6BB57");
            _rim = Material(shader, "#B77D38");
            _relief = Material(shader, "#FFDD91");
            _coin = Create("Minted coin", _studio.transform).transform;
            _mesh = MakeBlank();
            _seal = MakeSeal();
            AddMesh(_coin.gameObject, _mesh, _gold, _rim);
            var emboss = Create("Raised stamp", _coin);
            AddMesh(emboss, _seal, _relief);
            var reverse = Create("Reverse stamp", _coin);
            reverse.transform.localRotation = Quaternion.Euler(0, 180, 0);
            AddMesh(reverse, _seal, _relief);

            _camera = Create("Coin camera", _studio.transform).AddComponent<Camera>();
            _camera.transform.localPosition = new Vector3(0, 0, -4);
            _camera.enabled = false;
            _camera.orthographic = true;
            _camera.aspect = 1;
            _camera.orthographicSize = 1.16f;
            _camera.nearClipPlane = .15f;
            _camera.farClipPlane = 8;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.clear;
            _camera.cullingMask = 1 << Layer;
            _camera.allowHDR = false;
            var data = _camera.GetUniversalAdditionalCameraData();
            data.SetRenderer(1);
            data.renderPostProcessing = false;
            data.renderShadows = false;
            _moving = Target("Interactive coin");
            _resting = Target("Coin on counter");
            _stacked = Target("Coin resting on the pile");
        }

        public Texture Resting(bool stacked = false)
        {
            if (stacked)
            {
                if (!_stackedReady) _stackedReady = Draw(_stacked, StackedPose);
                return _stackedReady ? _stacked : null;
            }
            if (!_restingReady) _restingReady = Draw(_resting, RestPose);
            return _restingReady ? _resting : null;
        }

        public Texture Moving(Quaternion rotation)
        {
            if (_movingFrame != Time.frameCount && Draw(_moving, rotation)) _movingFrame = Time.frameCount;
            return _movingFrame >= 0 ? _moving : null;
        }

        bool Draw(RenderTexture target, Quaternion pose)
        {
            _coin.localRotation = pose;
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(_camera, request))
            {
                RenderPipeline.SubmitRenderRequest(_camera, request);
                return true;
            }
            if (GraphicsSettings.currentRenderPipeline != null) return false;
            _camera.targetTexture = target;
            _camera.Render();
            _camera.targetTexture = null;
            return true;
        }

        static Material Material(Shader shader, string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            material.SetColor("_BaseColor", color);
            return material;
        }

        static RenderTexture Target(string name) => new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32)
        { name = name, antiAliasing = 4, filterMode = FilterMode.Bilinear };

        static GameObject Create(string name, Transform parent)
        {
            var obj = new GameObject(name) { layer = Layer, hideFlags = HideFlags.HideAndDontSave };
            obj.transform.SetParent(parent, false);
            return obj;
        }

        static void AddMesh(GameObject obj, Mesh mesh, params Material[] materials)
        {
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static Mesh MakeBlank()
        {
            var profile = new[]
            {
                new Vector2(0, -.105f), new Vector2(.82f, -.105f),
                new Vector2(.86f, -.145f), new Vector2(.95f, -.145f),
                new Vector2(1, -.092f), new Vector2(1, .092f),
                new Vector2(.95f, .145f), new Vector2(.86f, .145f),
                new Vector2(.82f, .105f), new Vector2(0, .105f)
            };
            var vertices = new List<Vector3>();
            var face = new List<int>();
            var edge = new List<int>();
            for (int ring = 0; ring < profile.Length; ring++)
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * 2f * Mathf.PI / Segments;
                float radius = profile[ring].x;
                if ((ring == 4 || ring == 5) && i % 2 == 1) radius -= .026f;
                vertices.Add(new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, profile[ring].y));
                if (ring >= profile.Length - 1) continue;
                int a = ring * Segments + i, b = ring * Segments + (i + 1) % Segments;
                var triangles = ring >= 3 && ring <= 5 ? edge : face;
                if (ring > 0) { triangles.Add(a); triangles.Add(b); triangles.Add(a + Segments); }
                if (ring < profile.Length - 2) { triangles.Add(b); triangles.Add(b + Segments); triangles.Add(a + Segments); }
            }
            var mesh = new Mesh { name = "Beveled milled brass blank", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(face, 0);
            mesh.SetTriangles(edge, 1);
            mesh.RecalculateNormals();
            return mesh;
        }

        static Mesh MakeSeal()
        {
            var vertices = new List<Vector3> { new Vector3(0, 0, -.168f) };
            var triangles = new List<int>();
            const int points = 8;
            for (int i = 0; i < points; i++)
            {
                float angle = Mathf.PI * .5f + i * Mathf.PI / 4f;
                float radius = i % 2 == 0 ? .62f : .22f;
                vertices.Add(new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, -.151f));
                triangles.Add(0); triangles.Add(1 + (i + 1) % points); triangles.Add(1 + i);
            }
            var mesh = new Mesh { name = "Four-point raised star" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        public void Dispose()
        {
            _studio.SetActive(false);
            _moving.Release();
            _resting.Release();
            _stacked.Release();
            foreach (var item in new Object[] { _studio, _moving, _resting, _stacked, _mesh, _seal, _gold, _rim, _relief })
                Object.Destroy(item);
        }
    }
}
