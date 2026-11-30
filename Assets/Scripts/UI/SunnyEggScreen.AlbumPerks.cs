using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        Color RarityInk(int toy) => _game.HasUltra(toy) ? Hex("68428E")
            : EggGame.IsRare(toy) ? Hex("8D4D0E") : Muted;

        void DrawUltraMark(Rect rect)
        {
            Panel(rect, Hex("68428E"), rect.width / 2, Cream);
            float pulse = .62f + .11f * Mathf.Sin(Now * 3.4f);
            Label(rect, "✦", Mathf.RoundToInt(rect.height * pulse), Cream);
        }
    }
}
