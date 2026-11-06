// Фаунария — единая визуальная тема интерфейса (IMGUI).
// v3: «мягкие» карточки со скруглением, оркестровка руки с пульсирующим тактильным тапом,
// кастомные полоски скролла и skin из скруглённых текстур (ни углов не остаётся).
using System.Collections.Generic;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public static class UIStyles
    {
        public static readonly Color BackgroundDark = new Color(0.031f, 0.043f, 0.071f, 1f);
        public static readonly Color BackgroundMid = new Color(0.058f, 0.074f, 0.108f, 1f);
        public static readonly Color Surface = new Color(0.071f, 0.090f, 0.129f, 0.98f);
        public static readonly Color SurfaceLight = new Color(0.098f, 0.122f, 0.170f, 1f);
        public static readonly Color TextPrimary = new Color(0.925f, 0.945f, 0.975f, 1f);
        public static readonly Color TextSecondary = new Color(0.600f, 0.655f, 0.735f, 1f);
        public static readonly Color Border = new Color(0.235f, 0.290f, 0.380f, 0.45f);
        public static readonly Color AccentGold = new Color(0.960f, 0.760f, 0.360f, 1f);
        public static readonly Color AccentCool = new Color(0.300f, 0.760f, 0.880f, 1f);
        public static readonly Color AccentWarm = new Color(0.940f, 0.420f, 0.420f, 1f);
        public static readonly Color AccentSuccess = new Color(0.360f, 0.850f, 0.660f, 1f);

        public static readonly Color RarityCommon = new Color(0.55f, 0.58f, 0.62f, 1f);
        public static readonly Color RarityUncommon = new Color(0.32f, 0.78f, 0.68f, 1f);
        public static readonly Color RarityRare = new Color(0.30f, 0.62f, 0.90f, 1f);
        public static readonly Color RarityEpic = new Color(0.64f, 0.42f, 0.88f, 1f);
        public static readonly Color RarityLegendary = new Color(0.95f, 0.70f, 0.28f, 1f);

        public static readonly Color ElementFlame = new Color(0.92f, 0.34f, 0.22f, 1f);
        public static readonly Color ElementSpring = new Color(0.28f, 0.70f, 0.72f, 1f);
        public static readonly Color ElementWind = new Color(0.48f, 0.72f, 0.42f, 1f);
        public static readonly Color ElementStone = new Color(0.56f, 0.50f, 0.44f, 1f);
        public static readonly Color ElementSpark = new Color(0.92f, 0.73f, 0.28f, 1f);

        public const float CornerRadius = 26f;
        public const float BorderWidth = 1f;
        public const float CardPadding = 16f;
        public const float GridGap = 8f;
        public const float ContentMaxWidth = 980f;
        public const float MobileContentMaxWidth = 560f;
        public const float BottomBarHeight = 76f;
        public const float ContentTop = 18f;

        /// <summary>Ширина колонки контента: телефон, планшет и десктоп.</summary>
        public static float ContentWidth => Layout.ColumnWidth;
        public static bool IsMobile => Layout.IsPhone;

        static GUIStyle _headerStyle, _bodyStyle, _captionStyle, _buttonStyle, _cardStyle, _navBar, _navButton;
        static GUIStyle _displayStyle, _titleStyle, _sectionStyle, _monoStyle, _chipStyle, _pillStyle, _miniBold;
        static GUIStyle _scroll, _thumb, _hidden;
        static GUISkin _skin;

        // ===== Активность (для пульса кнопок) =====

        static float _interactTime;
        static float _interactId;
        public static float InteractAlpha => _interactTime + 0.55f - Time.realtimeSinceStartup;

        static void NoteInteraction()
        {
            _interactTime = Time.realtimeSinceStartup;
            if (_interactId == 0f) _interactId = Random.value + 0.317f;
        }

        public static float EaseOut(float t) => 1f - (1f - Mathf.Clamp01(t)) * (1f - Mathf.Clamp01(t));

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        // ===== Шрифтовые стили =====

        static GUIStyle _miniLabel, _microLabel, _headerLabel, _navLabel, _controlLabel;
        public static GUIStyle HeaderLabel => _headerLabel ??= new GUIStyle(Section) { wordWrap = false, clipping = TextClipping.Clip, padding = new RectOffset() };
        public static GUIStyle NavLabel => _navLabel ??= new GUIStyle(MiniLabel) { wordWrap = false, clipping = TextClipping.Clip, padding = new RectOffset() };
        static GUIStyle ControlLabel => _controlLabel ??= new GUIStyle(GUI.skin.label) { wordWrap = false };
        /// <summary>Скруглённая текстура для фонов GUIStyle (обёртка над UIGfx).</summary>
        static Texture2D RoundedTexture(Color fill, Color stroke, float radius) => UIGfx.RoundTexture(fill, stroke, radius);

        public static GUIStyle Header => _headerStyle ??= Text(18, FontStyle.Bold, TextPrimary);
        public static GUIStyle Title => _titleStyle ??= Text(Tokens.FontTitle, FontStyle.Bold, TextPrimary);
        public static GUIStyle Body => _bodyStyle ??= Text(13, FontStyle.Normal, TextPrimary);
        public static GUIStyle Caption => _captionStyle ??= Text(11, FontStyle.Normal, TextSecondary);

        /// <summary>Небольшой текст-пояснение (11px, переносится по словам).</summary>
        public static GUIStyle MiniLabel
        {
            get
            {
                if (_miniLabel == null)
                {
                    _miniLabel = Text(11, FontStyle.Normal, TextSecondary);
                    _miniLabel.wordWrap = true;
                }
                return _miniLabel;
            }
        }

        /// <summary>Мелкая «моно»-подпись в разрядку: то, что в референсах набрано капсом с трекингом.</summary>
        public static GUIStyle MicroLabel
        {
            get
            {
                if (_microLabel == null)
                {
                    _microLabel = Text(9, FontStyle.Bold, TextSecondary);
                    _microLabel.wordWrap = false;
                }
                return _microLabel;
            }
        }

        /// <summary>Крупное число-акцент (сколько капель, сколько очков).</summary>
        public static GUIStyle DisplayNumber
        {
            get
            {
                if (_displayStyle == null)
                {
                    _displayStyle = Text(Tokens.FontDisplay + 4, FontStyle.Bold, TextPrimary);
                    _displayStyle.wordWrap = false;
                }
                return _displayStyle;
            }
        }

        /// <summary>Микроподпись в духе референсов: разрядка, приглушённый цвет.</summary>
        public static GUIStyle Section
        {
            get
            {
                if (_sectionStyle == null) _sectionStyle = Text(10, FontStyle.Bold, TextSecondary);
                return _sectionStyle;
            }
        }

        public static GUIStyle MiniBold
        {
            get
            {
                if (_miniBold == null) _miniBold = Text(11, FontStyle.Bold, TextPrimary);
                return _miniBold;
            }
        }

        public static GUIStyle Mono
        {
            get
            {
                if (_monoStyle == null) _monoStyle = Text(11, FontStyle.Normal, TextSecondary);
                return _monoStyle;
            }
        }

        public static GUIStyle Chip
        {
            get
            {
                if (_chipStyle == null)
                {
                    _chipStyle = new GUIStyle();
                    _chipStyle.fontSize = 10;
                    _chipStyle.fontStyle = FontStyle.Bold;
                    _chipStyle.alignment = TextAnchor.MiddleCenter;
                    _chipStyle.padding = new RectOffset(11, 11, 5, 5);
                }
                return _chipStyle;
            }
        }

        public static GUIStyle Pill
        {
            get
            {
                if (_pillStyle == null)
                {
                    _pillStyle = new GUIStyle();
                    _pillStyle.fontSize = 11;
                    _pillStyle.fontStyle = FontStyle.Bold;
                    _pillStyle.alignment = TextAnchor.MiddleCenter;
                    _pillStyle.padding = new RectOffset(12, 12, 6, 6);
                }
                return _pillStyle;
            }
        }

        // ===== Устаревшие стили-фоны (встроенные кнопки/боксы) =====

        public static GUIStyle Card
        {
            get
            {
                if (_cardStyle == null)
                {
                    _cardStyle = new GUIStyle();
                    Paint(_cardStyle, RoundedTexture(Surface, Border, 22f), RoundedTexture(SurfaceLight, Border, 22f), 22, new RectOffset(16, 16, 14, 14));
                }
                return _cardStyle;
            }
        }

        public static GUIStyle NavBar
        {
            get
            {
                if (_navBar == null)
                {
                    _navBar = new GUIStyle();
                    Paint(_navBar, RoundedTexture(new Color(0.055f, 0.068f, 0.090f, 0.98f), Border, 22f), RoundedTexture(new Color(0.062f, 0.076f, 0.100f, 0.98f), Border, 22f), 22, new RectOffset(8, 8, 8, 8));
                }
                return _navBar;
            }
        }

        public static GUIStyle NavButton
        {
            get
            {
                if (_navButton == null)
                {
                    _navButton = new GUIStyle();
                    _navButton.fontSize = 12;
                    _navButton.fontStyle = FontStyle.Bold;
                    _navButton.alignment = TextAnchor.MiddleCenter;
                    Paint(_navButton,
                        RoundedTexture(new Color(0.08f, 0.10f, 0.13f, 0.01f), new Color(0, 0, 0, 0), 18f),
                        RoundedTexture(new Color(0.10f, 0.22f, 0.24f, 1f), new Color(0.30f, 0.76f, 0.88f, 1f), 18f),
                        18, new RectOffset(8, 8, 8, 8));
                    _navButton.normal.textColor = TextSecondary;
                    _navButton.hover.textColor = TextPrimary;
                    _navButton.active.textColor = TextPrimary;
                }
                return _navButton;
            }
        }

        public static GUIStyle Button
        {
            get
            {
                if (_buttonStyle == null)
                {
                    _buttonStyle = new GUIStyle();
                    _buttonStyle.fontSize = 13;
                    _buttonStyle.fontStyle = FontStyle.Bold;
                    _buttonStyle.alignment = TextAnchor.MiddleCenter;
                    _buttonStyle.normal.textColor = new Color(0.10f, 0.08f, 0.05f, 1f);
                    _buttonStyle.hover.textColor = _buttonStyle.normal.textColor;
                    _buttonStyle.active.textColor = _buttonStyle.normal.textColor;
                    Paint(_buttonStyle,
                        RoundedTexture(new Color(0.98f, 0.84f, 0.46f, 1f), new Color(0.72f, 0.48f, 0.12f, 1f), 18f),
                        RoundedTexture(new Color(1f, 0.89f, 0.58f, 1f), new Color(0.82f, 0.60f, 0.20f, 1f), 18f),
                        18, new RectOffset(16, 16, 8, 8));
                }
                return _buttonStyle;
            }
        }

        public static string NavTitle(string title, bool active) => active ? "?  " + title : title;

        // ===== Skin =====

        public static void ApplySkin()
        {
            if (_skin == null)
            {
                _skin = ScriptableObject.CreateInstance<GUISkin>();
                _skin.font = GUI.skin.font;
                _skin.box = Card;
                _skin.button = Button;
                _skin.label = Body;
                _skin.window = Card;
                _skin.textField = Card;
                _skin.textArea = Card;
                _scroll = new GUIStyle();
                Paint(_scroll, RoundedTexture(new Color(0.04f, 0.05f, 0.07f, 0.35f), new Color(0, 0, 0, 0), 4f), RoundedTexture(new Color(0.04f, 0.05f, 0.07f, 0.35f), new Color(0, 0, 0, 0), 4f), 4, new RectOffset(0, 0, 0, 0));
                _scroll.fixedWidth = 8;
                _thumb = new GUIStyle();
                Paint(_thumb, RoundedTexture(new Color(0.30f, 0.62f, 0.72f, 0.85f), new Color(0, 0, 0, 0), 4f), RoundedTexture(new Color(0.40f, 0.78f, 0.88f, 0.95f), new Color(0, 0, 0, 0), 4f), 4, new RectOffset(0, 0, 0, 0));
                _thumb.fixedWidth = 8;
                _hidden = new GUIStyle { fixedWidth = 0, fixedHeight = 0, stretchWidth = false, stretchHeight = false };
                _skin.verticalScrollbar = _scroll;
                _skin.verticalScrollbarThumb = _thumb;
                _skin.verticalScrollbarUpButton = _hidden;
                _skin.verticalScrollbarDownButton = _hidden;
                _skin.horizontalScrollbar = _scroll;
                _skin.horizontalScrollbarThumb = _thumb;
                _skin.horizontalScrollbarLeftButton = _hidden;
                _skin.horizontalScrollbarRightButton = _hidden;
                _skin.scrollView = new GUIStyle();
            }
            GUI.skin = _skin;
        }

        static GUIStyle Text(int size, FontStyle weight, Color color)
        {
            var style = new GUIStyle();
            style.fontSize = size;
            style.fontStyle = weight;
            style.richText = true;
            style.wordWrap = true;
            style.normal.textColor = color;
            style.hover.textColor = color;
            style.active.textColor = color;
            style.focused.textColor = color;
            style.padding = new RectOffset(6, 6, 3, 3);
            return style;
        }

        static void Paint(GUIStyle style, Texture2D normal, Texture2D hover, int slice, RectOffset padding)
        {
            style.normal.background = normal;
            style.hover.background = hover;
            style.active.background = hover;
            style.focused.background = hover;
            style.onNormal.background = hover;
            style.onHover.background = hover;
            style.onActive.background = hover;
            style.border = new RectOffset(slice, slice, slice, slice);
            style.padding = padding;
            style.overflow = new RectOffset(0, 0, 0, 0);
        }

        // ===== Совместимость со старыми экранами =====

        public static void DrawPill(Rect rect, Color color)
        {
            UIGfx.Panel(rect, color, rect.height * 0.5f);
        }

        public static void DrawRounded(Rect rect, Color color, float radius)
        {
            UIGfx.Panel(rect, color, radius);
        }

        public static void DrawProgressBar(Rect rect, float progress, Color fillColor)
        {
            progress = Mathf.Clamp01(progress);
            float radius = rect.height * 0.5f;
            UIGfx.Panel(rect, new Color(0.055f, 0.070f, 0.095f, 1f), radius);
            if (progress <= 0.001f) return;
            float inset = Mathf.Clamp(rect.height * 0.16f, 2f, 4f);
            var inner = new Rect(rect.x + inset, rect.y + inset, Mathf.Max(0f, rect.width - inset * 2f), Mathf.Max(0f, rect.height - inset * 2f));
            float width = Mathf.Clamp(inner.width * progress, inner.height, inner.width);
            // Мягкая подсветка и градиент к правому краю — полоска выглядит «дороже».
            UIGfx.Panel(new Rect(inner.x, inner.y, width, inner.height), fillColor, inner.height * 0.5f, null, 1f,
                new Color(fillColor.r * 0.75f, fillColor.g * 0.75f, fillColor.b * 0.75f, fillColor.a));
            UIGfx.Panel(new Rect(inner.x + inset, inner.y + inset * 0.4f, Mathf.Max(0f, width - inset * 2f), inner.height * 0.4f),
                new Color(1f, 1f, 1f, 0.18f), inner.height * 0.2f);
        }

        public static Color GetElementColor(Element e)
        {
            switch (e)
            {
                case Element.Flame: return ElementFlame;
                case Element.Spring: return ElementSpring;
                case Element.Wind: return ElementWind;
                case Element.Stone: return ElementStone;
                case Element.Spark: return ElementSpark;
                default: return TextPrimary;
            }
        }

        public static Color GetRarityColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common: return RarityCommon;
                case Rarity.Uncommon: return RarityUncommon;
                case Rarity.Rare: return RarityRare;
                case Rarity.Epic: return RarityEpic;
                case Rarity.Legendary: return RarityLegendary;
                default: return TextPrimary;
            }
        }

        // ===== Примитивы «руки» (панели, кнопки, чипы, навигация) =====

        /// <summary>Фон с крупным неоновым свечением в углу и верхним градиентом.</summary>
        public static void DrawBackdrop(UITheme theme)
        {
            var saved = GUI.color;
            GUI.color = theme.Back;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = new Color(theme.Neon.r, theme.Neon.g, theme.Neon.b, 0.10f);
            var halo = new Rect(-Screen.width * 0.35f, -Screen.height * 0.40f, Screen.width * 0.95f, Screen.width * 0.95f);
            GUI.DrawTexture(halo, UIGfx.Halo());
            GUI.color = new Color(theme.Accent.r, theme.Accent.g, theme.Accent.b, 0.07f);
            var halo2 = new Rect(Screen.width * 0.45f, Screen.height * 0.55f, Screen.width * 0.85f, Screen.width * 0.85f);
            GUI.DrawTexture(halo2, UIGfx.Halo());
            GUI.color = saved;
        }

        public static void Panel(Rect rect, UITheme theme, bool raised = true, float radius = Tokens.RadiusCard)
        {
            UIGfx.Panel(rect, theme.Card, radius, theme.Stroke, 1f, raised ? theme.CardRaised : theme.Card);
        }

        public static bool IsHovered(Rect rect) =>
            Event.current != null && Event.current.type == EventType.Repaint && rect.Contains(Event.current.mousePosition);

        /// <summary>Золотая кнопка действия со скруглением-pill и мягким свечением при нажатии.</summary>
        public static bool PrimaryButton(Rect rect, string text, UITheme theme, bool enabled = true, float radius = Tokens.RadiusInner)
        {
            bool hover = enabled && IsHovered(rect);
            float pulse = Mathf.Clamp01(InteractAlpha / 0.55f);
            float glow = enabled ? Mathf.Max(pulse * 0.35f, hover ? 0.12f : 0f) : 0f;
            UIGfx.Panel(new Rect(rect.x - 3f, rect.y - 3f, rect.width + 6f, rect.height + 6f),
                new Color(theme.Accent.r, theme.Accent.g, theme.Accent.b, 0.10f + glow), radius + 3f);
            UIGfx.Panel(rect, enabled ? (hover ? Color.Lerp(theme.Accent, Color.white, 0.08f) : theme.Accent) : new Color(0.18f, 0.20f, 0.24f, 1f), radius);
            UIGfx.TopGlow(new Rect(rect.x + 2f, rect.y + 1f, rect.width - 4f, rect.height * 0.45f), new Color(1f, 1f, 1f, 0.16f), rect.height * 0.45f, radius);

            var style = ControlLabel;
            var saved = style.normal.textColor;
            style.alignment = TextAnchor.MiddleCenter;
            style.fontStyle = FontStyle.Bold;
            style.fontSize = Tokens.FontTitle;
            style.normal.textColor = enabled ? theme.AccentText : theme.TextMute;
            GUI.Label(rect, text, style);
            style.normal.textColor = saved;
            style.alignment = TextAnchor.MiddleLeft;

            if (enabled && GUI.Button(rect, GUIContent.none, GUIStyle.none)) { NoteInteraction(); return true; }
            return false;
        }

        /// <summary>Второстепенная кнопка: стекло на поверхности, тонкая обводка.</summary>
        public static bool SoftButton(Rect rect, string text, UITheme theme, bool enabled = true, float radius = Tokens.RadiusInner, int fontSize = Tokens.FontTitle)
        {
            bool hover = enabled && IsHovered(rect);
            UIGfx.Panel(rect, hover ? theme.CardRaised : new Color(0.10f, 0.12f, 0.16f, hover ? 0.98f : 0.92f), radius, theme.Stroke, 1f);

            var style = ControlLabel;
            var saved = style.normal.textColor;
            style.alignment = TextAnchor.MiddleCenter;
            style.fontStyle = FontStyle.Bold;
            style.fontSize = fontSize;
            style.normal.textColor = enabled ? (hover ? theme.Text : theme.TextDim) : theme.TextMute;
            GUI.Label(rect, text, style);
            style.normal.textColor = saved;
            style.alignment = TextAnchor.MiddleLeft;

            if (enabled && GUI.Button(rect, GUIContent.none, GUIStyle.none)) { NoteInteraction(); return true; }
            return false;
        }

        /// <summary>Чип-подпись (стихия, редкость, счётчик) с цветной заливкой и текстом одного цвета.</summary>
        public static void ChipLabel(Rect rect, string text, Color color, int fontSize = Tokens.FontCaption)
        {
            float radius = rect.height * 0.5f;
            UIGfx.Panel(rect, new Color(color.r, color.g, color.b, 0.16f), radius, new Color(color.r, color.g, color.b, 0.45f), 1f);
            var style = ControlLabel;
            var saved = style.normal.textColor;
            style.alignment = TextAnchor.MiddleCenter;
            style.fontStyle = FontStyle.Bold;
            style.fontSize = fontSize;
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
            style.normal.textColor = saved;
            style.alignment = TextAnchor.MiddleLeft;
        }

        public static float ChipWidth(string text, int fontSize = Tokens.FontCaption)
        {
            var content = new GUIContent(text);
            var style = ControlLabel;
            style.fontSize = fontSize;
            style.fontStyle = FontStyle.Bold;
            return Mathf.Clamp(style.CalcSize(content).x + 26f, 40f, 320f);
        }

        /// <summary>Радиальный круг стихии (рука) с вращающимся кольцом вокруг.</summary>
        public static void ElementDisc(Rect rect, Color color, float pulse01, bool active)
        {
            var center = rect.center;
            float size = Mathf.Min(rect.width, rect.height);
            // Свечение за диском
            var haloSaved = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, active ? 0.16f + 0.10f * pulse01 : 0.06f);
            GUI.DrawTexture(new Rect(center.x - size * 0.75f, center.y - size * 0.75f, size * 1.5f, size * 1.5f), UIGfx.Halo());
            GUI.color = haloSaved;

            var disc = new Rect(center.x - size * 0.40f, center.y - size * 0.40f, size * 0.80f, size * 0.80f);
            var fill = Color.Lerp(new Color(0.055f, 0.070f, 0.098f, 1f), color, active ? 0.20f : 0.08f);
            UIGfx.Panel(disc, fill, disc.width * 0.5f, new Color(color.r, color.g, color.b, 0.55f), 1.5f);
            UIGfx.TopGlow(new Rect(disc.x + 2f, disc.y + 2f, disc.width - 4f, disc.height * 0.45f), new Color(1f, 1f, 1f, 0.10f), disc.height * 0.45f, disc.width * 0.5f);

            // Кольцо-прогресс: рисуем сегментами по окружности.
            int segments = 40;
            float sweep = Mathf.Clamp01(pulse01) * 360f;
            var saved = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, active ? 0.95f : 0.55f);
            float ringRadius = size * 0.45f;
            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)segments;
                if (t * 360f > sweep) break;
                float angle = -t * 360f + 90f;
                float rad = angle * Mathf.Deg2Rad;
                var p = new Vector2(center.x + Mathf.Cos(rad) * ringRadius, center.y - Mathf.Sin(rad) * ringRadius);
                var dotRect = new Rect(p.x - 2f, p.y - 2f, 4f, 4f);
                GUI.DrawTexture(dotRect, UIGfx.Halo());
            }
            GUI.color = saved;
        }
    }
}
