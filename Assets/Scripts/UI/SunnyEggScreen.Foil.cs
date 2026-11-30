using Faunaria.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        static readonly Vector2[] FoilSeam =
        {
            new Vector2(168, 516), new Vector2(141, 488), new Vector2(126, 449),
            new Vector2(128, 403), new Vector2(143, 352), new Vector2(168, 306),
            new Vector2(201, 269), new Vector2(240, 249), new Vector2(279, 269),
            new Vector2(312, 306), new Vector2(337, 352), new Vector2(352, 403),
            new Vector2(354, 449), new Vector2(339, 488), new Vector2(312, 516)
        };
        const float FoilTouchRadius = 32;
        const int FoilTrackSubdivisions = 8;
        static readonly Vector2[] FoilTrack = BuildFoilTrack();

        Material _foilMaterial;
        Mesh _foilSheet;
        RenderTexture _foilLayer;
        CommandBuffer _foilCommands;
        bool _foilInitialized;
        Texture _renderedWrapper;
        float _renderedPeel = -1, _shownPeel = -1, _lastPeelTime;
        float _foilExitAt = -10, _foilExitFrom;

        void ResetFoilFeedback()
        {
            _shownPeel = -1;
            _foilExitAt = -10;
        }

        void DrawFoil()
        {
            if (Event.current.type != EventType.Repaint) return;
            float target = P.PendingFoilPeel;
            if (_shownPeel < 0 || target - _shownPeel < .0005f) _shownPeel = target;
            else _shownPeel = Mathf.Lerp(_shownPeel, target, 1 - Mathf.Exp(-28 * (Now - _lastPeelTime)));
            _lastPeelTime = Now;

            Sprite(UnwrapArt, "opening-atlas", 2, 2, 2, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, _shownPeel * 4)));
            DrawFoilSheet(_shownPeel);
            float grip = _shownPeel * (FoilSeam.Length - 1);
            Color remaining = Hex("8B6C49"), traced = Hex("258173");
            for (int i = 0; i < FoilSeam.Length - 1; i++)
            {
                for (int dash = 0; dash < 2; dash++)
                {
                    float along = i + .10f + dash * .5f;
                    Vector2 start = FoilPosition(along), end = FoilPosition(along + .20f);
                    UnwrapStroke(start, end, Cream, 6);
                    Color dashColor = Color.Lerp(remaining, traced, Mathf.InverseLerp(along, along + .20f, grip));
                    UnwrapStroke(start, end, dashColor, 3.4f);
                }
            }
            Vector2 direction = (FoilPosition(grip + .1f) - FoilPosition(grip - .1f)).normalized;
            DrawFoilThumb(FoilPosition(grip), direction);
        }

        void FollowFoil(Vector2 pointer)
        {
            Vector2 start = _previousUnwrapPointer;
            _previousUnwrapPointer = pointer;
            if (start == pointer) return;

            float peel = P.PendingFoilPeel;
            // Sweep the pointer so fast movement still follows the continuous track.
            int samples = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(start, pointer) / 6), 1, 64);
            for (int i = 1; i <= samples && peel < 1; i++)
                peel = ProjectFoilProgress(peel, Vector2.Lerp(start, pointer, (float)i / samples));
            if (_game.PeelFoil(peel)) UnwrapChanged(UnwrapStage.Foil);
        }

        static Vector2[] BuildFoilTrack()
        {
            int count = (FoilSeam.Length - 1) * FoilTrackSubdivisions;
            var track = new Vector2[count + 1];
            for (int i = 0; i <= count; i++) track[i] = FoilPosition(i / (float)FoilTrackSubdivisions);
            return track;
        }

        static float ProjectFoilProgress(float peel, Vector2 pointer)
        {
            int last = FoilTrack.Length - 1;
            int around = Mathf.FloorToInt(peel * last);
            int first = Mathf.Max(0, around - FoilTrackSubdivisions);
            int end = Mathf.Min(last, around + FoilTrackSubdivisions + 4);
            float distance = FoilTouchRadius * FoilTouchRadius;
            float closest = peel;
            // Search near the leading edge to prevent shortcuts across the egg.
            for (int segment = first; segment < end; segment++)
            {
                Vector2 edge = FoilTrack[segment + 1] - FoilTrack[segment];
                Vector2 offset = pointer - FoilTrack[segment];
                float fraction = Mathf.Clamp01(Vector2.Dot(offset, edge) / edge.sqrMagnitude);
                float squared = (offset - edge * fraction).sqrMagnitude;
                if (squared >= distance) continue;
                distance = squared;
                closest = (segment + fraction) / last;
            }
            if (closest >= (last - 2f) / last && (pointer - FoilTrack[last]).sqrMagnitude <= 9 * 9)
                return 1;
            return Mathf.Max(peel, closest);
        }

        static Vector2 FoilPosition(float along)
        {
            int last = FoilSeam.Length - 1;
            int segment = Mathf.Clamp(Mathf.FloorToInt(along), 0, last - 1);
            float t = Mathf.Clamp01(along - segment);
            Vector2 a = FoilSeam[Mathf.Max(0, segment - 1)], b = FoilSeam[segment];
            Vector2 c = FoilSeam[segment + 1], d = FoilSeam[Mathf.Min(last, segment + 2)];
            return .5f * ((2 * b) + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t
                + (-a + 3 * b - 3 * c + d) * t * t * t);
        }

        static void DrawFoilThumb(Vector2 grip, Vector2 direction)
        {
            Vector2 side = new Vector2(-direction.y, direction.x);
            Panel(new Rect(grip.x - 16, grip.y - 13, 32, 32), Hex("B9A17F"), 16);
            Panel(new Rect(grip.x - 16, grip.y - 16, 32, 32), Cream, 16);
            Panel(new Rect(grip.x - 13.5f, grip.y - 13.5f, 27, 27), Ink, 13.5f);
            Vector2 start = grip - direction * 4, tip = grip + direction * 5;
            UnwrapStroke(start - side * 5, tip, Cream, 2.5f);
            UnwrapStroke(start + side * 5, tip, Cream, 2.5f);
        }

        void DrawLastFoilFold()
        {
            float t = (Now - _foilExitAt) / .23f;
            if (t >= 1 || Event.current.type != EventType.Repaint) return;
            DrawFoilSheet(Mathf.SmoothStep(_foilExitFrom, 1, t));
        }

        void DrawFoilSheet(float amount)
        {
            var wrapper = P.PendingToy >= 0 && EggGame.SeriesOf(P.PendingToy) == EggAlbum.ArchivedDeepIndex
                ? Art("Album/Foil/" + EggAlbum.ArchivedDeep.Art) : EggWrapper(P.PendingEggType);
            if (wrapper == null) return;
            if (!_foilInitialized) CreateFoilSheet();
            if (_foilMaterial == null)
            {
                if (amount >= 1) return;
                Rect rect = new Rect(UnwrapArt.x + UnwrapArt.width * (.175f + .65f * amount),
                    UnwrapArt.y + UnwrapArt.height * .067f, UnwrapArt.width * .65f * (1 - amount), UnwrapArt.height * .825f);
                GUI.DrawTextureWithTexCoords(rect, wrapper, new Rect(amount, 0, 1 - amount, 1), true);
                return;
            }
            if (_renderedPeel != amount || _renderedWrapper != wrapper || !_foilLayer.IsCreated())
            {
                _renderedWrapper = wrapper;
                _renderedPeel = amount;
                _foilMaterial.mainTexture = wrapper;
                _foilMaterial.SetFloat("_Peel", amount);
                if (!_foilLayer.IsCreated()) _foilLayer.Create();
                var previousTarget = RenderTexture.active;
                Graphics.ExecuteCommandBuffer(_foilCommands);
                RenderTexture.active = previousTarget;
            }
            Color old = GUI.color;
            GUI.color *= new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, (amount - .92f) / .08f));
            GUI.DrawTexture(UnwrapArt, _foilLayer, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        void CreateFoilSheet()
        {
            _foilInitialized = true;
            var shader = Resources.Load<Shader>("Sunny/FoilPeel");
            if (shader == null || !shader.isSupported) return;
            _foilMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            const int columns = 80, rows = 88;
            var vertices = new Vector3[(columns + 1) * (rows + 1)];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[columns * rows * 6];
            int index = 0;
            for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++)
            {
                int i = y * (columns + 1) + x;
                vertices[i] = new Vector3((float)x / columns, (float)y / rows, 0);
                uvs[i] = new Vector2(vertices[i].x, 1 - vertices[i].y);
                if (x == columns || y == rows) continue;
                triangles[index++] = i; triangles[index++] = i + columns + 1; triangles[index++] = i + 1;
                triangles[index++] = i + 1; triangles[index++] = i + columns + 1; triangles[index++] = i + columns + 2;
            }
            _foilSheet = new Mesh { name = "Foil sheet", vertices = vertices, uv = uvs, triangles = triangles };
            _foilSheet.UploadMeshData(true);
            _foilLayer = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
                { name = "Lifted foil", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            _foilCommands = new CommandBuffer { name = "Draw lifted foil" };
            _foilCommands.SetRenderTarget(_foilLayer);
            _foilCommands.ClearRenderTarget(true, true, Color.clear);
            _foilCommands.DrawMesh(_foilSheet, Matrix4x4.identity, _foilMaterial, 0, 1);
            _foilCommands.DrawMesh(_foilSheet, Matrix4x4.identity, _foilMaterial, 0, 0);
        }

        void DisposeFoilSheet()
        {
            _foilCommands?.Release();
            if (_foilLayer != null) { _foilLayer.Release(); Destroy(_foilLayer); }
            if (_foilSheet != null) Destroy(_foilSheet);
            if (_foilMaterial != null) Destroy(_foilMaterial);
        }
    }
}
