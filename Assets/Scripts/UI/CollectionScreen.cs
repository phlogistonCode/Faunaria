// Фаунария — экран коллекции (UI, референсный стиль). Книга Чаммиков: виды, редкость, уровни, лор.
using Faunaria.Core;
using Faunaria.Data;
using UnityEngine;

namespace Faunaria.UI
{
    public class CollectionScreen : ScreenBase
    {
        public override string Title => "Книга";
        public override int IconKind => 2;

        protected override UITheme Theme => UITheme.Book;
        protected override string Subtitle => "Книга Чаммиков";
        protected override string Hint => "Дубликаты видов повышают уровень вида";

        protected override void DrawContent(GameController gc)
        {
            var discovered = gc.Progress.DiscoveredChammikIds;
            var t = Theme;
            int total = ChammikCatalog.All.Count;
            float progress = total > 0 ? discovered.Count / (float)total : 0f;

            Card(t, () =>
            {
                var head = GUILayoutUtility.GetRect(0f, 84f, GUILayout.ExpandWidth(true), GUILayout.Height(84f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    UIGfx.Label(new Rect(head.x, head.y, head.width, 20f), Spaced("Открыто"), UIStyles.Section, t.Neon);
                    UIGfx.Label(new Rect(head.x, head.y + 22f, head.width, 38f), discovered.Count + " <size=18><color=#4C5D78>/ " + total + "</color></size>", UIStyles.DisplayNumber, t.Text);
                    UIGfx.Glyph(new Rect(head.xMax - 40f, head.y + 22f, 32f, 32f), new Color(t.Neon.r, t.Neon.g, t.Neon.b, 0.55f), 2);
                }

                GUILayout.Space(Tokens.Space1);
                var bar = GUILayoutUtility.GetRect(0f, 10f, GUILayout.ExpandWidth(true), GUILayout.Height(10f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                    UIStyles.DrawProgressBar(bar, progress, t.Neon);
            });

            GUILayout.Space(Tokens.Space4);
            foreach (var species in ChammikCatalog.All)
            {
                DrawSpecies(gc, species, discovered.Contains(species.Id));
                GUILayout.Space(Tokens.Space3);
            }

            GUILayout.Space(Tokens.Space1);
            HintPill(t, "15 комбинаций × 5 тиров = 75 видов · дубликат = опыт виду");
        }

        void DrawSpecies(GameController gc, ChammikSpecies species, bool found)
        {
            var t = Theme;
            Color rarity = UIStyles.GetRarityColor(species.Rarity);
            Color element = UIStyles.ResourceColor(species.Resource);
            Color elementInk = UIStyles.ResourceInk(species.Resource);

            Card(t, () =>
            {
                GUILayout.BeginHorizontal();

                float avatarSize = 64f;
                var avatar = GUILayoutUtility.GetRect(avatarSize, avatarSize, GUILayout.Width(avatarSize), GUILayout.Height(avatarSize));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    if (found)
                    {
                        UIGfx.Panel(new Rect(avatar.x - 4f, avatar.y - 4f, avatar.width + 8f, avatar.height + 8f),
                            new Color(element.r, element.g, element.b, 0.16f), (avatar.width + 8f) * 0.5f, null, 1f);
                        UIGfx.Panel(avatar, new Color(element.r, element.g, element.b, 0.34f), avatar.width * 0.36f,
                            new Color(element.r, element.g, element.b, 0.70f), 1.5f);
                        UIGfx.Glyph(new Rect(avatar.center.x - 13f, avatar.center.y - 13f, 26f, 26f), elementInk, 1);
                    }
                    else
                    {
                        UIGfx.Panel(avatar, t.Sunken, avatar.width * 0.36f, t.Stroke, 1f);
                        UIGfx.Label(avatar, "?", UIStyles.Title, t.TextMute, TextAnchor.MiddleCenter);
                    }
                }

                GUILayout.Space(Tokens.Space3);
                GUILayout.BeginVertical();

                var nameRow = GUILayoutUtility.GetRect(0f, 30f, GUILayout.ExpandWidth(true), GUILayout.Height(30f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    UIGfx.Label(new Rect(nameRow.x, nameRow.y, nameRow.width - 118f, nameRow.height),
                        found ? species.Name : "Неизвестный вид", UIStyles.MiniBold, found ? t.Text : t.TextDim, TextAnchor.MiddleLeft);
                    UIStyles.ChipLabel(new Rect(nameRow.xMax - 116f, nameRow.y + 3f, 116f, 24f),
                        (RarityName(species.Rarity) + " · тир " + species.Threshold).ToUpperInvariant(), found ? rarity : t.TextMute, Tokens.FontMicro);
                }

                GUILayout.Space(Tokens.Space1);
                if (found)
                {
                    var sp = gc.Progress.SpeciesOf(species.Id);
                    GUILayout.Label("<b>Уровень " + sp.Level + "</b>   <color=#4C5D78>" + sp.Exp + " / " + sp.Level + " опыта</color>", UIStyles.Caption);
                    GUILayout.Space(2f);
                    GUILayout.Label(species.Description, UIStyles.Caption);
                    GUILayout.Label("<i>" + species.Mystery + "</i>", UIStyles.Caption);
                }
                else
                {
                    GUILayout.Label("Подсказка: " + HintFor(species), UIStyles.Caption);
                }

                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }, tint: found ? Color.Lerp(t.Card, rarity, 0.05f) : t.Card);
        }

        static string HintFor(ChammikSpecies s)
        {
            string res = s.Resource.IsHybrid
                ? "смешение " + ElementName(s.Resource.Hybrid.First) + " и " + ElementName(s.Resource.Hybrid.Second)
                : ElementName(s.Resource.Element);
            return "доведите цепочку " + res + " до тира " + s.Threshold
                 + " (Чаммик " + s.Threshold + " тира)";
        }

        static string ElementName(Element e)
        {
            switch (e)
            {
                case Element.Flame: return "Пламя";
                case Element.Spring: return "Вода";
                case Element.Wind: return "Ветер";
                case Element.Stone: return "Камень";
                case Element.Spark: return "Молния";
                default: return e.ToString();
            }
        }

        static string RarityName(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common: return "Обычный";
                case Rarity.Uncommon: return "Необычный";
                case Rarity.Rare: return "Редкий";
                case Rarity.Epic: return "Эпический";
                case Rarity.Legendary: return "Легендарный";
                default: return r.ToString();
            }
        }
    }
}
