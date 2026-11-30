// Фаунария — единая визуальная тема интерфейса (IMGUI).
// v4: светлая палитра, проверенная геометрия панелей v2 и круги стихий.
// Все фоновые GUIStyle используют nine-slice RoundTexture; прямые панели рисуются
// через UIGfx.Panel в координатах назначения, без растяжения круглых масок.
using System.Collections.Generic;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public static class UIStyles
    {
        // Тёплая светлая тема (синхронизировано с UITheme.Root / UITokens).
        public static readonly Color BackgroundDark = TapaiPalette.Page;
        public static readonly Color BackgroundMid = TapaiPalette.PageDeep;
        public static readonly Color Surface = TapaiPalette.Card;
        public static readonly Color SurfaceLight = TapaiPalette.CardWhite;
        public static readonly Color TextPrimary = TapaiPalette.Ink;
        public static readonly Color TextSecondary = TapaiPalette.InkSoft;
        public static readonly Color Border = TapaiPalette.Line;
        public static readonly Color AccentGold = TapaiPalette.Gold;
        public static readonly Color AccentCool = TapaiPalette.Teal;
        public static readonly Color AccentWarm = TapaiPalette.Coral;
        public static readonly Color AccentSuccess = TapaiPalette.Hex("#12745D");

        public static readonly Color RarityCommon = new Color(0.32f, 0.38f, 0.48f, 1f);
        public static readonly Color RarityUncommon = new Color(0.08f, 0.52f, 0.36f, 1f);
        public static readonly Color RarityRare = new Color(0.16f, 0.43f, 0.72f, 1f);
        public static readonly Color RarityEpic = new Color(0.46f, 0.27f, 0.72f, 1f);
        public static readonly Color RarityLegendary = new Color(0.72f, 0.43f, 0.08f, 1f);

        // Пять стихий: насыщенные, проверенные по ui-ux-pro-max
        // (Arcade & Retro Game / Idle & Clicker Game: #DC2626, #2563EB,
        // #22C55E, #7C3AED; коричневый — тёплый amber-700 #B45309).
        public static readonly Color ElementFlame = new Color(0.862745f, 0.149020f, 0.149020f, 1f); // #DC2626
        public static readonly Color ElementSpring = new Color(0.145098f, 0.388235f, 0.921569f, 1f); // #2563EB
        public static readonly Color ElementWind = new Color(0.133333f, 0.772549f, 0.368627f, 1f); // #22C55E
        public static readonly Color ElementStone = new Color(0.705882f, 0.325490f, 0.035294f, 1f); // #B45309
        public static readonly Color ElementSpark = new Color(0.486275f, 0.227451f, 0.929412f, 1f); // #7C3AED

        // Тёмные чернила для текста/иконок на светлых (0.12–0.20) заливках чипов.
        // Контраст >= 4.50:1 (WCAG AA) даже на hover 0.20.
        static readonly Color InkFlame = new Color(0.600000f, 0.105882f, 0.105882f, 1f); // #991B1B
        static readonly Color InkSpring = new Color(0.117647f, 0.250980f, 0.686275f, 1f); // #1E40AF
        static readonly Color InkWind = new Color(0.086275f, 0.396078f, 0.203922f, 1f); // #166534
        static readonly Color InkStone = new Color(0.572549f, 0.250980f, 0.054902f, 1f); // #92400E
        static readonly Color InkSpark = new Color(0.356863f, 0.129412f, 0.713725f, 1f); // #5B21B6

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
                    _displayStyle = Text(Tokens.FontDisplay, FontStyle.Bold, TextPrimary);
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
                    Paint(_navBar, RoundedTexture(Surface, Border, 22f), RoundedTexture(SurfaceLight, Border, 22f), 22, new RectOffset(8, 8, 8, 8));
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
                        RoundedTexture(new Color(0.925f, 0.945f, 0.975f, 0.01f), new Color(0, 0, 0, 0), 18f),
                        RoundedTexture(new Color(0.735f, 0.895f, 0.935f, 1f), new Color(0.040f, 0.430f, 0.560f, 1f), 18f),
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

        // ===== Skin =====

        public static void ApplySkin()
        {
            if (_skin == null)
            {
                _skin = ScriptableObject.CreateInstance<GUISkin>();
                _skin.font = TapaiFont.Bold;
                _skin.box = Card;
                _skin.button = Button;
                _skin.label = Body;
                _skin.window = Card;
                _skin.textField = Card;
                _skin.textArea = Card;
                _scroll = new GUIStyle();
                Paint(_scroll, RoundedTexture(new Color(0.859f, 0.824f, 0.769f, 0.35f), new Color(0, 0, 0, 0), 4f), RoundedTexture(new Color(0.859f, 0.824f, 0.769f, 0.35f), new Color(0, 0, 0, 0), 4f), 4, new RectOffset(0, 0, 0, 0));
                _scroll.fixedWidth = 8;
                _thumb = new GUIStyle();
                Paint(_thumb, RoundedTexture(new Color(0.184f, 0.490f, 0.431f, 0.85f), new Color(0, 0, 0, 0), 4f), RoundedTexture(new Color(0.310f, 0.620f, 0.540f, 0.95f), new Color(0, 0, 0, 0), 4f), 4, new RectOffset(0, 0, 0, 0));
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
            style.font = TapaiFont.Bold;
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
            UIGfx.Panel(rect, UITokens.Sand, radius);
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

        /// <summary>Контрастный «чернильный» цвет стихии для текста и иконок на светлом чипе.</summary>
        public static Color ElementInk(Element e)
        {
            switch (e)
            {
                case Element.Flame: return InkFlame;
                case Element.Spring: return InkSpring;
                case Element.Wind: return InkWind;
                case Element.Stone: return InkStone;
                case Element.Spark: return InkSpark;
                default: return TextPrimary;
            }
        }

        /// <summary>Иконка стихии из единого контурного набора.</summary>
        public static GlyphId ElementGlyph(Element e)
        {
            switch (e)
            {
                case Element.Flame: return GlyphId.Flame;
                case Element.Spring: return GlyphId.Water;
                case Element.Wind: return GlyphId.Wind;
                case Element.Stone: return GlyphId.Stone;
                case Element.Spark: return GlyphId.Spark;
                default: return GlyphId.Drop;
            }
        }

        /// <summary>Иконка капли/гибрида из единого контурного набора.</summary>
        public static GlyphId ResourceGlyph(DropKey key) =>
            key.IsHybrid ? GlyphId.Hybrid : ElementGlyph(key.Element);

        /// <summary>Иконка узла мерж-поля по лестнице тиров: капля / яйцо / Чаммик / предел.</summary>
        public static GlyphId NodeGlyph(MergeNode node)
        {
            if (node == null) return GlyphId.None;
            if (node.IsEgg || node.NeedsHatching) return GlyphId.Egg;
            if (node.IsChammik) return node.Tier >= MergeRules.MaxTier ? GlyphId.Pinnacle : GlyphId.Chammik;
            return GlyphId.Drop;
        }

        /// <summary>Цвет ресурса: гибрид смешивается в HSV по кратчайшей дуге оттенка.</summary>
        /// <remarks>RGB-Lerp давал грязный серо-коричневый (Пламя+Вода = #814589); HSV сохраняет насыщенность.</remarks>
        public static Color ResourceColor(DropKey key)
        {
            return key.IsHybrid ? HybridColor(key) : GetElementColor(key.Element);
        }

        /// <summary>Тот же «чернильный» цвет для подписи гибридного чипа (HSV-смесь пары).</summary>
        public static Color ResourceInk(DropKey key)
        {
            if (!key.IsHybrid) return ElementInk(key.Element);
            Color a = ElementInk(key.Hybrid.First), b = ElementInk(key.Hybrid.Second);
            float ah, asat, av, bh, bsat, bv;
            RgbToHsv(a, out ah, out asat, out av);
            RgbToHsv(b, out bh, out bsat, out bv);
            float d = bh - ah;
            if (d > 0.5f) d -= 1f;
            if (d < -0.5f) d += 1f;
            return HsvToRgb(ah + d * 0.5f, Mathf.Clamp((asat + bsat) * 0.53f, 0.82f, 0.95f), Mathf.Min(av, bv) * 0.78f);
        }

        static Color HybridColor(DropKey key)
        {
            Color a = GetElementColor(key.Hybrid.First), b = GetElementColor(key.Hybrid.Second);
            float ah, asat, av, bh, bsat, bv;
            RgbToHsv(a, out ah, out asat, out av);
            RgbToHsv(b, out bh, out bsat, out bv);
            float d = bh - ah;
            if (d > 0.5f) d -= 1f;
            if (d < -0.5f) d += 1f;
            return HsvToRgb(ah + d * 0.5f, Mathf.Clamp((asat + bsat) * 0.53f, 0.82f, 0.95f), (av + bv) * 0.5f);
        }

        /// <summary>Фон ячейки: оттенок и насыщенность фиксированы, темнеет только Value.</summary>
        /// <remarks>Линейная RGB-интерполяция к чёрному давала грязные полутона — не используем.</remarks>
        public static Color TierFill(DropKey key, int tier)
        {
            Color accent = ResourceColor(key);
            float h, sat, v;
            RgbToHsv(accent, out h, out sat, out v);
            sat = Mathf.Clamp(sat * 1.06f, 0.82f, 0.95f);
            float t = (Mathf.Clamp(tier, 1, MergeRules.MaxTier) - 1f) / (MergeRules.MaxTier - 1f);
            return HsvToRgb(h, sat, v * (1f + (0.34f - 1f) * t));
        }

        /// <summary>Цвет текста/иконки поверх TierFill: выбирается по контрасту (минимум 4.5:1).</summary>
        public static Color TierText(Color fill)
        {
            Color dark = new Color(0.02f, 0.025f, 0.035f, 1f);
            return Contrast(dark, fill) >= Contrast(Color.white, fill) ? dark : Color.white;
        }

        static float Contrast(Color a, Color b)
        {
            float la = RelativeLuminance(a), lb = RelativeLuminance(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }

        static float RelativeLuminance(Color c)
        {
            return 0.2126f * Linear(c.r) + 0.7152f * Linear(c.g) + 0.0722f * Linear(c.b);
        }

        static float Linear(float v) => v <= 0.04045f
            ? v / 12.92f
            : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);

        static void RgbToHsv(Color c, out float h, out float s, out float v)
        {
            float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            float min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            float d = max - min;
            h = 0f;
            if (d > 0f)
            {
                if (max == c.r) h = ((c.g - c.b) / d + 6f) % 6f;
                else if (max == c.g) h = (c.b - c.r) / d + 2f;
                else h = (c.r - c.g) / d + 4f;
                h /= 6f;
            }
            s = max <= 0f ? 0f : d / max;
            v = max;
        }

        static Color HsvToRgb(float h, float s, float v)
        {
            h = ((h % 1f) + 1f) % 1f;
            int i = Mathf.FloorToInt(h * 6f);
            float f = h * 6f - i;
            float p = v * (1f - s), q = v * (1f - f * s), t = v * (1f - (1f - f) * s);
            switch (i % 6)
            {
                case 0: return new Color(v, t, p, 1f);
                case 1: return new Color(q, v, p, 1f);
                case 2: return new Color(p, v, t, 1f);
                case 3: return new Color(p, q, v, 1f);
                case 4: return new Color(t, p, v, 1f);
                default: return new Color(v, p, q, 1f);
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

        /// <summary>Тёплый off-white фон с двумя мягкими пастельными гало.</summary>
        public static void DrawBackdrop(UITheme theme)
        {
            // В 9:16-превью GUI.matrix уже задаёт рамку телефона — рисуем в
            // логических координатах, а не в физических пикселях окна.
            var area = UIAnchors.Active ? UIAnchors.LogicalFrame : new Rect(0, 0, Screen.width, Screen.height);
            var saved = GUI.color;
            GUI.color = theme.Back;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = new Color(theme.Neon.r, theme.Neon.g, theme.Neon.b, 0.07f);
            var halo = new Rect(area.x - area.width * 0.35f, area.y - area.height * 0.40f, area.width * 0.95f, area.width * 0.95f);
            GUI.DrawTexture(halo, UIGfx.Halo());
            GUI.color = new Color(theme.Accent.r, theme.Accent.g, theme.Accent.b, 0.06f);
            var halo2 = new Rect(area.x + area.width * 0.45f, area.y + area.height * 0.55f, area.width * 0.85f, area.width * 0.85f);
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
            UIGfx.Panel(rect, enabled ? (hover ? Color.Lerp(theme.Accent, Color.white, 0.08f) : theme.Accent) : theme.Sunken, radius, theme.Stroke, 1f);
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
            UIGfx.Panel(rect, hover ? theme.CardRaised : theme.Sunken, radius, theme.Stroke, 1f);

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
            var fill = Color.Lerp(new Color(1f, 1f, 1f, 1f), color, active ? 0.44f : 0.30f);
            UIGfx.Panel(disc, fill, disc.width * 0.5f, new Color(color.r, color.g, color.b, 0.55f), 1.5f);
            UIGfx.TopGlow(new Rect(disc.x + 2f, disc.y + 2f, disc.width - 4f, disc.height * 0.45f), new Color(1f, 1f, 1f, 0.18f), disc.height * 0.45f, disc.width * 0.5f);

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
