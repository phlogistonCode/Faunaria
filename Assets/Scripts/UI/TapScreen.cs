// Фаунария — экран тапа (UI, дизайн из референсов).
// Крупные карточки со скруглением, круг стихии с кольцом заряда, «золотая» кнопка действия
// и мягкая вторичная кнопка. Хоткеи 1-5 перехватывает GameUI.
using System.Collections.Generic;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public class TapScreen : ScreenBase
    {
        public override string Title => "Игра";
        public override int IconKind => 0;

        static readonly Element[] AllElements = { Element.Flame, Element.Spring, Element.Wind, Element.Stone, Element.Spark };
        static readonly Dictionary<Element, string> ElementNames = new Dictionary<Element, string>
        {
            { Element.Flame, "Пламя" }, { Element.Spring, "Родник" }, { Element.Wind, "Ветер" },
            { Element.Stone, "Камень" }, { Element.Spark, "Искра" },
        };

        protected override UITheme Theme => UITheme.Game;

        protected override string Subtitle
        {
            get
            {
                var gc = GameController.Instance;
                if (gc == null) return "Этап 1 · Пламя";
                int unlocked = gc.Progress.Tap.UnlockedElements.Count;
                return "Этап " + unlocked + " · " + (unlocked > 0 ? ElementNames[gc.Progress.Tap.UnlockedElements[unlocked - 1]] : "Пламя");
            }
        }

        protected override string Hint => "Держите стихии активными";

        protected override void DrawContent(GameController gc)
        {
            var tap = gc.Progress.Tap;

            DrawInventory(gc, tap);
            GUILayout.Space(Tokens.Space4);

            SectionLabel("Стихии", Theme);
            GUILayout.Space(Tokens.Space2);
            foreach (var e in AllElements)
            {
                if (!tap.UnlockedElements.Contains(e)) continue;
                DrawElement(gc, e);
                GUILayout.Space(Tokens.Space3);
            }

            GUILayout.Space(Tokens.Space1);
            HintPill(Theme, "Откройте новые стихии в разделе «Законы»");
        }

        // ===== Инвентарь капель =====

        void DrawInventory(GameController gc, TapState tap)
        {
            var t = Theme;
            Card(t, () =>
            {
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical();
                int total = 0;
                foreach (var kv in tap.Drops) total += kv.Value;

                var labelRect = GUILayoutUtility.GetRect(0f, 22f, GUILayout.ExpandWidth(true), GUILayout.Height(22f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    // Капля + микро-подпись, как в шапке референса.
                    UIGfx.HasDropGlyph(new Rect(labelRect.x, labelRect.center.y - 9f, 18f, 18f), t.Neon);
                    UIGfx.Label(new Rect(labelRect.x + 26f, labelRect.y, labelRect.width - 26f, labelRect.height),
                        Spaced("Капли в инвентаре"), UIStyles.Section, t.TextDim);
                }

                var numberRect = GUILayoutUtility.GetRect(0f, 40f, GUILayout.ExpandWidth(true), GUILayout.Height(40f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    UIGfx.Label(numberRect, total.ToString(), UIStyles.DisplayNumber, t.Text);
                }
                GUILayout.EndVertical();

                GUILayout.Space(Tokens.Space3);
                var chip = GUILayoutUtility.GetRect(96f, 26f, GUILayout.Width(96f), GUILayout.Height(26f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 1.6f);
                    UIStyles.ChipLabel(chip, total == 0 ? "ПУСТО" : "× " + total, Color.Lerp(t.Neon, Color.white, pulse * 0.25f));
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(Tokens.Space2);
                if (tap.Drops.Count == 0)
                {
                    GUILayout.Label("Пока пусто — начните тапать стихии ниже.", UIStyles.Caption);
                }
                else
                {
                    DrawDropChips(tap);
                }
            }, tint: t.Card);
        }

        void DrawDropChips(TapState tap)
        {
            float available = Mathf.Max(40f, Layout.ColumnWidth - 52f);
            GUILayout.BeginHorizontal();
            float rowWidth = 0f;
            foreach (var kv in tap.Drops)
            {
                Color c = kv.Key.IsHybrid ? Theme.Neon : UIStyles.GetElementColor(kv.Key.Element);
                string text = DropLabel(kv.Key);
                string count = "×" + kv.Value;
                float w = Mathf.Min(available - 8f, 26f + UIStyles.ChipWidth(text + "   " + count));
                if (rowWidth + w > available && rowWidth > 0f)
                {
                    GUILayout.EndHorizontal();
                    GUILayout.Space(Tokens.Space1);
                    GUILayout.BeginHorizontal();
                    rowWidth = 0f;
                }
                var rect = GUILayoutUtility.GetRect(w, 34f, GUILayout.Width(w), GUILayout.Height(34f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    UIGfx.Panel(rect, new Color(c.r, c.g, c.b, 0.13f), rect.height * 0.5f, new Color(c.r, c.g, c.b, 0.42f), 1f);
                    UIGfx.Glyph(new Rect(rect.x + 11f, rect.center.y - 6f, 12f, 12f), c, kv.Key.IsHybrid ? 2 : 0);
                    UIGfx.Label(new Rect(rect.x + 29f, rect.y, rect.width - 35f, rect.height),
                        "<b>" + text + "</b>  <color=#8F9AB0>" + count + "</color>", UIStyles.Caption, c, TextAnchor.MiddleLeft);
                }
                rowWidth += w + 8f;
                GUILayout.Space(8f);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        // ===== Стихия: круг, заряд, статус =====

        void DrawElement(GameController gc, Element e)
        {
            var tap = gc.Progress.Tap;
            bool active = tap.ActiveElements.Contains(e);
            bool bombed = tap.Bombs.Contains(e);
            int scale = tap.GetScale(e);
            float frac = Mathf.Clamp01(scale / (float)Balance.PortionsPerDrop);
            Color color = UIStyles.GetElementColor(e);
            var t = Theme;
            bool wide = Layout.ColumnWidth - 52f >= 440f;

            Card(t, () =>
            {
                GUILayout.BeginHorizontal();

                if (wide)
                {
                    var discRect = GUILayoutUtility.GetRect(112f, 112f, GUILayout.Width(112f), GUILayout.Height(112f));
                    if (Event.current != null && Event.current.type == EventType.Repaint) DrawDisc(discRect, color, frac, active, scale, t);
                    GUILayout.Space(Tokens.Space4);
                }

                GUILayout.BeginVertical();

                // Заголовок: название + чип состояния
                GUILayout.BeginHorizontal();
                var nameRect = GUILayoutUtility.GetRect(0f, 28f, GUILayout.ExpandWidth(true), GUILayout.Height(28f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                    UIGfx.Label(nameRect, ElementNames[e], UIStyles.Title, t.Text);
                GUILayout.FlexibleSpace();
                var stateChip = GUILayoutUtility.GetRect(104f, 26f, GUILayout.Width(104f), GUILayout.Height(26f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    UIStyles.ChipLabel(stateChip, active ? "АКТИВНА" : bombed ? "БОМБА" : "ПАУЗА",
                        bombed ? t.Danger : active ? t.Success : t.TextMute, Tokens.FontMicro);
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(Tokens.Space2);
                var barLabel = GUILayoutUtility.GetRect(0f, 16f, GUILayout.ExpandWidth(true), GUILayout.Height(16f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    UIGfx.Label(barLabel, Spaced("Заряд"), UIStyles.MicroLabel, t.TextMute, TextAnchor.MiddleLeft);
                    UIGfx.Label(barLabel, "<b>" + scale + "</b> / " + Balance.PortionsPerDrop, UIStyles.MicroLabel, t.TextDim, TextAnchor.MiddleRight);
                }

                GUILayout.Space(6f);
                var barRect = GUILayoutUtility.GetRect(0f, 10f, GUILayout.ExpandWidth(true), GUILayout.Height(10f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                    UIStyles.DrawProgressBar(barRect, frac, color);

                GUILayout.Space(Tokens.Space3);
                float buttonH = 52f;
                var tapRect = GUILayoutUtility.GetRect(0f, buttonH, GUILayout.ExpandWidth(true), GUILayout.Height(buttonH));
                if (UIStyles.PrimaryButton(tapRect, bombed ? "Обезвредить бомбу" : "Тапнуть  ·  " + ElementNames[e], t))
                    gc.Tap(e);

                GUILayout.Space(Tokens.Space2);
                var toggleRect = GUILayoutUtility.GetRect(0f, 48f, GUILayout.ExpandWidth(true), GUILayout.Height(48f));
                if (UIStyles.SoftButton(toggleRect, active ? "Остановить" : "Включить в тап", t, radius: 20f, fontSize: Tokens.FontBody))
                    gc.ToggleActive(e);

                GUILayout.EndVertical();
                GUILayout.EndHorizontal();

                if (!wide)
                {
                    GUILayout.Space(Tokens.Space3);
                    var discRect = GUILayoutUtility.GetRect(0f, 150f, GUILayout.ExpandWidth(true), GUILayout.Height(150f));
                    if (Event.current != null && Event.current.type == EventType.Repaint) DrawDisc(discRect, color, frac, active, scale, t);
                }
            }, tint: Color.Lerp(t.Card, color, active ? 0.05f : 0.02f));
        }

        static void DrawDisc(Rect rect, Color color, float frac, bool active, int scale, UITheme t)
        {
            float size = Mathf.Min(rect.width, rect.height);
            var disc = new Rect(rect.center.x - size * 0.5f, rect.center.y - size * 0.5f, size, size);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 2.2f);
            UIStyles.ElementDisc(disc, color, frac * 0.6f + pulse * 0.4f, active);
            UIGfx.Label(new Rect(disc.x, disc.y + disc.height * 0.33f, disc.width, 30f), "<b>" + scale + "</b>", UIStyles.DisplayNumber, t.Text, TextAnchor.MiddleCenter);
            UIGfx.Label(new Rect(disc.x, disc.y + disc.height * 0.58f, disc.width, 18f), "/ " + Balance.PortionsPerDrop, UIStyles.Caption, t.TextMute, TextAnchor.MiddleCenter);
        }

        static string DropLabel(DropKey key) => key.IsHybrid
            ? ElementNames[key.Hybrid.First] + "+" + ElementNames[key.Hybrid.Second]
            : ElementNames[key.Element];

        // ===== Мини-событие =====

        public override void DrawOverlay(GameController gc)
        {
            var ev = gc.Progress.Tap.SequenceEvent;
            if (ev == null || ev.Pattern.Count == 0) return;

            var t = Theme;
            float width = Mathf.Min(440f, Screen.width - 32f);
            float height = 120f;
            float x = (Screen.width - width) * 0.5f;
            float y = Mathf.Min(Screen.height * 0.5f - height * 0.5f, 132f);
            var rect = new Rect(x, y, width, height);
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                UIGfx.Glass(rect, new Color(t.Card.r, t.Card.g, t.Card.b, 0.98f), Tokens.RadiusInner, new Color(t.Accent.r, t.Accent.g, t.Accent.b, 0.55f), t.Back, true);
                UIGfx.Panel(new Rect(rect.x + 18f, rect.y + 18f, 4f, rect.height - 36f), t.Accent, 2f);
                UIGfx.Label(new Rect(rect.x + 34f, rect.y + 16f, rect.width - 52f, 20f), Spaced("Повторите последовательность"), UIStyles.Section, t.Accent);
                string pattern = string.Join("  >  ", ev.Pattern.ConvertAll(p => ElementNames[p]));
                UIGfx.Label(new Rect(rect.x + 34f, rect.y + 44f, rect.width - 52f, 26f), pattern, UIStyles.MiniBold, t.Text);
                UIGfx.Label(new Rect(rect.x + 34f, rect.y + 74f, rect.width - 52f, 22f),
                    "Прогресс " + ev.Progress + " из " + ev.Pattern.Count, UIStyles.Caption, t.TextMute);
            }
        }
    }
}
