using Faunaria.Core;
using Faunaria.Data;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed class UpgradeScreen : ScreenBase
    {
        public override string Title => "Развитие";
        public override GlyphId IconKind => GlyphId.Upgrade;

        int _section;
        Vector2 _scroll;
        static readonly string[] Sections = { "Забег", "Улучшения", "Стихии" };

        protected override void DrawTapai(GameController gc)
        {
            var body = TapaiBlocks.Header(gc, Title, IconKind, TapaiPalette.Teal);
            float tabWidth = (body.width - 16f) / Sections.Length;
            for (int i = 0; i < Sections.Length; i++)
            {
                var tab = new Rect(body.x + i * (tabWidth + 8f), body.y, tabWidth, 48f);
                if (Tapai.Button(tab, Sections[i], _section == i ? TapaiPalette.TealLight : TapaiPalette.Track,
                        TapaiPalette.Ink, 24f, 12) && _section != i)
                {
                    _section = i;
                    _scroll = Vector2.zero;
                }
            }
            float top = body.y + 56f;
            var view = new Rect(body.x, top, body.width, TapaiBlocks.NavTop - top - 8f);
            string points = "Мета-очки: " + gc.Progress.Meta.ResetPoints;
            Tapai.Label(new Rect(view.x + 8f, view.y, view.width - 16f, 36f), points, TapaiFont.H2);
            view.yMin += 44f;
            float width = view.width - 18f;
            float y = 0f;
            int count = 0;
            foreach (var perk in MetaTree.Nodes)
                if (Visible(perk)) count++;
            float height = _section == 0 ? 350f : 100f * count;
            _scroll = GUI.BeginScrollView(view, _scroll, new Rect(0f, 0f, width, height));
            if (_section == 0) DrawRun(gc, width);
            else
            {
                foreach (var perk in MetaTree.Nodes)
                {
                    if (!Visible(perk)) continue;
                    DrawUpgrade(gc, new Rect(0f, y, width, 92f), perk);
                    y += 100f;
                }
            }
            GUI.EndScrollView();
            TapaiBlocks.Nav(3, GameUI.GoTo);
        }

        bool Visible(MetaNodeDef perk) => _section == 2 ? perk.Line == "elements" : _section == 1 && perk.Line != "elements";

        static void DrawRun(GameController gc, float width)
        {
            Tapai.Card(new Rect(0f, 0f, width, 152f), TapaiPalette.CardWhite, 16f);
            Tapai.Label(new Rect(16f, 8f, width - 32f, 28f), "Перерождение", TapaiFont.H2);
            int points = gc.ComputeResetPoints();
            string hint = points > 0
                ? "Мета-очки за этот забег: +" + points + "."
                : "Выведи Чаммика 5-го тира в этом забеге.";
            Tapai.Label(new Rect(16f, 42f, width - 32f, 38f), hint, TapaiFont.Body);
            if (Tapai.Button(new Rect(16f, 88f, width - 32f, 48f), "Начать новый забег…",
                    TapaiPalette.Teal, TapaiPalette.CtaInk, 24f, enabled: points > 0))
                GameUI.OpenRebirth();

            if (Tapai.Soft(new Rect(0f, 164f, width, 48f), "Задания", 24f))
                GameUI.OpenQuests();

            var companion = ChammikCatalog.ById(gc.Progress.CompanionId);
            if (companion == null) return;
            Tapai.Card(new Rect(0f, 224f, width, 116f), TapaiPalette.CardWhite, 16f);
            Tapai.Label(new Rect(16f, 232f, width - 32f, 26f), "Спутник: " + companion.Name, TapaiFont.Body);
            Tapai.Label(new Rect(16f, 258f, width - 32f, 26f),
                gc.Progress.SpeciesOf(companion.Id).BonusText, TapaiFont.BodyDim);
            if (Tapai.Soft(new Rect(16f, 284f, width - 32f, 48f), "Выбрать в Книге", 24f, 12))
                GameUI.GoTo(2);
        }

        static void DrawUpgrade(GameController gc, Rect rect, MetaNodeDef perk)
        {
            int rank = gc.Progress.Meta.Level(perk.Key);
            int cost = perk.CostPerLevel * (rank + 1);
            bool maxed = rank >= perk.MaxLevel;
            bool affordable = !maxed && gc.Progress.Meta.ResetPoints >= cost;
            Tapai.Card(rect, TapaiPalette.CardWhite, 16f);
            float textWidth = rect.width - 118f;
            Tapai.Label(new Rect(rect.x + 12f, rect.y + 8f, textWidth, 32f), perk.Title,
                TapaiFont.Get(15, TapaiPalette.Ink, TextAnchor.MiddleLeft, true));
            string detail = perk.Description;
            if (perk.MaxLevel > 1) detail += " · " + rank + "/" + perk.MaxLevel;
            Tapai.Label(new Rect(rect.x + 12f, rect.y + 42f, textWidth, 42f), detail, TapaiFont.Small);
            var button = new Rect(rect.xMax - 96f, rect.center.y - 24f, 84f, 48f);
            string label = maxed ? "Открыто" : "За " + cost;
            if (Tapai.Button(button, label, TapaiPalette.Teal, TapaiPalette.CtaInk, 24f, 12, affordable))
            {
                if (gc.BuyMetaNode(perk.Key)) UIFx.ShowToast(perk.Title, GlyphId.Check, TapaiPalette.Teal);
            }
        }
    }
}
