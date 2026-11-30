using System;
using System.Collections.Generic;

namespace Faunaria.Core
{
    public enum WorkshopUpgrade { Handle, Motor, FasterMotor, Hopper, BowlFour, BowlSeven, BowlTen, Gear, CoinCassette, PairClamp, FlexibleDelivery }
    public enum WorkKind { Sequence, Sort, Packing, Stamp }

    public sealed partial class EggProgress
    {
        public int EconomyVersion;
        public int Coins;
        public int PrestigePoints;
        public int WorkshopUpgrades;
        public int OrdersCompleted;
        public bool CoinLoaded;
        public List<int> TradedRepeats = new List<int>();
    }

    public sealed partial class EggGame
    {
        const int InitialCoins = 1;
        public bool FreeMachine => SeriesComplete(9);
        public int EggsPerTurn => SeriesComplete(5) ? 2 : 1;
        public bool PaidTurn => Progress.CoinLoaded || FreeMachine;
        public bool MarketUnlocked => Progress.OrdersCompleted > 0 || Progress.TrayOrder?.FirstDelivered > 0 ||
            Progress.TrayOrder?.SecondDelivered > 0 || (NewOnboarding
                ? SeriesComplete(2) && !(Progress.PendingSeries && Progress.PendingToy >= 0 && SeriesOf(Progress.PendingToy) == 2)
                : Progress.LegacyCampaign ? Progress.Found.Count > 0 : SeriesComplete(0));
        public int LoadedCoins => (Progress.CoinLoaded ? 1 : 0) + (Progress.CassetteCoin ? 1 : 0);
        public int CoinCapacity => HasUpgrade(WorkshopUpgrade.CoinCassette) ? 2 : 1;
        public bool CanInsertCoin => !FreeMachine && Progress.PendingToy < 0 && Progress.Stock < int.MaxValue &&
            Progress.Coins > 0 && LoadedCoins < CoinCapacity;
        public int PrestigePrice => 120 * (1 + Math.Min(24, Progress.PrestigePoints));
        public bool CanRecoverCoin => Progress.Coins == 0 && !PaidTurn && Progress.PendingToy < 0;
        public bool CanOpenWork => Progress.PendingToy < 0 && (NewOnboarding && !StarterMergeUnlocked
            ? CanRecoverCoin && (RequiredCoinWork >= 0 || BasketStock == 0 && Progress.Basket.Count == 0)
            : AlbumUnlocked && Progress.Found.Count > 0 || CanRecoverCoin);

        public bool WorkAvailable(WorkKind kind)
        {
            if (!CanOpenWork || kind < WorkKind.Sequence || kind > WorkKind.Stamp) return false;
            int required = RequiredCoinWork;
            if (required >= 0) return (int)kind == required && CanRecoverCoin;
            if (kind is WorkKind.Packing or WorkKind.Stamp) return NewOnboarding ? StarterMergeUnlocked : MarketUnlocked;
            return true;
        }

        public int WorkReward(WorkKind kind)
        {
            if (RequiredCoinWork >= 0 || NewOnboarding && !StarterMergeUnlocked) return 1;
            return kind is WorkKind.Packing or WorkKind.Stamp ? 4 : 3;
        }
        public bool QuickUnwrapAvailable => SeriesComplete(3) && AtStage(UnwrapStage.Foil) &&
            !Progress.PendingNew && !Progress.PendingUltra && !IsRare(Progress.PendingToy);
        public bool HasUpgrade(WorkshopUpgrade upgrade) =>
            (Progress.WorkshopUpgrades & (1 << (int)upgrade)) != 0;

        public static int UpgradePrice(WorkshopUpgrade upgrade) => upgrade switch
        {
            WorkshopUpgrade.Handle => 5,
            WorkshopUpgrade.Motor => 12,
            WorkshopUpgrade.FasterMotor => 28,
            WorkshopUpgrade.Hopper => 18,
            WorkshopUpgrade.BowlFour => 8,
            WorkshopUpgrade.BowlSeven => 16,
            WorkshopUpgrade.BowlTen => 24,
            WorkshopUpgrade.Gear => 3,
            WorkshopUpgrade.CoinCassette => 8,
            WorkshopUpgrade.PairClamp => 6,
            WorkshopUpgrade.FlexibleDelivery => 7,
            _ => 0
        };

        public static WorkshopUpgrade? UpgradeParent(WorkshopUpgrade upgrade) => upgrade switch
        {
            WorkshopUpgrade.CoinCassette or WorkshopUpgrade.PairClamp or WorkshopUpgrade.FlexibleDelivery => WorkshopUpgrade.Gear,
            WorkshopUpgrade.Handle => WorkshopUpgrade.CoinCassette,
            WorkshopUpgrade.Motor => WorkshopUpgrade.Handle,
            WorkshopUpgrade.FasterMotor or WorkshopUpgrade.Hopper => WorkshopUpgrade.Motor,
            WorkshopUpgrade.BowlFour => WorkshopUpgrade.PairClamp,
            WorkshopUpgrade.BowlSeven => WorkshopUpgrade.BowlFour,
            WorkshopUpgrade.BowlTen => WorkshopUpgrade.BowlSeven,
            _ => null
        };

        public bool UpgradeDiscovered(WorkshopUpgrade upgrade) => HasUpgrade(upgrade) || WorkshopUnlocked && (upgrade switch
        {
            WorkshopUpgrade.Gear => true,
            WorkshopUpgrade.CoinCassette => SeriesComplete(1),
            WorkshopUpgrade.PairClamp or WorkshopUpgrade.BowlFour => SeriesComplete(1) || ArchivedDeepComplete,
            WorkshopUpgrade.FlexibleDelivery => SeriesComplete(1) && MarketUnlocked,
            WorkshopUpgrade.Handle => SeriesComplete(2),
            WorkshopUpgrade.Motor or WorkshopUpgrade.BowlSeven => SeriesComplete(3),
            WorkshopUpgrade.FasterMotor or WorkshopUpgrade.Hopper => SeriesComplete(4),
            WorkshopUpgrade.BowlTen => SeriesComplete(5),
            _ => false
        });

        public bool UpgradeAvailable(WorkshopUpgrade upgrade) => UpgradeDiscovered(upgrade) &&
            (UpgradeParent(upgrade) is not WorkshopUpgrade parent || HasUpgrade(parent));

        public bool BuyUpgrade(WorkshopUpgrade upgrade)
        {
            int price = UpgradePrice(upgrade);
            if (price <= 0 || Progress.PendingToy >= 0 || HasUpgrade(upgrade) ||
                !UpgradeAvailable(upgrade) || !SpendCoins(price)) return false;
            GrantUpgrade(upgrade);
            return true;
        }

        void GrantUpgrade(WorkshopUpgrade upgrade)
        {
            if (HasUpgrade(upgrade)) return;
            Progress.WorkshopUpgrades |= 1 << (int)upgrade;
            if (upgrade == WorkshopUpgrade.Gear) Progress.Charge = (int)((long)Progress.Charge * ChargeLimit / FullCharge);
        }

        void MigrateEconomy()
        {
            Progress.TradedRepeats ??= new List<int>();
            if (Progress.EconomyVersion != 0) return;
            int completed = 0;
            for (int series = 0; series < EggAlbum.Series.Length; series++)
                if (SeriesComplete(series)) completed++;
            Progress.Coins = (Progress.LegacyCampaign ? 4 : InitialCoins) + completed * 6;
            Progress.CoinLoaded = Progress.Charge > 0;
            bool wasRunning = Progress.MotorRunning;
            Progress.MotorRunning = false;
            if (Progress.LegacyMotorUnlocked || wasRunning || SeriesCount(1) >= 5)
            {
                GrantUpgrade(WorkshopUpgrade.Handle);
                GrantUpgrade(WorkshopUpgrade.Motor);
                GrantUpgrade(WorkshopUpgrade.BowlFour);
            }
            if (SeriesComplete(1) || Progress.BasketUpgrade >= 2 || Progress.Basket.Count > 4)
            {
                GrantUpgrade(WorkshopUpgrade.BowlFour);
                GrantUpgrade(WorkshopUpgrade.BowlSeven);
            }
            else if (Progress.BasketUpgrade > 0 || Progress.Basket.Count > 2)
                GrantUpgrade(WorkshopUpgrade.BowlFour);
            if (Progress.WorkshopUpgrades != 0) GrantUpgrade(WorkshopUpgrade.Gear);
            Progress.EconomyVersion = 1;
        }

        void CreditCoins(int coins) => Progress.Coins = (int)Math.Min(int.MaxValue, (long)Progress.Coins + coins);

        bool SpendCoins(int coins)
        {
            if (Progress.Coins < coins) return false;
            Progress.Coins -= coins;
            return true;
        }

        public bool InsertCoin()
        {
            if (!CanInsertCoin || !SpendCoins(1)) return false;
            if (Progress.CoinLoaded) Progress.CassetteCoin = true;
            else Progress.CoinLoaded = true;
            return true;
        }

        public int InsertCoinBatch()
        {
            if (!InsertCoin()) return 0;
            return InsertCoin() ? 2 : 1;
        }

        public bool ExchangePrestige()
        {
            if (!PrestigeUnlocked || Progress.PendingToy >= 0 || Progress.PrestigePoints == int.MaxValue || !SpendCoins(PrestigePrice)) return false;
            Progress.PrestigePoints++;
            return true;
        }

        public int ClaimCoinWorkWage(WorkKind kind)
        {
            if (!WorkAvailable(kind)) return 0;
            int required = RequiredCoinWork;
            int wage = WorkReward(kind);
            if (required >= 0) Progress.IntroWorkMask |= 1 << required;
            else if ((!NewOnboarding || StarterMergeUnlocked) && Progress.PaidWorkShifts < int.MaxValue) Progress.PaidWorkShifts++;
            CreditCoins(wage);
            return wage;
        }

        int MaxOrderEgg
        {
            get
            {
                int egg = 1;
                while (egg < EggAlbum.Series.Length && egg < BasketCapacity && IsSeriesUnlocked(egg)) egg++;
                return egg;
            }
        }

        public int TradableRepeats(int toy)
        {
            if (toy < 0 || toy >= EggAlbum.Toys.Length || !HasToy(toy)) return 0;
            int traded = toy < Progress.TradedRepeats.Count ? Progress.TradedRepeats[toy] : 0;
            return Math.Max(0, RepeatCount(toy) - traded);
        }

        public int RepeatPrice(int toy) => (1 << (EggAlbum.GetSeries(SeriesOf(toy)).EggType - 1)) +
            (IsRare(toy) ? 2 : 1);

        public bool TradeRepeat(int toy)
        {
            if (!WorkshopUnlocked || Progress.PendingToy >= 0 || TradableRepeats(toy) == 0) return false;
            while (Progress.TradedRepeats.Count <= toy) Progress.TradedRepeats.Add(0);
            Progress.TradedRepeats[toy]++;
            CreditCoins(RepeatPrice(toy));
            return true;
        }

        public bool QuickUnwrap()
        {
            if (!QuickUnwrapAvailable) return false;
            SetUnwrapStage(UnwrapStage.Reward);
            return true;
        }
    }
}
