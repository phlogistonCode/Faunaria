using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        static readonly Rect TreeBuyRect = new Rect(254, 644, 181, 46);
        static readonly Rect TreeViewport = new Rect(34, 133, 413, 421);
        static readonly (WorkshopUpgrade upgrade, float x, int row)[] TreeLayout =
        {
            (WorkshopUpgrade.Gear, 205, 0),
            (WorkshopUpgrade.CoinCassette, 66, 1), (WorkshopUpgrade.PairClamp, 205, 1), (WorkshopUpgrade.FlexibleDelivery, 344, 1),
            (WorkshopUpgrade.Handle, 66, 2), (WorkshopUpgrade.BowlFour, 205, 2),
            (WorkshopUpgrade.Motor, 66, 3), (WorkshopUpgrade.BowlSeven, 205, 3),
            (WorkshopUpgrade.FasterMotor, 42, 4), (WorkshopUpgrade.Hopper, 124, 4), (WorkshopUpgrade.BowlTen, 205, 4)
        };
        static readonly Color TreeBrass = Hex("CDA268"), TreeLight = Hex("F5D78E");
        Vector2 _treeScroll;

        static Vector2 TreeCenter(float x, int row) => new Vector2(x, 66 + row * 105);

        void DrawWorkshopUpgrades()
        {
            if (!_game.UpgradeDiscovered(_workshopSelection)) _workshopSelection = WorkshopUpgrade.Gear;
            int last = 0;
            foreach (var node in TreeLayout)
                if (_game.UpgradeDiscovered(node.upgrade)) last = Mathf.Max(last, node.row);

            float contentHeight = Mathf.Max(TreeViewport.height, TreeCenter(0, last).y + 59);
            _treeScroll = GUI.BeginScrollView(TreeViewport, _treeScroll, new Rect(0, 0, 394, contentHeight), false, false);
            foreach (var node in TreeLayout)
            {
                if (!_game.UpgradeDiscovered(node.upgrade) || EggGame.UpgradeParent(node.upgrade) is not WorkshopUpgrade parent ||
                    !_game.UpgradeDiscovered(parent)) continue;
                foreach (var prior in TreeLayout)
                {
                    if (prior.upgrade != parent) continue;
                    DrawTreeLink(TreeCenter(prior.x, prior.row), TreeCenter(node.x, node.row), _game.HasUpgrade(parent));
                    break;
                }
            }
            foreach (var node in TreeLayout)
                if (_game.UpgradeDiscovered(node.upgrade)) DrawTreeNode(node.upgrade, TreeCenter(node.x, node.row));
            GUI.EndScrollView();

            DrawTreeDetails(_workshopSelection);
            if (_game.PrestigeUnlocked) DrawWorkshopPrestige();
        }

        void DrawTreeLink(Vector2 from, Vector2 to, bool active)
        {
            float mid = (from.y + to.y) * .5f;
            Color tint = active ? TreeBrass : Hex("A2A688");
            Panel(new Rect(from.x - 2, from.y, 4, mid - from.y + 2), tint, 2);
            if (from.x != to.x)
                Panel(new Rect(Mathf.Min(from.x, to.x) - 1, mid - 2, Mathf.Abs(from.x - to.x) + 2, 4), tint, 2);
            Panel(new Rect(to.x - 2, mid, 4, to.y - mid), tint, 2);
        }

        void DrawTreeNode(WorkshopUpgrade upgrade, Vector2 center)
        {
            float size = upgrade == WorkshopUpgrade.Gear ? 86 : 74;
            var node = new Rect(center - Vector2.one * size / 2, Vector2.one * size);
            bool selected = _workshopSelection == upgrade;
            bool owned = _game.HasUpgrade(upgrade);
            bool available = _game.UpgradeAvailable(upgrade);
            if (selected) Panel(Inset(node, -5), TreeLight, size);
            Panel(new Rect(node.x + 1, node.y + 4, size, size), new Color(.025f, .04f, .035f, .59f), size);
            Panel(node, available || owned ? TreeBrass : Hex("9F9B80"), size, Hex("6E542F"));
            Panel(Inset(node, 4), available || owned ? Hex("F4DFB8") : Hex("DBD0B7"), size, Hex("FFF0CF"));
            DrawUpgradeIllustration(upgrade, Inset(node, upgrade == WorkshopUpgrade.Gear ? 14 : 13));
            if (owned)
            {
                var mark = new Rect(node.xMax - 24, node.yMax - 24, 24, 24);
                Panel(mark, Hex("3C633A"), 12, TreeLight);
                Label(mark, "✓", 15, Paper);
            }
            else if (!available)
                DrawWorkshopLock(new Rect(node.xMax - 26, node.yMax - 24, 21, 19), ShopMuted);
            if (GUI.Button(node, GUIContent.none, GUIStyle.none)) _workshopSelection = upgrade;
        }

        void DrawTreeDetails(WorkshopUpgrade upgrade)
        {
            var (title, description, _) = UpgradeDetails(upgrade);
            Plate(new Rect(27, 560, 426, 139), Paper, 20);
            Label(new Rect(45, 569, 389, 36), title, 26, ShopInk, align: TextAnchor.MiddleLeft);
            Label(new Rect(45, 607, 390, 31), description, 17, ShopMuted, true, TextAnchor.MiddleLeft);

            if (_game.HasUpgrade(upgrade))
            {
                Panel(TreeBuyRect, Hex("E3EBDD"), 11);
                Label(TreeBuyRect, "Установлено", 17, ShopTeal);
                return;
            }
            bool available = _game.UpgradeAvailable(upgrade);
            int price = EggGame.UpgradePrice(upgrade);
            if (!available && EggGame.UpgradeParent(upgrade) is WorkshopUpgrade parent)
                Label(new Rect(45, 644, 199, 46), $"Требуется: {UpgradeDetails(parent).Item1}", 15, ShopMuted, true, TextAnchor.MiddleLeft);
            else if (P.Coins < price)
                Label(new Rect(45, 644, 199, 46), $"Не хватает {price - P.Coins} мон.", 15, ShopMuted, align: TextAnchor.MiddleLeft);
            if (WorkshopAction(TreeBuyRect, $"Купить · {price}", available && P.Coins >= price) && _game.BuyUpgrade(upgrade))
            {
                UpdateBasketTier();
                Save();
            }
        }
    }
}
