using Faunaria.Core;
using Faunaria.Data;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed class BirthOverlay : ModalBase
    {
        ChammikSpecies _species;

        protected override string Heading => "Новый Чаммик";
        protected override GlyphId HeadingIcon => GlyphId.Chammik;
        protected override Color Accent => TapaiPalette.Teal;
        protected override float CardWidth => 344f;
        protected override float CardHeight => 320f;

        public void Show(string speciesId)
        {
            _species = ChammikCatalog.ById(speciesId);
            if (_species != null) Open();
        }

        protected override void DrawBody(GameController gc, Rect card, UITheme theme)
        {
            if (_species == null) return;
            var key = _species.Resource;
            float x = card.x + 16f;
            float w = card.width - 32f;
            var art = new Rect(card.center.x - 38f, card.y + 60f, 76f, 76f);
            TapaiArt.Draw(art, TapaiArt.Creature(key.IsHybrid ? key.Hybrid.First : key.Element));
            Tapai.Label(new Rect(x, card.y + 138f, w, 32f), _species.Name,
                TapaiFont.Get(19, TapaiPalette.Ink, TextAnchor.MiddleCenter, true));
            Tapai.Label(new Rect(x, card.y + 174f, w, 24f),
                TapaiBlocks.RarityName(_species.Rarity) + " · " + TapaiBlocks.ResourceName(key),
                TapaiFont.Get(12, TapaiPalette.InkSoft, TextAnchor.MiddleCenter));
            string info = gc.Progress.SpeciesOf(_species.Id).BonusText;
            if (gc.Progress.DiscoveredCount == 1) info += "\nПятая клетка открыта";
            Tapai.Label(new Rect(x, card.y + 202f, w, 44f), info,
                TapaiFont.Get(13, TapaiPalette.Ink, TextAnchor.MiddleCenter, true));
            if (Tapai.Primary(new Rect(x, card.yMax - 64f, w, 48f), "Продолжить", 24f)) Close();
        }
    }
}
