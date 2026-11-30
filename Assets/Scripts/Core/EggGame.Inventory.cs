using System;
using System.Collections.Generic;

namespace Faunaria.Core
{
    public sealed partial class EggGame
    {
        public static bool ValidEgg(int egg) => egg >= Ordinary && egg <= EggAlbum.Series.Length;
        public static int SeriesForEgg(int egg) => egg - 1;
        public bool CanMergeTier(int egg) => CanMerge && egg >= Ordinary && egg < EggAlbum.Series.Length &&
            (egg == Ordinary || IsSeriesUnlocked(egg));

        public int StockForEgg(int egg) => egg == Ordinary ? Progress.Stock : Progress.EggReserve[egg - 1];

        public int NextStockEgg()
        {
            for (int egg = EggAlbum.Series.Length; egg >= Ordinary; egg--)
                if (StockForEgg(egg) > 0 && (Progress.LegacyCampaign || IsSeriesUnlocked(SeriesForEgg(egg)))) return egg;
            return 0;
        }

        public bool ReturnBasketEgg(int index)
        {
            if (!HasBasketEgg(index)) return false;
            int egg = Progress.Basket[index];
            if (StockForEgg(egg) == int.MaxValue) return false;
            AddEggStock(egg, 1);
            Progress.Basket.RemoveAt(index);
            return true;
        }

        void SetEggStock(int egg, int count)
        {
            if (egg == Ordinary) Progress.Stock = count;
            else Progress.EggReserve[egg - 1] = count;
        }

        void AddEggStock(int egg, int count) =>
            SetEggStock(egg, (int)Math.Min(int.MaxValue, (long)StockForEgg(egg) + count));

        void RepairEggInventory()
        {
            Progress.Basket ??= new List<int>();
            Array.Resize(ref Progress.EggReserve, EggAlbum.Series.Length);
            AddEggStock(Special, Math.Max(0, Progress.ReservedSpecial));
            Progress.ReservedSpecial = 0;

            var oldStackSizes = Progress.BasketCounts;
            for (int i = Progress.Basket.Count - 1; i >= 0; i--)
            {
                int egg = Progress.Basket[i];
                if (!ValidEgg(egg))
                {
                    Progress.Basket.RemoveAt(i);
                    continue;
                }
                // The visible egg stays in the tray. The rest keep their original tier in reserve.
                if (oldStackSizes != null && i < oldStackSizes.Count && oldStackSizes[i] > 1)
                    AddEggStock(egg, oldStackSizes[i] - 1);
            }
            oldStackSizes?.Clear();
        }
    }
}
