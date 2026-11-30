// Фаунария — экран разработчика (UI, референсный стиль). Debug-инструменты из брифа §12.
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public class DebugScreen : ScreenBase
    {
        public override string Title => "Отладка";
        public override GlyphId IconKind => GlyphId.Sliders;

        protected override UITheme Theme => UITheme.Debug;
        protected override string Subtitle => "Панель разработчика";
        protected override string Hint => "Только для разработки и балансировки";

        Vector2 _scroll;

        /// <summary>
        /// Новый ScreenBase рисует только DrawTapai. Раньше DebugScreen
        /// переопределял старый DrawContent, поэтому F9 переключал на пустой
        /// экран. Оборачиваем прежние GUILayout-инструменты в текущий canvas.
        /// </summary>
        protected override void DrawTapai(GameController gc)
        {
            var body = TapaiBlocks.Header(gc, "ОТЛАДКА · F9", GlyphId.Sliders, TapaiPalette.Purple);
            var view = new Rect(body.x, body.y, body.width, Mathf.Max(0f, TapaiBlocks.NavTop - body.y - 8f));
            var content = new Rect(0f, 0f, Mathf.Max(1f, view.width - 2f), 920f);

            _scroll = GUI.BeginScrollView(view, _scroll, content, false, false,
                GUIStyle.none, GUIStyle.none);
            GUILayout.BeginArea(new Rect(0f, 0f, content.width, content.height));
            DrawContent(gc);
            GUILayout.EndArea();
            GUI.EndScrollView();

            TapaiBlocks.Nav(-1, GameUI.GoTo);
        }

        protected override void DrawContent(GameController gc)
        {
            var tap = gc.Progress.Tap;
            var meta = gc.Progress.Meta;
            var t = Theme;
            float w = (Layout.ColumnWidth - 36f - Tokens.Space2) * 0.5f;

            Card(t, () =>
            {
                SectionLabel("Быстрые действия", t);
                GUILayout.Space(Tokens.Space2);
                GUILayout.BeginHorizontal();
                if (UIStyles.SoftButton(GUILayoutUtility.GetRect(w, 44f, GUILayout.Width(w), GUILayout.Height(44f)), "+10 яиц", t, radius: 22f))
                    GiveDrops(gc, DropKey.Pure(Element.Flame), 10);
                GUILayout.Space(Tokens.Space2);
                if (UIStyles.SoftButton(GUILayoutUtility.GetRect(w, 44f, GUILayout.Width(w), GUILayout.Height(44f)), "+10 гибрид", t, radius: 22f))
                    GiveDrops(gc, DropKey.Of(Element.Flame, Element.Spring), 10);
                GUILayout.EndHorizontal();

                GUILayout.Space(Tokens.Space2);
                GUILayout.BeginHorizontal();
                if (UIStyles.SoftButton(GUILayoutUtility.GetRect(w, 44f, GUILayout.Width(w), GUILayout.Height(44f)), "+10 очков", t, radius: 22f))
                {
                    meta.ResetPoints += 10;
                    gc.Save();
                }
                GUILayout.Space(Tokens.Space2);
                if (UIStyles.SoftButton(GUILayoutUtility.GetRect(w, 44f, GUILayout.Width(w), GUILayout.Height(44f)), "Все стихии", t, radius: 22f))
                {
                    tap.UnlockedElements.Clear();
                    tap.UnlockedElements.Add(Element.Flame);
                    tap.UnlockedElements.Add(Element.Spring);
                    tap.UnlockedElements.Add(Element.Wind);
                    tap.UnlockedElements.Add(Element.Stone);
                    tap.UnlockedElements.Add(Element.Spark);
                    gc.Save();
                }
                GUILayout.EndHorizontal();
            });

            GUILayout.Space(Tokens.Space3);

            Card(t, () =>
            {
                SectionLabel("Забег", t);
                GUILayout.Space(Tokens.Space2);
                GUILayout.BeginHorizontal();
                if (UIStyles.SoftButton(GUILayoutUtility.GetRect(w, 44f, GUILayout.Width(w), GUILayout.Height(44f)), "Перерождение", t, radius: 22f))
                    gc.Reset();
                GUILayout.Space(Tokens.Space2);
                if (UIStyles.SoftButton(GUILayoutUtility.GetRect(w, 44f, GUILayout.Width(w), GUILayout.Height(44f)), "Очистить сейв", t, radius: 22f))
                    gc.ClearSave();
                GUILayout.EndHorizontal();

                GUILayout.Space(Tokens.Space2);
                if (UIStyles.SoftButton(GUILayoutUtility.GetRect(0f, 44f, GUILayout.ExpandWidth(true), GUILayout.Height(44f)), "Сохранить сейчас", t, radius: 22f))
                    gc.Save();
            });

            GUILayout.Space(Tokens.Space3);

            Card(t, () =>
            {
                SectionLabel("Состояние", t);
                GUILayout.Space(Tokens.Space2);
                Row("Яиц всего", tap.TotalDrops.ToString(), t);
                Row("Мержей всего", gc.Progress.Merge.TotalMerges.ToString(), t);
                Row("Чаммиков найдено", gc.Progress.DiscoveredCount.ToString(), t);
                Row("Очки сброса", meta.ResetPoints.ToString(), t);
                Row("Сбросов", meta.TotalResets.ToString(), t);
                Row("Стихии", string.Join(", ", tap.UnlockedElements), t);
            });

            GUILayout.Space(Tokens.Space3);
            HintPill(t, "F9 — вернуться к игре · «Очистить сейв» удаляет прогресс полностью", t.Danger, GlyphId.Warning);
        }

        static void Row(string label, string value, UITheme t)
        {
            var rect = GUILayoutUtility.GetRect(0f, 40f, GUILayout.ExpandWidth(true), GUILayout.Height(40f));
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            UIGfx.Panel(rect, t.Sunken, rect.height * 0.5f, t.Stroke, 1f);
            UIGfx.Label(new Rect(rect.x + 16f, rect.y, rect.width * 0.62f, rect.height), label, UIStyles.Caption, t.TextDim, TextAnchor.MiddleLeft);
            UIGfx.Label(new Rect(rect.x, rect.y, rect.width - 16f, rect.height), value, UIStyles.MiniBold, t.Text, TextAnchor.MiddleRight);
            GUILayout.Space(6f);
        }

        void GiveDrops(GameController gc, DropKey key, int amount)
        {
            var drops = gc.Progress.Tap.Drops;
            int cur = drops.TryGetValue(key, out var v) ? v : 0;
            drops[key] = cur + amount;
            gc.Save();
        }
    }
}
