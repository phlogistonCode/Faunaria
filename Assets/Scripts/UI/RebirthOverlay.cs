using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed class RebirthOverlay : ModalBase
    {
        int _starter;
        protected override string Heading => "Перерождение";
        protected override GlyphId HeadingIcon => GlyphId.Rebirth;
        protected override float CardWidth => 360f;
        protected override float CardHeight => 350f;

        protected override void OnOpen() => _starter = 0;

        protected override void DrawBody(GameController gc, Rect card, UITheme theme)
        {
            float x = card.x + 16f;
            float w = card.width - 32f;
            var unlocked = gc.Progress.Tap.UnlockedElements;
            int points = gc.ComputeResetPoints();
            Tapai.Label(new Rect(x, card.y + 62f, w, 32f), "Мета-очки за забег: +" + points, TapaiFont.H2);
            Tapai.Label(new Rect(x, card.y + 98f, w, 74f),
                "Поле, резерв, яйца и заряд начнутся заново. Книга, спутники, задания, открытые стихии и улучшения сохранятся.",
                TapaiFont.Body);
            string option = _starter == 0 ? "Старт без яйца" : "Яйцо: " + TapaiBlocks.ElementName(unlocked[_starter - 1]);
            if (Tapai.Soft(new Rect(x, card.y + 180f, w, 48f), option + " ↻", 24f, 13))
                _starter = (_starter + 1) % (unlocked.Count + 1);
            if (Tapai.Button(new Rect(x, card.yMax - 64f, w, 48f), "Подтвердить перерождение",
                    TapaiPalette.Coral, TapaiPalette.CtaInk, 24f, 13, points > 0))
            {
                Element? starter = _starter == 0 ? (Element?)null : unlocked[_starter - 1];
                if (!gc.Reset(starter)) return;
                Close();
                UIFx.ShowToast("Мета-очки: +" + points, GlyphId.Rebirth, TapaiPalette.Teal, 2.5f);
            }
        }
    }
}
