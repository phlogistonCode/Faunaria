// Фаунария — каталог Чаммиков (Data).
// 5 чистых стихий x 4 порога + 10 гибридных пар x 4 порога. См. бриф раздел 8.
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
            { Element.Flame,  new[] { "Пламенный феникс", "Лавовый дракончик", "Магмовый дракон", "Феникс возрождения" } },
            { Element.Spring, new[] { "Росинка-непоседа", "Речной хорёк", "Водяной дракон", "Хранительница глубин" } },
            { Element.Wind,   new[] { "Ветрокрыл", "Облачный бараш", "Смерч-птенец", "Повелитель бурь" } },
            { Element.Stone,  new[] { "Камнешлёп", "Кристальный крот", "Гранитный голем", "Сердце горы" } },
            { Element.Spark,  new[] { "Искряшка", "Грозовой светляч", "Шторм-жук", "Молниеносный дракон" } },
        };

        static readonly Dictionary<Element, string[]> PureLore = new Dictionary<Element, string[]>
        {
            { Element.Flame, new[] {
                "Рождён из искры, упавшей в вулканическое гнездо.",
                "Кормится жаром земли; оставляет угольки на снегу.",
                "Спит в расплавленной породе, просыпается от грома.",
                "Перерождается в пламени каждые сто лет." } },
            { Element.Spring, new[] {
                "Любит капли росы больше, чем реки.",
                "Течёт против течения, если услышит песню.",
                "Дышит под водой и над водой одновременно.",
                "Хранит в себе все ключи мира." } },
            { Element.Wind, new[] {
                "Не имеет веса, но оставляет следы.",
                "Строит гнёзда из облаков и паутины.",
                "Рождается в глазу бури.",
                "Поднимает в небо целые леса." } },
            { Element.Stone, new[] {
                "Медлителен, но верен слову.",
                "Грызёт кристаллы, чтобы вырасти.",
                "Камень его тела старше гор.",
                "В его сердце горит вечный огонь." } },
            { Element.Spark, new[] {
                "Мелькает быстрее мысли.",
                "Заряжается от грозы.",
                "Жужжит, когда счастлив.",
                "Его молния — не оружие, а приветствие." } },
        };

        static readonly Dictionary<Element, string[]> PureMystery = new Dictionary<Element, string[]>
        {
            { Element.Flame, new[] {
                "Говорят, его пепел может зажечь любую свечу.",
                "Он не горит — он есть пламя.",
                "Его сердце бьётся в ритме вулкана.",
                "Только один раз в жизни он стынет." } },
            { Element.Spring, new[] {
                "В его глазах отражается дно океана.",
                "Он умеет слышать, как растёт трава.",
                "Капля его слёз становится родником.",
                "Он помнит каждый дождь." } },
            { Element.Wind, new[] {
                "Его невозможно удержать в клетке.",
                "Он поёт голосом тысячи птиц.",
                "Ветер носит его имя.",
                "Он не умирает — просто становится тише." } },
            { Element.Stone, new[] {
                "Под его кожей — карта всех гор.",
                "Он растёт на один миллиметр в год.",
                "Его тень тяжелее его самого.",
                "Он помнит, как выглядела земля." } },
            { Element.Spark, new[] {
                "Его можно увидеть только в грозу.",
                "Он разговаривает на языке молний.",
                "Его прикосновение оставляет свет.",
                "Он живёт в промежутке между секундами." } },
        };

        static readonly Dictionary<string, ChammikSpecies> _byId;
        public static readonly List<ChammikSpecies> All;

        static ChammikCatalog()
        {
            All = new List<ChammikSpecies>();
            int[] thresholds = MergeRules.CreatureThresholds;

            foreach (Element e in System.Enum.GetValues(typeof(Element)))
            {
                for (int i = 0; i < thresholds.Length; i++)
                {
                    All.Add(new ChammikSpecies
                    {
                        Id = SpeciesId(DropKey.Pure(e), thresholds[i]),
                        Name = PureNames[e][i],
                        Resource = DropKey.Pure(e),
                        Threshold = thresholds[i],
                        Rarity = MergeRules.RarityForMerge(thresholds[i]),
                        Description = PureLore[e][i],
                        Mystery = PureMystery[e][i],
                    });
                }
            }

            // Гибриды: 10 пар x 4 порога (рабочие имена, доработать в Фазе 4).
            foreach (var pair in AllHybridPairs())
            {
                for (int i = 0; i < thresholds.Length; i++)
                {
                    string a = pair.Item1.ToString();
                    string b = pair.Item2.ToString();
                    All.Add(new ChammikSpecies
                    {
                        Id = SpeciesId(DropKey.Of(pair.Item1, pair.Item2), thresholds[i]),
                        Name = "Гибрид " + a + "-" + b + " " + (i + 1),
                        Resource = DropKey.Of(pair.Item1, pair.Item2),
                        Threshold = thresholds[i],
                        Rarity = MergeRules.RarityForMerge(thresholds[i]),
                        Description = "Гибрид стихий " + a + " и " + b + ".",
                        Mystery = "Загадка гибрида пока не раскрыта.",
                    });
                }
            }

            _byId = new Dictionary<string, ChammikSpecies>();
            foreach (var s in All) _byId[s.Id] = s;
        }

        static IEnumerable<System.Tuple<Element, Element>> AllHybridPairs()
        {
            var all = new List<Element> { Element.Flame, Element.Spring, Element.Wind, Element.Stone, Element.Spark };
            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                    yield return System.Tuple.Create(all[i], all[j]);
        }

        public static string SpeciesId(DropKey resource, int threshold)
        {
            return (resource.IsHybrid ? "hybrid_" + resource.Hybrid.First + "_" + resource.Hybrid.Second
                                      : "pure_" + resource.Element) + "_" + threshold;
        }

        public static ChammikSpecies ById(string id) => _byId.TryGetValue(id, out var s) ? s : null;
        public static ChammikSpecies Find(DropKey resource, int threshold) => ById(SpeciesId(resource, threshold));
    }
}
