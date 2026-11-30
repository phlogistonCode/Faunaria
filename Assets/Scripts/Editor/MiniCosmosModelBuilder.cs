using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine.Rendering.Universal;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Faunaria.Editor
{
    public sealed partial class MiniCosmosModelBuilder
    {
        const string Models = "Assets/Resources/Sunny/ToyModels";
        const string Data = "Assets/Art/MiniCosmos3D";
        readonly Dictionary<string, Material> _palette = new Dictionary<string, Material>();
        Dictionary<string, Mesh> _savedMeshes;
        int _nextMesh;
        string _meshPath;
        Mesh _sphere, _cylinder;

        [MenuItem("Collectorria/Generate Mini-Cosmos models")]
        public static void BuildModels()
        {
            var maker = new MiniCosmosModelBuilder();
            EnsurePreviewRenderer();
            maker.BuildAll();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("COLLECTORRIA_MINI_3D_GENERATED · 10 toys");
        }

        void BuildAll()
        {
            EnsureFolder(Models);
            EnsureFolder(Data);
            EnsureFolder(Data + "/Materials");
            EnsureFolder(Data + "/Meshes");
            _sphere = Primitive(PrimitiveType.Sphere);
            _cylinder = Primitive(PrimitiveType.Cylinder);
            DefinePalette();
            Action<Transform, Transform, Transform>[] figures =
            {
                Robot, Rocket, Satellite, Puppy, Globe, Tram, Helmet, Antenna, Station, Probe
            };
            for (int i = 0; i < figures.Length; i++)
            {
                string key = $"mini-{i + 1:D2}";
                _meshPath = Data + "/Meshes/" + key + ".asset";
                if (AssetDatabase.LoadMainAssetAtPath(_meshPath) == null)
                    AssetDatabase.CreateAsset(new Mesh { name = key }, _meshPath);
                _savedMeshes = AssetDatabase.LoadAllAssetsAtPath(_meshPath).OfType<Mesh>()
                    .ToDictionary(mesh => mesh.name);
                _nextMesh = 0;
                var root = new GameObject(key);
                try
                {
                    figures[i](Node(root.transform, "Base"), Node(root.transform, "PartA"), Node(root.transform, "PartB"));
                    PrefabUtility.SaveAsPrefabAsset(root, Models + "/" + key + ".prefab");
                }
                finally { Object.DestroyImmediate(root); }
            }
        }

        static void EnsurePreviewRenderer()
        {
            const string path = "Assets/Settings/ToyStudioRenderer.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/UniversalRP.asset");
            if (pipeline == null) throw new InvalidOperationException("Project URP asset was not found.");
            var studio = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (studio == null)
            {
                studio = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(studio, path);
            }
            var settings = new SerializedObject(pipeline);
            var renderers = settings.FindProperty("m_RendererDataList");
            if (renderers.arraySize < 2) renderers.arraySize = 2;
            renderers.GetArrayElementAtIndex(1).objectReferenceValue = studio;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/');
            string parent = path.Substring(0, split);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
        }

        static Mesh Primitive(PrimitiveType kind)
        {
            var sample = GameObject.CreatePrimitive(kind);
            Mesh mesh = sample.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(sample);
            return mesh;
        }

        void DefinePalette()
        {
            Paint("Teal", "309D94", .08f, .44f);
            Paint("Deep teal", "12666A", .18f, .45f);
            Paint("Cream", "F4D9A4", .03f, .34f);
            Paint("Porcelain", "FFF0D4", .04f, .46f);
            Paint("Red", "DA5142", .08f, .52f);
            Paint("Wine", "9C302C", .08f, .46f);
            Paint("Brass", "D99846", .53f, .54f);
            Paint("Gold", "F8C16D", .42f, .54f);
            Paint("Copper", "BF7044", .53f, .60f);
            Paint("Chrome", "AEBFCA", .55f, .62f);
            Paint("Blue", "316FAE", .12f, .53f);
            Paint("Panel blue", "234889", .24f, .58f);
            Paint("Glass", "184C65", .31f, .82f);
            Paint("Navy", "17273A", .13f, .62f);
            Paint("Night violet", "292445", .16f, .69f);
            Paint("Lavender", "68629F", .11f, .57f);
            Paint("Cyan", "79CEE0", .13f, .68f, .30f);
            Paint("Amber", "FFB349", .04f, .61f, .19f);
            Paint("Glow", "FFE6AD", .02f, .59f, .31f);
            Paint("Black", "211D20", .03f, .60f);
            Paint("Fawn", "D49655", .02f, .30f);
            Paint("Fur", "F5D3A3", .01f, .27f);
            Paint("Tan", "A8643D", .02f, .33f);
            Paint("Flame", "F48241", .05f, .52f, .28f);
        }

        void Paint(string key, string hex, float metal, float smooth, float emission = 0)
        {
            string path = $"{Data}/Materials/{key}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader is required for the toy materials.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = key };
                AssetDatabase.CreateAsset(material, path);
            }
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Smoothness", smooth);
            if (emission > 0)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color.linear * emission);
            }
            EditorUtility.SetDirty(material);
            _palette.Add(key, material);
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Transform Node(Transform parent, string name, Vector3 position = default)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = position;
            return node;
        }

        Transform Form(Transform parent, string name, Mesh mesh, string paint, Vector3 position,
            Vector3 scale, Vector3 rotation)
        {
            var t = Node(parent, name, position);
            t.localScale = scale;
            t.localEulerAngles = rotation;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = _palette[paint];
            return t;
        }

        Mesh KeepMesh(Mesh mesh)
        {
            string key = $"Shape {_nextMesh++:D3}";
            mesh.name = key;
            if (_savedMeshes.TryGetValue(key, out Mesh saved))
            {
                EditorUtility.CopySerialized(mesh, saved);
                EditorUtility.SetDirty(saved);
                Object.DestroyImmediate(mesh);
                return saved;
            }
            AssetDatabase.AddObjectToAsset(mesh, _meshPath);
            return mesh;
        }

        Transform Orb(Transform t, string name, string paint, Vector3 at, Vector3 size, Vector3 rotation = default) =>
            Form(t, name, _sphere, paint, at, size, rotation);

        Transform Box(Transform t, string name, string paint, Vector3 at, Vector3 size, float corner = .07f,
            Vector3 rotation = default) =>
            Form(t, name, KeepMesh(RoundedBox(size, corner)), paint, at, Vector3.one, rotation);

        Transform Drum(Transform t, string name, string paint, Vector3 at, float diameter, float height, Vector3 rotation = default) =>
            Form(t, name, _cylinder, paint, at, V(diameter, height * .5f, diameter), rotation);

        Transform Rod(Transform t, string name, string paint, Vector3 a, Vector3 b, float diameter)
        {
            Vector3 direction = b - a;
            var rod = Drum(t, name, paint, (a + b) / 2, diameter, direction.magnitude);
            rod.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
            return rod;
        }

        Transform Ring(Transform t, string name, string paint, Vector3 at, float radius, float thickness,
            Vector3 rotation = default, Vector3 scale = default)
        {
            const int sides = 40, sections = 12;
            Mesh mesh = Grid(sides, sections, (u, v) =>
            {
                float a = u * Mathf.PI * 2, b = v * Mathf.PI * 2;
                float r = radius + thickness * Mathf.Cos(b);
                return V(r * Mathf.Cos(a), thickness * Mathf.Sin(b), r * Mathf.Sin(a));
            }, reverse: true);
            return Form(t, name, KeepMesh(mesh), paint, at, scale == default ? Vector3.one : scale, rotation);
        }

        Transform Lathe(Transform t, string name, string paint, Vector3 at, (float y, float radius)[] profile,
            Vector3 rotation = default)
        {
            Mesh mesh = Grid(56, profile.Length - 1, (u, v) =>
            {
                int row = Mathf.RoundToInt(v * (profile.Length - 1));
                var (y, r) = profile[row];
                float theta = u * Mathf.PI * 2;
                return V(r * Mathf.Cos(theta), y, r * Mathf.Sin(theta));
            }, reverse: true);
            return Form(t, name, KeepMesh(mesh), paint, at, Vector3.one, rotation);
        }

        Transform PlateShape(Transform t, string name, string paint, Vector3 at, Vector2[] outline, float thickness,
            Vector3 rotation = default)
        {
            Vector2 center = Vector2.zero;
            foreach (Vector2 p in outline) center += p;
            center /= outline.Length;
            int length = outline.Length;
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            float[] widths = { 0, .88f, 1, 1, .88f, 0 };
            float[] depth = { -.5f, -.5f, -.28f, .28f, .5f, .5f };
            float winding = 0;
            for (int i = 0; i < length; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % length];
                winding += a.x * b.y - b.x * a.y;
            }
            for (int row = 0; row < widths.Length; row++)
                for (int i = 0; i < length; i++)
                {
                    Vector2 p = Vector2.Lerp(center, outline[i], widths[row]);
                    vertices.Add(V(p.x, p.y, depth[row] * thickness));
                    if (row > 0)
                    {
                        int j = (i + 1) % length;
                        Face(indices, (row - 1) * length + i, (row - 1) * length + j,
                            row * length + j, row * length + i, winding < 0);
                    }
                }
            return Form(t, name, KeepMesh(NewMesh(vertices, indices)), paint, at, Vector3.one, rotation);
        }

        static Mesh RoundedBox(Vector3 size, float radius)
        {
            Vector3 half = size / 2;
            radius = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * .94f);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var indices = new List<int>();
            var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };
            for (int axis = 0; axis < 3; axis++)
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 normal = axes[axis] * sign;
                Vector3 u = axes[(axis + 1) % 3] * sign, v = axes[(axis + 2) % 3];
                float hu = half[(axis + 1) % 3], hv = half[(axis + 2) % 3];
                float[] x = RoundSamples(hu, radius), y = RoundSamples(hv, radius);
                int start = vertices.Count;
                Vector3 core = half - Vector3.one * radius;
                for (int iy = 0; iy < y.Length; iy++)
                for (int ix = 0; ix < x.Length; ix++)
                {
                    Vector3 outer = normal * half[axis] + u * x[ix] + v * y[iy];
                    Vector3 inner = V(Mathf.Clamp(outer.x, -core.x, core.x), Mathf.Clamp(outer.y, -core.y, core.y),
                        Mathf.Clamp(outer.z, -core.z, core.z));
                    Vector3 facing = (outer - inner).normalized;
                    vertices.Add(inner + facing * radius);
                    normals.Add(facing);
                    if (ix + 1 < x.Length && iy + 1 < y.Length)
                    {
                        int a = start + iy * x.Length + ix;
                        Face(indices, a, a + 1, a + 1 + x.Length, a + x.Length);
                    }
                }
            }
            var mesh = NewMesh(vertices, indices);
            mesh.SetNormals(normals);
            return mesh;
        }

        static float[] RoundSamples(float half, float r) =>
            new[] { -half, -half+r*.15f, -half+r*.35f, -half+r*.62f, -half+r, half-r, half-r*.62f, half-r*.35f, half-r*.15f, half };

        static Mesh Grid(int width, int height, Func<float, float, Vector3> vertex, bool reverse)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            int stride = width + 1;
            for (int y = 0; y <= height; y++)
                for (int x = 0; x <= width; x++)
                {
                    vertices.Add(vertex(x / (float)width, y / (float)height));
                    if (x < width && y < height)
                    {
                        int a = y * stride + x;
                        Face(triangles, a, a + 1, a + stride + 1, a + stride, reverse);
                    }
                }
            return NewMesh(vertices, triangles);
        }

        static Mesh NewMesh(List<Vector3> vertices, List<int> triangles)
        {
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Face(List<int> indices, int a, int b, int c, int d, bool reverse = false)
        {
            indices.Add(a); indices.Add(reverse ? c : b); indices.Add(reverse ? b : c);
            indices.Add(a); indices.Add(reverse ? d : c); indices.Add(reverse ? c : d);
        }
    }
}

