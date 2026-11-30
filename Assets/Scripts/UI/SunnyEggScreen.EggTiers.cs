using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        string FoilAsset(int egg)
        {
            int series = EggGame.SeriesForEgg(egg);
            string path = "Album/Foil/" + _game.CampaignSeries(series).Art;
            return Art(path) != null ? path : "Album/Foil/" + EggAlbum.Series[series].Art;
        }

        Texture EggWrapper(int egg)
        {
            var pattern = Art(FoilAsset(egg));
            return pattern != null ? pattern : Art(egg == EggGame.Ordinary ? "basket-ordinary" : "basket-special");
        }

        string EggOutline(int egg)
        {
            string outline = FoilAsset(egg) + "-outline";
            return Art(outline) != null ? outline
                : egg == EggGame.Ordinary ? "basket-ordinary-outline" : "basket-special-outline";
        }
    }
}
