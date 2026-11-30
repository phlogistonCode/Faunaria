// Фаунария — настройки: звук, вибрация, меньше анимаций, 9:16-превью,
// язык и двухшаговый сброс сохранения. Без скрытых пунктов и без рекламы.
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed class SettingsOverlay : ModalBase
    {
        bool _confirmWipe;

        protected override string Heading => "Настройки";
        protected override GlyphId HeadingIcon => GlyphId.Gear;
        protected override Color Accent => TapaiPalette.Teal;
        protected override float CardWidth => 336f;
        protected override float CardHeight => 584f;
        protected override bool Dismissible => true;

        protected override void OnOpen() { _confirmWipe = false; }

        protected override void DrawBody(GameController gc, Rect card, UITheme t)
        {
            float x = card.x + 20f;
            float w = card.width - 40f;
            float y = card.y + 62f;

            if (_confirmWipe)
            {
                DrawConfirmWipe(gc, card, t, x, w, ref y);
                return;
            }

            // Reserve the fixed footer before allocating the five setting rows.
            float rowStep = Mathf.Min(64f, (card.height - 310f) / 5f);
            Tapai.Label(new Rect(x, y, w, 18f), "Комфорт", TapaiFont.Small);
            y += 24f;

            y = ToggleRow(x, w, y, rowStep, t, GlyphId.Sound, "Звук", "Звуковые эффекты появятся в следующем обновлении",
                FaunariaSettings.Sound, v => FaunariaSettings.Sound = v);
            y = ToggleRow(x, w, y, rowStep, t, GlyphId.Vibration, "Вибрация", "Короткий отклик на тап и мерж",
                FaunariaSettings.Haptics, v => FaunariaSettings.Haptics = v);
            y = ToggleRow(x, w, y, rowStep, t, GlyphId.Motion, "Меньше анимаций", "Убрать движение, оставить подсказки",
                FaunariaSettings.ReducedMotion, v => FaunariaSettings.ReducedMotion = v);

            Tapai.Label(new Rect(x, y + 4f, w, 18f), "Вид", TapaiFont.Small);
            y += 26f;
            y = ToggleRow(x, w, y, rowStep, t, GlyphId.Play, "Превью 9:16 (F8)", "Рамка телефона на десктопе",
                FaunariaSettings.PhonePreview, v => FaunariaSettings.PhonePreview = v);
            y = ToggleRow(x, w, y, rowStep, t, GlyphId.Sparkle, "Объёмные иконки", "Мягкий 3D вместо тонкого контура",
                FaunariaSettings.RichIcons, v => FaunariaSettings.RichIcons = v);

            if (Tapai.Soft(new Rect(x, y, w, 48f), "Как играть", 24f))
            {
                Close();
                GameUI.OpenHelp();
            }
            y += 56f;

            // Двухшаговый сброс с явным предупреждением.
            var wipe = new Rect(x, y, w, 48f);
            if (UIStyles.SoftButton(wipe, "Удалить сохранение…", t, radius: 22f, fontSize: Tokens.FontBody))
                _confirmWipe = true;

            var close = new Rect(x, card.yMax - 64f, w, 48f);
            if (UIStyles.PrimaryButton(close, "Готово", t)) Close();
        }

        void DrawConfirmWipe(GameController gc, Rect card, UITheme t, float x, float w, ref float y)
        {
            UIGfx.Glyph(new Rect(x, y, Tokens.IconLg, Tokens.IconLg), t.Danger, GlyphId.Warning);
            Tapai.Label(new Rect(x + 36f, y, w - 36f, 28f), "Удалить сохранение?", TapaiFont.Get(17, TapaiPalette.Ink));
            y += 38f;
            UIGfx.Label(new Rect(x, y, w, 72f),
                "Яйца, поле, коллекция Чаммиков, открытые стихии и улучшения будут потеряны. Отменить это нельзя.",
                UIStyles.MiniLabel, t.TextDim, TextAnchor.UpperLeft);
            y += 82f;

            var cancel = new Rect(x, y, w, 48f);
            if (UIStyles.SoftButton(cancel, "Отмена", t, radius: 24f)) { _confirmWipe = false; return; }

            var confirm = new Rect(x, y + 56f, w, 48f);
            if (UIStyles.PrimaryButton(confirm, "Да, удалить", UIThemeWipe()))
            {
                gc.ClearSave();
                _confirmWipe = false;
                UIFx.ShowToast("Сохранение удалено", GlyphId.Check, UITokens.Leaf, 4f);
                Close();
            }
        }

        static UITheme UIThemeWipe()
        {
            var t = new UITheme
            {
                Accent = TapaiPalette.Coral,
                AccentSoft = TapaiPalette.CoralLight,
                AccentText = TapaiPalette.CtaInk,
                Stroke = TapaiPalette.Line,
                Sunken = TapaiPalette.Page,
                TextMute = TapaiPalette.InkSoft,
            };
            return t;
        }

        /// <summary>Строка с иконкой, подписью и переключателем ≥44×44.</summary>
        static float ToggleRow(float x, float w, float y, float step, UITheme t, GlyphId icon,
            string title, string hint, bool value, System.Action<bool> set)
        {
            var row = new Rect(x, y, w, step - 4f);
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                Tapai.SoftPanel(row, TapaiPalette.Page, 14f);
                UIGfx.Glyph(new Rect(x + 10f, row.center.y - Tokens.IconSm * 0.5f, Tokens.IconSm, Tokens.IconSm), TapaiPalette.Teal, icon);
                bool showHint = row.height >= 54f;
                Tapai.Label(new Rect(x + 34f, showHint ? y + 3f : y, w - 96f, showHint ? 20f : row.height), title,
                    TapaiFont.Get(12, TapaiPalette.Ink));
                if (showHint)
                    Tapai.Label(new Rect(x + 34f, y + 23f, w - 96f, row.height - 25f), hint,
                        TapaiFont.Get(10, TapaiPalette.InkSoft, TextAnchor.UpperLeft, true));
            }

            var hit = UIFx.HitRect(new Rect(row.xMax - 60f, row.center.y - 22f, 52f, 44f));
            var track = new Rect(hit.center.x - 24f, hit.center.y - 13f, 48f, 26f);
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                UIGfx.Panel(track, value ? TapaiPalette.Teal : TapaiPalette.Track, 13f);
                var knob = new Rect(value ? track.xMax - 24f : track.x + 2f, track.y + 2f, 22f, 22f);
                UIGfx.Panel(knob, Color.white, 11f, UITokens.Fade(UITokens.Ink, 0.18f), 1f);
            }
            if (GUI.Button(hit, GUIContent.none, GUIStyle.none))
            {
                set(!value);
                UIFx.ShowToast(title + ": " + (!value ? "вкл" : "выкл"), icon, UITokens.Mint, 1.6f);
                FaunariaSettings.PlayHaptic();
            }
            return y + step;
        }
    }
}
