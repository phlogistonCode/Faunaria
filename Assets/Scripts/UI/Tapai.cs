// ТАПАЙ — визуальный слой по reference/core.png (UI/UX кейс-стади).
// Единый kit: палитра, шрифты, арт, примитивы и готовые блоки экранов.
// Игровая логика (Faunaria.Core) не изменяется: слой только читает состояние
// и вызывает существующие публичные методы GameController.
using System;
using System.Collections.Generic;
using Faunaria.Core;
using Faunaria.Data;
using UnityEngine;

namespace Faunaria.UI
{
    /// <summary>Палитра, снятая с reference/core.png.</summary>
    public static class TapaiPalette
    {
        public static readonly Color Page = Hex("#FEF3EC");        // фон «бумаги»
        public static readonly Color PageDeep = Hex("#FBE6DA");    // тёплый край
        public static readonly Color Card = Hex("#FFF9F5");        // карточка
        public static readonly Color CardWhite = Color.white;
        public static readonly Color Line = Hex("#F3DFD3");        // тонкая рамка
        public static readonly Color LineStrong = Hex("#E8CDBE");
        public static readonly Color Track = Hex("#F1E1D6");       // незаполненный прогресс
        public static readonly Color Ink = Hex("#3B3856");         // основной тёмно-фиолетовый
        public static readonly Color CtaInk = Hex("#281526");         // readable on coral/teal accents
        public static readonly Color InkSoft = Hex("#6B6680");     // вторичный
        public static readonly Color InkMute = Hex("#9A93A6");
        public static readonly Color Teal = Hex("#12A183");        // актив / прогресс
        public static readonly Color TealLight = Hex("#D8F2E9");
        public static readonly Color Coral = Hex("#FB756C");       // CTA / покупка / активный таб
        public static readonly Color CoralLight = Hex("#FFE1DC");
        public static readonly Color CoralDeep = Hex("#F05C55");
        public static readonly Color Gold = Hex("#FDBE3D");        // звезда /Level
        public static readonly Color GoldSoft = Hex("#FFF1CE");
        public static readonly Color Purple = Hex("#A477C9");      // заголовки, «Ещё»
        public static readonly Color PurpleSoft = Hex("#EFE0FA");
        public static readonly Color BlueSoft = Hex("#DDEEFF");
        public static readonly Color GreenSoft = Hex("#DCF3D6");
        public static readonly Color MintSoft = Hex("#D6F2EA");

        public static Color Hex(string hex)
        {
            Color c;
            ColorUtility.TryParseHtmlString(hex, out c);
            return c;
        }

        public static Color A(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);

        public static Color Rarity(Faunaria.Core.Rarity r)
        {
            switch (r)
            {
                case Faunaria.Core.Rarity.Common: return Hex("#6B7280");
                case Faunaria.Core.Rarity.Uncommon: return Hex("#2B9B6E");
                case Faunaria.Core.Rarity.Rare: return Hex("#4A78D6");
                case Faunaria.Core.Rarity.Epic: return Hex("#9B62CE");
                default: return Hex("#C98A20");
            }
        }

        public static Color RaritySoft(Faunaria.Core.Rarity r) => A(Rarity(r), 0.14f);

        public static Color Element(Faunaria.Core.Element e)
        {
            switch (e)
            {
                case Faunaria.Core.Element.Flame: return Hex("#FB8B3C");
                case Faunaria.Core.Element.Spring: return Hex("#4DA6F5");
                case Faunaria.Core.Element.Wind: return Hex("#68C769");
                case Faunaria.Core.Element.Stone: return Hex("#B98A55");
                default: return Hex("#A477C9");
            }
        }

        public static Color ElementSoft(Faunaria.Core.Element e) => A(Element(e), 0.14f);
    }

    /// <summary>Шрифтовые стили «толстой» округлой типографики кейс-стади.</summary>
    public static class TapaiFont
    {
        static Font _font;
        public static Font Bold
        {
            get
            {
                if (_font == null)
                {
                    // Bundled OFL font includes Cyrillic and behaves identically in players.
                    _font = Resources.Load<Font>("Fonts/Inter-SemiBold");
                    if (_font == null) _font = GUI.skin.font;
                }
                return _font;
            }
        }

        static readonly Dictionary<string, GUIStyle> Cache = new Dictionary<string, GUIStyle>();

        public static GUIStyle Get(int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
        {
            string key = size + "|" + ColorUtility.ToHtmlStringRGBA(color) + "|" + (int)align + "|" + wrap;
            GUIStyle s;
            if (Cache.TryGetValue(key, out s)) return s;
            s = new GUIStyle(GUI.skin.label)
            {
                font = Bold,
                fontSize = size,
                fontStyle = size >= 17 ? FontStyle.Bold : FontStyle.Normal,
                alignment = align,
                wordWrap = wrap,
                richText = true,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
            };
            s.normal.textColor = color;
            s.hover.textColor = color;
            s.active.textColor = color;
            s.focused.textColor = color;
            Cache[key] = s;
            return s;
        }

        public static GUIStyle Display => Get(46, TapaiPalette.Ink, TextAnchor.MiddleCenter);
        public static GUIStyle H1 => Get(21, TapaiPalette.Ink);
        public static GUIStyle H2 => Get(17, TapaiPalette.Ink);
        public static GUIStyle Body => Get(13, TapaiPalette.Ink, TextAnchor.MiddleLeft, true);
        public static GUIStyle BodyDim => Get(12, TapaiPalette.InkSoft, TextAnchor.MiddleLeft, true);
        public static GUIStyle Small => Get(11, TapaiPalette.InkSoft, TextAnchor.MiddleLeft, true);
        public static GUIStyle Chip => Get(11, TapaiPalette.Ink, TextAnchor.MiddleCenter);
        public static GUIStyle Nav => Get(11, TapaiPalette.InkSoft, TextAnchor.MiddleCenter);
        public static GUIStyle NavActive => Get(11, TapaiPalette.CtaInk, TextAnchor.MiddleCenter);
        public static GUIStyle Button => Get(15, Color.white, TextAnchor.MiddleCenter);
        public static GUIStyle ButtonDark => Get(15, TapaiPalette.Ink, TextAnchor.MiddleCenter);
        public static GUIStyle Number => Get(30, TapaiPalette.Ink, TextAnchor.MiddleLeft);
        public static GUIStyle NumberBig => Get(52, TapaiPalette.Ink, TextAnchor.MiddleCenter);
        public static GUIStyle NumberSmall => Get(22, TapaiPalette.Ink, TextAnchor.MiddleCenter);
        public static GUIStyle Label => Get(11, TapaiPalette.InkSoft, TextAnchor.MiddleLeft);

        public static void ClearCache() { Cache.Clear(); _font = null; }
    }

    /// <summary>Загрузка RGBA-арта из Assets/Resources/Art с кэшем.</summary>
    public static class TapaiArt
    {
        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();
        static readonly HashSet<string> Missing = new HashSet<string>();

        public static Texture2D Get(string id)
        {
            if (Missing.Contains(id)) return null;
            Texture2D tex;
            if (Cache.TryGetValue(id, out tex)) return tex;
            tex = Resources.Load<Texture2D>("Art/" + id);
            if (tex == null)
            {
                // Собранный билд: дублируем ассеты в StreamingAssets/Icons/Art.
                string path = System.IO.Path.Combine(Application.streamingAssetsPath, "Art", id + ".png");
                try
                {
                    if (System.IO.File.Exists(path))
                    {
                        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        if (t.LoadImage(System.IO.File.ReadAllBytes(path)))
                        {
                            t.wrapMode = TextureWrapMode.Clamp;
                            t.filterMode = FilterMode.Bilinear;
                            tex = t;
                        }
                    }
                }
                catch (Exception) { /* арт опционален */ }
            }
            if (tex == null) { Missing.Add(id); return null; }
            Cache[id] = tex;
            return tex;
        }

        public static void Draw(Rect rect, string id, float alpha = 1f)
        {
            var tex = Get(id);
            if (tex == null || Event.current == null || Event.current.type != EventType.Repaint) return;
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(rect, tex, ScaleMode.ScaleToFit, true);
            GUI.color = prev;
        }

        public static void DrawStretch(Rect rect, string id, float alpha = 1f)
        {
            var tex = Get(id);
            if (tex == null || Event.current == null || Event.current.type != EventType.Repaint) return;
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(rect, tex, ScaleMode.StretchToFill, true);
            GUI.color = prev;
        }

        public static string Creature(Faunaria.Core.Element e)
        {
            switch (e)
            {
                case Faunaria.Core.Element.Flame: return "creature_flame";
                case Faunaria.Core.Element.Spring: return "creature_water";
                case Faunaria.Core.Element.Wind: return "creature_leaf";
                case Faunaria.Core.Element.Stone: return "creature_leaf";
                default: return "creature_spark";
            }
        }
    }

    /// <summary>Примитивы: скруглённые панели, прогресс, кнопки, клики.</summary>
    public static class Tapai
    {
        static bool Repaint => Event.current != null && Event.current.type == EventType.Repaint;

        public static void Background()
        {
            if (!Repaint) return;
            var r = PageRect();
            GUI.color = TapaiPalette.Page;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            // Radial alpha textures avoid the hard-edged flat discs of the old backdrop.
            DrawHalo(new Rect(r.x - r.width * 0.3f, r.y - 200f, r.width * 1.3f, 520f),
                TapaiPalette.A(TapaiPalette.PageDeep, 0.75f));
            DrawHalo(new Rect(r.x + r.width * 0.1f, r.yMax - 460f, r.width * 1.1f, 580f),
                TapaiPalette.A(TapaiPalette.CoralLight, 0.38f));
            GUI.color = TapaiPalette.Page;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        public static void DrawHalo(Rect rect, Color color)
        {
            if (!Repaint) return;
            var saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, UIGfx.Halo(), ScaleMode.StretchToFill, true);
            GUI.color = saved;
        }

        public static Rect PageRect()
        {
            if (UIAnchors.Active) return UIAnchors.LogicalFrame;
            return new Rect(0f, 0f, Screen.width, Screen.height);
        }

        public static Rect ContentRect()
        {
            var safe = Layout.SafeRect;
            float w = Mathf.Min(safe.width - 32f, 420f);
            return new Rect(safe.x + (safe.width - w) * 0.5f, safe.y + 8f, w, safe.height - 16f);
        }

        public static void Card(Rect rect, Color? fill = null, float radius = 24f, Color? stroke = null)
        {
            if (!Repaint) return;
            UIGfx.Shadow(rect, radius, TapaiPalette.Page, 0.16f);
            UIGfx.Panel(rect, fill ?? TapaiPalette.Card, radius,
                stroke ?? TapaiPalette.Line, 1.2f);
        }

        public static void CardWhite(Rect rect, float radius = 24f) => Card(rect, TapaiPalette.CardWhite, radius);

        public static void SoftPanel(Rect rect, Color color, float radius = 18f)
        {
            if (!Repaint) return;
            UIGfx.Panel(rect, color, radius);
        }

        public static void Pill(Rect rect, Color fill, Color? stroke = null)
        {
            if (!Repaint) return;
            UIGfx.Panel(rect, fill, rect.height * 0.5f, stroke, 1f);
        }

        public static void Label(Rect rect, string text, GUIStyle style, Color? color = null)
        {
            if (!Repaint) return;
            UIGfx.Label(rect, text, style, color ?? style.normal.textColor, style.alignment);
        }

        public static void Progress(Rect rect, float value, Color fill, Color? track = null, float radius = 999f)
        {
            if (!Repaint) return;
            UIGfx.Panel(rect, track ?? TapaiPalette.Track, radius);
            float w = Mathf.Clamp01(value) * rect.width;
            if (w > 1f)
            {
                var f = new Rect(rect.x, rect.y, w, rect.height);
                UIGfx.Panel(f, fill, radius);
                UIGfx.TopGlow(new Rect(f.x, f.y, f.width, f.height * 0.5f), new Color(1f, 1f, 1f, 0.25f), radius, radius);
            }
        }

        public static bool Button(Rect rect, string label, Color fill, Color text, float radius = 20f, int fontSize = 15, bool enabled = true)
        {
            bool hovered = enabled && rect.Contains(Event.current != null ? Event.current.mousePosition : Vector2.zero);
            if (Repaint)
            {
                Color c = enabled ? (hovered ? Color.Lerp(fill, Color.white, 0.10f) : fill) : TapaiPalette.Track;
                UIGfx.Shadow(rect, radius, TapaiPalette.Page, 0.18f);
                UIGfx.Panel(rect, c, radius);
                UIGfx.TopGlow(new Rect(rect.x + 2f, rect.y + 1f, rect.width - 4f, rect.height * 0.45f),
                    new Color(1f, 1f, 1f, 0.18f), radius, radius);
                var ink = enabled ? text : TapaiPalette.InkMute;
                var textRect = new Rect(rect.x + 6f, rect.y, rect.width - 12f, rect.height);
                var style = TapaiFont.Get(fontSize, ink, TextAnchor.MiddleCenter);
                var content = new GUIContent(label);
                while (fontSize > 10 && style.CalcSize(content).x > textRect.width)
                    style = TapaiFont.Get(--fontSize, ink, TextAnchor.MiddleCenter);
                Label(textRect, label, style);
            }
            if (!enabled) return false;
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        public static bool Primary(Rect rect, string label, float radius = 20f, int fontSize = 15) =>
            Button(rect, label, TapaiPalette.Coral, TapaiPalette.CtaInk, radius, fontSize);

        public static bool Soft(Rect rect, string label, float radius = 20f, int fontSize = 14) =>
            Button(rect, label, TapaiPalette.Card, TapaiPalette.Ink, radius, fontSize);

        public static bool Invisible(Rect rect) => GUI.Button(rect, GUIContent.none, GUIStyle.none);

        public static void Chip(Rect rect, string text, Color color, Color? fill = null)
        {
            if (Repaint) UIGfx.Panel(rect, fill ?? TapaiPalette.A(color, 0.14f), rect.height * 0.5f);
            Label(rect, text, TapaiFont.Get(11, color, TextAnchor.MiddleCenter), color);
        }

        public static void Icon(Rect rect, GlyphId id, Color color)
        {
            UIGfx.GlyphContour(rect, color, id);
        }

        public static void RichIcon(Rect rect, GlyphId id, Color color)
        {
            // Shared UI symbols stay legible as silhouettes instead of tiny boxed badges.
            if (id == GlyphId.Tap || id == GlyphId.Blueprint || id == GlyphId.Book ||
                id == GlyphId.Upgrade || id == GlyphId.Gear || id == GlyphId.Coin ||
                id == GlyphId.Sliders || id == GlyphId.Sparkle)
                UIGfx.GlyphContour(rect, color, id);
            else
                UIGfx.Glyph(rect, color, id);
        }

        public static float DottedProgress(Rect rect, int level, int max, Color fill)
        {
            if (!Repaint) return rect.yMax;
            int n = Mathf.Max(1, max);
            float gap = 6f;
            float w = (rect.width - gap * (n - 1)) / n;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(rect.x + i * (w + gap), rect.y, w, rect.height);
                UIGfx.Panel(r, i < level ? fill : TapaiPalette.Track, rect.height * 0.5f);
            }
            return rect.yMax;
        }

        /// <summary>Прозрачная «стеклянная» пилюля шапки с иконкой-гемом и числом.</summary>
        public static void Divider(Rect rect)
        {
            if (!Repaint) return;
            GUI.color = TapaiPalette.Line;
            GUI.DrawTexture(new Rect(rect.x, rect.center.y, rect.width, 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        public static string Thousands(long n)
        {
            string s = n.ToString();
            if (s.Length <= 3) return s;
            var sb = new System.Text.StringBuilder();
            int first = s.Length % 3;
            if (first > 0) sb.Append(s, 0, first);
            for (int i = first; i < s.Length; i += 3)
            {
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(s, i, 3);
            }
            return sb.ToString();
        }
    }

    /// <summary>Готовые блоки: шапка, нижняя навигация, карточки экранов.</summary>
    public static class TapaiBlocks
    {
        static bool Repaint => Event.current != null && Event.current.type == EventType.Repaint;

        public static readonly string[] NavLabels = { "Игра", "Чертёж", "Книга", "Развитие" };
        public static readonly GlyphId[] NavIcons = { GlyphId.Tap, GlyphId.Blueprint, GlyphId.Book, GlyphId.Upgrade };

        public static string ElementName(Element element)
        {
            switch (element)
            {
                case Element.Spring: return "Вода";
                case Element.Wind: return "Ветер";
                case Element.Stone: return "Камень";
                case Element.Spark: return "Молния";
                default: return "Пламя";
            }
        }

        public static string ResourceName(DropKey key) => key.IsHybrid
            ? ElementName(key.Hybrid.First) + " + " + ElementName(key.Hybrid.Second)
            : ElementName(key.Element);

        public static string RarityName(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Uncommon: return "Необычный";
                case Rarity.Rare: return "Редкий";
                case Rarity.Epic: return "Эпический";
                case Rarity.Legendary: return "Легендарный";
                default: return "Обычный";
            }
        }

        public static Rect Header(GameController gc, string title, GlyphId icon, Color accent, bool gear = true)
        {
            var c = Tapai.ContentRect();
            var bar = new Rect(c.x, c.y, c.width, 56f);
            Tapai.Icon(new Rect(bar.x + 8f, bar.y + 16f, 24f, 24f), icon, accent);
            Tapai.Label(new Rect(bar.x + 44f, bar.y, bar.width - 104f, bar.height), title, TapaiFont.H1);
            if (gear)
            {
                var button = new Rect(bar.xMax - 48f, bar.y + 4f, 48f, 48f);
                Tapai.Icon(new Rect(button.x + 12f, button.y + 12f, 24f, 24f), GlyphId.Gear, TapaiPalette.InkSoft);
                if (Tapai.Invisible(button)) GameUI.OpenSettings();
            }
            return new Rect(c.x, bar.yMax + 8f, c.width, c.yMax - bar.yMax - 8f);
        }

        public static float NavTop => Tapai.ContentRect().yMax - 74f;

        /// <summary>Нижний бар: 4 вкладки, активный — цветная «таблетка» с иконкой сверху.</summary>
        public static void Nav(int active, Action<int> go)
        {
            var c = Tapai.ContentRect();
            float h = 64f;
            var bar = new Rect(c.x, c.yMax - h - 8f, c.width, h);
            if (Repaint)
            {
                UIGfx.Panel(bar, TapaiPalette.CardWhite, 16f,
                    TapaiPalette.Line, 1f);
            }
            float pad = 8f;
            float w = (bar.width - pad * 2f) / NavLabels.Length;
            for (int i = 0; i < NavLabels.Length; i++)
            {
                var tab = new Rect(bar.x + pad + i * w, bar.y + 5f, w - 2f, h - 10f);
                bool act = i == active;
                Color activeColor = TapaiPalette.TealLight;
                if (Repaint && act)
                    UIGfx.Panel(new Rect(tab.center.x - 26f, tab.y + 2f, 52f, 32f), activeColor, 16f);
                float gs = 21f;
                var gr = new Rect(tab.center.x - gs * 0.5f, tab.y + 6f, gs, gs);
                // rich-иконки на активном табе контурим белым, остальные — мягким чернилом
                Tapai.Icon(gr, NavIcons[i], act ? TapaiPalette.Ink : TapaiPalette.InkSoft);
                Tapai.Label(new Rect(tab.x, tab.yMax - 20f, tab.width, 18f), NavLabels[i],
                    act ? TapaiFont.NavActive : TapaiFont.Nav);
                if (Tapai.Invisible(tab)) go(i);
            }
        }

        public static void Hint(Rect rect, string text, Color? fill = null)
        {
            if (Repaint) UIGfx.Panel(rect, fill ?? TapaiPalette.MintSoft, rect.height * 0.5f);
            Tapai.Icon(new Rect(rect.x + 16f, rect.center.y - 10f, 20f, 20f), GlyphId.Info, TapaiPalette.Teal);
            Tapai.Label(new Rect(rect.x + 46f, rect.y, rect.width - 56f, rect.height), text,
                TapaiFont.Get(12, TapaiPalette.Ink, TextAnchor.MiddleCenter, true));
        }

        public static void TwoButtons(Rect rect, string a, string b, Action onA, Action onB)
        {
            float gap = 10f;
            float w = (rect.width - gap) * 0.5f;
            if (Tapai.Soft(new Rect(rect.x, rect.y, w, rect.height), a)) onA?.Invoke();
            if (Tapai.Soft(new Rect(rect.x + w + gap, rect.y, w, rect.height), b)) onB?.Invoke();
        }

        public static void SectionTab(Rect rect, string left, string right, bool leftActive, Action<bool> set)
        {
            float gap = 8f;
            float w = (rect.width - gap) * 0.5f;
            var a = new Rect(rect.x, rect.y, w, rect.height);
            var b = new Rect(a.xMax + gap, rect.y, w, rect.height);
            if (Repaint)
            {
                UIGfx.Panel(a, leftActive ? TapaiPalette.Teal : TapaiPalette.CardWhite, rect.height * 0.5f,
                    leftActive ? Color.clear : TapaiPalette.Line, 1f);
                UIGfx.Panel(b, !leftActive ? TapaiPalette.Teal : TapaiPalette.CardWhite, rect.height * 0.5f,
                    !leftActive ? Color.clear : TapaiPalette.Line, 1f);
            }
            Tapai.Label(a, left, TapaiFont.Get(14, leftActive ? TapaiPalette.CtaInk : TapaiPalette.Ink, TextAnchor.MiddleCenter));
            Tapai.Label(b, right, TapaiFont.Get(14, !leftActive ? TapaiPalette.CtaInk : TapaiPalette.Ink, TextAnchor.MiddleCenter));
            if (Tapai.Invisible(a)) set(true);
            if (Tapai.Invisible(b)) set(false);
        }

        public static void StarBadge(Rect rect, int level)
        {
            if (Repaint) UIGfx.Panel(rect, TapaiPalette.GoldSoft, rect.height * 0.5f);
            Tapai.RichIcon(new Rect(rect.x + 4f, rect.y + 4f, rect.height - 8f, rect.height - 8f),
                GlyphId.Trophy, TapaiPalette.Gold);
            Tapai.Label(new Rect(rect.x, rect.y, rect.width, rect.height), level.ToString(),
                TapaiFont.Get(13, TapaiPalette.Ink, TextAnchor.MiddleCenter));
        }

        public static void Chevron(Rect rect, Color color)
        {
            Tapai.Icon(new Rect(rect.x, rect.y, 20f, 20f), GlyphId.ChevronRight, color);
        }

        public static void Row(Rect rect, GlyphId icon, Color iconColor, string title, string value, Action onClick)
        {
            Tapai.Card(rect, TapaiPalette.CardWhite, 18f);
            Tapai.RichIcon(new Rect(rect.x + 14f, rect.center.y - 12f, 24f, 24f), icon, iconColor);
            Tapai.Label(new Rect(rect.x + 48f, rect.y, rect.width - 80f, rect.height), title, TapaiFont.H2);
            Tapai.Label(new Rect(rect.xMax - 90f, rect.y, 62f, rect.height), value,
                TapaiFont.Get(17, TapaiPalette.Ink, TextAnchor.MiddleRight));
            Chevron(new Rect(rect.xMax - 26f, rect.center.y - 10f, 20f, 20f), TapaiPalette.InkMute);
            if (onClick != null && Tapai.Invisible(rect)) onClick();
        }
    }
}
