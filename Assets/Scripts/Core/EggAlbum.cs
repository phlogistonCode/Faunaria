using System;
using System.Collections.Generic;

namespace Faunaria.Core
{
    public sealed class AlbumToy
    {
        public readonly int Series, Slot, ArtSlot;
        public readonly string Name, Art, ModelKey;
        public readonly bool Rare, HasUltra;
        public readonly bool IsTutorialToy;

        public AlbumToy(int series, int slot, string seriesArt, string name, string art, int artSlot,
            bool rare, bool hasUltra, bool isTutorialToy = false)
        {
            Series = series;
            Slot = slot;
            Name = name;
            Art = art;
            ModelKey = $"{seriesArt}-{slot + 1:D2}";
            ArtSlot = artSlot;
            Rare = rare;
            HasUltra = hasUltra;
            IsTutorialToy = isTutorialToy;
        }
    }

    public sealed class AlbumSeries
    {
        public readonly string Name, Art, Milestone;
        public readonly int EggType;
        public readonly int[] Toys;

        public AlbumSeries(string name, string art, int eggType, string milestone, int count = EggAlbum.SeriesSize)
        {
            Name = name;
            Art = art;
            EggType = eggType;
            Milestone = milestone;
            Toys = new int[count];
        }
    }

    public static class EggAlbum
    {
        public const int SeriesSize = 10;
        public const int ArchivedDeepIndex = 10;
        public static readonly AlbumSeries[] Series =
        {
            new AlbumSeries("Мини-космос", "mini", 1, "Чашка на два яйца и ручное слияние"),
            new AlbumSeries("Дальний космос", "deep", 2, "Архивная коллекция"),
            new AlbumSeries("Тайный сад", "garden", 3, "Каждое третье слияние возвращает одно яйцо пары"),
            new AlbumSeries("Коралловый риф", "reef", 4, "Ключ капсулы быстро открывает обычные повторы"),
            new AlbumSeries("Высокие горы", "summit", 5, "Можно выбирать яйцо из запаса. Появились крупные заказы."),
            new AlbumSeries("Часовой город", "clock", 6, "Автомат выдаёт два яйца за один оплаченный оборот"),
            new AlbumSeries("Гавань облаков", "cloud", 7, "После одного повтора выпадает новая игрушка"),
            new AlbumSeries("Долина динозавров", "dino", 8, "Каждое второе слияние возвращает одно яйцо пары"),
            new AlbumSeries("Полярное сияние", "aurora", 9, "Сдача старшего яйца возвращает яйцо на ступень ниже"),
            new AlbumSeries("Звёздный карнавал", "festival", 10, "Автомат работает без монет")
        };

        public static readonly AlbumToy[] Toys;
        public static readonly AlbumSeries ArchivedDeep;
        public static readonly AlbumSeries[] TutorialSeries =
        {
            new AlbumSeries("Мастерская огоньков", "lanterns", 1, "Открылись слияние и новые подработки", 3),
            new AlbumSeries("Почта у реки", "riverpost", 2, "Открылась новая оснастка", 5)
        };
        public static AlbumSeries GetSeries(int series) => series == ArchivedDeepIndex ? ArchivedDeep : Series[series];
        public static AlbumSeries ForToy(AlbumToy toy) => toy.IsTutorialToy ? TutorialSeries[toy.Series] : GetSeries(toy.Series);

        static EggAlbum()
        {
            var toys = new List<AlbumToy>();
            var oldDeep = Series[1];
            void Add(int series, string name, string art, int artSlot, bool rare = false, bool ultra = false)
            {
                var entry = Series[series];
                var row = entry.Toys;
                int slot = Array.IndexOf(row, -1);
                row[slot] = toys.Count;
                int index = ReferenceEquals(entry, oldDeep) ? ArchivedDeepIndex : series;
                toys.Add(new AlbumToy(index, slot, entry.Art, name, art, artSlot, rare, ultra));
            }

            foreach (var series in Series)
                for (int i = 0; i < series.Toys.Length; i++) series.Toys[i] = -1;

            // The first five IDs are used by prior save files, repeat counters and pending rewards.
            Add(0, "Робот Лучик", "robot", -1, ultra: true);
            Add(0, "Ракета Стрела", "rocket", -1, rare: true);
            Add(0, "Спутник Пик", "satellite", -1, ultra: true);
            Add(1, "Луноход Пончик", "rover", -1, rare: true);
            Add(1, "Тарелка Комета", "saucer", -1, ultra: true);

            var themes = new[]
            {
                new[] { "Пёс Орбик", "Глобус Звёздочка", "Лунный трамвай", "Шлем Пилот", "Антенна Маяк",
                    "Станция Рассвет", "Зонд Вихрь" },
                new[] { "Тягач Фотон", "Шахтёр Клёпка", "Двигатель Факел", "Лампа Аргон", "Тележка Осколок",
                    "Компас Вектор", "Ворота Горизонт", "Ретранслятор Эхо" },
                new[] { "Садовая божья коровка", "Домик Подберёзовик", "Лейка Капля", "Тюльпан Шкатулка", "Улитка Мята",
                    "Теплица Луч", "Ёжик Топи", "Розовая беседка", "Дирижабль Пчёлка", "Часы Орхидея" },
                new[] { "Колокол Нырок", "Черепаха Риф", "Краб Клешня", "Конёк Латунь", "Телескоп Ракушка",
                    "Подлодка Пузырь", "Лампа Медуза", "Осьминог Оркестр", "Скат Волна", "Коралловый дворец" },
                new[] { "Кабинка Фуникулёр", "Шале Искорка", "Козлик Пик", "Снегоход Метель", "Змей Ветер",
                    "Барометр Ясно", "Локомотив Перевал", "Альпинист Пинг", "Телескоп Вершина", "Вертолёт Сокол" },
                new[] { "Кофейная тележка", "Башенные часы", "Курьер Шестерёнка", "Домик Кукушка", "Автобус Бирюза",
                    "Птица Трель", "Велосипед Педаль", "Механик Пружина", "Карусель Вальс", "Башня Завод" },
                new[] { "Самолёт Почта", "Причал Облачко", "Солнечный змей", "Шар Корзинка", "Чайка Бриз",
                    "Маяк Гроза", "Шар Радуга", "Дирижабль Жемчуг", "Планер Стриж", "Паром Зефир" },
                new[] { "Трицератопс Тоша", "Древняя окаменелость", "Стегозавр Гребешок", "Джип След", "Янтарный комар",
                    "Длинношеий Листик", "Птерозавр Крыло", "Вулкан Искра", "Раптор Прыг", "Обсерватория Палео" },
                new[] { "Лиса Иней", "Станция Иглу", "Снегоуборщик Вьюга", "Проектор Аврора", "Ледовый бур",
                    "Пингвин Полюс", "Ледокол Снежок", "Маяк Кристалл", "Морж Бублик", "Спутник Магнит" },
                new[] { "Касса Билет", "Фонарь Звезда", "Акробат Сальто", "Колесо Ночь", "Лунная кондитерская",
                    "Карета Парад", "Карусель Сумерки", "Орган Созвездие", "Барабан Комета", "Платформа Финал" }
            };
            for (int series = 0; series < Series.Length; series++)
            for (int artSlot = 0; artSlot < themes[series].Length; artSlot++)
            {
                bool last = artSlot == themes[series].Length - 1;
                bool rare = last || (series >= 2 && artSlot == 6);
                Add(series, themes[series][artSlot], Series[series].Art, artSlot, rare, series >= 2 && artSlot == 2);
            }

            ArchivedDeep = oldDeep;
            Series[1] = new AlbumSeries("Лисья пекарня", "bakery", 2, "Открываются заказы на старшие яйца");
            Array.Fill(Series[1].Toys, -1);
            Add(1, "Лис Пирожок", "bakery", 0, ultra: true);
            Add(1, "Кролик Ягодка", "bakery", 1);
            Add(1, "Барсук Замес", "bakery", 2, rare: true);
            Add(1, "Ёжик Корзинка", "bakery", 3);
            Add(1, "Мышка Мука", "bakery", 4);
            Add(1, "Сова Звонок", "bakery", 5);
            Add(1, "Белка Варенье", "bakery", 6, ultra: true);
            Add(1, "Голубка Булочка", "bakery", 7);
            Add(1, "Оленёнок Скалка", "bakery", 8);
            Add(1, "Енот Крендель", "bakery", 9, rare: true);
            string[][] tutorialNames =
            {
                new[] { "Фонарь Луч", "Жучок Катушка", "Тележка Искра" },
                new[] { "Шлюз Щелчок", "Лодка Письмо", "Мельница Ветерок", "Маяк Блик", "Краб Почтальон" }
            };
            for (int series = 0; series < TutorialSeries.Length; series++)
            {
                var starter = TutorialSeries[series];
                for (int slot = 0; slot < starter.Toys.Length; slot++)
                {
                    starter.Toys[slot] = toys.Count;
                    toys.Add(new AlbumToy(series, slot, starter.Art, tutorialNames[series][slot], starter.Art,
                        slot, series == 1 && slot == 4, false, isTutorialToy: true));
                }
            }
            Toys = toys.ToArray();
        }
    }
}
