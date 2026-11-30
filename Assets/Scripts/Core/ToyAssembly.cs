using System;

namespace Faunaria.Core
{
    public enum AssemblyMotion { Insert, Turn, Unfold, Press, Slide, Paint, Start, Decal, RouteWire, WindKey, Operate, Calibrate, Bespoke }

    public readonly struct AssemblyStep
    {
        public readonly int Part;
        public readonly AssemblyMotion Motion;

        public AssemblyStep(int part, AssemblyMotion motion)
        {
            Part = part;
            Motion = motion;
        }
    }

    public sealed class ToyAssembly
    {
        public const int RecipeVersion = 4;
        public const string WireBugModel = "lanterns-02";
        public static bool IsWireBug(int toy) => EggAlbum.Toys[toy].ModelKey == WireBugModel;
        const int FitsFirst = 1, FitsSecond = 2;
        static readonly AssemblyStep[] Socket = { Fit(FitsSecond), Fit(FitsFirst), Press(FitsFirst) };
        static readonly AssemblyStep[] Axle = { Fit(FitsSecond), Turn(FitsSecond), Fit(FitsFirst) };
        static readonly AssemblyStep[] Hinge = { Open(FitsFirst), Fit(FitsFirst), Fit(FitsSecond) };
        static readonly AssemblyStep[] Lock = { Fit(FitsFirst), Fit(FitsSecond), Press(FitsSecond) };
        static readonly AssemblyStep[] FoldLock = { Open(FitsSecond), Fit(FitsSecond), Fit(FitsFirst), Turn(FitsFirst) };
        static readonly AssemblyStep[] TwistLock = { Fit(FitsFirst), Turn(FitsFirst), Fit(FitsSecond), Press(FitsSecond) };
        static readonly AssemblyStep[] FoldTwist = { Open(FitsFirst), Fit(FitsFirst), Fit(FitsSecond), Turn(FitsSecond) };
        static readonly AssemblyStep[][] Motions = { Socket, Axle, Hinge, Lock, FoldLock, TwistLock, FoldTwist };

        // The plans use each toy's separate portrait pieces in the order its joints go together.
        static readonly string[] Plans =
        {
            "0513012045", "2130246135", "3012634250", "1250362165", "1302564315",
            "3204156235", "2103461256", "0563140654", "2314625046", "3025641365", "4106520634"
        };

        static readonly string[][] EarlyParts =
        {
            new[] { "Голова|Ботинки", "Обтекатель|Двигатель", "Левая панель|Правая панель", "Шлем|Лапки", "Купол|Подставка",
                "Токосъёмник|Колёсная тележка", "Верх шлема|Воротник", "Антенна|Основание", "Башня|Стыковочное кольцо", "Датчик|Двигатель" },
            new[] { "Колпак|Лопата", "Ушки|Чаша с ягодами", "Голова|Тесто", "Голова|Корзина", "Ушки|Мешок муки",
                "Колпак|Колокольчик", "Хвост|Пирог", "Голубка|Тележка", "Голова|Скалка", "Голова|Поднос" }
        };

        static readonly AssemblyStep[][] MiniPlans =
        {
            WorkbenchRecipe(2, AssemblyMotion.Press), WorkbenchRecipe(1, AssemblyMotion.Start),
            WorkbenchRecipe(2, AssemblyMotion.Slide), WorkbenchRecipe(1, AssemblyMotion.Decal),
            WorkbenchRecipe(2, AssemblyMotion.Paint), WorkbenchRecipe(2, AssemblyMotion.Start),
            WorkbenchRecipe(1, AssemblyMotion.Paint), WorkbenchRecipe(2, AssemblyMotion.Slide),
            WorkbenchRecipe(2, AssemblyMotion.Decal), WorkbenchRecipe(1, AssemblyMotion.Start)
        };

        static AssemblyStep[] WorkbenchRecipe(int first, AssemblyMotion finish)
        {
            int second = 3 - first;
            return new[] { Fit(first), Turn(first), Fit(second), Turn(second), new AssemblyStep(0, finish) };
        }

        public static int StepsFor(int toy, bool ultra)
        {
            if (BespokeAssembly.For(EggAlbum.Toys[toy].ModelKey) is { } design) return design.Parts.Length + 1;
            if (TryMechanism(toy, out _)) return ultra ? 4 : 3;
            int count = Recipe(toy).Length;
            return count + (ultra || EggGame.IsRare(toy) ? 1 : 0);
        }

        public static AssemblyStep StepFor(int toy, bool ultra, int step)
        {
            if (BespokeAssembly.For(EggAlbum.Toys[toy].ModelKey) is { } design)
                return step < design.Parts.Length ? Fit(step + 1) : new AssemblyStep(design.Parts.Length, AssemblyMotion.Bespoke);
            if (TryMechanism(toy, out var mechanism))
            {
                int first = FirstLegacyJoin(toy);
                return step switch
                {
                    0 => Fit(first),
                    1 => Fit(3 - first),
                    2 => new AssemblyStep(mechanism.Part, AssemblyMotion.Operate),
                    _ => new AssemblyStep(mechanism.Part, AssemblyMotion.Calibrate)
                };
            }
            var recipe = Recipe(toy);
            if (step < recipe.Length) return recipe[step];
            if (EggGame.SeriesOf(toy) == 0)
                return new AssemblyStep(0, ultra && recipe[recipe.Length - 1].Motion != AssemblyMotion.Start
                    ? AssemblyMotion.Start : AssemblyMotion.Press);
            return ultra ? Turn(0) : Press(0);
        }

        public static int RestoreLegacyMiniProgress(int toy, int oldProgress)
        {
            var oldSteps = LegacyRecipe(toy);
            int[] state = new int[3];
            for (int i = 0; i < oldProgress && i < oldSteps.Length; i++)
            {
                var step = oldSteps[i];
                if (step.Motion == AssemblyMotion.Insert) state[step.Part] = 1;
                else if (step.Motion == AssemblyMotion.Turn && state[step.Part] == 1) state[step.Part] = 2;
            }
            var updated = Recipe(toy);
            int restored = 0;
            while (restored < updated.Length)
            {
                var step = updated[restored];
                int required = step.Motion == AssemblyMotion.Insert ? 1 : step.Motion == AssemblyMotion.Turn ? 2 : 3;
                if (state[step.Part] < required) break;
                restored++;
            }
            return restored;
        }

        public static string PartName(int toy, int part)
        {
            if (part > 0 && BespokeAssembly.For(EggAlbum.Toys[toy].ModelKey) is { } design) return design.Parts[part - 1];
            if (TryMechanism(toy, out var mechanism)) return mechanism.PartName(part);
            if (part == 0) return "Основа";
            var item = EggAlbum.Toys[toy];
            if (item.IsTutorialToy) return TutorialParts[SpatialProfile(item) - 10][part - 1];
            if (item.Series >= EarlyParts.Length) return part == 1 ? "Верхняя деталь" : "Нижняя деталь";
            string pair = EarlyParts[item.Series][item.Slot];
            int split = pair.IndexOf('|');
            return part == 1 ? pair.Substring(0, split) : pair.Substring(split + 1);
        }

        static AssemblyStep[] Recipe(int toy)
        {
            var item = EggAlbum.Toys[toy];
            if (item.IsTutorialToy) return TutorialPlans[SpatialProfile(item) - 10];
            return item.Series == 0 ? MiniPlans[item.Slot] : LegacyRecipe(toy);
        }

        public static bool TryMechanism(int toy, out ToyMechanism mechanism) =>
            ToyMechanisms.TryGet(EggAlbum.Toys[toy].ModelKey, out mechanism);

        static int FirstLegacyJoin(int toy)
        {
            foreach (var step in Recipe(toy))
                if (step.Motion == AssemblyMotion.Insert) return step.Part;
            return 1;
        }

        public static int RestoreMechanismProgress(int toy, int oldProgress)
        {
            int fitted = 0;
            var recipe = Recipe(toy);
            for (int i = 0; i < oldProgress && i < recipe.Length; i++)
                if (recipe[i].Motion == AssemblyMotion.Insert) fitted++;
            return Math.Min(fitted, 2);
        }

        public static int RestoreBespokeProgress(BespokeAssembly design, int fitted)
        {
            fitted = Math.Min(2, fitted);
            // Keep the longest prefix whose parts existed and were seated in the previous recipe.
            return design.Key switch
            {
                "lanterns-03" or "riverpost-04" => fitted,
                "riverpost-03" => fitted == 2 ? 3 : fitted,
                "riverpost-02" or "garden-03" => fitted == 2 ? 1 : 0,
                "lanterns-01" or "garden-02" => fitted == 2 ? 2 : 0,
                _ => 0
            };
        }

        public static int SpatialProfile(AlbumToy toy) => toy.IsTutorialToy ? 10 + toy.Series * 3 + toy.Slot : toy.Slot;

        static readonly string[][] TutorialParts =
        {
            new[] { "Световая колба", "Крыша с ручкой" }, new[] { "Катушка провода", "Заводной ключ" },
            new[] { "Световой груз", "Колёсная ось" }, new[] { "Створка шлюза", "Подъёмное колесо" },
            new[] { "Рубка", "Руль" }, new[] { "Крылья мельницы", "Купол" },
            new[] { "Сигнальная линза", "Крыша маяка" }, new[] { "Клешни", "Почтовая сумка" }
        };

        static readonly AssemblyStep[][] TutorialPlans =
        {
            new[] { Fit(1), Fit(2), Turn(2), new AssemblyStep(0, AssemblyMotion.Start) },
            new[] { Fit(2), Fit(1), new AssemblyStep(0, AssemblyMotion.RouteWire), new AssemblyStep(2, AssemblyMotion.WindKey) },
            new[] { Fit(2), Fit(1), new AssemblyStep(0, AssemblyMotion.Press) },
            new[] { Fit(1), Fit(2), Turn(2), new AssemblyStep(0, AssemblyMotion.Slide) },
            new[] { Fit(2), Turn(2), Fit(1), new AssemblyStep(0, AssemblyMotion.Decal) },
            new[] { Fit(2), Fit(1), Turn(1), new AssemblyStep(0, AssemblyMotion.Start) },
            new[] { Fit(1), Turn(1), Fit(2), new AssemblyStep(0, AssemblyMotion.Paint) },
            new[] { Fit(1), Turn(1), Fit(2), Turn(2), new AssemblyStep(0, AssemblyMotion.Decal) }
        };

        static AssemblyStep[] LegacyRecipe(int toy)
        {
            var item = EggAlbum.Toys[toy];
            return Motions[Plans[item.Series][item.Slot] - '0'];
        }

        static AssemblyStep Fit(int part) => new AssemblyStep(part, AssemblyMotion.Insert);
        static AssemblyStep Turn(int part) => new AssemblyStep(part, AssemblyMotion.Turn);
        static AssemblyStep Open(int part) => new AssemblyStep(part, AssemblyMotion.Unfold);
        static AssemblyStep Press(int part) => new AssemblyStep(part, AssemblyMotion.Press);
    }
}

