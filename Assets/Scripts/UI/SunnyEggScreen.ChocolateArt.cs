using System;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        const int ShellResolution = 384;
        const int ChipResolution = 30;
        const int ChipsPerImpact = 6;
        const float ShatterDuration = .48f;

        // Rows in the chocolate atlas cell, measured to the shell edge where it meets the foil.
        static readonly Vector3[] ShellOutline =
        {
            new Vector3(.126f, .494f, .505f), new Vector3(.156f, .428f, .570f),
            new Vector3(.196f, .380f, .620f), new Vector3(.244f, .341f, .657f),
            new Vector3(.340f, .283f, .714f), new Vector3(.435f, .251f, .745f),
            new Vector3(.540f, .236f, .759f), new Vector3(.640f, .243f, .751f),
            new Vector3(.722f, .269f, .724f), new Vector3(.772f, .298f, .700f),
            new Vector3(.820f, .334f, .655f), new Vector3(.861f, .387f, .608f),
            new Vector3(.884f, .490f, .515f)
        };
        static readonly Color32 CocoaWall = new Color32(88, 37, 20, 255);
        static readonly Color32 CocoaCrumb = new Color32(210, 137, 94, 255);
        readonly float[] _chocolateHitAt = new float[EggGame.ChocolateHits];
        readonly ChocolateCut[] _chocolateCuts = new ChocolateCut[EggGame.ChocolateHits];
        Vector2 _chocolatePress;
        float _lastChocolateHit = -10;
        int _chocolateApplied = -1;
        bool _chocolateShatterReady;
        Texture2D _chocolateShell, _chocolateInterior, _chocolateChips, _chocolateShatter;
        Color32[] _wholeChocolate, _brokenChocolate, _chipPixels, _shatterPixels;
        Texture2D _chocolateShadow;
        Color32[] _chocolateShadowPixels;
        Vector2[] _shellEdges;

        readonly struct ChocolateCut
        {
            public readonly Vector2 Center;
            public readonly float Radius;
            public readonly Vector2[] Contour;

            public ChocolateCut(Vector2 center, float radius, Vector2[] contour)
            {
                Center = center;
                Radius = radius;
                Contour = contour;
            }
        }

        Vector2 ChocolateShake()
        {
            float energy = Mathf.Clamp01(1 - (Now - _lastChocolateHit) * 10);
            return new Vector2(Mathf.Sin((1 - energy) * 14) * energy * 4, -energy * 2);
        }

        Vector2 ChocolatePosition(Vector2 pointer)
        {
            Vector2 local = pointer - UnwrapArt.position - ChocolateShake();
            return new Vector2(local.x / UnwrapArt.width, local.y / UnwrapArt.height);
        }

        static bool HitsChocolate(Vector2 uv)
        {
            Vector2 edge = ChocolateEdges(uv.y);
            return uv.x >= edge.x && uv.x <= edge.y;
        }

        static Vector2 ChocolateEdges(float y)
        {
            if (y < ShellOutline[0].x || y > ShellOutline[ShellOutline.Length - 1].x)
                return new Vector2(1, 0);
            for (int row = 1; row < ShellOutline.Length; row++)
            {
                Vector3 bottom = ShellOutline[row];
                if (y > bottom.x) continue;
                Vector3 top = ShellOutline[row - 1];
                float t = (y - top.x) / (bottom.x - top.x);
                return new Vector2(Mathf.Lerp(top.y, bottom.y, t), Mathf.Lerp(top.z, bottom.z, t));
            }
            return new Vector2(1, 0);
        }

        void RecordChocolateHit()
        {
            _lastChocolateHit = Now;
            _chocolateHitAt[P.PendingChocolateImpacts.Count - 1] = Now;
        }

        void ResetChocolateFeedback()
        {
            _lastChocolateHit = -10;
            _chocolateApplied = -1;
            _chocolateShatterReady = false;
            Array.Clear(_chocolateHitAt, 0, _chocolateHitAt.Length);
        }

        void DisposeChocolateArt()
        {
            Destroy(_chocolateShell);
            Destroy(_chocolateInterior);
            Destroy(_chocolateShadow);
            Destroy(_chocolateChips);
            Destroy(_chocolateShatter);
        }

        void DrawChocolate()
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect art = UnwrapArt;
            art.position += ChocolateShake();
            int hits = P.PendingUnwrapProgress;
            if (hits == 0 || !PrepareChocolate(hits))
            {
                Sprite(art, "opening-atlas", 2, 2, 2);
                return;
            }

            Rect hollow = new Rect(art.x + 6, art.y + 6, art.width - 12, art.height - 12);
            GUI.DrawTexture(hollow, _chocolateInterior);
            Texture2D capsule = Art("unwrap-capsule");
            if (capsule != null)
            {
                Color previous = GUI.color;
                float light = Mathf.Lerp(.64f, .88f, hits / (float)EggGame.ChocolateHits);
                GUI.color *= new Color(light, light * .95f, light * .88f, 1);
                GUI.DrawTextureWithTexCoords(new Rect(art.x + 108, art.y + 178, 114, 95), capsule, CapsuleBottomUv, true);
                GUI.DrawTextureWithTexCoords(new Rect(art.x + 108, art.y + 102, 114, 82), capsule, CapsuleTopUv, true);
                GUI.color = previous;
            }
            GUI.DrawTexture(art, _chocolateShadow);
            GUI.DrawTexture(art, _chocolateShell);
            DrawImpactChips(hits);
        }

        bool PrepareChocolate(int hits)
        {
            if (_chocolateShell == null && !CaptureChocolate()) return false;
            if (_chocolateApplied < 0)
            {
                Array.Copy(_wholeChocolate, _brokenChocolate, _wholeChocolate.Length);
                _chocolateApplied = 0;
            }
            if (hits <= _chocolateApplied) return true;

            for (int hit = _chocolateApplied; hit < hits; hit++)
            {
                Vector2 center = P.PendingChocolateImpacts[hit] * ShellResolution;
                StampChocolateCut(hit, center);
                StampImpactChips(hit, center);
            }
            _chocolateShell.SetPixels32(_brokenChocolate);
            _chocolateShell.Apply(false);
            UpdateChocolateShadow();
            _chocolateChips.SetPixels32(_chipPixels);
            _chocolateChips.Apply(false);
            _chocolateApplied = hits;
            return true;
        }

        void UpdateChocolateShadow()
        {
            if (_chocolateShadow == null)
            {
                _chocolateShadow = ChocolateTexture(ShellResolution, ShellResolution);
                _chocolateShadowPixels = new Color32[_brokenChocolate.Length];
            }
            // Project the remaining shell onto the recessed capsule. Three nearby samples soften the rim.
            for (int y = 9; y < ShellResolution; y++)
            {
                Vector2 edge = _shellEdges[y];
                for (int x = Mathf.Max(8, Mathf.CeilToInt(edge.x)); x < edge.y; x++)
                {
                    int pixel = ShellPixel(x, y);
                    int open = 255 - _brokenChocolate[pixel].a;
                    int cast = _brokenChocolate[ShellPixel(x - 3, y - 5)].a
                        + _brokenChocolate[ShellPixel(x - 5, y - 7)].a
                        + _brokenChocolate[ShellPixel(x - 7, y - 9)].a;
                    _chocolateShadowPixels[pixel] = new Color32(42, 18, 10, (byte)(open * cast / (255 * 5)));
                }
            }
            _chocolateShadow.SetPixels32(_chocolateShadowPixels);
            _chocolateShadow.Apply(false);
        }

        bool CaptureChocolate()
        {
            Texture2D atlas = Art("opening-atlas");
            if (atlas == null) return false;
            _chocolateShell = ChocolateTexture(ShellResolution, ShellResolution);
            var previous = RenderTexture.active;
            bool wasSrgb = GL.sRGBWrite;
            var target = RenderTexture.GetTemporary(ShellResolution, ShellResolution, 0, RenderTextureFormat.ARGB32);
            try
            {
                GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                Graphics.Blit(atlas, target, new Vector2(.5f, .5f), Vector2.zero);
                RenderTexture.active = target;
                _chocolateShell.ReadPixels(new Rect(0, 0, ShellResolution, ShellResolution), 0, 0, false);
                _wholeChocolate = _chocolateShell.GetPixels32();
            }
            finally
            {
                GL.sRGBWrite = wasSrgb;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }

            _brokenChocolate = new Color32[_wholeChocolate.Length];
            _shellEdges = new Vector2[ShellResolution];
            var interior = new Color32[_wholeChocolate.Length];
            for (int y = 0; y < ShellResolution; y++)
            {
                Vector2 edge = ChocolateEdges((y + .5f) / ShellResolution) * ShellResolution;
                _shellEdges[y] = edge;
                for (int x = Mathf.Max(0, Mathf.CeilToInt(edge.x)); x < edge.y; x++)
                {
                    int pixel = ShellPixel(x, y);
                    Color32 shade = Color32.Lerp(new Color32(46, 18, 12, 255), _wholeChocolate[pixel], .17f);
                    shade.a = (byte)Mathf.Min(_wholeChocolate[pixel].a, Mathf.Clamp01((edge.y - x) * .6f) * 255);
                    interior[pixel] = shade;
                }
            }
            _chocolateInterior = ChocolateTexture(ShellResolution, ShellResolution);
            _chocolateInterior.SetPixels32(interior);
            _chocolateInterior.Apply(false, true);
            _chocolateChips = ChocolateTexture(ChipResolution * ChipsPerImpact, ChipResolution * EggGame.ChocolateHits);
            _chipPixels = new Color32[_chocolateChips.width * _chocolateChips.height];
            return true;
        }

        static Texture2D ChocolateTexture(int width, int height) =>
            new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };

        static int ShellPixel(int x, int y) => (ShellResolution - 1 - y) * ShellResolution + x;

        void StampChocolateCut(int hit, Vector2 center)
        {
            float radius = 18 + hit * 1.35f;
            for (int earlier = 0; earlier < hit; earlier++)
            {
                ChocolateCut previous = _chocolateCuts[earlier];
                float distance = ChocolateCutDistance(previous.Contour, center, out _);
                radius = Mathf.Max(radius, 16 - distance);
                float offset = (previous.Center - center).magnitude;
                if (offset < 17) radius = Mathf.Max(radius, previous.Radius + 8.5f - offset * .28f);
            }

            // The same location keeps its fracture pattern as repeated hits push its edge outward.
            int seed = Mathf.RoundToInt(center.x * 3) * 17 + Mathf.RoundToInt(center.y * 3) * 41;
            var rim = new Vector2[13];
            for (int corner = 0; corner < rim.Length; corner++)
            {
                float angle = seed * .016f + (corner + ChocolateNoise(corner, seed) * .61f)
                    * Mathf.PI * 2 / rim.Length;
                float reach = radius * (.72f + ChocolateNoise(corner + 31, seed) * .42f);
                if (corner % 5 == 2) reach *= 1.36f;
                rim[corner] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * .88f) * reach;
            }
            _chocolateCuts[hit] = new ChocolateCut(center, radius, rim);
            RasterizeChocolatePolygon(rim, 4.3f, false);

            Vector2 neighbor = Vector2.zero;
            float maxLink = 94;
            for (int earlier = 0; earlier < hit; earlier++)
            {
                Vector2 delta = _chocolateCuts[earlier].Center - center;
                if (delta.sqrMagnitude <= (radius + 9) * (radius + 9) || delta.sqrMagnitude >= maxLink * maxLink)
                    continue;
                neighbor = delta;
                maxLink = delta.magnitude;
            }
            float heading = neighbor == Vector2.zero ? seed * .071f : Mathf.Atan2(neighbor.y, neighbor.x);
            int branches = 2 + (seed & 1);
            for (int branch = 0; branch < branches; branch++)
            {
                float angle = heading + branch * 2.31f;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float reach = branch == 0 && neighbor != Vector2.zero
                    ? maxLink
                    : radius + 23 + ChocolateNoise(seed, branch + 47) * 18;
                StampChocolateFissure(center, direction, radius, reach, seed, branch);
            }
        }

        void StampChocolateFissure(Vector2 center, Vector2 direction, float radius, float reach, int seed, int branch)
        {
            Vector2 side = new Vector2(-direction.y, direction.x);
            float lean = ChocolateNoise(seed + 4, branch) > .5f ? 1 : -1;
            Vector2 root = center + direction * (radius * .55f);
            Vector2 elbow = center + direction * Mathf.Lerp(radius, reach, .24f) + side * (7 * lean);
            Vector2 knee = center + direction * Mathf.Lerp(radius, reach, .65f) - side * (4 * lean);
            Vector2 tip = center + direction * reach;
            if (branch < 2)
            {
                var face = new[]
                {
                    center + direction * (radius * .72f) + side * (4 * lean),
                    knee + side * (1.5f * lean),
                    elbow + side * ((14 + ChocolateNoise(seed, branch + 4) * 8) * lean)
                };
                RasterizeChocolatePolygon(face, 1, true);
            }
            var fissure = new[]
            {
                root + side * 4.5f, elbow + side * 2.9f, knee + side * 1.45f,
                tip, knee - side * 1.45f, elbow - side * 2.9f, root - side * 4.5f
            };
            RasterizeChocolatePolygon(fissure, 1.85f, false);
        }

        void RasterizeChocolatePolygon(Vector2[] polygon, float bevel, bool fractureFace)
        {
            Vector2 min = polygon[0], max = polygon[0];
            foreach (Vector2 point in polygon)
            {
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            float shadow = bevel * 1.75f;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(min.x - shadow));
            int x1 = Mathf.Min(ShellResolution - 1, Mathf.CeilToInt(max.x + shadow));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(min.y - shadow));
            int y1 = Mathf.Min(ShellResolution - 1, Mathf.CeilToInt(max.y + shadow));
            for (int y = y0; y <= y1; y++)
            {
                Vector2 limits = _shellEdges[y];
                int left = Mathf.Max(x0, Mathf.CeilToInt(limits.x));
                int right = Mathf.Min(x1, Mathf.FloorToInt(limits.y));
                for (int x = left; x <= right; x++)
                {
                    int pixel = ShellPixel(x, y);
                    Color32 source = _brokenChocolate[pixel];
                    if (source.a < 8) continue;
                    float distance = ChocolateCutDistance(polygon, new Vector2(x + .5f, y + .5f), out Vector2 normal);
                    if (distance > shadow) continue;
                    float grain = ChocolateNoise(x, y);
                    if (fractureFace)
                    {
                        Color32 rough = Color32.Lerp(CocoaWall, CocoaCrumb, .14f + grain * .21f);
                        rough.a = source.a;
                        _brokenChocolate[pixel] = Color32.Lerp(source, rough, Mathf.Clamp01(.5f - distance) * .42f);
                        continue;
                    }
                    float wallLight = Mathf.Clamp01(.55f - normal.x * .32f - normal.y * .24f + (grain - .5f) * .55f);
                    Color32 wall = Color32.Lerp(CocoaWall, CocoaCrumb, wallLight);
                    Color32 surface = Color32.Lerp(source, CocoaWall, Mathf.Clamp01((shadow - distance) / (bevel * 2.55f)));
                    Color32 color = Color32.Lerp(wall, surface, Mathf.InverseLerp(bevel * .65f, bevel * 1.22f, distance + grain));
                    color.a = (byte)Mathf.RoundToInt(source.a * Mathf.Clamp01(distance + .5f));
                    _brokenChocolate[pixel] = color;
                }
            }
        }

        // Measure the polygon in texture pixels so the chipped cross-section has a constant thickness.
        static float ChocolateCutDistance(Vector2[] polygon, Vector2 point, out Vector2 normal)
        {
            float nearest = float.MaxValue;
            Vector2 closest = point;
            bool inside = false;
            Vector2 start = polygon[polygon.Length - 1];
            foreach (Vector2 end in polygon)
            {
                Vector2 edge = end - start;
                Vector2 toPoint = point - start;
                if ((start.y > point.y) != (end.y > point.y) && point.x < start.x + toPoint.y * edge.x / edge.y)
                    inside = !inside;
                Vector2 candidate = start + edge * Mathf.Clamp01(Vector2.Dot(toPoint, edge) / edge.sqrMagnitude);
                float distance = (point - candidate).sqrMagnitude;
                if (distance < nearest)
                {
                    nearest = distance;
                    closest = candidate;
                }
                start = end;
            }
            float length = Mathf.Sqrt(nearest);
            normal = (point - closest) / Mathf.Max(.001f, length);
            return inside ? -length : length;
        }

        void StampImpactChips(int hit, Vector2 impact)
        {
            for (int chip = 0; chip < ChipsPerImpact; chip++)
            {
                Vector2 direction = _chocolateCuts[hit].Contour[chip * 2] - impact;
                Vector2 sample = impact + direction * .66f;
                float size = 4 + ChocolateNoise(hit + 81, chip) * 9;
                var corners = new Vector2[5];
                Vector2 center = Vector2.one * (ChipResolution / 2f);
                for (int corner = 0; corner < corners.Length; corner++)
                {
                    float angle = (corner + ChocolateNoise(hit + corner, chip) * .43f) * Mathf.PI * 2 / corners.Length;
                    corners[corner] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * size;
                }
                for (int y = 0; y < ChipResolution; y++)
                    for (int x = 0; x < ChipResolution; x++)
                    {
                        float distance = ChocolateCutDistance(corners, new Vector2(x + .5f, y + .5f), out Vector2 normal);
                        int pixel = (hit * ChipResolution + ChipResolution - 1 - y) * _chocolateChips.width
                            + chip * ChipResolution + x;
                        if (distance >= .5f)
                        {
                            _chipPixels[pixel] = default;
                            continue;
                        }
                        float sourceY = Mathf.Clamp(sample.y + y - center.y, ShellResolution * .15f, ShellResolution * .85f);
                        Vector2 limits = _shellEdges[(int)sourceY];
                        int sourceX = Mathf.FloorToInt(Mathf.Clamp(sample.x + x - center.x, limits.x + 2, limits.y - 2));
                        Color32 face = _wholeChocolate[ShellPixel(sourceX, (int)sourceY)];
                        Color32 edge = Color32.Lerp(CocoaWall, CocoaCrumb, .57f - normal.y * .24f);
                        Color32 color = Color32.Lerp(edge, face, Mathf.InverseLerp(-.8f, -2.6f, distance));
                        color.a = (byte)Mathf.RoundToInt(Mathf.Clamp01(.5f - distance) * 255);
                        _chipPixels[pixel] = color;
                    }
            }
        }

        static float ChocolateNoise(int x, int y)
        {
            unchecked
            {
                uint hash = (uint)(x * 374761393 + y * 668265263);
                hash = (hash ^ (hash >> 13)) * 1274126177u;
                return ((hash ^ (hash >> 16)) & 1023u) / 1023f;
            }
        }

        void DrawImpactChips(int hits)
        {
            for (int hit = 0; hit < hits; hit++)
            {
                float age = Now - _chocolateHitAt[hit];
                if (_chocolateHitAt[hit] <= 0 || age >= ShatterDuration) continue;
                Vector2 uv = P.PendingChocolateImpacts[hit];
                Vector2 impact = UnwrapArt.position + Vector2.Scale(uv, UnwrapArt.size);
                for (int chip = 0; chip < ChipsPerImpact; chip++)
                {
                    float angle = (chip + ChocolateNoise(hit, chip + 13) * .69f) * Mathf.PI * 2 / ChipsPerImpact;
                    float speed = 80 + ChocolateNoise(hit, chip + 20) * 124;
                    Vector2 travel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (speed * age);
                    Vector2 center = impact + travel + new Vector2(0, age * age * 270);
                    float size = ChipResolution * (.66f + ChocolateNoise(hit + 24, chip) * .36f);
                    var frame = new Rect(center.x - size / 2, center.y - size / 2, size, size);
                    var tex = new Rect(chip / (float)ChipsPerImpact, hit / (float)EggGame.ChocolateHits,
                        1f / ChipsPerImpact, 1f / EggGame.ChocolateHits);
                    float spin = ((chip & 1) == 0 ? 240 : -290) * age;
                    DrawChocolatePiece(frame, tex, _chocolateChips, spin, center,
                        1 - Mathf.InverseLerp(.23f, ShatterDuration, age));
                }
            }
        }

        void DrawFinalChocolateBreak()
        {
            float age = Now - _lastChocolateHit;
            if (age >= ShatterDuration || P.PendingChocolateImpacts.Count != EggGame.ChocolateHits ||
                !PrepareChocolate(EggGame.ChocolateHits)) return;
            if (!_chocolateShatterReady) PrepareShatter();
            float t = Mathf.Clamp01(age / ShatterDuration);
            for (int piece = 0; piece < 4; piece++)
            {
                float side = piece % 2 == 0 ? -1 : 1;
                float up = piece < 2 ? -1 : 1;
                Rect frame = UnwrapArt;
                frame.position += new Vector2(side * t * 68, up * t * 21 + t * t * 110);
                Vector2 pivot = frame.center + new Vector2(side * 38, up * 57);
                var tex = new Rect((piece % 2) * .5f, (piece / 2) * .5f, .5f, .5f);
                DrawChocolatePiece(frame, tex, _chocolateShatter, side * (up < 0 ? 25 : 16) * t, pivot,
                    1 - Mathf.InverseLerp(.22f, 1, t));
            }
            DrawImpactChips(EggGame.ChocolateHits);
        }

        void PrepareShatter()
        {
            if (_chocolateShatter == null)
            {
                _chocolateShatter = ChocolateTexture(ShellResolution * 2, ShellResolution * 2);
                _shatterPixels = new Color32[_chocolateShatter.width * _chocolateShatter.height];
            }
            Array.Clear(_shatterPixels, 0, _shatterPixels.Length);
            Vector2 impact = P.PendingChocolateImpacts[EggGame.ChocolateHits - 1] * ShellResolution;
            float splitX = Mathf.Clamp(impact.x, 165, 221);
            float splitY = Mathf.Clamp(impact.y, 142, 253);
            for (int y = 0; y < ShellResolution; y++)
            {
                Vector2 limits = _shellEdges[y];
                float vertical = splitX + Mathf.Sin(y * .071f) * 9 + Mathf.Sin(y * .19f) * 3;
                for (int x = Mathf.CeilToInt(limits.x); x <= Mathf.FloorToInt(limits.y); x++)
                {
                    Color32 chocolate = _brokenChocolate[ShellPixel(x, y)];
                    float horizontal = splitY + Mathf.Sin(x * .079f) * 8 + Mathf.Sin(x * .21f) * 3;
                    int column = x < vertical ? 0 : ShellResolution;
                    int row = y < horizontal ? 0 : ShellResolution;
                    _shatterPixels[(ShellResolution - 1 - y + row) * _chocolateShatter.width + x + column] = chocolate;
                }
            }
            _chocolateShatter.SetPixels32(_shatterPixels);
            _chocolateShatter.Apply(false);
            _chocolateShatterReady = true;
        }

        static void DrawChocolatePiece(Rect frame, Rect tex, Texture2D texture, float spin, Vector2 center, float opacity)
        {
            Matrix4x4 matrix = GUI.matrix;
            Color color = GUI.color;
            GUIUtility.RotateAroundPivot(spin, center);
            GUI.color = new Color(color.r, color.g, color.b, color.a * opacity);
            GUI.DrawTextureWithTexCoords(frame, texture, tex, true);
            GUI.color = color;
            GUI.matrix = matrix;
        }
    }
}
