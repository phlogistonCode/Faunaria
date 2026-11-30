// Фаунария — каталог Чаммиков (Data).
// В каждом из 75 сочетаний стихии и тира доступны два вида.
using System;
using System.Collections.Generic;
using Faunaria.Core;

namespace Faunaria.Data
{
    /// <summary>Вид Чаммика.</summary>
    public class ChammikSpecies
    {
        public string Id;
        public string Name;
        public DropKey Resource;
        public int Threshold;
        public Rarity Rarity;
        public string Description;
        public string Mystery;
    }

    /// <summary>Каталог видов Чаммиков.</summary>
    public static class ChammikCatalog
    {
        static readonly Dictionary<Element, string[]> PureNames = new Dictionary<Element, string[]>
        {
            { Element.Flame,  new[] { "Искринка", "Лавовый дракончик", "Магмовый дракон", "Феникс возрождения", "Пепельный архонт" } },
            { Element.Spring, new[] { "Росинка-непоседа", "Речной хорёк", "Водяной дракон", "Хранительница глубин", "Матерь океанов" } },
            { Element.Wind,   new[] { "Ветрокрыл", "Облачный бараш", "Смерч-птенец", "Повелитель бурь", "Дыхание небес" } },
            { Element.Stone,  new[] { "Камнешлёп", "Кристальный крот", "Гранитный голем", "Сердце горы", "Страж недр" } },
            { Element.Spark,  new[] { "Искряшка", "Грозовой светляч", "Шторм-жук", "Молниеносный дракон", "Громовержец" } },
        };

        static readonly Dictionary<Element, string[]> PureLore = new Dictionary<Element, string[]>
        {
            { Element.Flame, new[] {
                "Рождён из искры, упавшей в вулканическое гнездо.",
                "Кормится жаром земли; оставляет угольки на снегу.",
                "Спит в расплавленной породе, просыпается от грома.",
                "Перерождается в пламени каждые сто лет.",
                "В его пепле прорастают новые миры." } },
            { Element.Spring, new[] {
                "Любит капли росы больше, чем реки.",
                "Течёт против течения, если услышит песню.",
                "Дышит под водой и над водой одновременно.",
                "Хранит в себе все ключи мира.",
                "Её тише, но глубже любого моря." } },
            { Element.Wind, new[] {
                "Не имеет веса, но оставляет следы.",
                "Строит гнёзда из облаков и паутины.",
                "Рождается в глазу бури.",
                "Поднимает в небо целые леса.",
                "Он и есть то небо, по которому летит." } },
            { Element.Stone, new[] {
                "Медлителен, но верен слову.",
                "Грызёт кристаллы, чтобы вырасти.",
                "Камень его тела старше гор.",
                "В его сердце горит вечный огонь.",
                "Он держит на себе всю тяжесть времени." } },
            { Element.Spark, new[] {
                "Мелькает быстрее мысли.",
                "Заряжается от грозы.",
                "Жужжит, когда счастлив.",
                "Его молния — не оружие, а приветствие.",
                "Один его удар освещает сразу все миры." } },
        };

        static readonly Dictionary<Element, string[]> PureMystery = new Dictionary<Element, string[]>
        {
            { Element.Flame, new[] {
                "Говорят, его пепел может зажечь любую свечу.",
                "Он не горит — он есть пламя.",
                "Его сердце бьётся в ритме вулкана.",
                "Только один раз в жизни он стынет.",
                "Никто не видел, чтобы он остывал." } },
            { Element.Spring, new[] {
                "В его глазах отражается дно океана.",
                "Он умеет слышать, как растёт трава.",
                "Капля его слёз становится родником.",
                "Он помнит каждый дождь.",
                "Она помнит имя каждой капли." } },
            { Element.Wind, new[] {
                "Его невозможно удержать в клетке.",
                "Он поёт голосом тысячи птиц.",
                "Ветер носит его имя.",
                "Он не умирает — просто становится тише.",
                "Его нельзя догнать, но можно позвать." } },
            { Element.Stone, new[] {
                "Под его кожей — карта всех гор.",
                "Он растёт на один миллиметр в год.",
                "Его тень тяжелее его самого.",
                "Он помнит, как выглядела земля.",
                "Он старше самого слова «вечность»." } },
            { Element.Spark, new[] {
                "Его можно увидеть только в грозу.",
                "Он разговаривает на языке молний.",
                "Его прикосновение оставляет свет.",
                "Он живёт в промежутке между секундами.",
                "Счёт его ударов — это счёт времени." } },
        };

        static readonly Dictionary<string, ChammikSpecies> _byId;
        static readonly Dictionary<string, List<ChammikSpecies>> Pools;
        public static readonly List<ChammikSpecies> All;

        static ChammikCatalog()
        {
            All = new List<ChammikSpecies>();
            int[] tiers = MergeRules.CreatureThresholds;

            foreach (Element e in System.Enum.GetValues(typeof(Element)))
            {
                for (int i = 0; i < tiers.Length; i++)
                {
                    All.Add(new ChammikSpecies
                    {
                        Id = SpeciesId(DropKey.Pure(e), tiers[i]),
                        Name = PureNames[e][i],
                        Resource = DropKey.Pure(e),
                        Threshold = tiers[i],
                        Rarity = MergeRules.RarityForTier(tiers[i]),
                        Description = PureLore[e][i],
                        Mystery = PureMystery[e][i],
                    });
                }
            }

            // Гибриды: 10 пар x 5 тиров (рабочие имена-заглушки, доработать в Фазе 4).
            foreach (var pair in AllHybridPairs())
            {
                for (int i = 0; i < tiers.Length; i++)
                {
                    string a = pair.Item1.ToString();
                    string b = pair.Item2.ToString();
                    All.Add(new ChammikSpecies
                    {
                        Id = SpeciesId(DropKey.Of(pair.Item1, pair.Item2), tiers[i]),
                        Name = "Гибрид " + a + "-" + b + " " + (i + 1),
                        Resource = DropKey.Of(pair.Item1, pair.Item2),
                        Threshold = tiers[i],
                        Rarity = MergeRules.RarityForTier(tiers[i]),
                        Description = "Гибрид стихий " + a + " и " + b + ".",
                        Mystery = "Загадка гибрида пока не раскрыта.",
                    });
                }
            }

            string[][] pureVariants =
            {
                new[] { "Уголёк", "Лавовый виверн", "Вулканический змей", "Огненная саламандра", "Солнечный феникс" },
                new[] { "Капелька", "Пенный тюлень", "Приливный змей", "Хранитель рифов", "Владыка течений" },
                new[] { "Пёрышко", "Туманный лис", "Вихревой ястреб", "Страж облаков", "Небесный кит" },
                new[] { "Галька", "Мшистый крот", "Обсидиановый бык", "Страж утёсов", "Горный великан" },
                new[] { "Зарядик", "Искристый мотылёк", "Грозовой скат", "Вестник грозы", "Хозяин молний" },
            };
            Pools = new Dictionary<string, List<ChammikSpecies>>();
            foreach (var original in All.ToArray())
            {
                var variant = new ChammikSpecies
                {
                    Id = original.Id + "_variant",
                    Name = original.Resource.IsHybrid ? original.Name + " · Сияние" :
                        pureVariants[(int)original.Resource.Element][Array.IndexOf(tiers, original.Threshold)],
                    Resource = original.Resource,
                    Threshold = original.Threshold,
                    Rarity = original.Rarity,
                    Description = "Родственный вид из яйца той же стихии и тира.",
                };
                Pools.Add(original.Id, new List<ChammikSpecies> { original, variant });
                All.Add(variant);
            }

            _byId = new Dictionary<string, ChammikSpecies>();
            foreach (var s in All) _byId[s.Id] = s;
        }

        public static ChammikSpecies Roll(DropKey resource, int tier, List<string> discovered, Random random)
        {
            if (!Pools.TryGetValue(SpeciesId(resource, tier), out var pool)) return null;
            if (discovered.Count == 0 && tier == 3 && resource.Equals(DropKey.Pure(Element.Flame)))
                return pool[0];

            var rolled = pool[random.Next(pool.Count)];
            if (!discovered.Contains(rolled.Id)) return rolled;
            return pool.Find(species => !discovered.Contains(species.Id)) ?? rolled;
        }

        static IEnumerable<System.Tuple<Element, Element>> AllHybridPairs()
        {
            var all = new List<Element> { Element.Flame, Element.Spring, Element.Wind, Element.Stone, Element.Spark };
            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                    yield return System.Tuple.Create(all[i], all[j]);
        }

        public static string SpeciesId(DropKey resource, int tier)
        {
            return (resource.IsHybrid ? "hybrid_" + resource.Hybrid.First + "_" + resource.Hybrid.Second
                                      : "pure_" + resource.Element) + "_" + tier;
        }

        public static ChammikSpecies ById(string id) => !string.IsNullOrEmpty(id) && _byId.TryGetValue(id, out var s) ? s : null;
        public static ChammikSpecies Find(DropKey resource, int tier) => ById(SpeciesId(resource, tier));
    }
}
