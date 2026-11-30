namespace Faunaria.Core
{
    public enum BespokeFinale { Optics, Brake, Sluice, Pilot, Balance, Signal, Grip, Bolt, Water, Melody }

    public sealed class BespokeAssembly
    {
        public readonly string Key, Task, Reward;
        public readonly BespokeFinale Finale;
        public readonly string[] Parts;

        BespokeAssembly(string key, BespokeFinale finale, string task, string reward, params string[] parts)
        {
            Key = key;
            Finale = finale;
            Task = task;
            Reward = reward;
            Parts = parts;
        }

        public static string NodeName(int part) => part == 0 ? "Base" : "Part" + (char)('A' + part - 1);
        public static string SocketName(int part) => "Assembly socket " + (char)('A' + part - 1);

        public static readonly BespokeAssembly[] Designs =
        {
            new("lanterns-01", BespokeFinale.Optics, "Сдвинь линзу, чтобы лучи сложились в звезду", "Звезда зажглась",
                "Крыша с ручкой", "Линза в рамке"),
            new("lanterns-03", BespokeFinale.Brake, "Отпусти ручник и мягко затормози у буфера", "Фонарь доставлен",
                "Колёсная рама", "Грузовой ящик", "Рычаг тормоза"),
            new("riverpost-01", BespokeFinale.Sluice, "Приоткрой клапан. Сравняй поплавки и подними створку", "Лодка прошла через шлюз",
                "Водяной лоток", "Створка", "Поплавки", "Уравнительный клапан"),
            new("riverpost-02", BespokeFinale.Pilot, "Возьми румпель и проведи лодку между буйками", "Письмо у причала",
                "Рубка", "Грузовой отсек", "Ходовой винт", "Румпель"),
            new("riverpost-03", BespokeFinale.Balance, "Проверь вращение. Поставь противовес напротив тяжёлого крыла", "Крылья идут ровно",
                "Купол", "Первая пара лопастей", "Вторая пара лопастей", "Ось", "Противовес"),
            new("riverpost-04", BespokeFinale.Signal, "Передай сигнал: короткий, длинный, короткий", "Корабль ответил",
                "Линза", "Крыша", "Сигнальный ключ"),
            new("riverpost-05", BespokeFinale.Grip, "Зажми письмо клешнёй, поднеси к сумке и отпусти", "Краб уносит письмо",
                "Левая клешня", "Почтовая сумка", "Крышка сумки", "Нижняя челюсть", "Верхняя клешня"),
            new("garden-02", BespokeFinale.Bolt, "Освободи прорезь засова обоими штифтами и отведи засов", "В кладовой зажёгся свет",
                "Грибная крыша", "Дверца", "Засов"),
            new("garden-03", BespokeFinale.Water, "Подними листья поливом. Наклони лейку над сухим горшком", "Рассада подняла листья",
                "Голова", "Корпус лейки", "Ручка", "Носик"),
            new("garden-04", BespokeFinale.Melody, "Расставь штифты по схеме и прокрути барабан", "Тюльпан раскрылся под мелодию",
                "Крышка-лепестки", "Чаша шкатулки", "Гребёнка", "Ось", "Мехи", "Барабан")
        };

        public static BespokeAssembly For(string key)
        {
            foreach (var design in Designs)
                if (design.Key == key) return design;
            return null;
        }
    }
}
