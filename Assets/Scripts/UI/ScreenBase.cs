// ТАПАЙ — базовый экран. Общий фон и колонка контента; вся разметка экранов
// строится на Tapai/TapaiBlocks (reference/core.png). Старые защищённые хелперы
// сохранены как совместимые обёртки для оверлеев и Debug-экрана.
using System;
using System.Collections.Generic;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public abstract class ScreenBase
    {
        public abstract string Title { get; }
        public virtual GlyphId IconKind => GlyphId.Info;

        protected virtual UITheme Theme => UITheme.Game;
        protected virtual string Subtitle => "";
        protected virtual string Hint => "";

        protected static GUIStyle _richLabel;
        protected static GUIStyle RichLabel => _richLabel ?? (_richLabel = new GUIStyle(GUI.skin.label)
        {
            richText = true,
            wordWrap = true,
            normal = { textColor = TapaiPalette.Ink },
            hover = { textColor = TapaiPalette.Ink },
            active = { textColor = TapaiPalette.Ink },
        });

        protected static GUIStyle MiniLabel => TapaiFont.Small;

        Vector2 _scroll;
        protected void ResetScroll() => _scroll = Vector2.zero;
        public void ResetScrollPublic() => _scroll = Vector2.zero;

        /// <summary>Единая точка входа: новый фон + контент экрана.</summary>
        public void Draw(GameController gc)
        {
            Tapai.Background();
            UIStyles.ApplySkin();
            DrawTapai(gc);
        }

        /// <summary>Экраны рисуют себя в absolutes-координатах через Tapai/TapaiBlocks.</summary>
        protected virtual void DrawTapai(GameController gc) { }

        public virtual void DrawOverlay(GameController gc) { }

        // ===== Совместимые обёртки (используются оверлеями / DebugScreen) =====

        protected virtual void DrawBody(GameController gc) { DrawContent(gc); }
        protected virtual void DrawContent(GameController gc) { }
        protected virtual void DrawHeaderContent(Rect rect, UITheme t) { }

        protected static void Card(UITheme t, Action body, float radius = Tokens.RadiusCard,
            Color? tint = null, int padTop = 16, bool outlined = true)
        {
            GUILayout.BeginVertical(GUIStyle.none);
            body?.Invoke();
            GUILayout.EndVertical();
            GUILayout.Space(Tokens.Space1);
        }

        protected static void Gap() => GUILayout.Space(Tokens.Space1);

        protected static void HintPill(UITheme t, string text, Color? accent = null, GlyphId icon = GlyphId.Info)
        {
            var r = GUILayoutUtility.GetRect(0f, 44f, GUILayout.ExpandWidth(true));
            TapaiBlocks.Hint(r, text, accent.HasValue ? TapaiPalette.A(accent.Value, 0.18f) : null);
        }

        protected static void ConfirmHeader(UITheme t, string text, Color accent)
        {
            var r = GUILayoutUtility.GetRect(0f, 34f, GUILayout.ExpandWidth(true));
            Tapai.Icon(new Rect(r.x, r.center.y - 10f, 20f, 20f), GlyphId.Warning, accent);
            Tapai.Label(new Rect(r.x + 28f, r.y, r.width - 28f, r.height), Spaced(text),
                TapaiFont.Get(11, accent));
        }

        protected static void Hairline(UITheme t)
        {
            var r = GUILayoutUtility.GetRect(0f, 1f, GUILayout.ExpandWidth(true));
            Tapai.Divider(r);
        }

        protected static void SectionLabel(string text, UITheme t)
        {
            var r = GUILayoutUtility.GetRect(0f, 24f, GUILayout.ExpandWidth(true));
            Tapai.Label(r, Spaced(text), TapaiFont.Get(10, TapaiPalette.InkSoft));
        }

        public static string FormatCount(long value)
        {
            if (value >= 1000000L) return (value / 1000000f).ToString("0.0M");
            if (value >= 10000L) return (value / 1000L) + "K";
            if (value >= 1000L) return (value / 1000f).ToString("0.0K");
            return value.ToString();
        }

        protected static string Spaced(string text) => SpacedPublic(text);

        public static string SpacedPublic(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var sb = new System.Text.StringBuilder();
            foreach (var ch in text.ToUpperInvariant())
            {
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(ch);
            }
            return sb.ToString();
        }
    }
}
