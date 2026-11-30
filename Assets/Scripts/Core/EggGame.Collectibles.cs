using System;
using System.Collections.Generic;

namespace Faunaria.Core
{
    [Serializable]
    public sealed class EggOrder
    {
        public int Client, FirstEgg, FirstCount, FirstDelivered, SecondEgg, SecondCount, SecondDelivered, Reward;
        public bool Flexible, UsesSubstitute;

        public int Remaining(int egg) => egg == FirstEgg ? FirstCount - FirstDelivered :
            egg == SecondEgg ? SecondCount - SecondDelivered : 0;

        public bool Complete => FirstDelivered == FirstCount && SecondDelivered == SecondCount;
    }

    [Serializable]
    public sealed class AlbumSticker
    {
        public int Design, Page;
        public float X, Y;
    }

    public sealed partial class EggProgress
    {
        public EggOrder TrayOrder;
        public bool PendingSticker;
        public List<int> StickerPackets = new List<int>();
        public List<AlbumSticker> AlbumStickers = new List<AlbumSticker>();
    }

    public sealed partial class EggGame
    {
        public const int StickerPages = 24;
        const int StickerDropPercent = 12;
        static readonly int[] CustomerSlots = { 0, 1, 2, 5 };

        public static int CustomerActorIndex(int toy) => Array.IndexOf(CustomerSlots, EggAlbum.Toys[toy].Slot);

        static int CustomerFromRoster(int number) =>
            EggAlbum.Series[1].Toys[CustomerSlots[(number % CustomerSlots.Length + 3) % CustomerSlots.Length]];

        void RepairCollectibles()
        {
            Progress.StickerPackets ??= new List<int>();
            Progress.AlbumStickers ??= new List<AlbumSticker>();
            Progress.StickerPackets.RemoveAll(design => design < 0 || design >= EggAlbum.Series.Length);
            Progress.AlbumStickers.RemoveAll(sticker => sticker == null || sticker.Page < 0 ||
                sticker.Page >= StickerPages || sticker.Design < 0 || sticker.Design >= EggAlbum.Series.Length ||
                !ValidStickerPosition(sticker.X) || !ValidStickerPosition(sticker.Y));

            var order = Progress.TrayOrder;
            if (order != null && (order.Complete || !ValidEgg(order.FirstEgg) || order.FirstCount < 1 ||
                order.FirstCount > 3 || order.FirstDelivered < 0 || order.FirstDelivered > order.FirstCount ||
                order.SecondCount < 0 || order.SecondCount > 2 || order.SecondDelivered < 0 ||
                order.SecondDelivered > order.SecondCount || (order.SecondCount > 0 &&
                (!ValidEgg(order.SecondEgg) || order.SecondEgg == order.FirstEgg)) ||
                order.Client < 0 || order.Client >= EggAlbum.Toys.Length || order.Reward <= 0))
                Progress.TrayOrder = null;
            else if (order != null && (SeriesOf(order.Client) != 1 || CustomerActorIndex(order.Client) < 0))
                order.Client = CustomerFromRoster(Progress.OrdersCompleted);
        }

        public EggOrder GetTrayOrder()
        {
            if (!MarketUnlocked) return null;
            if (Progress.TrayOrder != null) return Progress.TrayOrder;

            int number = Progress.OrdersCompleted;
            int rotation = number % 6;
            bool firstDelivery = !Progress.LegacyCampaign && number == 0;
            bool starter = !Progress.LegacyCampaign && !SeriesComplete(1);
            bool flexible = HasUpgrade(WorkshopUpgrade.FlexibleDelivery) && rotation == 2;
            int maximum = SeriesComplete(1) ? MaxOrderEgg : starter ? Ordinary : CanMerge ? Special : Ordinary;
            int first = maximum == Ordinary || rotation < 2 ? Ordinary :
                rotation == 2 || rotation == 4 ? maximum : Math.Max(Special, maximum - 1);
            int count = firstDelivery || starter || number == 0 ? 1 : rotation == 3 ? 3 : rotation % 2 == 1 ? 2 : 1;
            if (SeriesComplete(4) && rotation >= 2) count = Math.Min(3, count + 1);
            var order = new EggOrder
            {
                Client = CustomerFromRoster(number),
                FirstEgg = first,
                FirstCount = count,
                SecondEgg = first > Ordinary && rotation >= 4 ? Ordinary : 0,
                SecondCount = first > Ordinary && rotation >= 4 ? (rotation == 4 ? 2 : 1) : 0
            };
            order.Reward = order.FirstCount * OrderUnitPrice(order.FirstEgg) +
                (order.SecondCount > 0 ? order.SecondCount * OrderUnitPrice(order.SecondEgg) : 0);
            if (firstDelivery) order.Reward = 4;
            if (flexible)
            {
                order.Flexible = true;
                order.FirstEgg = Special;
                order.FirstCount = 1;
                order.SecondEgg = order.SecondCount = 0;
                order.Reward = 5;
            }
            return Progress.TrayOrder = order;
        }

        public bool CanSwitchDelivery(EggOrder order) => order != null && order.Flexible &&
            order.FirstDelivered == 0 && order.SecondDelivered == 0 && HasUpgrade(WorkshopUpgrade.FlexibleDelivery);

        public bool SwitchDelivery()
        {
            var order = GetTrayOrder();
            if (!CanSwitchDelivery(order) || Progress.PendingToy >= 0) return false;
            order.UsesSubstitute = !order.UsesSubstitute;
            order.FirstEgg = order.UsesSubstitute ? Ordinary : Special;
            order.FirstCount = order.UsesSubstitute ? 2 : 1;
            order.Reward = order.UsesSubstitute ? 3 : 5;
            return true;
        }

        static int OrderUnitPrice(int egg) => 2 + (1 << (egg - 1));

        public bool AcceptBasketDelivery(int index, out int payout)
        {
            payout = 0;
            if (!HasBasketEgg(index) || Progress.PendingToy >= 0) return false;
            var order = GetTrayOrder();
            int egg = Progress.Basket[index];
            if (order == null || order.Remaining(egg) <= 0) return false;
            Progress.Basket.RemoveAt(index);
            if (egg == order.FirstEgg) order.FirstDelivered++;
            else order.SecondDelivered++;
            if (!order.Complete) return true;

            payout = order.Reward;
            CreditCoins(payout);
            if (SeriesComplete(8))
            {
                if (order.FirstEgg > Ordinary) AddEggStock(order.FirstEgg - 1, order.FirstCount);
                if (order.SecondEgg > Ordinary) AddEggStock(order.SecondEgg - 1, order.SecondCount);
            }
            if (Progress.OrdersCompleted < int.MaxValue) Progress.OrdersCompleted++;
            Progress.TrayOrder = null;
            return true;
        }

        void RollSticker() => Progress.PendingSticker = _random.Next(100) < StickerDropPercent;

        void CollectPendingSticker()
        {
            if (Progress.PendingSticker && ValidEgg(Progress.PendingEggType))
                Progress.StickerPackets.Add(SeriesForEgg(Progress.PendingEggType));
            Progress.PendingSticker = false;
        }

        static bool ValidStickerPosition(float value) => value >= 0f && value <= 1f;

        public bool PlaceSticker(int page, float x, float y)
        {
            if (page < 0 || page >= StickerPages || !ValidStickerPosition(x) || !ValidStickerPosition(y) ||
                Progress.PendingToy >= 0 || Progress.StickerPackets.Count == 0) return false;

            Progress.AlbumStickers.Add(new AlbumSticker
            {
                Design = Progress.StickerPackets[0],
                Page = page,
                X = x,
                Y = y
            });
            Progress.StickerPackets.RemoveAt(0);
            return true;
        }
    }
}
