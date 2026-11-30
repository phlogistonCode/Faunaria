// Фаунария — онбординг: 3 шага, понятный за 10–15 секунд, всегда «Пропустить».
// Никакого принудительного туториала: игрок может закрыть сразу.
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed class OnboardingOverlay : ModalBase
    {
        int _step;
        GameController _gc;

        static readonly string[] Titles = { "Тапай", "Соединяй", "Собирай" };
        static readonly string[] Bodies =
        {
            "Нажимай на круг Пламени. Первый полный заряд даст яйцо.",
            "На Чертеже соедини одинаковые яйца. Нажми на яйцо третьего тира, чтобы открыть его.",
            "Первый Чаммик откроет пятую клетку. Все новые виды сохраняются в Книге.",
        };
        static readonly GlyphId[] Icons = { GlyphId.Tap, GlyphId.Blueprint, GlyphId.Book };

        protected override string Heading => "Как играть";
        protected override GlyphId HeadingIcon => GlyphId.Play;
        protected override Color Accent => TapaiPalette.Teal;
        protected override float CardWidth => 330f;
        protected override float CardHeight => 430f;
        protected override bool ShowClose => true;
        protected override bool Dismissible => true;

        protected override void OnOpen()
        {
            _step = 0;
            _gc = GameController.Instance;
        }

        protected override void OnClose()
        {
            FaunariaSettings.OnboardingDone = true;
            if (_gc != null) UIFx.ShowToast("Начни с круга Пламени", GlyphId.Info, UITokens.Mint);
        }

        protected override void DrawBody(GameController gc, Rect card, UITheme t)
        {
            float x = card.x + 20f;
            float w = card.width - 40f;

            // Крупная иконка шага с «дыханием» (не бесконечная: только 0.5 с появления).
            float y = card.y + 66f;
            var iconRect = new Rect(card.center.x - 40f, y, 80f, 80f);
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                float pop = FaunariaSettings.ReducedMotion ? 1f : 1f + 0.06f * Mathf.Sin(UIMotion.Now * 3f);
                var r = new Rect(iconRect.center.x - 40f * pop, iconRect.center.y - 40f * pop, 80f * pop, 80f * pop);
                // У rich-иконки уже есть своя пузырь-подложка: второй цветной
                // круг под ней давал «наклейку на наклейке». Рисуем только
                // мягкий ореол, а для контурного режима — как раньше.
                if (!FaunariaSettings.RichIcons)
                    UIGfx.Panel(r, UITokens.Fade(Accent, 0.12f), 40f * pop, UITokens.Fade(Accent, 0.42f), 1.5f);
                UIGfx.Glyph(new Rect(r.center.x - Tokens.IconXl * 0.5f, r.center.y - Tokens.IconXl * 0.5f,
                    Tokens.IconXl, Tokens.IconXl), Accent, Icons[_step]);
            }

            y += 92f;
            UIGfx.Label(new Rect(x, y, w, 28f), Titles[_step], UIStyles.Title, t.Text, TextAnchor.MiddleCenter);
            y += 32f;
            var bodyStyle = UIStyles.MiniLabel;
            UIGfx.Label(new Rect(x + 8f, y, w - 16f, 62f), Bodies[_step], bodyStyle, t.TextDim, TextAnchor.UpperCenter);

            // Точки шагов 1..3: цвет + подпись «шаг N из 3» (не только цвет).
            y += 74f;
            for (int i = 0; i < 3; i++)
            {
                var dot = new Rect(card.center.x - 34f + i * 26f, y, 12f, 12f);
                if (Event.current != null && Event.current.type == EventType.Repaint)
                    UIGfx.Panel(dot, i == _step ? Accent : TapaiPalette.Page, 6f, i == _step ? Accent : t.Stroke, 1f);
            }
            UIGfx.Label(new Rect(x, y + 16f, w, 18f), "Шаг " + (_step + 1) + " из 3",
                UIStyles.MicroLabel, t.TextMute, TextAnchor.MiddleCenter);

            // Главный CTA + вторичный «Пропустить» (всегда доступен).
            float btnY = card.yMax - 112f;
            var next = new Rect(x, btnY, w, 48f);
            string label = _step < 2 ? "Далее" : "Начать игру";
            if (UIStyles.PrimaryButton(next, label, t))
            {
                if (_step < 2) _step++;
                else Close();
            }

            var skip = new Rect(x, btnY + 56f, w, 48f);
            if (UIStyles.SoftButton(skip, "Пропустить", t, radius: 18f, fontSize: Tokens.FontBody)) Close();
        }
    }
}
