// Фаунария — визуальный язык интерфейса (v4): проверенная геометрия v2 + светлая палитра.
// Панели рисуются в координатах назначения через GUI.DrawTexture с радиусом,
// поэтому широкие карточки и навигация остаются скруглёнными прямоугольниками,
// а не растягиваются в линзы. nine-slice текстуры используются только в GUIStyle.
using System.Collections.Generic;
using UnityEngine;

namespace Faunaria.UI
{
    /// <summary>Палитра темы: поверхности и акценты одного экрана.</summary>
    public sealed class UITheme
    {
        public Color Back = new Color(0.945f, 0.957f, 0.980f, 1f);
        public Color BackAccent = new Color(0.855f, 0.895f, 0.965f, 1f);
        public Color Card = new Color(1f, 1f, 1f, 0.96f);
        public Color CardRaised = new Color(1f, 1f, 1f, 1f);
        public Color Sunken = new Color(0.885f, 0.910f, 0.950f, 1f);
        public Color Stroke = new Color(0.670f, 0.725f, 0.820f, 0.72f);
        public Color StrokeStrong = new Color(0.340f, 0.410f, 0.550f, 0.90f);
        public Color Accent = new Color(0.680f, 0.440f, 0.100f, 1f);
        public Color AccentSoft = new Color(0.985f, 0.935f, 0.820f, 1f);
        public Color AccentText = new Color(0.105f, 0.080f, 0.035f, 1f);
        public Color Neon = new Color(0.040f, 0.430f, 0.560f, 1f);
        public Color NeonDeep = new Color(0.705f, 0.865f, 0.930f, 1f);
        public Color Text = new Color(0.105f, 0.135f, 0.205f, 1f);
        public Color TextDim = new Color(0.285f, 0.345f, 0.455f, 1f);
        public Color TextMute = new Color(0.330f, 0.390f, 0.500f, 1f);
        public Color Success = new Color(0.060f, 0.460f, 0.280f, 1f);
        public Color Danger = new Color(0.785f, 0.220f, 0.225f, 1f);

        public static readonly UITheme Root = new UITheme();

        public static UITheme Game => Overlay(Root.Accent, Root.Neon, Root.NeonDeep, Root.BackAccent);

        public static UITheme Merge => Overlay(
            new Color(0.055f, 0.400f, 0.475f, 1f),
            new Color(0.040f, 0.430f, 0.560f, 1f),
            new Color(0.735f, 0.895f, 0.935f, 1f),
            new Color(0.815f, 0.915f, 0.950f, 1f));

        public static UITheme Book => Overlay(
            new Color(0.535f, 0.355f, 0.815f, 1f),
            new Color(0.555f, 0.425f, 0.865f, 1f),
            new Color(0.885f, 0.835f, 0.975f, 1f),
            new Color(0.915f, 0.885f, 0.985f, 1f));

        public static UITheme Laws => Overlay(
            new Color(0.060f, 0.410f, 0.270f, 1f),
            new Color(0.060f, 0.460f, 0.280f, 1f),
            new Color(0.765f, 0.925f, 0.865f, 1f),
            new Color(0.825f, 0.945f, 0.900f, 1f));

        public static UITheme Debug => Overlay(
            new Color(0.355f, 0.425f, 0.595f, 1f),
            new Color(0.385f, 0.525f, 0.735f, 1f),
            new Color(0.835f, 0.880f, 0.950f, 1f),
            new Color(0.885f, 0.915f, 0.965f, 1f));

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

    /// <summary>Сетка экрана: колонка контента, нижний бар, безопасные отступы.</summary>
    public static class Layout
    {
        /// <summary>На телефоне интерфейс занимает всю ширину с полями 14 px.</summary>
        // Screen.safeArea uses bottom-left coordinates; IMGUI uses top-left.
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

        /// <summary>Высота плавающего бара навигации вместе с отступом.</summary>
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

    /// <summary>Токены отступов, радиусов и шрифтов, читаемые панелями.</summary>
    public static class Tokens
    {
        public const int Space1 = 4;
        public const int Space2 = 8;
        public const int Space3 = 12;
        public const int Space4 = 16;
        public const int Space5 = 22;
        public const int Space6 = 30;

        public const float RadiusCard = 26f;
        public const float RadiusInner = 18f;
        public const float RadiusChip = 13f;
        public const float RadiusPill = 999f;

        public const int FontDisplay = 24;
        public const int FontTitle = 17;
        public const int FontBody = 13;
        public const int FontCaption = 10;
        public const int FontMicro = 9;

        public static bool Narrow => Layout.IsPhone;
    }

    /// <summary>Скругления, градиенты и минималистичные иконки.</summary>
    public static class UIGfx
    {
        const int RoundTexSize = 128;
        static readonly Dictionary<int, Texture2D> RoundCache = new Dictionary<int, Texture2D>();
        static readonly List<Texture2D> RoundOrder = new List<Texture2D>();
        static readonly Dictionary<int, Texture2D> GradientCache = new Dictionary<int, Texture2D>();

        static Texture2D RoundWhite(float radiusPx)
        {
            int key = Mathf.Clamp(Mathf.RoundToInt(radiusPx), 1, RoundTexSize / 2);
            if (RoundCache.TryGetValue(key, out var cached) && cached != null) return cached;

            if (RoundOrder.Count > 48)
            {
                for (int i = 0; i < 24; i++)
                {
                    if (RoundOrder[i] == null) continue;
                    RoundCache.Remove(Mathf.RoundToInt(RoundOrder[i].height * 0.5f));
                    Object.Destroy(RoundOrder[i]);
                    RoundOrder[i] = null;
                }
                RoundOrder.RemoveRange(0, 24);
            }

            int size = RoundTexSize;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float sx = x + 0.5f, sy = y + 0.5f;
                    float cx = Mathf.Clamp(sx, key, size - key);
                    float cy = Mathf.Clamp(sy, key, size - key);
                    float d = Vector2.Distance(new Vector2(sx, sy), new Vector2(cx, cy));
                    float alpha = Mathf.Clamp01(key + 0.75f - d);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            RoundCache[key] = tex;
            RoundOrder.Add(tex);
            return tex;
        }

        static Texture2D GradientTex(Color top)
        {
            var key = new Color32((byte)(top.r * 255), (byte)(top.g * 255), (byte)(top.b * 255), (byte)(top.a * 255));
            int hash = key.r << 24 | key.g << 16 | key.b << 8 | key.a;
            if (GradientCache.TryGetValue(hash, out var cached) && cached != null) return cached;

            const int h = 32;
            var tex = new Texture2D(1, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            for (int i = 0; i < h; i++)
            {
                float t = i / (float)(h - 1);              // 0 — низ текстуры, 1 — верх
                var c = Color.Lerp(top, new Color(top.r, top.g, top.b, 0f), t);
                tex.SetPixel(0, i, c);
            }
            tex.Apply();
            GradientCache[hash] = tex;
            return tex;
        }

        /// <summary>«Таблетка» со скруглением для встроенных GUIStyle-фонов.</summary>
        static readonly Dictionary<(Color, Color, float), Texture2D> SurfaceCache = new Dictionary<(Color, Color, float), Texture2D>();

        public static Texture2D RoundTexture(Color fill, Color stroke, float radius)
        {
            const int size = 96;
            float r = Mathf.Clamp(radius, 1f, size * 0.5f);
            var key = (fill, stroke, r);
            if (SurfaceCache.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float sx = x + 0.5f, sy = y + 0.5f;
                // Signed distance retains the one-pixel outline on straight
                // edges as well as corners when the texture is nine-sliced.
                float qx = Mathf.Abs(sx - size * 0.5f) - (size * 0.5f - r);
                float qy = Mathf.Abs(sy - size * 0.5f) - (size * 0.5f - r);
                float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude
                    + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                float alpha = Mathf.Clamp01(0.5f - d);
                var color = fill;
                if (stroke.a > 0.001f)
                {
                    float edge = Mathf.Clamp01(d + 1.5f);
                    color = Color.Lerp(fill, stroke, edge * stroke.a);
                }
                color.a *= alpha;
                px[y * size + x] = color;
            }
            tex.SetPixels32(px);
            tex.Apply();
            SurfaceCache[key] = tex;
            return tex;
        }

        static Texture2D _halo;
        /// <summary>Мягкое радиальное свечение (фон и подсветка).</summary>
        public static Texture2D Halo()
        {
            if (_halo != null) return _halo;
            const int s = 128;
            _halo = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[s * s];
            var center = new Vector2(s * 0.5f, s * 0.5f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / (s * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                a *= a;
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            _halo.SetPixels32(px);
            _halo.Apply();
            return _halo;
        }

        /// <summary>Кэш 9-слайсных скруглённых текстур. Ключ = целочисленный радиус (в пикселях исходной текстуры).</summary>
        static readonly Dictionary<int, Texture2D> RoundWhiteCache = new Dictionary<int, Texture2D>();
        static readonly List<Texture2D> RoundWhiteOrder = new List<Texture2D>();

        /// <summary>Генерирует (или возвращает из кэша) текстуру скруглённого прямоугольника
        /// для 9-слайса. Радиус всегда фиксирован в пикселях текстуры, поэтому при растяжении
        /// углы остаются круглыми, а не «квадратными». Вызывайте с единым радиусом для всех панелей.</summary>
        static Texture2D RoundWhiteForSlice(int radiusPx)
        {
            radiusPx = Mathf.Clamp(radiusPx, 1, RoundTexSize / 2 - 1);
            if (RoundWhiteCache.TryGetValue(radiusPx, out var cached) && cached != null) return cached;

            if (RoundWhiteOrder.Count > 64)
            {
                for (int i = 0; i < 32; i++)
                {
                    if (RoundWhiteOrder[i] == null) continue;
                    RoundWhiteCache.Remove(Mathf.RoundToInt(RoundWhiteOrder[i].height * 0.5f));
                    Object.Destroy(RoundWhiteOrder[i]);
                    RoundWhiteOrder[i] = null;
                }
                RoundWhiteOrder.RemoveRange(0, 32);
            }

            int size = RoundTexSize;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            float r = radiusPx;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float sx = x + 0.5f, sy = y + 0.5f;
                    float cx = Mathf.Clamp(sx, r, size - r);
                    float cy = Mathf.Clamp(sy, r, size - r);
                    float d = Vector2.Distance(new Vector2(sx, sy), new Vector2(cx, cy));
                    float alpha = Mathf.Clamp01(r + 0.8f - d);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            RoundWhiteCache[radiusPx] = tex;
            RoundWhiteOrder.Add(tex);
            return tex;
        }

        /// <summary>Срез 9-слайса: радиус углов в пикселях текстуры. ВАЖНО: значение slice
        /// не должно меняться при растяжении панели — иначе углы «квадратятся». Используем
        /// фиксированный размер кэша (RoundTexSize), а slice всегда равен этому размеру.</summary>
        public static float Slice(float radius)
        {
            // slice задаётся в пикселях исходной текстуры, а не в пикселях экрана.
            // Для 9-слайса border(left/top) — это половина ширины «угловой» части текстуры.
            // Мы всегда используем половину текстуры, чтобы при любом растяжении углы
            // оставались круглыми, а не превращались в прямоугольники.
            return RoundTexSize * 0.5f;
        }

        /// <summary>Срез 9-слайса: по фотографиям углов референса радиус ? 1/5 высоты блока.</summary>
        public static float RadiusOf(Rect rect, float radius) => Mathf.Min(radius, rect.height * 0.5f);

        /// <summary>Мягкая «линза» под карточкой: тень, чтобы блок не выглядел плоским.</summary>
        public static void Shadow(Rect rect, float radius, Color themeBack, float strength = 0.55f)
        {
            if (rect.width < 4f || rect.height < 4f) return;
            var saved = GUI.color;
            GUI.color = new Color(0.12f, 0.18f, 0.32f, 0.12f * strength);
            var tex = Halo();
            GUI.DrawTexture(new Rect(rect.x - rect.height * 0.18f, rect.y + rect.height * 0.16f,
                rect.width + rect.height * 0.36f, rect.height * 0.9f), tex, ScaleMode.StretchToFill, true);
            GUI.color = saved;
        }

        /// <summary>Стеклянная поверхность: тень, заливка, тонкая обводка и верхний блик.</summary>
        public static void Glass(Rect rect, Color fill, float radius, Color stroke, Color back, bool glow = false)
        {
            radius = RadiusOf(rect, radius);
            Shadow(rect, radius, back);
            Panel(rect, fill, radius, stroke, 1f);
            TopGlow(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, Mathf.Min(rect.height * 0.55f, rect.height * 0.5f + 10f)),
                new Color(1f, 1f, 1f, glow ? 0.08f : 0.05f), rect.height * 0.5f, radius);
        }

        public static float Luminance(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;

        /// <summary>Скруглённый прямоугольник: заливка, опциональная обводка и нижняя подсветка.</summary>
        public static void Panel(Rect rect, Color fill, float radius, Color? stroke = null, float strokeWidth = 1f, Color? glow = null)
        {
            if (rect.width < 1f || rect.height < 1f) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            // The rounded DrawTexture overload takes an explicit tint. GUI.color is
            // not a substitute for that argument (it previously painted white ovals).
            // A white source plus a destination-space radius also avoids stretching
            // circular source textures across wide cards. The rounded overload draws
            // an opaque center, so translucent fills are composited offline first.
            radius = Mathf.Clamp(radius, 0f, Mathf.Min(rect.width, rect.height) * 0.5f);
            if (stroke.HasValue && stroke.Value.a > 0.002f)
            {
                float pad = Mathf.Max(1f, strokeWidth);
                var outer = new Rect(rect.x - pad, rect.y - pad, rect.width + pad * 2f, rect.height + pad * 2f);
                GUI.DrawTexture(outer, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                    stroke.Value * GUI.color, 0f, radius + pad);
            }
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                fill * GUI.color, 0f, radius);
        }

        public static void Panel(Rect rect, Color fill, Color stroke, Color glow, float radius, float strokeWidth = 1f)
        {
            Panel(rect, fill, radius, stroke, strokeWidth, glow);
        }

        /// <summary>Верхний тонкий градиент «стекла» — панель выглядит освещённой сверху.</summary>
        public static void TopGlow(Rect rect, Color color, float height, float radius)
        {
            rect.height = Mathf.Min(rect.height, height);
            if (rect.height <= 1f) return;
            var saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, GradientTex(color), ScaleMode.StretchToFill, true);
            GUI.color = saved;
        }

        public static void Hairline(Rect rect, Color color)
        {
            if (rect.width <= 0f || rect.height <= 0f) return;
            var saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = saved;
        }

        static Texture2D _ring;
        static Texture2D Ring()
        {
            if (_ring != null) return _ring;
            const int s = 64;
            _ring = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var center = new Vector2(s * 0.5f, s * 0.5f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float outer = Mathf.Clamp01(s * 0.5f - d);
                float inner = Mathf.Clamp01(d - (s * 0.5f - 3.2f));
                _ring.SetPixel(x, y, new Color(1f, 1f, 1f, outer * inner));
            }
            _ring.Apply();
            return _ring;
        }

        static Texture2D _triangle;
        static Texture2D Triangle()
        {
            if (_triangle != null) return _triangle;
            const int s = 64;
            _triangle = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float t = (y + 0.5f) / s;                       // 1 — вершина
                float half = (1f - t) * 0.5f * s * 0.86f;
                float dx = Mathf.Abs(x + 0.5f - s * 0.5f);
                float alpha = Mathf.Clamp01(half - dx + 0.75f) * Mathf.Clamp01((t - 0.08f) * 40f);
                _triangle.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
            _triangle.Apply();
            return _triangle;
        }

        static Texture2D _diamond;
        static Texture2D Diamond()
        {
            if (_diamond != null) return _diamond;
            const int s = 64;
            _diamond = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - s * 0.5f);
                float dy = Mathf.Abs(y + 0.5f - s * 0.5f);
                float alpha = Mathf.Clamp01(s * 0.5f - (dx + dy) + 0.75f);
                _diamond.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
            _diamond.Apply();
            return _diamond;
        }

        static Texture2D _drop;
        /// <summary>Иконка капли (стихия воды) — заменяет эмодзи в шапке.</summary>
        public static Texture2D Drop()
        {
            if (_drop != null) return _drop;
            const int s = 64;
            _drop = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = (x + 0.5f) / s - 0.5f;
                float v = (y + 0.5f) / s;                     // 1 — низ (круглая часть)
                float r = 0.30f;
                float cy = 0.62f;
                float dCircle = Mathf.Sqrt(u * u / (r * r) + (v - cy) * (v - cy) / (r * r));
                float halfWidth = Mathf.Clamp01((cy - v) / cy) * r * 2.6f;
                float tail = v > cy ? 0f : Mathf.Clamp01(1f - Mathf.Abs(u) / Mathf.Max(0.0001f, halfWidth));
                float a = Mathf.Clamp01((1f - dCircle) * s * 0.5f);
                a = Mathf.Max(a, Mathf.Clamp01(tail * s * 0.06f));
                _drop.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            _drop.Apply();
            return _drop;
        }

        public static void HasDropGlyph(Rect rect, Color color)
        {
            var saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Drop(), ScaleMode.ScaleToFit, true);
            GUI.color = saved;
        }

        /// <summary>Минималистичная «руническая» иконка вместо эмодзи: кольцо, ромб или треугольник.</summary>
        public static void Glyph(Rect rect, Color color, int kind = 0)
        {
            var tex = kind == 1 ? Triangle() : (kind == 2 ? Diamond() : Ring());
            var saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, tex, ScaleMode.ScaleToFit, true);
            GUI.color = saved;
        }

        public static void Label(Rect rect, string text, GUIStyle style, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var saved = style.normal.textColor;
            style.normal.textColor = color;
            style.alignment = align;
            GUI.Label(rect, text, style);
            style.normal.textColor = saved;
        }
    }
}
