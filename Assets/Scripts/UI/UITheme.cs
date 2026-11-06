// Фаунария — визуальный язык интерфейса (v3): светлая магическая палитра.
// Сохранена композиция референсов, но тёмные стеклянные поверхности заменены
// воздушными светлыми с достаточным контрастом текста и разделителей.
using System.Collections.Generic;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed class UITheme
    {
        public Color Back = new Color(0.945f, 0.957f, 0.980f, 1f);
        public Color BackAccent = new Color(0.855f, 0.895f, 0.965f, 1f);
        public Color Card = new Color(1f, 1f, 1f, 0.96f);
        public Color CardRaised = new Color(1f, 1f, 1f, 1f);
        public Color Sunken = new Color(0.885f, 0.910f, 0.950f, 1f);
        public Color Stroke = new Color(0.670f, 0.725f, 0.820f, 0.72f);
        public Color StrokeStrong = new Color(0.390f, 0.475f, 0.625f, 0.82f);
        public Color Accent = new Color(0.825f, 0.565f, 0.145f, 1f);
        public Color AccentSoft = new Color(0.980f, 0.895f, 0.690f, 1f);
        public Color AccentText = new Color(0.105f, 0.080f, 0.035f, 1f);
        public Color Neon = new Color(0.075f, 0.520f, 0.665f, 1f);
        public Color NeonDeep = new Color(0.705f, 0.865f, 0.930f, 1f);
        public Color Text = new Color(0.105f, 0.135f, 0.205f, 1f);
        public Color TextDim = new Color(0.285f, 0.345f, 0.455f, 1f);
        public Color TextMute = new Color(0.415f, 0.485f, 0.600f, 1f);
        public Color Success = new Color(0.075f, 0.545f, 0.335f, 1f);
        public Color Danger = new Color(0.785f, 0.220f, 0.225f, 1f);

        public static readonly UITheme Root = new UITheme();
        public static UITheme Game => Overlay(Root.Accent, Root.Neon, Root.NeonDeep, Root.BackAccent);
        public static UITheme Merge => Overlay(new Color(0.105f, 0.555f, 0.625f, 1f), new Color(0.175f, 0.625f, 0.745f, 1f), new Color(0.735f, 0.895f, 0.935f, 1f), new Color(0.815f, 0.915f, 0.950f, 1f));
        public static UITheme Book => Overlay(new Color(0.535f, 0.355f, 0.815f, 1f), new Color(0.555f, 0.425f, 0.865f, 1f), new Color(0.885f, 0.835f, 0.975f, 1f), new Color(0.915f, 0.885f, 0.985f, 1f));
        public static UITheme Laws => Overlay(new Color(0.075f, 0.545f, 0.385f, 1f), new Color(0.105f, 0.615f, 0.435f, 1f), new Color(0.765f, 0.925f, 0.865f, 1f), new Color(0.825f, 0.945f, 0.900f, 1f));
        public static UITheme Debug => Overlay(new Color(0.355f, 0.425f, 0.595f, 1f), new Color(0.385f, 0.525f, 0.735f, 1f), new Color(0.835f, 0.880f, 0.950f, 1f), new Color(0.885f, 0.915f, 0.965f, 1f));

        public static UITheme Overlay(Color accent, Color neon, Color neonDeep, Color backAccent)
        {
            return new UITheme
            {
                Accent = accent,
                AccentSoft = Color.Lerp(new Color(0.94f, 0.94f, 0.96f, 1f), accent, 0.18f),
                AccentText = UIGfx.Luminance(accent) > 0.55f ? new Color(0.05f, 0.06f, 0.08f, 1f) : Color.white,
                Neon = neon,
                NeonDeep = neonDeep,
                BackAccent = backAccent,
            };
        }
    }

    public static class Layout
    {
        public static Rect SafeRect
        {
            get
            {
                var safe = Screen.safeArea;
                if (safe.width <= 0f || safe.height <= 0f) return new Rect(0, 0, Screen.width, Screen.height);
                return new Rect(safe.x, Screen.height - safe.yMax, safe.width, safe.height);
            }
        }

        public static bool IsPhone => SafeRect.width < 560f || SafeRect.height > SafeRect.width * 1.15f;
        public static float NavHeight => IsPhone ? 62f : 68f;
        public static float NavBottomGap => 14f;
        public static float NavReserve => NavHeight + NavBottomGap * 2f;
        public static float ColumnWidth
        {
            get
            {
                float pad = IsPhone ? 14f : 24f;
                float max = IsPhone ? 620f : 760f;
                return Mathf.Min(max, Mathf.Max(0f, SafeRect.width - pad * 2f));
            }
        }
        public static float ColumnX => SafeRect.x + Mathf.Round((SafeRect.width - ColumnWidth) * 0.5f);
        public static float TopBarHeight => IsPhone ? 62f : 68f;
        public static float TopGap => SafeRect.y + (IsPhone ? 10f : 14f);
    }

    public static class Tokens
    {
        public const int Space1 = 4, Space2 = 8, Space3 = 12, Space4 = 16, Space5 = 22, Space6 = 30;
        public const float RadiusCard = 26f, RadiusInner = 18f, RadiusChip = 13f, RadiusPill = 999f;
        public const int FontDisplay = 24, FontTitle = 17, FontBody = 13, FontCaption = 10, FontMicro = 9;
        public static bool Narrow => Layout.IsPhone;
    }

    public static class UIGfx
    {
        const int RoundTexSize = 128;
        static readonly Dictionary<int, Texture2D> RoundCache = new Dictionary<int, Texture2D>();
        static readonly List<Texture2D> RoundOrder = new List<Texture2D>();
        static readonly Dictionary<int, Texture2D> GradientCache = new Dictionary<int, Texture2D>();
        static readonly Dictionary<(Color, Color, float), Texture2D> SurfaceCache = new Dictionary<(Color, Color, float), Texture2D>();

        static Texture2D RoundWhite(float radiusPx)
        {
            int key = Mathf.Clamp(Mathf.RoundToInt(radiusPx), 1, RoundTexSize / 2);
            if (RoundCache.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = MakeMask(RoundTexSize, key);
            RoundCache[key] = tex;
            RoundOrder.Add(tex);
            return tex;
        }

        static Texture2D MakeMask(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float sx = x + 0.5f, sy = y + 0.5f;
                float qx = Mathf.Abs(sx - size * 0.5f) - (size * 0.5f - radius);
                float qy = Mathf.Abs(sy - size * 0.5f) - (size * 0.5f - radius);
                float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f - d) * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D RoundTexture(Color fill, Color stroke, float radius)
        {
            float r = Mathf.Clamp(radius, 1f, 48f);
            var key = (fill, stroke, r);
            if (SurfaceCache.TryGetValue(key, out var cached) && cached != null) return cached;

            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float sx = x + 0.5f, sy = y + 0.5f;
                float qx = Mathf.Abs(sx - size * 0.5f) - (size * 0.5f - r);
                float qy = Mathf.Abs(sy - size * 0.5f) - (size * 0.5f - r);
                float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                float alpha = Mathf.Clamp01(0.5f - d);
                Color color = fill;
                if (stroke.a > 0.001f) color = Color.Lerp(fill, stroke, Mathf.Clamp01(d + 1.5f) * stroke.a);
                color.a *= alpha;
                px[y * size + x] = color;
            }
            tex.SetPixels32(px);
            tex.Apply();
            SurfaceCache[key] = tex;
            return tex;
        }

        static Texture2D GradientTex(Color top)
        {
            int hash = Mathf.RoundToInt(top.r * 255f) << 24 | Mathf.RoundToInt(top.g * 255f) << 16 | Mathf.RoundToInt(top.b * 255f) << 8 | Mathf.RoundToInt(top.a * 255f);
            if (GradientCache.TryGetValue(hash, out var cached) && cached != null) return cached;
            const int h = 32;
            var tex = new Texture2D(1, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            for (int i = 0; i < h; i++) tex.SetPixel(0, i, Color.Lerp(top, new Color(top.r, top.g, top.b, 0f), i / (float)(h - 1)));
            tex.Apply();
            GradientCache[hash] = tex;
            return tex;
        }

        public static Texture2D Halo()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(size * 0.5f, size * 0.5f)) / (size * 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d) * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static void Shadow(Rect rect, float radius, Color themeBack, float strength = 0.55f)
        {
            if (rect.width < 4f || rect.height < 4f) return;
            var saved = GUI.color;
            GUI.color = new Color(themeBack.r * 0.25f, themeBack.g * 0.32f, themeBack.b * 0.45f, 0.14f * strength);
            GUI.DrawTexture(new Rect(rect.x - rect.height * 0.12f, rect.y + rect.height * 0.10f, rect.width + rect.height * 0.24f, rect.height * 0.94f), Halo(), ScaleMode.StretchToFill, true);
            GUI.color = saved;
        }

        public static void Glass(Rect rect, Color fill, float radius, Color stroke, Color back, bool glow = false)
        {
            radius = RadiusOf(rect, radius);
            Shadow(rect, radius, back);
            Panel(rect, fill, radius, stroke, 1f);
            TopGlow(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, Mathf.Min(rect.height * 0.55f, rect.height * 0.5f + 10f)), new Color(1f, 1f, 1f, glow ? 0.10f : 0.04f), rect.height * 0.5f, radius);
        }

        public static void Panel(Rect rect, Color fill, float radius, Color? stroke = null, float strokeWidth = 1f, Color? glow = null)
        {
            if (rect.width < 1f || rect.height < 1f) return;
            radius = RadiusOf(rect, radius);
            var saved = GUI.color;
            GUI.color = fill;
            GUI.DrawTexture(rect, RoundWhite(radius), ScaleMode.StretchToFill, true);
            if (stroke.HasValue && stroke.Value.a > 0.001f)
            {
                GUI.color = stroke.Value * GUI.color;
                GUI.DrawTexture(rect, RoundTexture(Color.clear, stroke.Value, radius), ScaleMode.StretchToFill, true);
            }
            if (glow.HasValue) TopGlow(rect, glow.Value, rect.height * 0.5f, radius);
            GUI.color = saved;
        }

        public static void TopGlow(Rect rect, Color color, float height, float radius)
        {
            if (rect.width < 1f || rect.height < 1f) return;
            var saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, GradientTex(color), ScaleMode.StretchToFill, true);
            GUI.color = saved;
        }

        public static void Hairline(Rect rect, Color color)
        {
            if (rect.height < 1f) return;
            var saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = saved;
        }

        public static float RadiusOf(Rect rect, float radius) => Mathf.Min(radius, rect.height * 0.5f);
        public static float Luminance(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;

        public static void Label(Rect rect, string text, GUIStyle style, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var savedAlign = style.alignment;
            var savedColor = style.normal.textColor;
            style.alignment = align;
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
            style.alignment = savedAlign;
            style.normal.textColor = savedColor;
        }

        public static void Glyph(Rect rect, Color color, int kind)
        {
            var saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, RoundWhite(Mathf.Min(rect.width, rect.height) * 0.18f));
            GUI.color = saved;
        }

        public static void HasDropGlyph(Rect rect, Color color)
        {
            var saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, RoundWhite(rect.width * 0.5f));
            GUI.color = saved;
        }
    }
}
