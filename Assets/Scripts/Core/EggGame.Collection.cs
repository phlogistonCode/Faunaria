using System;
using System.Collections.Generic;
using UnityEngine;

namespace Faunaria.Core
{
    public sealed partial class EggGame
    {
        public const int Robot = 0, Rocket = 1, Satellite = 2, Rover = 3, Saucer = 4;
        const int UltraGuarantee = 12;

        public bool HasToy(int toy) => Progress.Found.Contains(toy);
        public static bool IsRare(int toy) => EggAlbum.Toys[toy].Rare;
        public bool HasUltra(int toy) => HasToy(toy) && Progress.UltraToys.Contains(toy);
        public bool SeriesComplete(int series)
        {
            if (series < 0 || series > EggAlbum.ArchivedDeepIndex) return false;
            foreach (int toy in CampaignToys(series))
                if (!HasToy(toy)) return false;
            return true;
        }
        public bool ArchivedDeepComplete => SeriesComplete(EggAlbum.ArchivedDeepIndex);
        public int ActiveToyCount => Progress.Found.Count - SeriesCount(EggAlbum.ArchivedDeepIndex);

        public bool IsSeriesUnlocked(int series) => series >= 0 && series < EggAlbum.Series.Length &&
            (series == 0 || (series == 1 && Progress.LegacyMergeUnlocked) ||
                (series == 2 && ArchivedDeepComplete) || SeriesComplete(series - 1));

        public int UltraCount
        {
            get
            {
                int count = 0;
                foreach (int toy in Progress.UltraToys)
                    if (HasToy(toy)) count++;
                return count;
            }
        }
        public bool HasMergeRefund => SeriesComplete(2);
        public int RoverCycle => SeriesComplete(7) ? 2 : 3;
        public int TapPower => 10;
        public int MotorSpeed => HasUpgrade(WorkshopUpgrade.FasterMotor) ? 820 : 320;
        public int MotorStockLimit => HasUpgrade(WorkshopUpgrade.Hopper) ? 50 : 16;
        public int RepeatLimit => SeriesComplete(6) ? 1 : 2;

        void MigrateAlbum()
        {
            Progress.Found.RemoveAll(toy => toy < 0 || toy >= EggAlbum.Toys.Length);
            Progress.UltraToys.RemoveAll(toy => toy < 0 || toy >= EggAlbum.Toys.Length || !EggAlbum.Toys[toy].HasUltra);
            Array.Resize(ref Progress.SeriesRepeats, EggAlbum.Series.Length);
            Array.Resize(ref Progress.SeriesUltraMisses, EggAlbum.Series.Length);
            if (Progress.AlbumVersion == 0)
            {
                Progress.LegacyMergeUnlocked = HasToy(Robot) && HasToy(Rocket) && HasToy(Satellite);
                Progress.LegacyMotorUnlocked = HasToy(Rover) && HasToy(Saucer);
                if (Progress.LegacyMergeUnlocked && (HasToy(Rover) || HasToy(Saucer)))
                    Progress.BasketUpgrade = Math.Max(Progress.BasketUpgrade, Progress.LegacyMotorUnlocked ? 2 : 1);
                Progress.SeriesRepeats[0] = Progress.MiniRepeatStreak;
                Progress.SeriesUltraMisses[0] = Progress.MiniUltraMisses;
            }

            if (Progress.AlbumVersion >= 2) return;
            if (Progress.AlbumVersion == 1)
            {
                Progress.DeepRepeatStreak = Progress.SeriesRepeats[1];
                Progress.DeepUltraMisses = Progress.SeriesUltraMisses[1];
            }
            Progress.SeriesRepeats[1] = Progress.SeriesUltraMisses[1] = 0;
            int archived = SeriesCount(EggAlbum.ArchivedDeepIndex);
            if (archived >= 5) Progress.LegacyMotorUnlocked = true;
            if (archived >= EggAlbum.SeriesSize) Progress.BasketUpgrade = Math.Max(2, Progress.BasketUpgrade);
            Progress.AlbumVersion = 2;
        }

        void CreditMerge(int egg)
        {
            if (!HasMergeRefund || ++Progress.RoverMerges < RoverCycle) return;
            Progress.RoverMerges = 0;
            AddEggStock(egg, 1);
        }

        int RollToy(int series, List<int> missing)
        {
            var toys = CampaignToys(series);
            int found = toys.Length - missing.Count;
            int streak = Progress.SeriesRepeats[series];
            int repeatLimit = !Progress.LegacyCampaign && series == 1 ? 1 : RepeatLimit;
            bool guarantee = missing.Count > 0 && (found < 3 || streak >= repeatLimit);
            int reward = series == 0 && found == 0 ? toys[0] : PickToy(series, missing, guarantee);
            Progress.SeriesRepeats[series] = missing.Count == 0 || missing.Contains(reward)
                ? 0 : Math.Min(2, streak + 1);
            return reward;
        }

        int PickToy(int series, List<int> missing, bool guarantee)
        {
            var rare = new List<int>();
            var common = new List<int>();
            var toys = CampaignToys(series);
            IEnumerable<int> candidates = guarantee ? missing : toys;
            foreach (int toy in candidates)
                (IsRare(toy) ? rare : common).Add(toy);
            int rareChance = Math.Min(52, 13 + (toys.Length - missing.Count) * 2);
            var pool = rare.Count > 0 && (common.Count == 0 || _random.Next(100) < rareChance) ? rare : common;
            return pool[_random.Next(pool.Count)];
        }

        bool RollUltra(int series)
        {
            var candidates = new List<int>();
            foreach (int toy in CampaignToys(series))
                if (EggAlbum.Toys[toy].HasUltra && !HasUltra(toy)) candidates.Add(toy);
            if (candidates.Count == 0) return false;
            int misses = Progress.SeriesUltraMisses[series];
            if (misses < UltraGuarantee - 1 && _random.Next(20) != 0)
            {
                Progress.SeriesUltraMisses[series]++;
                return false;
            }

            int ultra = candidates[_random.Next(candidates.Count)];
            Progress.PendingToy = ultra;
            Progress.UltraToys.Add(ultra);
            Progress.PendingUltra = true;
            Progress.SeriesUltraMisses[series] = 0;
            return true;
        }
    }
}
