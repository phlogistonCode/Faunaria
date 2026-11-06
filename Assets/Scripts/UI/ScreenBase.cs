// Фаунария — базовый класс экрана (UI).
// Общая «рука» для всех экранов: звёздный фон, плавающая стеклянная шапка-пилюля со счётчиками,
// колонка карточек большого радиуса (24-28 px) и отступ под плавающую навигацию.
using System;
using System.Collections.Generic;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public abstract class ScreenBase
    {
        public abstract string Title { get; }

        /// <summary>Иконка таба (0 — кольцо, 1 — треугольник, 2 — ромб).</summary>
        public virtual int IconKind => 0;

        protected static GUIStyle _richLabel;
        protected static GUIStyle RichLabel
        {
            get
            {
                if (_richLabel == null)
                {
                    _richLabel = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true, normal = { textColor = UIStyles.TextPrimary }, hover = { textColor = UIStyles.TextPrimary }, active = { textColor = UIStyles.TextPrimary } };
                }
                return _richLabel;
            }
        }

        protected static GUIStyle MiniLabel => UIStyles.MiniLabel;

        /// <summary>Единая точка входа: фон, шапка, колонка. Экраны переопределяют DrawContent.</summary>
        public void Draw(GameController gc) => DrawScreen(gc);

        public virtual void DrawOverlay(GameController gc) { }

        // ===== Палитра и тексты экрана =====

        protected virtual UITheme Theme => UITheme.Game;

        /// <summary>Подпись под названием в шапке (этап, стихия).</summary>
        protected virtual string Subtitle => "Этап 1 · Пламя";

        /// <summary>Короткая подсказка в шапке — то, что игрок может сделать прямо сейчас.</summary>
        protected virtual string Hint => "Нажимайте стихии, чтобы собрать капли";

        protected virtual void DrawHeaderContent(Rect rect, UITheme t) { }

        // ===== Прокрутка =====

        Vector2 _scroll;

        protected void ResetScroll() => _scroll = Vector2.zero;

        /// <summary>Сбросить прокрутку при переходе на экран (вызывает GameUI).</summary>
        public void ResetScrollPublic() => _scroll = Vector2.zero;

        protected void DrawScreen(GameController gc)
        {
            var t = Theme;
            UIStyles.ApplySkin();

            float width = Layout.ColumnWidth;
            float x = Layout.ColumnX;

            UIStyles.DrawBackdrop(t);
            DrawTopBar(gc, width, x, t);

            float top = Layout.TopGap + Layout.TopBarHeight + 12f;
            float bottom = Layout.NavReserve + 8f;
            float height = Mathf.Max(0f, Layout.SafeRect.yMax - top - bottom);
            GUILayout.BeginArea(new Rect(x, top, width, height));
            DrawBody(gc);
            GUILayout.EndArea();
        }

        /// <summary>Скролл скрыт: полосы не рисуем, чтобы не было «квадратных» линий.</summary>
        protected virtual void DrawBody(GameController gc)
        {
            // Unity defaults provide valid named scrollbar states; empty custom GUIStyles break repaint.
            _scroll = GUILayout.BeginScrollView(_scroll, false, false);
            DrawContent(gc);
            GUILayout.EndScrollView();
        }

        protected virtual void DrawContent(GameController gc) { }

        // ===== Карточка большого радиуса =====

        /// <summary>Стеклянная карточка: тень, скругление, тонкая обводка, верхний блик.</summary>
        protected static void Card(UITheme t, Action body, float radius = Tokens.RadiusCard, Color? tint = null, int padTop = 16, bool outlined = true)
        {
            // A layout background is painted before children. Runtime GUILayout
            // BeginVertical returns void, unlike EditorGUILayout.BeginVertical.
            var fill = tint ?? t.Card;
            var stroke = outlined ? t.Stroke : Color.clear;
            var key = (fill, stroke, radius, padTop);
            if (!CardStyles.TryGetValue(key, out var style))
            {
                int slice = Mathf.Clamp(Mathf.CeilToInt(radius), 1, 48);
                style = new GUIStyle
                {
                    padding = new RectOffset(18, 18, padTop, 18),
                    border = new RectOffset(slice, slice, slice, slice),
                    normal = { background = UIGfx.RoundTexture(fill, stroke, radius) },
                };
                CardStyles[key] = style;
            }
            GUILayout.BeginVertical(style);
            body();
            GUILayout.EndVertical();
            GUILayout.Space(Tokens.Space1);
        }

        /// <summary>Вертикальный зазор между карточками.</summary>
        protected static void Gap() => GUILayout.Space(Tokens.Space1);

        static readonly Dictionary<(Color, Color, float, int), GUIStyle> CardStyles =
            new Dictionary<(Color, Color, float, int), GUIStyle>();

        // ===== Шапка-пилюля =====

        void DrawTopBar(GameController gc, float width, float x, UITheme t)
        {
            float height = Layout.TopBarHeight;
            var bar = new Rect(x, Layout.TopGap, width, height);
            float circle = height - 16f;

            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                UIGfx.Glass(bar, t.Card, height * 0.5f, t.Stroke, t.Back);
            }

            // Левая «кнопка-аватар» этапа.
            var avatar = new Rect(bar.x + 8f, bar.y + 8f, circle, circle);
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                UIGfx.Panel(avatar, new Color(t.Neon.r, t.Neon.g, t.Neon.b, 0.16f), circle * 0.5f, new Color(t.Neon.r, t.Neon.g, t.Neon.b, 0.45f), 1f);
                UIGfx.Glyph(new Rect(avatar.center.x - circle * 0.19f, avatar.center.y - circle * 0.19f, circle * 0.38f, circle * 0.38f), t.Neon, IconKind);
            }

            // Правая часть: капли и очки сброса — «пилюли» внутри шапки.
            float pad = 8f;
            float rightX = bar.xMax - pad;
            int points = gc != null ? gc.Progress.Meta.ResetPoints : 0;

            var resetRect = new Rect(rightX - circle, bar.y + 8f, circle, circle);
            rightX -= circle + 6f;
            float coinW = Mathf.Clamp(circle * 1.55f, 74f, 104f);
            var coinRect = new Rect(rightX - coinW, bar.y + 8f, coinW, circle);
            rightX -= coinW + 10f;

            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                UIGfx.Panel(coinRect, t.Sunken, circle * 0.5f, t.Stroke, 1f);
                UIGfx.HasDropGlyph(new Rect(coinRect.x + 9f, coinRect.center.y - circle * 0.20f, circle * 0.40f, circle * 0.40f), t.Success);
                long drops = gc != null ? gc.Progress.Tap.TotalDrops : 0;
                UIGfx.Label(new Rect(coinRect.x + circle * 0.50f, coinRect.y, coinRect.width - circle * 0.54f, coinRect.height),
                    FormatCount(drops), UIStyles.MiniBold, t.Text, TextAnchor.MiddleLeft);

                UIGfx.Panel(resetRect, t.Sunken, circle * 0.5f, t.Stroke, 1f);
                UIGfx.Glyph(new Rect(resetRect.center.x - circle * 0.15f, resetRect.center.y - circle * 0.15f, circle * 0.30f, circle * 0.30f), t.Accent, 2);
                if (points > 0)
                {
                    var r = Mathf.Clamp(circle * 0.42f, 14f, 20f);
                    var badge = new Rect(resetRect.xMax - r * 0.85f, resetRect.y - r * 0.25f, r * 1.5f, r);
                    UIGfx.Panel(badge, t.Accent, r * 0.5f, null, 1f, t.Accent);
                    UIGfx.Label(badge, points.ToString(), UIStyles.MicroLabel, t.AccentText, TextAnchor.MiddleCenter);
                }
            }

            // Заголовок экрана — слева после аватара, подсказка — в свободной середине.
            float titleX = avatar.xMax + 12f;
            string title = Spaced(Title);
            var titleStyle = UIStyles.HeaderLabel;
            float titleW = Mathf.Min(Mathf.Max(0f, coinRect.x - 10f - titleX), titleStyle.CalcSize(new GUIContent(title)).x + 8f);
            UIGfx.Label(new Rect(titleX, bar.y, titleW, bar.height), title, titleStyle, t.Neon, TextAnchor.MiddleLeft);

            float hintX = titleX + titleW + 8f;
            float hintW = Mathf.Max(0f, coinRect.x - 10f - hintX);
            if (hintW > 90f)
            {
                UIGfx.Label(new Rect(hintX, bar.y, hintW, bar.height), Hint, UIStyles.MicroLabel, t.TextMute, TextAnchor.MiddleRight);
            }
        }

        public static string FormatCount(long value)
        {
            if (value >= 1_000_000) return (value / 1_000_000f).ToString("0.0") + "M";
            if (value >= 10_000) return (value / 1_000f).ToString("0") + "K";
            if (value >= 1_000) return (value / 1_000f).ToString("0.0") + "K";
            return value.ToString();
        }

        // ===== Мелкие элементы =====

        protected static void HintPill(UITheme t, string text, Color? accent = null)
        {
            var color = accent ?? t.Neon;
            var rect = GUILayoutUtility.GetRect(0f, 44f, GUILayout.ExpandWidth(true), GUILayout.Height(44f));
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            UIGfx.Panel(rect, new Color(color.r, color.g, color.b, 0.08f), rect.height * 0.5f, new Color(color.r, color.g, color.b, 0.28f), 1f);
            UIGfx.Glyph(new Rect(rect.x + 16f, rect.center.y - 8f, 16f, 16f), color, 1);
            UIGfx.Label(new Rect(rect.x + 42f, rect.y, rect.width - 58f, rect.height), text, UIStyles.MiniLabel, t.TextDim, TextAnchor.MiddleLeft);
        }

        protected static void Hairline(UITheme t)
        {
            var rect = GUILayoutUtility.GetRect(0f, 1f, GUILayout.ExpandWidth(true), GUILayout.Height(1f));
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            UIGfx.Hairline(rect, t.Stroke);
        }

        protected static void SectionLabel(string text, UITheme t)
        {
            GUILayout.Label(Spaced(text), UIStyles.Section);
        }

        /// <summary>Разрядка букв — «моно-подписи» из референсов.</summary>
        protected static string Spaced(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var sb = new System.Text.StringBuilder(text.Length * 2);
            bool first = true;
            foreach (char c in text.ToUpperInvariant())
            {
                if (!first) sb.Append('\u2009');
                sb.Append(c);
                first = false;
            }
            return sb.ToString();
        }
    }
}
