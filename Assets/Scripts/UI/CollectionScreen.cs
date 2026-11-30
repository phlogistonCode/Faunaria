using System;
using System.Collections.Generic;
using Faunaria.Core;
using Faunaria.Data;
using UnityEngine;

namespace Faunaria.UI
{
    public class CollectionScreen : ScreenBase
    {
        public override string Title => "Книга";
        public override GlyphId IconKind => GlyphId.Book;

        Rarity? _rarity;
        Element? _element;
        int _status;
        Vector2 _scroll;
        readonly List<ChammikSpecies> _visible = new List<ChammikSpecies>();

        protected override void DrawTapai(GameController gc)
        {
            var body = TapaiBlocks.Header(gc, Title, IconKind, TapaiPalette.Purple);
            int found = gc.Progress.DiscoveredCount;
            Tapai.Label(new Rect(body.x, body.y, body.width - 120f, 48f),
                "Открыто " + found + " / " + ChammikCatalog.All.Count, TapaiFont.H2);
            int active = (_rarity.HasValue ? 1 : 0) + (_element.HasValue ? 1 : 0) + (_status != 0 ? 1 : 0);
            if (Tapai.Soft(new Rect(body.xMax - 112f, body.y, 112f, 48f),
                    active == 0 ? "Фильтры" : "Фильтры · " + active, 24f, 13))
                GameUI.OpenBookFilters(_rarity, _element, _status, ApplyFilters);

            float top = body.y + 56f;
            var view = new Rect(body.x, top, body.width, TapaiBlocks.NavTop - top - 8f);
            UpdateVisible(gc);
            if (_visible.Count == 0)
                Tapai.Label(view, "По выбранным фильтрам видов нет.",
                    TapaiFont.Get(14, TapaiPalette.InkSoft, TextAnchor.MiddleCenter, true));
            else
            {
                const float rowHeight = 100f;
                float width = view.width - 18f;
                _scroll = GUI.BeginScrollView(view, _scroll, new Rect(0f, 0f, width, _visible.Count * rowHeight));
                int first = Mathf.Max(0, Mathf.FloorToInt(_scroll.y / rowHeight));
                int last = Mathf.Min(_visible.Count, Mathf.CeilToInt((_scroll.y + view.height) / rowHeight) + 1);
                for (int i = first; i < last; i++)
                    DrawCard(gc, new Rect(0f, i * rowHeight, width, rowHeight - 8f), _visible[i]);
                GUI.EndScrollView();
            }
            TapaiBlocks.Nav(2, GameUI.GoTo);
        }

        void ApplyFilters(Rarity? rarity, Element? element, int status)
        {
            _rarity = rarity;
            _element = element;
            _status = status;
            _scroll = Vector2.zero;
        }

        void UpdateVisible(GameController gc)
        {
            _visible.Clear();
            if (_status != 2) Append(gc, true);
            if (_status != 1) Append(gc, false);
        }

        void Append(GameController gc, bool discovered)
        {
            foreach (var species in ChammikCatalog.All)
            {
                if (_rarity.HasValue && species.Rarity != _rarity.Value) continue;
                if (_element.HasValue)
                {
                    var key = species.Resource;
                    bool matches = key.IsHybrid
                        ? key.Hybrid.First == _element.Value || key.Hybrid.Second == _element.Value
                        : key.Element == _element.Value;
                    if (!matches) continue;
                }
                if (gc.Progress.DiscoveredChammikIds.Contains(species.Id) == discovered)
                    _visible.Add(species);
            }
        }

        static void DrawCard(GameController gc, Rect rect, ChammikSpecies species)
        {
            bool found = gc.Progress.DiscoveredChammikIds.Contains(species.Id);
            bool active = gc.Progress.CompanionId == species.Id;
            var key = species.Resource;
            Tapai.Card(rect, active ? TapaiPalette.TealLight : TapaiPalette.CardWhite, 16f);
            var art = new Rect(rect.x + 10f, rect.y + 12f, 48f, 48f);
            if (found) TapaiArt.Draw(art, TapaiArt.Creature(key.IsHybrid ? key.Hybrid.First : key.Element));
            else Tapai.Icon(new Rect(art.x + 10f, art.y + 10f, 28f, 28f), GlyphId.Lock, TapaiPalette.InkMute);
            float x = rect.x + 66f;
            float width = rect.width - 78f;
            Tapai.Label(new Rect(x, rect.y + 6f, width, 32f), found ? species.Name : "Не открыт",
                TapaiFont.Get(14, TapaiPalette.Ink, TextAnchor.MiddleLeft, true));
            string info = TapaiBlocks.ResourceName(key) + " · " + TapaiBlocks.RarityName(species.Rarity);
            if (found) info += "\n" + gc.Progress.SpeciesOf(species.Id).BonusText;
            Tapai.Label(new Rect(x, rect.y + 36f, width, 46f), info, TapaiFont.Small);
            if (!found) return;
            Tapai.Label(new Rect(rect.x + 4f, rect.y + 60f, 60f, 24f), active ? "Спутник" : "Выбрать",
                TapaiFont.Get(10, TapaiPalette.Ink, TextAnchor.MiddleCenter));
            if (!active && Tapai.Invisible(rect))
            {
                gc.SelectCompanion(species.Id);
                UIFx.ShowToast("Спутник: " + species.Name, GlyphId.Chammik, TapaiPalette.Teal);
            }
        }
    }

    public sealed class BookFiltersOverlay : ModalBase
    {
        Rarity? _rarity;
        Element? _element;
        int _status;
        Action<Rarity?, Element?, int> _apply;

        protected override string Heading => "Фильтры Книги";
        protected override GlyphId HeadingIcon => GlyphId.Book;
        protected override float CardWidth => 420f;
        protected override float CardHeight => 480f;
        protected override bool BottomSheet => true;

        public void Show(Rarity? rarity, Element? element, int status, Action<Rarity?, Element?, int> apply)
        {
            _rarity = rarity;
            _element = element;
            _status = status;
            _apply = apply;
            Open();
        }

        protected override void DrawBody(GameController gc, Rect card, UITheme theme)
        {
            float x = card.x + 16f;
            float y = card.y + 60f;
            float width = (card.width - 48f) / 3f;
            Tapai.Label(new Rect(x, y, card.width - 32f, 24f), "Редкость", TapaiFont.H2);
            y += 28f;
            for (int i = 0; i < 6; i++)
            {
                Rarity? rarity = i == 0 ? (Rarity?)null : (Rarity)(i - 1);
                if (Chip(x, y, width, i, rarity.HasValue ? TapaiBlocks.RarityName(rarity.Value) : "Любая", _rarity == rarity))
                    _rarity = rarity;
            }
            y += 116f;
            Tapai.Label(new Rect(x, y, card.width - 32f, 24f), "Стихия", TapaiFont.H2);
            y += 28f;
            for (int i = 0; i < 6; i++)
            {
                Element? element = i == 0 ? (Element?)null : (Element)(i - 1);
                if (Chip(x, y, width, i, element.HasValue ? TapaiBlocks.ElementName(element.Value) : "Любая", _element == element))
                    _element = element;
            }
            y += 116f;
            string[] status = { "Все", "Открытые", "Закрытые" };
            for (int i = 0; i < status.Length; i++)
                if (Chip(x, y, width, i, status[i], _status == i)) _status = i;

            if (Tapai.Primary(new Rect(x, card.yMax - 64f, card.width - 32f, 48f), "Применить", 24f))
            {
                _apply?.Invoke(_rarity, _element, _status);
                Close();
            }
        }

        static bool Chip(float x, float y, float width, int index, string text, bool active) =>
            Tapai.Button(new Rect(x + index % 3 * (width + 8f), y + index / 3 * 56f, width, 48f),
                text, active ? TapaiPalette.TealLight : TapaiPalette.Track, TapaiPalette.Ink, 16f, 11);
    }
}
