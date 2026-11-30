using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed class QuestOverlay : ModalBase
    {
        static readonly string[] Keys = { "uncommon", "water", "hybrid" };
        static readonly string[] Titles = { "Выведи Чаммика 5-го тира", "Выведи водного Чаммика", "Выведи гибридного Чаммика" };

        protected override string Heading => "Задания";
        protected override GlyphId HeadingIcon => GlyphId.Book;
        protected override float CardWidth => 360f;
        protected override float CardHeight => 440f;

        protected override void DrawBody(GameController gc, Rect card, UITheme theme)
        {
            float x = card.x + 16f;
            float w = card.width - 32f;
            Tapai.Label(new Rect(x, card.y + 54f, w, 36f), "Выполняй в своём темпе", TapaiFont.BodyDim);
            for (int i = 0; i < Keys.Length; i++)
            {
                float y = card.y + 98f + i * 106f;
                string key = Keys[i];
                bool claimed = gc.Progress.ClaimedQuests.Contains(key);
                bool ready = !claimed && gc.QuestReady(key);
                Tapai.Card(new Rect(x, y, w, 98f), TapaiPalette.CardWhite, 16f);
                Tapai.Label(new Rect(x + 12f, y + 4f, w - 24f, 32f), Titles[i], TapaiFont.Body);
                Tapai.Label(new Rect(x + 12f, y + 36f, w - 136f, 48f),
                    key == "water" ? "2 яйца Воды" : "2 яйца Пламени", TapaiFont.BodyDim);
                if (Tapai.Button(new Rect(x + w - 116f, y + 38f, 104f, 48f),
                        claimed ? "Получено" : ready ? "Забрать" : "В процессе",
                        TapaiPalette.Teal, TapaiPalette.CtaInk, 24f, 12, ready))
                    gc.ClaimQuest(key);
            }
        }
    }
}
