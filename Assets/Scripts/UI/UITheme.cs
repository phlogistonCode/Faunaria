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
        // Compatibility theme for existing overlays; use the same visual tokens as Tapai.
        public Color Back = TapaiPalette.Page;
        public Color BackAccent = TapaiPalette.PageDeep;
        public Color Card = TapaiPalette.Card;
        public Color CardRaised = TapaiPalette.CardWhite;
        public Color Sunken = TapaiPalette.Track;
        public Color Stroke = TapaiPalette.Line;
        public Color StrokeStrong = TapaiPalette.LineStrong;
        public Color Accent = TapaiPalette.Coral;
        public Color AccentSoft = TapaiPalette.CoralLight;
        public Color AccentText = TapaiPalette.CtaInk;
        public Color Neon = TapaiPalette.Teal;
        public Color NeonDeep = TapaiPalette.TealLight;
        public Color Text = TapaiPalette.Ink;
        public Color TextDim = TapaiPalette.InkSoft;
        public Color TextMute = TapaiPalette.InkMute;
        public Color Success = TapaiPalette.Hex("#12745D");
        public Color Danger = TapaiPalette.Hex("#AE3936");

        public static readonly UITheme Root = new UITheme();

        public static UITheme Game => Overlay(Root.Accent, Root.Neon, Root.NeonDeep, Root.BackAccent);

        public static UITheme Merge => Overlay(
            new Color(0.145f, 0.510f, 0.510f, 1f),
            new Color(0.176f, 0.478f, 0.545f, 1f),
            new Color(0.855f, 0.925f, 0.925f, 1f),
            new Color(0.898f, 0.949f, 0.941f, 1f));

        public static UITheme Book => Overlay(
            new Color(0.573f, 0.443f, 0.729f, 1f),
            new Color(0.510f, 0.420f, 0.690f, 1f),
            new Color(0.914f, 0.882f, 0.965f, 1f),
            new Color(0.945f, 0.925f, 0.976f, 1f));

        public static UITheme Laws => Overlay(
            new Color(0.400f, 0.510f, 0.290f, 1f),
            new Color(0.310f, 0.470f, 0.350f, 1f),
            new Color(0.886f, 0.925f, 0.851f, 1f),
            new Color(0.925f, 0.945f, 0.890f, 1f));

        /// <summary>Экран «Улучшения»: мягкий шалфей, отличный от Перерождения.</summary>
        public static UITheme Upgrade => Overlay(
            new Color(0.184f, 0.490f, 0.431f, 1f),
            new Color(0.184f, 0.490f, 0.431f, 1f),
            new Color(0.863f, 0.937f, 0.902f, 1f),
            new Color(0.898f, 0.949f, 0.918f, 1f));

        public static UITheme Debug => Overlay(
            new Color(0.420f, 0.435f, 0.470f, 1f),
            new Color(0.400f, 0.470f, 0.560f, 1f),
            new Color(0.886f, 0.906f, 0.937f, 1f),
            new Color(0.918f, 0.929f, 0.953f, 1f));

        public static UITheme Overlay(Color accent, Color neon, Color neonDeep, Color backAccent)
        {
            return new UITheme
            {
                Accent = accent,
                AccentSoft = Color.Lerp(new Color(0.988f, 0.973f, 0.953f, 1f), accent, 0.16f),
                AccentText = TapaiPalette.CtaInk,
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
        // В 9:16-превью (F8) GUI.matrix уже масштабирует координаты, поэтому
        // логической рамкой служит дизайн-размер 360x640.
        public static Rect SafeRect
        {
            get
            {
                if (UIAnchors.Active) return UIAnchors.LogicalFrame;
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

        // Единый набор размеров иконок: не смешиваем 12/16/20/28 в одном слое.
        public const float IconSm = 16f;   // чипы, подсказки, счётчики
        public const float IconMd = 20f;   // навигация, шапка
        public const float IconLg = 28f;   // аватары коллекции
        public const float IconXl = 56f;   // окно рождения

        public static bool Narrow => Layout.IsPhone;
    }

    /// <summary>Семантические иконки: один набор контурных глифов с общей толщиной штриха.</summary>
    public enum GlyphId
    {
        None = 0,
        Flame, Water, Wind, Stone, Spark, Hybrid,
        Drop, Egg, Chammik, Pinnacle,
        Tap, Blueprint, Book, Rebirth, Sliders,
        Info, Lock, Check, Warning, Reset,
        // Экраны и состояния дизайн-системы (UI_UX_SPEC.md §3.4).
        Gift, Gear, Close, ChevronRight, Sparkle, Sound, Vibration, Motion,
        Calendar, Clock, Coin, Heart, ArrowRight, Plus, Trophy, Play, Upgrade
    }

    /// <summary>Скругления, градиенты и минималистичные иконки.</summary>
    public static class UIGfx
    {
        static readonly Dictionary<int, Texture2D> GradientCache = new Dictionary<int, Texture2D>();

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



        /// <summary>Радиус панели ограничен половиной высоты блока.</summary>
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

        // ===== Иконки: единый контурный набор (без эмодзи, без смешанных заливок) =====

        const int GlyphTexSize = 96;
        static readonly int[] GlyphBuckets = { 12, 16, 22, 32, 56 };
        static readonly Dictionary<(GlyphId, int), Texture2D> GlyphCache = new Dictionary<(GlyphId, int), Texture2D>();

        sealed class GlyphShape
        {
            public readonly List<Vector2[]> Lines = new List<Vector2[]>();
            public readonly List<Vector3> Circles = new List<Vector3>();
            public readonly List<Vector3> Dots = new List<Vector3>();
        }
        static readonly Dictionary<GlyphId, GlyphShape> ShapeCache = new Dictionary<GlyphId, GlyphShape>();

        static Vector2 P(float x, float y) => new Vector2(x, y);

        static Vector2[] Path(params float[] xy)
        {
            var pts = new Vector2[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = P(xy[i * 2], xy[i * 2 + 1]);
            return pts;
        }

        static Vector2[] RingPath(float cx, float cy, float rx, float ry, int segments = 20)
        {
            var pts = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                pts[i] = P(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry);
            }
            return pts;
        }

        static Vector2[] ArcPath(float cx, float cy, float r, float degStart, float degEnd, int segments = 12)
        {
            var pts = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(degStart, degEnd, i / (float)segments) * Mathf.Deg2Rad;
                pts[i] = P(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            return pts;
        }

        static Vector2[] HexPath(float r)
        {
            var pts = new Vector2[7];
            for (int i = 0; i < 6; i++)
            {
                float a = -Mathf.PI * 0.5f + i * Mathf.PI / 3f;
                pts[i] = P(0.5f + Mathf.Cos(a) * r, 0.5f + Mathf.Sin(a) * r);
            }
            pts[6] = pts[0];
            return pts;
        }

        static Vector2[] StarPath(int points, float outer, float inner)
        {
            var pts = new Vector2[points * 2 + 1];
            for (int i = 0; i < points * 2; i++)
            {
                float a = -Mathf.PI * 0.5f + i * Mathf.PI / points;
                float rr = (i & 1) == 0 ? outer : inner;
                pts[i] = P(0.5f + Mathf.Cos(a) * rr, 0.5f + Mathf.Sin(a) * rr);
            }
            pts[points * 2] = pts[0];
            return pts;
        }

        static void Shapes(GlyphId id, List<Vector2[]> lines, List<Vector3> circles, List<Vector3> dots)
        {
            switch (id)
            {
                case GlyphId.Flame:
                    // Язык пламени: острый верх, волнистые бока и внутренний язычок.
                    lines.Add(Path(0.50f, 0.06f, 0.40f, 0.24f, 0.31f, 0.39f, 0.28f, 0.55f,
                        0.27f, 0.70f, 0.35f, 0.83f, 0.50f, 0.90f, 0.65f, 0.83f, 0.73f, 0.70f,
                        0.72f, 0.55f, 0.69f, 0.39f, 0.60f, 0.24f, 0.50f, 0.06f));
                    lines.Add(Path(0.50f, 0.42f, 0.42f, 0.58f, 0.44f, 0.72f, 0.50f, 0.79f,
                        0.56f, 0.72f, 0.58f, 0.58f, 0.50f, 0.42f));
                    break;

                case GlyphId.Water:
                    for (int row = 0; row < 3; row++)
                    {
                        float baseY = 0.30f + row * 0.20f;
                        float phase = row == 2 ? Mathf.PI : 0f;
                        var pts = new Vector2[9];
                        for (int i = 0; i < 9; i++)
                        {
                            float x = 0.12f + i * 0.095f;
                            float y = baseY + (row == 1 ? 0f : 0.045f * Mathf.Sin(i * Mathf.PI * 0.5f + phase));
                            pts[i] = P(x, y);
                        }
                        lines.Add(pts);
                    }
                    break;

                case GlyphId.Wind:
                    lines.Add(Path(0.14f, 0.30f, 0.66f, 0.30f, 0.78f, 0.42f, 0.66f, 0.42f));
                    lines.Add(Path(0.20f, 0.50f, 0.82f, 0.50f));
                    lines.Add(Path(0.14f, 0.70f, 0.66f, 0.70f, 0.78f, 0.58f, 0.66f, 0.58f));
                    break;

                case GlyphId.Stone:
                    lines.Add(HexPath(0.40f));
                    lines.Add(Path(0.5f, 0.10f, 0.35f, 0.44f, 0.5f, 0.90f));
                    lines.Add(Path(0.5f, 0.10f, 0.65f, 0.44f, 0.5f, 0.90f));
                    break;

                case GlyphId.Spark:
                    // Молния: зигзаг-разряд, не звезда (звезда зарезервирована за Pinnacle).
                    lines.Add(Path(0.56f, 0.06f, 0.30f, 0.54f, 0.47f, 0.54f, 0.40f, 0.92f,
                        0.70f, 0.44f, 0.53f, 0.44f, 0.56f, 0.06f));
                    break;

                case GlyphId.Hybrid:
                    circles.Add(new Vector3(0.36f, 0.5f, 0.26f));
                    circles.Add(new Vector3(0.64f, 0.5f, 0.26f));
                    break;

                case GlyphId.Drop:
                    lines.Add(Path(0.5f, 0.08f, 0.684f, 0.416f));
                    lines.Add(ArcPath(0.5f, 0.60f, 0.26f, -45f, 225f, 16));
                    lines.Add(Path(0.316f, 0.416f, 0.5f, 0.08f));
                    break;

                case GlyphId.Egg:
                    lines.Add(RingPath(0.5f, 0.5f, 0.27f, 0.36f, 20));
                    dots.Add(new Vector3(0.40f, 0.50f, 0.035f));
                    dots.Add(new Vector3(0.50f, 0.50f, 0.035f));
                    dots.Add(new Vector3(0.60f, 0.50f, 0.035f));
                    break;

                case GlyphId.Chammik:
                    circles.Add(new Vector3(0.5f, 0.5f, 0.38f));
                    dots.Add(new Vector3(0.38f, 0.44f, 0.055f));
                    dots.Add(new Vector3(0.62f, 0.44f, 0.055f));
                    lines.Add(ArcPath(0.5f, 0.54f, 0.16f, 20f, 160f, 10));
                    break;

                case GlyphId.Pinnacle:
                    lines.Add(StarPath(5, 0.44f, 0.19f));
                    dots.Add(new Vector3(0.5f, 0.5f, 0.06f));
                    break;

                case GlyphId.Tap:
                    // Original pointer silhouette, not a generic target badge.
                    lines.Add(Path(0.42f, 0.53f, 0.42f, 0.16f, 0.46f, 0.10f, 0.52f, 0.10f,
                        0.57f, 0.16f, 0.57f, 0.42f, 0.66f, 0.38f, 0.74f, 0.43f,
                        0.82f, 0.43f, 0.88f, 0.51f, 0.87f, 0.70f, 0.77f, 0.88f,
                        0.50f, 0.91f, 0.37f, 0.80f, 0.18f, 0.58f, 0.17f, 0.51f,
                        0.22f, 0.46f, 0.28f, 0.47f, 0.42f, 0.61f));
                    lines.Add(Path(0.15f, 0.25f, 0.24f, 0.31f));
                    lines.Add(Path(0.27f, 0.09f, 0.31f, 0.20f));
                    break;

                case GlyphId.Blueprint:
                    lines.Add(Path(0.14f, 0.14f, 0.44f, 0.14f, 0.44f, 0.44f, 0.14f, 0.44f, 0.14f, 0.14f));
                    lines.Add(Path(0.56f, 0.14f, 0.86f, 0.14f, 0.86f, 0.44f, 0.56f, 0.44f, 0.56f, 0.14f));
                    lines.Add(Path(0.14f, 0.56f, 0.44f, 0.56f, 0.44f, 0.86f, 0.14f, 0.86f, 0.14f, 0.56f));
                    lines.Add(Path(0.56f, 0.56f, 0.86f, 0.56f, 0.86f, 0.86f, 0.56f, 0.86f, 0.56f, 0.56f));
                    break;

                case GlyphId.Book:
                    lines.Add(Path(0.5f, 0.24f, 0.14f, 0.18f, 0.14f, 0.78f, 0.5f, 0.82f, 0.86f, 0.78f, 0.86f, 0.18f, 0.5f, 0.24f));
                    lines.Add(Path(0.5f, 0.24f, 0.5f, 0.82f));
                    lines.Add(Path(0.22f, 0.38f, 0.42f, 0.40f));
                    lines.Add(Path(0.58f, 0.40f, 0.78f, 0.38f));
                    lines.Add(Path(0.22f, 0.62f, 0.42f, 0.64f));
                    lines.Add(Path(0.58f, 0.64f, 0.78f, 0.62f));
                    break;

                case GlyphId.Rebirth:
                    lines.Add(ArcPath(0.5f, 0.5f, 0.32f, 10f, 170f, 10));
                    lines.Add(ArcPath(0.5f, 0.5f, 0.32f, 190f, 350f, 10));
                    for (int k = 0; k < 2; k++)
                    {
                        float a = (170f + k * 180f) * Mathf.Deg2Rad;
                        float c = Mathf.Cos(a), s = Mathf.Sin(a);
                        lines.Add(Path(0.5f + c * 0.32f, 0.5f + s * 0.32f, 0.5f + Mathf.Cos(a - 0.7f) * 0.20f, 0.5f + Mathf.Sin(a - 0.7f) * 0.20f));
                        lines.Add(Path(0.5f + c * 0.32f, 0.5f + s * 0.32f, 0.5f + Mathf.Cos(a + 0.7f) * 0.20f, 0.5f + Mathf.Sin(a + 0.7f) * 0.20f));
                    }
                    break;

                case GlyphId.Sliders:
                    lines.Add(Path(0.14f, 0.28f, 0.86f, 0.28f));
                    lines.Add(Path(0.14f, 0.50f, 0.86f, 0.50f));
                    lines.Add(Path(0.14f, 0.72f, 0.86f, 0.72f));
                    dots.Add(new Vector3(0.36f, 0.28f, 0.075f));
                    dots.Add(new Vector3(0.64f, 0.50f, 0.075f));
                    dots.Add(new Vector3(0.44f, 0.72f, 0.075f));
                    break;

                case GlyphId.Info:
                    circles.Add(new Vector3(0.5f, 0.5f, 0.36f));
                    lines.Add(Path(0.5f, 0.34f, 0.5f, 0.60f));
                    dots.Add(new Vector3(0.5f, 0.70f, 0.055f));
                    break;

                case GlyphId.Lock:
                    // Замок: дужка сверху, корпус и замочная скважина.
                    lines.Add(ArcPath(0.5f, 0.44f, 0.17f, 180f, 360f, 10));
                    lines.Add(Path(0.33f, 0.44f, 0.33f, 0.50f));
                    lines.Add(Path(0.67f, 0.44f, 0.67f, 0.50f));
                    lines.Add(Path(0.24f, 0.46f, 0.76f, 0.46f, 0.76f, 0.86f, 0.24f, 0.86f, 0.24f, 0.46f));
                    dots.Add(new Vector3(0.5f, 0.62f, 0.055f));
                    lines.Add(Path(0.5f, 0.62f, 0.5f, 0.75f));
                    break;

                case GlyphId.Check:
                    circles.Add(new Vector3(0.5f, 0.5f, 0.36f));
                    lines.Add(Path(0.32f, 0.51f, 0.45f, 0.64f, 0.68f, 0.36f));
                    break;

                case GlyphId.Warning:
                    lines.Add(Path(0.5f, 0.10f, 0.92f, 0.84f, 0.08f, 0.84f, 0.5f, 0.10f));
                    lines.Add(Path(0.5f, 0.38f, 0.5f, 0.62f));
                    dots.Add(new Vector3(0.5f, 0.72f, 0.045f));
                    break;

                case GlyphId.Reset:
                    lines.Add(ArcPath(0.5f, 0.5f, 0.32f, -40f, 250f, 14));
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float a = -40f * Mathf.Deg2Rad;
                        lines.Add(Path(0.5f + Mathf.Cos(a) * 0.32f, 0.5f + Mathf.Sin(a) * 0.32f,
                            0.5f + Mathf.Cos(a + k * 0.65f) * 0.20f, 0.5f + Mathf.Sin(a + k * 0.65f) * 0.20f));
                    }
                    dots.Add(new Vector3(0.5f, 0.5f, 0.05f));
                    break;

                // ===== Новые контурные глифы: тот же стиль, ~2px, без эмодзи =====

                case GlyphId.Gift:
                    lines.Add(Path(0.14f, 0.40f, 0.86f, 0.40f, 0.86f, 0.86f, 0.14f, 0.86f, 0.14f, 0.40f));
                    lines.Add(Path(0.14f, 0.40f, 0.20f, 0.24f, 0.80f, 0.24f, 0.86f, 0.40f));
                    lines.Add(Path(0.5f, 0.24f, 0.5f, 0.86f));
                    lines.Add(ArcPath(0.38f, 0.24f, 0.12f, 180f, 350f, 8));
                    lines.Add(ArcPath(0.62f, 0.24f, 0.12f, 190f, 360f, 8));
                    break;

                case GlyphId.Gear:
                    lines.Add(RingPath(0.5f, 0.5f, 0.20f, 0.20f, 16));
                    circles.Add(new Vector3(0.5f, 0.5f, 0.10f));
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI * 0.25f;
                        float c = Mathf.Cos(a), s = Mathf.Sin(a);
                        lines.Add(Path(0.5f + c * 0.20f, 0.5f + s * 0.20f,
                            0.5f + c * 0.38f, 0.5f + s * 0.38f));
                    }
                    break;

                case GlyphId.Close:
                    lines.Add(Path(0.26f, 0.26f, 0.74f, 0.74f));
                    lines.Add(Path(0.74f, 0.26f, 0.26f, 0.74f));
                    break;

                case GlyphId.ChevronRight:
                    lines.Add(Path(0.40f, 0.22f, 0.68f, 0.50f, 0.40f, 0.78f));
                    break;

                case GlyphId.Sparkle:
                    lines.Add(StarPath(4, 0.42f, 0.13f));
                    dots.Add(new Vector3(0.82f, 0.20f, 0.045f));
                    dots.Add(new Vector3(0.20f, 0.80f, 0.045f));
                    break;

                case GlyphId.Sound:
                    lines.Add(Path(0.14f, 0.40f, 0.30f, 0.40f, 0.46f, 0.22f, 0.46f, 0.78f, 0.30f, 0.60f, 0.14f, 0.60f, 0.14f, 0.40f));
                    lines.Add(ArcPath(0.46f, 0.5f, 0.20f, -60f, 60f, 8));
                    lines.Add(ArcPath(0.46f, 0.5f, 0.32f, -55f, 55f, 10));
                    break;

                case GlyphId.Vibration:
                    lines.Add(Path(0.30f, 0.22f, 0.30f, 0.78f));
                    lines.Add(Path(0.70f, 0.22f, 0.70f, 0.78f));
                    lines.Add(Path(0.42f, 0.30f, 0.58f, 0.30f, 0.58f, 0.70f, 0.42f, 0.70f, 0.42f, 0.30f));
                    lines.Add(Path(0.10f, 0.38f, 0.20f, 0.38f));
                    lines.Add(Path(0.80f, 0.38f, 0.90f, 0.38f));
                    lines.Add(Path(0.10f, 0.62f, 0.20f, 0.62f));
                    lines.Add(Path(0.80f, 0.62f, 0.90f, 0.62f));
                    break;

                case GlyphId.Motion:
                    lines.Add(ArcPath(0.5f, 0.5f, 0.30f, 200f, 340f, 10));
                    lines.Add(Path(0.5f + Mathf.Cos(200f * Mathf.Deg2Rad) * 0.30f,
                        0.5f + Mathf.Sin(200f * Mathf.Deg2Rad) * 0.30f,
                        0.5f + Mathf.Cos(170f * Mathf.Deg2Rad) * 0.18f,
                        0.5f + Mathf.Sin(170f * Mathf.Deg2Rad) * 0.18f));
                    lines.Add(Path(0.24f, 0.5f, 0.76f, 0.5f));
                    break;

                case GlyphId.Calendar:
                    lines.Add(Path(0.16f, 0.26f, 0.84f, 0.26f, 0.84f, 0.86f, 0.16f, 0.86f, 0.16f, 0.26f));
                    lines.Add(Path(0.16f, 0.44f, 0.84f, 0.44f));
                    lines.Add(Path(0.32f, 0.16f, 0.32f, 0.34f));
                    lines.Add(Path(0.68f, 0.16f, 0.68f, 0.34f));
                    dots.Add(new Vector3(0.36f, 0.62f, 0.045f));
                    dots.Add(new Vector3(0.50f, 0.62f, 0.045f));
                    dots.Add(new Vector3(0.64f, 0.62f, 0.045f));
                    break;

                case GlyphId.Clock:
                    circles.Add(new Vector3(0.5f, 0.5f, 0.36f));
                    lines.Add(Path(0.5f, 0.5f, 0.5f, 0.26f));
                    lines.Add(Path(0.5f, 0.5f, 0.68f, 0.58f));
                    break;

                case GlyphId.Coin:
                    circles.Add(new Vector3(0.5f, 0.5f, 0.36f));
                    circles.Add(new Vector3(0.5f, 0.5f, 0.26f));
                    break;

                case GlyphId.Heart:
                    lines.Add(Path(0.5f, 0.84f, 0.20f, 0.52f, 0.20f, 0.34f, 0.34f, 0.22f, 0.50f, 0.36f,
                        0.66f, 0.22f, 0.80f, 0.34f, 0.80f, 0.52f, 0.5f, 0.84f));
                    break;

                case GlyphId.ArrowRight:
                    lines.Add(Path(0.16f, 0.5f, 0.80f, 0.5f));
                    lines.Add(Path(0.62f, 0.32f, 0.80f, 0.5f, 0.62f, 0.68f));
                    break;

                case GlyphId.Plus:
                    lines.Add(Path(0.5f, 0.20f, 0.5f, 0.80f));
                    lines.Add(Path(0.20f, 0.5f, 0.80f, 0.5f));
                    break;

                case GlyphId.Trophy:
                    lines.Add(Path(0.32f, 0.20f, 0.68f, 0.20f, 0.68f, 0.48f, 0.60f, 0.62f, 0.40f, 0.62f, 0.32f, 0.48f, 0.32f, 0.20f));
                    lines.Add(Path(0.32f, 0.30f, 0.18f, 0.30f, 0.18f, 0.44f, 0.32f, 0.48f));
                    lines.Add(Path(0.68f, 0.30f, 0.82f, 0.30f, 0.82f, 0.44f, 0.68f, 0.48f));
                    lines.Add(Path(0.5f, 0.62f, 0.5f, 0.78f));
                    lines.Add(Path(0.34f, 0.82f, 0.66f, 0.82f));
                    break;

                case GlyphId.Play:
                    lines.Add(Path(0.36f, 0.22f, 0.36f, 0.78f, 0.78f, 0.5f, 0.36f, 0.22f));
                    break;

                case GlyphId.Upgrade:
                    lines.Add(Path(0.5f, 0.14f, 0.5f, 0.78f));
                    lines.Add(Path(0.30f, 0.34f, 0.5f, 0.14f, 0.70f, 0.34f));
                    lines.Add(Path(0.22f, 0.84f, 0.78f, 0.84f));
                    break;
            }
        }

        static GlyphShape ShapeOf(GlyphId id)
        {
            if (ShapeCache.TryGetValue(id, out var cached)) return cached;
            var shape = new GlyphShape();
            Shapes(id, shape.Lines, shape.Circles, shape.Dots);
            ShapeCache[id] = shape;
            return shape;
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float len2 = ab.x * ab.x + ab.y * ab.y;
            float t = len2 > 1e-9f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Покрытие глифа в точке (u,v) единичного квадрата; v = 0 — верх.</summary>
        /// <remarks>Чистая функция без Unity-текстур: используется и для рендера, и для проверки иконок.</remarks>
        public static float GlyphCoverage(GlyphId id, float u, float v, float halfStroke)
        {
            if (id == GlyphId.None) return 0f;
            var shape = ShapeOf(id);
            var p = new Vector2(u, v);
            float best = 10f;
            for (int i = 0; i < shape.Lines.Count; i++)
            {
                var path = shape.Lines[i];
                for (int j = 0; j + 1 < path.Length; j++)
                    best = Mathf.Min(best, SegDist(p, path[j], path[j + 1]));
            }
            for (int i = 0; i < shape.Circles.Count; i++)
            {
                var c = shape.Circles[i];
                best = Mathf.Min(best, Mathf.Abs(Vector2.Distance(p, P(c.x, c.y)) - c.z));
            }
            float alpha = Mathf.Clamp01((halfStroke - best) * GlyphTexSize + 0.5f);
            for (int i = 0; i < shape.Dots.Count; i++)
            {
                var d = shape.Dots[i];
                float dd = Vector2.Distance(p, P(d.x, d.y));
                alpha = Mathf.Max(alpha, Mathf.Clamp01((d.z - dd) * GlyphTexSize + 0.5f));
            }
            return alpha;
        }

        static int BucketOf(float size)
        {
            int best = GlyphBuckets[0];
            float delta = float.MaxValue;
            for (int i = 0; i < GlyphBuckets.Length; i++)
            {
                float d = Mathf.Abs(GlyphBuckets[i] - size);
                if (d < delta) { delta = d; best = GlyphBuckets[i]; }
            }
            return best;
        }

        static Texture2D GlyphTexture(GlyphId id, int bucket)
        {
            var key = (id, bucket);
            if (GlyphCache.TryGetValue(key, out var cached) && cached != null) return cached;
            float halfStroke = Mathf.Clamp(1f / bucket, 0.018f, 0.10f);
            var tex = new Texture2D(GlyphTexSize, GlyphTexSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[GlyphTexSize * GlyphTexSize];
            for (int y = 0; y < GlyphTexSize; y++)
            for (int x = 0; x < GlyphTexSize; x++)
            {
                float u = (x + 0.5f) / GlyphTexSize;
                // Shapes use top-left UI coordinates; texture pixels start at bottom-left.
                float v = 1f - (y + 0.5f) / GlyphTexSize;
                float a = GlyphCoverage(id, u, v, halfStroke);
                px[y * GlyphTexSize + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            GlyphCache[key] = tex;
            return tex;
        }

        /// <summary>
        /// Иконка: rich-ассет из Assets/Art/Icons (в собственных цветах) либо
        /// проверенный SDF-контур ~2px. На размерах &lt;20pxrich теряет детали —
        /// там всегда контур. Контур тонируется color; rich — нет (он уже цветной).
        /// </summary>
        public static void Glyph(Rect rect, Color color, GlyphId id = GlyphId.Info)
        {
            if (id == GlyphId.None || rect.width <= 0f || rect.height <= 0f) return;
            float size = Mathf.Min(rect.width, rect.height);

            // Порог 20px проверен живым рендером: на 16px пузырь-подложка
            // превращается в грязное пятно и теряет контраст. Мелкие чипы,
            // шапка и точки прогресса остаются контурными; ключевые иконки
            // (навигация, CTA, модалки, редкости) рисуются увеличенными.
            Texture2D rich = size >= 20f ? UIIconLoader.Get(id) : null;
            var saved = GUI.color;
            if (rich != null)
            {
                // Ассет многоцветный: красить в color нельзя, иначе пастели
                // превратятся в монохром. GUI.color сбрасываем в белый.
                GUI.color = Color.white;
                GUI.DrawTexture(rect, rich, ScaleMode.ScaleToFit, true);
            }
            else
            {
                var tex = GlyphTexture(id, BucketOf(size));
                GUI.color = color;
                GUI.DrawTexture(rect, tex, ScaleMode.ScaleToFit, true);
            }
            GUI.color = saved;
        }

        /// <summary>
        /// Принудительно контурная иконка для залитых цветных элементов
        /// (ячейки мерж-поля, призрак драга, золотой круг CTA): rich-ассет
        /// имеет собственную подложку и поверх заливки смотрелся бы наклейкой.
        /// </summary>
        public static void GlyphContour(Rect rect, Color color, GlyphId id)
        {
            if (id == GlyphId.None || rect.width <= 0f || rect.height <= 0f) return;
            float size = Mathf.Min(rect.width, rect.height);
            var tex = GlyphTexture(id, BucketOf(size));
            var saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, tex, ScaleMode.ScaleToFit, true);
            GUI.color = saved;
        }

        public static void Label(Rect rect, string text, GUIStyle style, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            // GUIStyles are cached by TapaiFont. Never leak a temporary colour or
            // alignment into the next label drawn with the same cached style.
            var saved = style.normal.textColor;
            var savedHover = style.hover.textColor;
            var savedActive = style.active.textColor;
            var savedFocused = style.focused.textColor;
            var savedAlignment = style.alignment;
            style.normal.textColor = color;
            style.hover.textColor = color;
            style.active.textColor = color;
            style.focused.textColor = color;
            style.alignment = align;
            GUI.Label(rect, text, style);
            style.normal.textColor = saved;
            style.hover.textColor = savedHover;
            style.active.textColor = savedActive;
            style.focused.textColor = savedFocused;
            style.alignment = savedAlignment;
        }
    }
}
