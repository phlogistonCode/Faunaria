// Фаунария — экран тапа: пять кругов стихий. Разблокированный круг сразу
// становится активным и доступен вместе с уже открытыми без отдельной полосы.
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
            { Element.Flame, "Пламя" }, { Element.Spring, "Вода" }, { Element.Wind, "Ветер" },
            { Element.Stone, "Камень" }, { Element.Spark, "Молния" },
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

        protected override string Hint => "Нажимайте открытые стихии";

        protected override void DrawContent(GameController gc)
        {
            DrawInventory(gc, gc.Progress.Tap);
            GUILayout.Space(Tokens.Space4);
            DrawElementCircles(gc);
            GUILayout.Space(Tokens.Space3);
            HintPill(Theme, "Откройте новые стихии в разделе «Перерождение»");
        }

        void DrawInventory(GameController gc, TapState tap)
        {
            var t = Theme;
            Card(t, () =>
            {
                int total = 0;
                foreach (var kv in tap.Drops) total += kv.Value;
                var labelRect = GUILayoutUtility.GetRect(0f, 22f, GUILayout.ExpandWidth(true), GUILayout.Height(22f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    UIGfx.HasDropGlyph(new Rect(labelRect.x, labelRect.center.y - 9f, 18f, 18f), t.Neon);
                    UIGfx.Label(new Rect(labelRect.x + 26f, labelRect.y, labelRect.width - 26f, labelRect.height), Spaced("Капли в инвентаре"), UIStyles.Section, t.TextDim);
                }
                var numberRect = GUILayoutUtility.GetRect(0f, 42f, GUILayout.ExpandWidth(true), GUILayout.Height(42f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                    UIGfx.Label(numberRect, total.ToString(), UIStyles.DisplayNumber, t.Text);
                GUILayout.Space(Tokens.Space2);
                if (tap.Drops.Count > 0) DrawDropChips(tap);
                else GUILayout.Label("Пока пусто — нажмите на открытую стихию.", UIStyles.Caption);
            }, tint: t.Card);
        }

        void DrawDropChips(TapState tap)
        {
            float available = Mathf.Max(40f, Layout.ColumnWidth - 52f);
            GUILayout.BeginHorizontal();
            float rowWidth = 0f;
            foreach (var kv in tap.Drops)
            {
                Color c = UIStyles.ResourceColor(kv.Key);
                Color ink = UIStyles.ResourceInk(kv.Key);
                string text = DropLabel(kv.Key) + " ×" + kv.Value;
                float w = Mathf.Min(available - 8f, 26f + UIStyles.ChipWidth(text));
                if (rowWidth + w > available && rowWidth > 0f)
                {
                    GUILayout.EndHorizontal();
                    GUILayout.Space(Tokens.Space1);
                    GUILayout.BeginHorizontal();
                    rowWidth = 0f;
                }
                var rect = GUILayoutUtility.GetRect(w, 36f, GUILayout.Width(w), GUILayout.Height(36f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    UIGfx.Panel(rect, new Color(c.r, c.g, c.b, 0.20f), rect.height * 0.5f, new Color(c.r, c.g, c.b, 0.58f), 1.5f);
                    UIGfx.Glyph(new Rect(rect.x + 11f, rect.center.y - 6f, 12f, 12f), ink, kv.Key.IsHybrid ? 2 : 0);
                    UIGfx.Label(new Rect(rect.x + 29f, rect.y, rect.width - 35f, rect.height), text, UIStyles.Caption, ink, TextAnchor.MiddleLeft);
                }
                rowWidth += w + 8f;
                GUILayout.Space(8f);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        // ===== Пять кругов стихий =====

        void DrawElementCircles(GameController gc)
        {
            var tap = gc.Progress.Tap;
            var t = Theme;
            int count = 0;
            foreach (var e in AllElements) if (tap.UnlockedElements.Contains(e)) count++;
            if (count == 0) count = 1;

            float gap = Tokens.Space3;
            float rowWidth = Layout.ColumnWidth - 36f;
            float diameter = Mathf.Clamp((rowWidth - gap * (count - 1)) / count, 76f, 142f);
            float rowHeight = diameter + 46f;

            for (int start = 0; start < count; start += 3)
            {
                int rowCount = Mathf.Min(3, count - start);
                float total = diameter * rowCount + gap * (rowCount - 1);
                float x = (Layout.ColumnWidth - total) * 0.5f;
                GUILayout.BeginHorizontal();
                GUILayout.Space(x);
                for (int i = 0; i < rowCount; i++)
                {
                    int index = start + i;
                    DrawElementCircle(gc, AllElements[index], diameter, rowHeight);
                    if (i < rowCount - 1) GUILayout.Space(gap);
                }
                GUILayout.Space(x);
                GUILayout.EndHorizontal();
                if (start + 3 < count) GUILayout.Space(Tokens.Space3);
            }
        }

        void DrawElementCircle(GameController gc, Element e, float diameter, float rowHeight)
        {
            var tap = gc.Progress.Tap;
            bool active = tap.ActiveElements.Contains(e);
            bool bombed = tap.Bombs.Contains(e);
            int scale = tap.GetScale(e);
            Color color = UIStyles.GetElementColor(e);
            Color ink = UIStyles.ElementInk(e);
            var t = Theme;

            var rect = GUILayoutUtility.GetRect(diameter, rowHeight, GUILayout.Width(diameter), GUILayout.Height(rowHeight));
            var disc = new Rect(rect.x, rect.y, diameter, diameter);
            if (Event.current.type == EventType.Repaint)
            {
                float pulse = bombed ? 0.85f : 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 2.2f);
                UIStyles.ElementDisc(disc, color, active ? pulse : 0.15f, active);
                UIGfx.Label(new Rect(disc.x, disc.y + diameter * 0.31f, disc.width, 30f), "<b>" + scale + "</b>", UIStyles.DisplayNumber, t.Text, TextAnchor.MiddleCenter);
                UIGfx.Label(new Rect(disc.x, disc.y + diameter * 0.58f, disc.width, 18f), "/" + Balance.PortionsPerDrop, UIStyles.Caption, ink, TextAnchor.MiddleCenter);
                UIGfx.Label(new Rect(rect.x, disc.yMax + 7f, rect.width, 22f), ElementNames[e], UIStyles.MiniBold, bombed ? t.Danger : t.Text, TextAnchor.MiddleCenter);
            }
            if (GUI.Button(disc, GUIContent.none, GUIStyle.none)) gc.Tap(e);
        }

        static string DropLabel(DropKey key) => key.IsHybrid
            ? ElementNames[key.Hybrid.First] + "+" + ElementNames[key.Hybrid.Second]
            : ElementNames[key.Element];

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
                UIGfx.Glass(rect, t.Card, Tokens.RadiusInner, t.AccentSoft, t.Back, true);
                UIGfx.Panel(new Rect(rect.x + 18f, rect.y + 18f, 4f, rect.height - 36f), t.Accent, 2f);
                UIGfx.Label(new Rect(rect.x + 34f, rect.y + 16f, rect.width - 52f, 20f), Spaced("Повторите последовательность"), UIStyles.Section, t.Accent);
                string pattern = string.Join("  >  ", ev.Pattern.ConvertAll(p => ElementNames[p]));
                UIGfx.Label(new Rect(rect.x + 34f, rect.y + 44f, rect.width - 52f, 26f), pattern, UIStyles.MiniBold, t.Text);
                UIGfx.Label(new Rect(rect.x + 34f, rect.y + 74f, rect.width - 52f, 22f), "Прогресс " + ev.Progress + " из " + ev.Pattern.Count, UIStyles.Caption, t.TextMute);
            }
        }
    }
}
