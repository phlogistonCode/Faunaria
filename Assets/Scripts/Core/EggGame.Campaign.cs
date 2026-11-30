using System.Linq;

namespace Faunaria.Core
{
    public sealed partial class EggProgress
    {
        public int CampaignVersion;
        public bool LegacyCampaign;
        public int IntroEggsIssued;
        public int IntroHeldEggs;
        public bool CassetteCoin;
        public int IntroWorkMask;
        public int PaidWorkShifts;
    }

    public sealed partial class EggGame
    {
        static readonly int[] OpeningCosmosToys = { Robot, Rocket, Satellite };
        static readonly int[] OpeningBakeryToys = new[] { 0, 1, 4, 5, 9 }
            .Select(slot => EggAlbum.Series[1].Toys[slot]).ToArray();

        public bool NewOnboarding => Progress.CampaignVersion >= 2 && !Progress.LegacyCampaign;
        public bool StarterMergeUnlocked => SeriesComplete(0) &&
            !(Progress.PendingSeries && Progress.PendingToy >= 0 && SeriesOf(Progress.PendingToy) == 0);
        public bool TrayUnlocked => Progress.LegacyCampaign || Progress.IntroEggsIssued >= (NewOnboarding ? 1 : 2) || Progress.Found.Count > 0;
        public bool FirstMergeDone => Progress.TutorialMergedEgg || !NewOnboarding && (Progress.LegacyCampaign || Progress.Found.Count > 0);
        public bool AlbumUnlocked => Progress.LegacyCampaign || Progress.Found.Count > (Progress.PendingNew ? 1 : 0);
        public bool WorkshopUnlocked => Progress.OrdersCompleted > 0 || Progress.WorkshopUpgrades != 0 ||
            SeriesComplete(1) || ArchivedDeepComplete ||
            NewOnboarding && StarterMergeUnlocked && Progress.PaidWorkShifts > 0 ||
            Progress.LegacyCampaign && (Progress.Found.Count > 0 || Progress.PrestigePoints > 0);
        public bool SealsStarterMerge => !NewOnboarding && !Progress.LegacyCampaign && !SeriesComplete(0);
        public bool StarterEggReady => Progress.IntroHeldEggs > 0 && SeriesComplete(0);
        public int ChargeLimit => HasUpgrade(WorkshopUpgrade.Gear) ? FullCharge - 100 : FullCharge;
        public bool PrestigeUnlocked => SeriesComplete(5) || Progress.PrestigePoints > 0;

        public int RequiredCoinWork => NewOnboarding && !SeriesComplete(0) ? SeriesCount(0) switch
        {
            1 when (Progress.IntroWorkMask & 1) == 0 => 0,
            2 when (Progress.IntroWorkMask & 2) == 0 => 1,
            _ => -1
        } : -1;

        public AlbumSeries CampaignSeries(int series) => NewOnboarding && series >= 0 && series < EggAlbum.TutorialSeries.Length
            ? EggAlbum.TutorialSeries[series] : EggAlbum.GetSeries(series);

        public int[] CampaignToys(int series)
        {
            if (NewOnboarding) return CampaignSeries(series).Toys;
            if (!Progress.LegacyCampaign)
            {
                if (series == 0) return OpeningCosmosToys;
                if (series == 1) return OpeningBakeryToys;
            }
            return EggAlbum.GetSeries(series).Toys;
        }

        public int SeriesTarget(int series) => CampaignToys(series).Length;

        public string SeriesMilestone(int series)
        {
            if (NewOnboarding) return series switch
            {
                1 => "В мастерской открылась ветка чаши на четыре яйца. Она поможет собрать яйцо следующей серии.",
                2 => "Открылись заказы. Каждое третье слияние возвращает яйцо.",
                _ => CampaignSeries(series).Milestone
            };
            if (Progress.LegacyCampaign) return EggAlbum.GetSeries(series).Milestone;
            return series switch
            {
                0 => "Открылись заказы и яйца следующей серии",
                1 => "Открылись три ветки улучшений",
                _ => EggAlbum.GetSeries(series).Milestone
            };
        }

        public bool DropStarterEgg()
        {
            if (!StarterEggReady || Progress.PendingToy >= 0 || Progress.Basket.Count >= BasketCapacity) return false;
            Progress.IntroHeldEggs--;
            Progress.Basket.Add(Special);
            return true;
        }

        void MigrateCampaign()
        {
            if (Progress.CampaignVersion >= 2) return;
            bool hasProgress = Progress.Found.Count > 0 || Progress.PendingToy >= 0 ||
                Progress.Stock > 0 || Progress.Basket.Count > 0 || Progress.Cells?.Any(ValidEgg) == true ||
                Progress.EggReserve.Any(count => count > 0) || Progress.Charge > 0 || Progress.CoinLoaded ||
                Progress.OrdersCompleted > 0 || Progress.TrayOrder?.Reward > 0 || Progress.WorkshopUpgrades != 0 ||
                Progress.PrestigePoints > 0 || Progress.StickerPackets?.Count > 0 || Progress.AlbumStickers?.Count > 0 ||
                Progress.IntroEggsIssued > 0 || Progress.IntroHeldEggs > 0;
            if (Progress.CampaignVersion == 1 && (hasProgress || Progress.LegacyCampaign)) return;
            Progress.LegacyCampaign = hasProgress;
            if (Progress.LegacyCampaign)
            {
                if (Progress.WorkshopUpgrades != 0)
                    GrantUpgrade(WorkshopUpgrade.Gear);
            }
            else Progress.Coins = InitialCoins;
            Progress.CampaignVersion = hasProgress ? 1 : 2;
        }
    }
}
