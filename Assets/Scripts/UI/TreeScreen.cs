// Фаунария — экран мета-дерева (UI, референсный стиль). Линии стиля + ветка стихий, сброс, подтверждение.
using System.Collections.Generic;
using System.Linq;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public class TreeScreen : ScreenBase
    {
        public override string Title => "Перерождение";
        public override int IconKind => 1;

        bool _confirmReset;
        bool _confirmWipe;
        float _wipeDoneAt = -1f;

        static readonly Dictionary<string, string> LineNames = new Dictionary<string, string>
        {
            { "active", "Активная линия" },
            { "passive", "Пассивная линия" },
            { "synth", "Линия синтеза" },
            { "elements", "Открытие стихий" },
        };

        static readonly Dictionary<string, string> LineShort = new Dictionary<string, string>
        {
            { "active", "тапер" },
            { "passive", "менеджер" },
            { "synth", "комбо" },
            { "elements", "стихии" },
        };

        protected override UITheme Theme => UITheme.Laws;
        protected override string Subtitle => "Мета · Перерождение";
        protected override string Hint => "Сброс даёт очки — вложите их в постоянные бонусы";

        float HalfButton => (Layout.ColumnWidth - 36f - Tokens.Space2) * 0.5f;

        protected override void DrawContent(GameController gc)
        {
            var meta = gc.Progress.Meta;
            var t = Theme;

            Card(t, () =>
            {
                var head = GUILayoutUtility.GetRect(0f, 76f, GUILayout.ExpandWidth(true), GUILayout.Height(76f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    UIGfx.Label(new Rect(head.x, head.y, head.width, 20f), Spaced("Очки сброса"), UIStyles.Section, t.Neon);
                    UIGfx.Label(new Rect(head.x, head.y + 22f, head.width, 40f), meta.ResetPoints.ToString(), UIStyles.DisplayNumber, t.Text);
                    UIStyles.ChipLabel(new Rect(head.xMax - 116f, head.y + 6f, 116f, 26f), "СБРОСОВ  " + meta.TotalResets, t.Neon, Tokens.FontMicro);
                }

                GUILayout.Space(Tokens.Space2);
                GUILayout.BeginHorizontal();
                float w = HalfButton;
                if (UIStyles.PrimaryButton(GUILayoutUtility.GetRect(w, 48f, GUILayout.Width(w), GUILayout.Height(48f)), "Сбросить прогресс", t))
                    _confirmReset = true;
                GUILayout.Space(Tokens.Space2);
                if (UIStyles.SoftButton(GUILayoutUtility.GetRect(w, 48f, GUILayout.Width(w), GUILayout.Height(48f)), "Откатить вложения", t, radius: 24f))
                    gc.RefundMeta();
                GUILayout.EndHorizontal();

                GUILayout.Space(Tokens.Space2);
                GUILayout.Label("За текущую сессию начислится <b>" + ComputePreviewPoints(gc) + "</b> очков", UIStyles.Caption);
            }, tint: Color.Lerp(t.Card, t.Accent, 0.035f));

            if (_confirmReset)
            {
                GUILayout.Space(Tokens.Space3);
                Card(t, () =>
                {
                    GUILayout.Label(Spaced("Подтверждение"), UIStyles.Section);
                    GUILayout.Space(Tokens.Space1);
                    GUILayout.Label("Сбросить прогресс?", UIStyles.Title);
                    GUILayout.Space(Tokens.Space1);
                    GUILayout.Label("Капли, шкалы и поле будут потеряны. Чаммики, стихии и дерево сохранятся.", UIStyles.Caption);
                    GUILayout.Space(Tokens.Space3);
                    GUILayout.BeginHorizontal();
                    float w = HalfButton;
                    if (UIStyles.PrimaryButton(GUILayoutUtility.GetRect(w, 46f, GUILayout.Width(w), GUILayout.Height(46f)), "Да, сбросить", t))
                    {
                        gc.Reset();
                        _confirmReset = false;
                    }
                    GUILayout.Space(Tokens.Space2);
                    if (UIStyles.SoftButton(GUILayoutUtility.GetRect(w, 46f, GUILayout.Width(w), GUILayout.Height(46f)), "Отмена", t, radius: 23f))
                        _confirmReset = false;
                    GUILayout.EndHorizontal();
                }, tint: Color.Lerp(t.Card, t.Danger, 0.06f));
            }

            // ===== Полный сброс сохранения (доступен без Debug-экрана) =====
            Card(t, () =>
            {
                SectionLabel("Сохранение", t);
                GUILayout.Space(Tokens.Space1);
                GUILayout.Label("Прогресс хранится на этом устройстве. Полное удаление сотрёт коллекцию Чаммиков, стихии и дерево перерождений — отменить нельзя.", UIStyles.Caption);
                GUILayout.Space(Tokens.Space2);
                var wipeRect = GUILayoutUtility.GetRect(0f, 46f, GUILayout.ExpandWidth(true), GUILayout.Height(46f));
                if (UIStyles.SoftButton(wipeRect, "Удалить сохранение…", t, radius: 23f))
                    _confirmWipe = true;
            }, tint: Color.Lerp(t.Card, t.Danger, 0.035f));

            if (_confirmWipe)
            {
                GUILayout.Space(Tokens.Space3);
                Card(t, () =>
                {
                    GUILayout.Label(Spaced("Подтверждение"), UIStyles.Section);
                    GUILayout.Space(Tokens.Space1);
                    GUILayout.Label("Удалить сохранение полностью?", UIStyles.Title);
                    GUILayout.Space(Tokens.Space1);
                    GUILayout.Label("Все Чаммики, капли, очки и вложения будут потеряны. Игра начнётся с первого тира.", UIStyles.Caption);
                    GUILayout.Space(Tokens.Space3);
                    GUILayout.BeginHorizontal();
                    float w = HalfButton;
                    if (UIStyles.PrimaryButton(GUILayoutUtility.GetRect(w, 46f, GUILayout.Width(w), GUILayout.Height(46f)), "Да, удалить", t))
                    {
                        gc.ClearSave();
                        _confirmWipe = false;
                        _confirmReset = false;
                        _wipeDoneAt = Time.realtimeSinceStartup;
                    }
                    GUILayout.Space(Tokens.Space2);
                    if (UIStyles.SoftButton(GUILayoutUtility.GetRect(w, 46f, GUILayout.Width(w), GUILayout.Height(46f)), "Отмена", t, radius: 23f))
                        _confirmWipe = false;
                    GUILayout.EndHorizontal();
                }, tint: Color.Lerp(t.Card, t.Danger, 0.06f));
            }

            if (_wipeDoneAt > 0f && Time.realtimeSinceStartup - _wipeDoneAt < 4f)
            {
                GUILayout.Space(Tokens.Space2);
                HintPill(t, "Сохранение удалено — игра начата заново", t.Success);
            }

            GUILayout.Space(Tokens.Space4);

            foreach (var line in LineNames.Keys)
            {
                var head = GUILayoutUtility.GetRect(0f, 22f, GUILayout.ExpandWidth(true), GUILayout.Height(22f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    UIGfx.Label(new Rect(head.x + 4f, head.y, head.width - 80f, head.height), Spaced(LineNames[line]), UIStyles.Section, t.TextDim, TextAnchor.MiddleLeft);
                    UIGfx.Label(new Rect(head.xMax - 80f, head.y, 76f, head.height), LineShort[line], UIStyles.MicroLabel, t.TextMute, TextAnchor.MiddleRight);
                }
                GUILayout.Space(Tokens.Space1);

                foreach (var node in MetaTree.Nodes.Where(n => n.Line == line))
                {
                    DrawNode(gc, node);
                    GUILayout.Space(Tokens.Space2);
                }
                GUILayout.Space(Tokens.Space2);
            }

            HintPill(t, "Узлы открытия стихий добавляют новые круги на экране «Игра»");
        }

        void DrawNode(GameController gc, MetaNodeDef def)
        {
            var meta = gc.Progress.Meta;
            var t = Theme;
            int level = meta.Level(def.Key);
            int cost = def.CostPerLevel * (level + 1);
            bool maxed = level >= def.MaxLevel;
            bool affordable = meta.ResetPoints >= cost && !maxed;

            Card(t, () =>
            {
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical();

                var titleRect = GUILayoutUtility.GetRect(0f, 24f, GUILayout.ExpandWidth(true), GUILayout.Height(24f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    UIGfx.Label(new Rect(titleRect.x, titleRect.y, titleRect.width - 90f, titleRect.height), def.Title, UIStyles.MiniBold, t.Text, TextAnchor.MiddleLeft);
                    UIStyles.ChipLabel(new Rect(titleRect.xMax - 88f, titleRect.y, 88f, 22f), "УР. " + level + " / " + def.MaxLevel, level > 0 ? t.Neon : t.TextMute, Tokens.FontMicro);
                }

                GUILayout.Space(Tokens.Space1);
                GUILayout.Label(def.Description, UIStyles.Caption);

                GUILayout.Space(Tokens.Space2);
                // Индикатор уровней: пилюли заполняются по мере вложений.
                var levelsRect = GUILayoutUtility.GetRect(0f, 8f, GUILayout.ExpandWidth(true), GUILayout.Height(8f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    float pipW = Mathf.Min(34f, (levelsRect.width - (def.MaxLevel - 1) * 6f) / Mathf.Max(1, def.MaxLevel));
                    for (int i = 0; i < def.MaxLevel; i++)
                    {
                        var pip = new Rect(levelsRect.x + i * (pipW + 6f), levelsRect.y, pipW, 7f);
                        bool filled = i < level;
                        UIGfx.Panel(pip, filled ? t.Neon : new Color(1f, 1f, 1f, 0.07f), 3.5f,
                            filled ? new Color(t.Neon.r, t.Neon.g, t.Neon.b, 0.8f) : t.Stroke, 1f);
                    }
                }
                GUILayout.EndVertical();

                GUILayout.Space(Tokens.Space3);
                float buttonW = 128f;
                var buttonRect = GUILayoutUtility.GetRect(buttonW, 48f, GUILayout.Width(buttonW), GUILayout.Height(48f));
                bool clicked = maxed
                    ? UIStyles.SoftButton(buttonRect, "МАКС", t, enabled: false, radius: 24f)
                    : UIStyles.PrimaryButton(buttonRect, "Купить  " + cost, t, affordable);
                if (clicked && !maxed && affordable) { gc.BuyMetaNode(def.Key); }
                GUILayout.EndHorizontal();
            }, tint: level > 0 ? Color.Lerp(t.Card, t.Neon, 0.045f) : t.Card);
        }

        int ComputePreviewPoints(GameController gc) => gc.ComputeResetPoints();
    }
}
