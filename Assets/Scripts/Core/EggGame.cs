using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Faunaria.Core
{
    public enum UnwrapStage { Foil, Chocolate, Capsule, Reward, Assembly }

    [Serializable]
    public sealed partial class EggProgress
    {
        public int Charge;
        public int Stock;
        public int[] Cells = new int[2];
        public List<int> Basket = new List<int>();
        public List<int> BasketCounts = new List<int>();
        public int[] EggReserve = new int[EggAlbum.Series.Length];
        public int BasketUpgrade;
        public int ReservedSpecial;
        public List<int> Found = new List<int>();
        public List<int> ToyRepeats = new List<int>();
        public List<int> UltraToys = new List<int>();
        public int MiniRepeatStreak, DeepRepeatStreak;
        public int MiniUltraMisses, DeepUltraMisses;
        public int RoverMerges;
        public bool PendingUltra;
        public int AlbumVersion;
        public bool EggChainMigrated;
        public bool PreferToyModels;
        public bool ToyViewConfigured;
        public bool LegacyMergeUnlocked, LegacyMotorUnlocked;
        public int[] SeriesRepeats = new int[EggAlbum.Series.Length];
        public int[] SeriesUltraMisses = new int[EggAlbum.Series.Length];
        public bool TutorialDismissed;
        public bool TutorialInspectedToy;
        public bool TutorialMergedEgg;
        public int PendingToy = -1;
        public int PendingEggType;
        public int PendingAlbumInsert;
        public UnwrapStage PendingUnwrapStage;
        public int PendingUnwrapProgress;
        public int AssemblyRecipeVersion;
        public float PendingFoilPeel;
        public List<Vector2> PendingChocolateImpacts = new List<Vector2>();
        public bool PendingNew;
        public bool PendingAssemblyBase;
        public bool PendingSeries;
        public bool MotorRunning;
        public bool DoubleTap;
    }

    public sealed partial class EggGame
    {
        public const int Ordinary = 1, Special = 2;
        const int LegacyFoilCheckpointCount = 15;
        public const int ChocolateHits = 10;
        public const int CapsuleTop = 1, CapsuleBottom = 2;
        public const int FullCharge = Balance.TapsPerEgg * 10;
        public int FirstSeriesSize => SeriesTarget(0);
        static readonly int[] BasketCapacities = { 1, 2, 4, 7, 10 };
        static readonly Vector2[] LegacyChocolateImpacts =
        {
            new Vector2(.48f, .47f), new Vector2(.59f, .55f), new Vector2(.41f, .65f),
            new Vector2(.55f, .72f), new Vector2(.40f, .43f), new Vector2(.56f, .35f),
            new Vector2(.65f, .66f), new Vector2(.36f, .55f), new Vector2(.48f, .80f),
            new Vector2(.50f, .57f)
        };
        public static readonly string[] ToyNames = Array.ConvertAll(EggAlbum.Toys, toy => toy.Name);
        public static readonly string[] ToyArt = Array.ConvertAll(EggAlbum.Toys, toy => toy.Art);

        readonly System.Random _random = new System.Random();
        public EggProgress Progress { get; }
        public bool CanMerge => NewOnboarding ? StarterMergeUnlocked :
            Progress.LegacyCampaign ? Progress.LegacyMergeUnlocked || SeriesComplete(0) : TrayUnlocked;
        public bool HasMotor => HasUpgrade(WorkshopUpgrade.Motor);
        public int CellCount => CanMerge ? 2 : 1;
        public int BasketTier => !CanMerge ? 0 : HasUpgrade(WorkshopUpgrade.BowlTen) ? 4 :
            HasUpgrade(WorkshopUpgrade.BowlSeven) ? 3 : HasUpgrade(WorkshopUpgrade.BowlFour) ? 2 : 1;
        public int BasketCapacity => BasketCapacities[BasketTier];
        public UnwrapStage Unwrapping => Progress.PendingEggType == 0
            ? UnwrapStage.Reward
            : Progress.PendingUnwrapStage;
        public int AlbumInsertSeries => Progress.PendingAlbumInsert - 1;
        public bool FirstSeriesFind => Progress.PendingToy >= 0 && Progress.PendingNew &&
            SeriesOf(Progress.PendingToy) < EggAlbum.Series.Length && SeriesCount(SeriesOf(Progress.PendingToy)) == 1;
        public bool HasAssemblyPieces => Progress.PendingToy >= 0 && (Progress.PendingNew || Progress.PendingUltra);
        public long BasketStock
        {
            get
            {
                long count = Progress.Stock;
                foreach (int reserve in Progress.EggReserve) count += reserve;
                return count;
            }
        }

        public static int CapacityForBasket(int tier) => BasketCapacities[tier];

        public EggGame(EggProgress progress)
        {
            Progress = progress ?? new EggProgress();
            if (!Progress.ToyViewConfigured)
            {
                Progress.PreferToyModels = true;
                Progress.ToyViewConfigured = true;
            }
            Progress.Found ??= new List<int>();
            Progress.UltraToys ??= new List<int>();
            MigrateAlbum();
            RepairEggInventory();
            MigrateCampaign();
            MigrateEconomy();
            RepairCollectibles();
            if (!Progress.EggChainMigrated)
            {
                if (Progress.PendingToy >= 0 && Progress.PendingToy < EggAlbum.Toys.Length && Progress.PendingEggType != 0)
                    Progress.PendingEggType = EggAlbum.GetSeries(SeriesOf(Progress.PendingToy)).EggType;
                Progress.EggChainMigrated = true;
            }
            Progress.PendingChocolateImpacts ??= new List<Vector2>();
            if (AtStage(UnwrapStage.Foil))
            {
                if (Progress.PendingFoilPeel == 0 && Progress.PendingUnwrapProgress > 0)
                {
                    float legacyFraction = (Progress.PendingUnwrapProgress - 1f) / (LegacyFoilCheckpointCount - 1);
                    Progress.PendingFoilPeel = Mathf.Clamp(legacyFraction, 0, .999f);
                }
                Progress.PendingUnwrapProgress = 0;
            }
            else if (AtStage(UnwrapStage.Chocolate))
            {
                // Older saves tracked the hit count without recording the impact positions.
                Progress.PendingUnwrapProgress = Mathf.Clamp(Progress.PendingUnwrapProgress, 0, ChocolateHits - 1);
                var impacts = Progress.PendingChocolateImpacts;
                while (impacts.Count < Progress.PendingUnwrapProgress)
                    impacts.Add(LegacyChocolateImpacts[impacts.Count]);
                if (impacts.Count > Progress.PendingUnwrapProgress)
                    impacts.RemoveRange(Progress.PendingUnwrapProgress, impacts.Count - Progress.PendingUnwrapProgress);
                for (int i = 0; i < impacts.Count; i++)
                    impacts[i] = ClampChocolateImpact(impacts[i], i);
            }
            else if (!AtStage(UnwrapStage.Capsule))
                Progress.PendingChocolateImpacts.Clear();
            if (AtStage(UnwrapStage.Assembly))
            {
                if (ToyAssembly.IsWireBug(Progress.PendingToy) && Progress.AssemblyRecipeVersion < 2)
                    Progress.PendingUnwrapProgress = Progress.PendingUnwrapProgress switch { 0 => 0, 1 or 2 => 1, _ => 2 };
                else if (Progress.AssemblyRecipeVersion == 0 && SeriesOf(Progress.PendingToy) == 0)
                    Progress.PendingUnwrapProgress = ToyAssembly.RestoreLegacyMiniProgress(Progress.PendingToy, Progress.PendingUnwrapProgress);
                if (Progress.AssemblyRecipeVersion < 3 && ToyAssembly.TryMechanism(Progress.PendingToy, out _))
                    Progress.PendingUnwrapProgress = ToyAssembly.RestoreMechanismProgress(Progress.PendingToy, Progress.PendingUnwrapProgress);
                if (Progress.AssemblyRecipeVersion < 4 && BespokeAssembly.For(EggAlbum.Toys[Progress.PendingToy].ModelKey) is { } design)
                    Progress.PendingUnwrapProgress = design.Parts.Length == 2 ? Mathf.Min(Progress.PendingUnwrapProgress, 2) : 0;
                Progress.PendingUnwrapProgress = Mathf.Clamp(Progress.PendingUnwrapProgress, 0,
                    ToyAssembly.StepsFor(Progress.PendingToy, Progress.PendingUltra) - 1);
            }
            Progress.AssemblyRecipeVersion = ToyAssembly.RecipeVersion;
            if (AlbumInsertSeries >= EggAlbum.Series.Length ||
                (AlbumInsertSeries >= 0 && SeriesCount(AlbumInsertSeries) == 0))
                Progress.PendingAlbumInsert = 0;
        }

        public int SeriesCount(int series)
        {
            int count = 0;
            foreach (int toy in Progress.Found)
                if (SeriesOf(toy) == series) count++;
            return count;
        }

        public static int SeriesOf(int toy) => EggAlbum.Toys[toy].Series;

        public bool Turn() => Turn(false, out _);

        public bool Turn(bool motor) => Turn(motor, out _);

        public bool Turn(bool motor, out int issued)
        {
            issued = 0;
            if (Progress.PendingToy >= 0 || Progress.Stock == int.MaxValue) return false;
            if (motor && (!HasMotor || Progress.Stock > MotorStockLimit - EggsPerTurn)) return false;
            if (!PaidTurn && (!motor || !InsertCoin())) return false;
            Progress.Charge += TapPower;
            if (Progress.Charge < ChargeLimit) return false;
            Progress.Charge -= ChargeLimit;
            int previous = Progress.Stock;
            AddEggStock(Ordinary, EggsPerTurn);
            issued = Progress.Stock - previous;
            Progress.CoinLoaded = Progress.CassetteCoin;
            Progress.CassetteCoin = false;
            Progress.IntroEggsIssued = Math.Min(2, Progress.IntroEggsIssued + issued);
            return true;
        }

        public int Place()
        {
            int egg = NextStockEgg();
            if (!TrayUnlocked || !ValidEgg(egg) || Progress.PendingToy >= 0) return -1;
            for (int index = 0; index < CellCount; index++)
            {
                if (Progress.Cells[index] != 0) continue;
                SetEggStock(egg, StockForEgg(egg) - 1);
                Progress.Cells[index] = egg;
                return index;
            }
            return -1;
        }

        public bool Merge(int from, int to)
        {
            if (!CanMerge || from == to || !HasEgg(from) || !HasEgg(to) || Progress.PendingToy >= 0) return false;
            int egg = Progress.Cells[from];
            if (egg != Progress.Cells[to] || !CanMergeTier(egg)) return false;
            Progress.Cells[from] = 0;
            Progress.Cells[to] = ReserveIntroMerge(egg) ? 0 : egg + 1;
            Progress.TutorialMergedEgg = true;
            CreditMerge(egg);
            return true;
        }

        public bool HasEgg(int cell) => cell >= 0 && cell < CellCount && Progress.Cells[cell] != 0;

        public void MigrateBasket()
        {
            foreach (int egg in Progress.Cells)
                if (ValidEgg(egg)) Progress.Basket.Add(egg);
            Array.Clear(Progress.Cells, 0, Progress.Cells.Length);
            FitBasket();
        }

        public void FitBasket()
        {
            int capacity = BasketCapacity;
            while (Progress.Basket.Count > capacity)
            {
                int index = Progress.Basket.Count - 1;
                if (!ReturnBasketEgg(index)) break;
            }
        }

        public bool DropBasketEgg(int requested = 0)
        {
            int egg = requested == 0 || !SeriesComplete(4) ? NextStockEgg() : requested;
            if (!TrayUnlocked || !ValidEgg(egg) || StockForEgg(egg) <= 0 ||
                Progress.PendingToy >= 0 || Progress.Basket.Count >= BasketCapacity) return false;
            SetEggStock(egg, StockForEgg(egg) - 1);
            Progress.Basket.Add(egg);
            return true;
        }

        public bool CanMergeBasketEggs(int from, int to) =>
            Progress.PendingToy < 0 && from != to && HasBasketEgg(from) && HasBasketEgg(to) &&
            Progress.Basket[from] == Progress.Basket[to] && CanMergeTier(Progress.Basket[from]);

        public bool MergeBasketEggs(int from, int to)
        {
            if (!CanMergeBasketEggs(from, to)) return false;
            int egg = Progress.Basket[from];
            if (ReserveIntroMerge(egg))
            {
                Progress.Basket.RemoveAt(Math.Max(from, to));
                Progress.Basket.RemoveAt(Math.Min(from, to));
            }
            else
            {
                Progress.Basket[to] = egg + 1;
                Progress.Basket.RemoveAt(from);
            }
            Progress.TutorialMergedEgg = true;
            CreditMerge(egg);
            return true;
        }

        public bool HasBasketEgg(int index) => index >= 0 && index < Progress.Basket.Count;

        bool ReserveIntroMerge(int egg)
        {
            if (egg != Ordinary || !SealsStarterMerge) return false;
            if (Progress.IntroHeldEggs < int.MaxValue) Progress.IntroHeldEggs++;
            return true;
        }

        public bool CanOpenBasketEgg(int index) => HasBasketEgg(index) && CanOpenEgg(Progress.Basket[index]);

        bool CanOpenEgg(int egg) => (NewOnboarding || FirstMergeDone) && Progress.PendingToy < 0 &&
            (Progress.LegacyCampaign || IsSeriesUnlocked(SeriesForEgg(egg)));

        public bool OpenBasketEgg(int index)
        {
            if (!CanOpenBasketEgg(index)) return false;
            OpenReward(Progress.Basket[index]);
            Progress.Basket.RemoveAt(index);
            return true;
        }

        public bool Open(int cell)
        {
            if (!HasEgg(cell) || !CanOpenEgg(Progress.Cells[cell])) return false;
            OpenReward(Progress.Cells[cell]);
            Progress.Cells[cell] = 0;
            return true;
        }

        public int RepeatCount(int toy) =>
            toy >= 0 && Progress.ToyRepeats != null && toy < Progress.ToyRepeats.Count
                ? Progress.ToyRepeats[toy]
                : 0;

        void OpenReward(int egg)
        {
            RollSticker();
            int series = SeriesForEgg(egg);
            var toys = CampaignToys(series);
            var missing = new List<int>();
            foreach (int toy in toys)
                if (!HasToy(toy)) missing.Add(toy);

            int reward = RollToy(series, missing);
            Progress.PendingToy = reward;
            Progress.PendingEggType = egg;
            SetUnwrapStage(UnwrapStage.Foil);
            Progress.PendingNew = missing.Contains(reward);
            Progress.PendingSeries = Progress.PendingNew && missing.Count == 1;
            Progress.PendingUltra = false;
            if (Progress.PendingNew) Progress.Found.Add(reward);
            else if (missing.Count != 0 || !RollUltra(series))
            {
                Progress.ToyRepeats ??= new List<int>();
                while (Progress.ToyRepeats.Count <= reward) Progress.ToyRepeats.Add(0);
                if (Progress.ToyRepeats[reward] < int.MaxValue) Progress.ToyRepeats[reward]++;
            }
        }

        public bool PeelFoil(float progress)
        {
            if (!AtStage(UnwrapStage.Foil) || float.IsNaN(progress) || float.IsInfinity(progress) ||
                progress <= Progress.PendingFoilPeel) return false;
            if (progress >= 1) SetUnwrapStage(UnwrapStage.Chocolate);
            else Progress.PendingFoilPeel = progress;
            return true;
        }

        public bool HitChocolate() =>
            HitChocolate(LegacyChocolateImpacts[Mathf.Clamp(Progress.PendingUnwrapProgress, 0, ChocolateHits - 1)]);

        public bool HitChocolate(Vector2 impact)
        {
            if (!AtStage(UnwrapStage.Chocolate)) return false;
            Progress.PendingChocolateImpacts.Add(ClampChocolateImpact(impact, Progress.PendingUnwrapProgress));
            if (++Progress.PendingUnwrapProgress >= ChocolateHits) SetUnwrapStage(UnwrapStage.Capsule);
            return true;
        }

        static Vector2 ClampChocolateImpact(Vector2 impact, int index) =>
            float.IsNaN(impact.x) || float.IsNaN(impact.y)
                ? LegacyChocolateImpacts[index]
                : new Vector2(Mathf.Clamp01(impact.x), Mathf.Clamp01(impact.y));

        public bool PullCapsuleHalf(int half)
        {
            if (!AtStage(UnwrapStage.Capsule) || (half != CapsuleTop && half != CapsuleBottom) ||
                (Progress.PendingUnwrapProgress & half) != 0) return false;
            Progress.PendingUnwrapProgress |= half;
            if (Progress.PendingUnwrapProgress == (CapsuleTop | CapsuleBottom))
                SetUnwrapStage(HasAssemblyPieces ? UnwrapStage.Assembly : UnwrapStage.Reward);
            return true;
        }

        public bool AssemblePart(AssemblyMotion motion)
        {
            if (!AtStage(UnwrapStage.Assembly)) return false;
            int step = Progress.PendingUnwrapProgress;
            int total = ToyAssembly.StepsFor(Progress.PendingToy, Progress.PendingUltra);
            if (step >= total || ToyAssembly.StepFor(Progress.PendingToy, Progress.PendingUltra, step).Motion != motion)
                return false;
            if (++Progress.PendingUnwrapProgress == total) SetUnwrapStage(UnwrapStage.Reward);
            return true;
        }

        public bool PrepareAssemblyBase()
        {
            if (!AtStage(UnwrapStage.Assembly) || Progress.PendingAssemblyBase || Progress.PendingUnwrapProgress != 0)
                return false;
            Progress.PendingAssemblyBase = true;
            return true;
        }

        bool AtStage(UnwrapStage stage) => Progress.PendingToy >= 0 && Unwrapping == stage;

        void SetUnwrapStage(UnwrapStage stage)
        {
            Progress.PendingUnwrapStage = stage;
            Progress.PendingUnwrapProgress = 0;
            Progress.PendingAssemblyBase = false;
            Progress.PendingFoilPeel = 0;
            if (stage != UnwrapStage.Capsule) Progress.PendingChocolateImpacts.Clear();
        }

        public void FinishOpening()
        {
            if (!AtStage(UnwrapStage.Reward)) return;
            int series = SeriesOf(Progress.PendingToy);
            if (FirstSeriesFind)
                Progress.PendingAlbumInsert = series + 1;
            if (NewOnboarding && series == 0 && Progress.PendingSeries)
                AddEggStock(Ordinary, 3);
            CollectPendingSticker();
            Progress.PendingToy = -1;
            Progress.PendingEggType = 0;
            SetUnwrapStage(UnwrapStage.Foil);
            Progress.PendingNew = false;
            Progress.PendingSeries = false;
            Progress.PendingUltra = false;
        }
    }

    public sealed class EggSave
    {
        const string LegacyKey = "faunaria_chocolate_eggs_mvp_v1";
        readonly string _path;
        readonly bool _allowLegacy;

        public EggSave(string path = null)
        {
            _path = path ?? Path.Combine(Application.persistentDataPath, "faunaria-eggs-save.json");
            _allowLegacy = path == null;
        }

        public EggProgress Load()
        {
            var paths = new List<string> { _path, _path + ".bak" };
            if (_allowLegacy)
            {
                string companyFolder = Path.GetDirectoryName(Application.persistentDataPath);
                if (!string.IsNullOrEmpty(companyFolder))
                {
                    foreach (string formerName in new[] { "Сюрпризариум", "Faunaria" })
                    {
                        string old = Path.Combine(companyFolder, formerName, "faunaria-eggs-save.json");
                        if (!string.Equals(old, _path, StringComparison.OrdinalIgnoreCase))
                        {
                            paths.Add(old);
                            paths.Add(old + ".bak");
                        }
                    }
                }
            }
            foreach (string path in paths)
            {
                if (!File.Exists(path)) continue;
                try
                {
                    var progress = JsonUtility.FromJson<EggProgress>(File.ReadAllText(path));
                    if (progress?.Cells?.Length == 2 && progress.Found != null) return progress;
                }
                catch (Exception error)
                {
                    Debug.LogWarning("Не удалось прочитать сохранение яиц: " + error.Message);
                }
            }

            if (!_allowLegacy) return new EggProgress();
            try
            {
                var legacy = JsonUtility.FromJson<EggProgress>(PlayerPrefs.GetString(LegacyKey, ""));
                if (legacy?.Cells?.Length == 2 && legacy.Found != null)
                {
                    legacy.DoubleTap = PlayerPrefs.GetInt("faunaria_egg_double_tap") != 0;
                    try { Write(legacy); }
                    catch (Exception error) { Debug.LogWarning("Не удалось записать перенесённое сохранение яиц: " + error.Message); }
                    return legacy;
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning("Не удалось перенести сохранение яиц: " + error.Message);
            }
            return new EggProgress();
        }

        public void Write(EggProgress progress)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            string temporary = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonUtility.ToJson(progress));
                if (File.Exists(_path)) File.Replace(temporary, _path, _path + ".bak");
                else File.Move(temporary, _path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}
