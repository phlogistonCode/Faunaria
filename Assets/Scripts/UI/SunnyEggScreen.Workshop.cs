using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        enum WorkshopPage { Upgrades, Repeats }
        static readonly Color Brass = Hex("A56529"), Gold = Hex("FFCE75"), Paper = Hex("FFF5E2");
        static readonly Color ShopInk = Hex("302D24"), ShopMuted = Hex("655849");
        static readonly Color ShopLine = Hex("E0CAA9"), ShopTeal = Hex("315B50");
        WorkshopPage _workshopPage;
        WorkshopUpgrade _workshopSelection = WorkshopUpgrade.Gear;
        Vector2 _workshopScroll;
        int _trayFeedEgg;
        float _manualAt;

        void Coin(Rect rect)
        {
            Panel(rect, Brass, rect.width / 2);
            Panel(Inset(rect, 2), Gold, rect.width / 2);
            Label(rect, "✦", Mathf.RoundToInt(rect.width * .62f), Hex("7F401B"));
        }

        void DrawWorkshop()
        {
            Image(new Rect(0, 0, W, H), "Assembly/workbench", ScaleMode.ScaleAndCrop);
            Image(new Rect(0, 0, W, H), "Workshop/upgrade-board", ScaleMode.StretchToFill);
            Panel(new Rect(24, 22, 287, 55), Hex("23473E"), 16, Hex("CFA46E"));
            Label(new Rect(40, 23, 252, 51), "Улучшения", 31, Paper, align: TextAnchor.MiddleLeft);
            DrawWorkshopWallet();

            if (_workshopPage == WorkshopPage.Upgrades) DrawWorkshopUpgrades();
            else
            {
                Panel(new Rect(24, 88, 432, 674), Paper, 23);
                DrawWorkshopRepeats();
            }

            Panel(new Rect(24, 773, 265, 37), Hex("EBD9B9"), 13);
            DrawWorkshopTab(new Rect(28, 777, 126, 29), WorkshopPage.Upgrades, "Дерево");
            DrawWorkshopTab(new Rect(158, 777, 127, 29), WorkshopPage.Repeats, "Обмен");
            var tutorial = new Rect(302, 773, 154, 37);
            Panel(tutorial, Paper, 12);
            Label(tutorial, P.TutorialDismissed ? "Вкл. обучение" : "Пропуск обучения", 14, ShopInk);
            if (GUI.Button(tutorial, GUIContent.none, GUIStyle.none))
            {
                P.TutorialDismissed = !P.TutorialDismissed;
                Save();
            }
        }

        void DrawWorkshopWallet()
        {
            var wallet = new Rect(329, 25, 127, 48);
            Panel(wallet, Paper, 16);
            Coin(new Rect(340, 37, 23, 23));
            Label(new Rect(371, 27, 76, 42), CompactCoins(P.Coins), 20, ShopInk, align: TextAnchor.MiddleLeft);
        }

        void DrawWorkshopIcon(Rect rect)
        {
            var wood = Hex("6F432A");
            Panel(new Rect(rect.x + 5, rect.y + 14, 24, 16), Hex("BE845C"), 4, wood);
            Outline(new Rect(rect.x + 11, rect.y + 5, 12, 17), wood, 5, 2.2f);
            Panel(new Rect(rect.x + 7, rect.y + 15, 20, 5), Hex("EFB989"), 2);
            Panel(new Rect(rect.center.x - 3, rect.y + 18, 6, 7), Hex("E9BC63"), 1, wood);
        }

        void DrawWorkshopTab(Rect rect, WorkshopPage page, string label)
        {
            bool active = page == _workshopPage;
            if (active) Panel(rect, ShopTeal, 10);
            Label(rect, label, 16, active ? Paper : ShopInk);
            if (!GUI.Button(rect, GUIContent.none, GUIStyle.none) || active) return;
            _workshopPage = page;
            _workshopScroll = Vector2.zero;
        }

        void DrawUpgradeIllustration(WorkshopUpgrade item, Rect rect)
        {
            if (Event.current.type != EventType.Repaint) return;
            string art = UpgradeDetails(item).Item3;
            if (item == WorkshopUpgrade.CoinCassette)
            {
                var box = new Rect(rect.x + 3, rect.y + rect.height * .23f, rect.width - 6, rect.height * .61f);
                Panel(box, Hex("7E552C"), 6, Hex("604023"));
                Panel(Inset(box, 3), Hex("B68146"), 4, Hex("E5B77C"));
                float size = box.width * .35f;
                Coin(new Rect(box.x + box.width * .12f, box.center.y - size * .47f, size, size));
                Coin(new Rect(box.x + box.width * .51f, box.center.y - size * .47f, size, size));
                return;
            }
            if (item == WorkshopUpgrade.PairClamp)
            {
                Image(rect, FoilAsset(EggGame.Ordinary));
                var jaw = new Rect(rect.center.x - rect.width * .36f, rect.center.y + rect.height * .16f, rect.width * .72f, 11);
                Panel(jaw, Hex("8B623F"), 5, Hex("E8B578"));
                return;
            }
            if (item == WorkshopUpgrade.FlexibleDelivery)
            {
                var ticket = new Rect(rect.x + rect.width * .15f, rect.y + 3, rect.width * .7f, rect.height - 6);
                Panel(ticket, Hex("FAE5B9"), 5, Hex("A67A54"));
                for (int i = 0; i < 3; i++)
                    Panel(new Rect(ticket.x + 6, ticket.y + 10 + i * 6, ticket.width - 12 - i * 3, 2), Hex("956345"), 1);
                Panel(new Rect(ticket.xMax - 18, ticket.yMax - 16, 13, 13), Hex("A4503B"), 7);
                return;
            }
            if (item is WorkshopUpgrade.BowlFour or WorkshopUpgrade.BowlSeven or WorkshopUpgrade.BowlTen)
            {
                var texture = Art(art);
                if (texture == null) return;
                var crop = new Rect(.015f, .265f, .97f, .30f);
                float aspect = texture.width * crop.width / (texture.height * crop.height);
                float width = Mathf.Min(rect.width, rect.height * aspect);
                float height = width / aspect;
                GUI.DrawTextureWithTexCoords(new Rect(rect.center.x - width / 2, rect.center.y - height / 2,
                    width, height), texture, crop, true);
            }
            else
            {
                string fallback = item == WorkshopUpgrade.Handle ? "handle-arms-centered" : "coin-machine";
                Image(rect, Art(art) == null ? fallback : art);
            }
        }

        void DrawWorkshopPrestige()
        {
            var band = new Rect(37, 705, 406, 58);
            Panel(band, Hex("EAE4EC"), 13);
            Label(new Rect(51, 709, 190, 24), "Престиж", 19, ShopInk, align: TextAnchor.MiddleLeft);
            Label(new Rect(52, 733, 162, 22), $"Очки · {P.PrestigePoints}", 14, ShopMuted, align: TextAnchor.MiddleLeft);
            int price = _game.PrestigePrice;
            if (WorkshopAction(new Rect(246, 716, 184, 36), $"{price} мон. → 1 очко", P.Coins >= price) &&
                _game.ExchangePrestige())
            {
                Toast("Получено очко престижа");
                Save();
            }
        }

        bool WorkshopAction(Rect rect, string title, bool available)
        {
            bool before = GUI.enabled;
            GUI.enabled &= available;
            bool active = GUI.enabled;
            Panel(rect, active ? ShopTeal : Hex("E7DDCB"), 11);
            Label(Inset(rect, 6), title, 16, active ? Paper : ShopMuted);
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            GUI.enabled = before;
            return clicked;
        }

        void DrawWorkshopLock(Rect rect, Color color)
        {
            Outline(new Rect(rect.x + 5, rect.y + 2, rect.width - 10, rect.height * .62f), color, 5, 1.4f);
            Panel(new Rect(rect.x + 3, rect.y + 9, rect.width - 6, rect.height - 8), color, 3);
            Panel(new Rect(rect.center.x - 1, rect.y + 12, 2, 5), Paper, 1);
        }

        static (string, string, string) UpgradeDetails(WorkshopUpgrade item) => item switch
        {
            WorkshopUpgrade.Gear => ("Шестерня", "40 нажатий на выпуск вместо 50.", "Workshop/motor-rotor"),
            WorkshopUpgrade.CoinCassette => ("Монетная кассета", "Одним движением заряжает две монеты на два выпуска.", ""),
            WorkshopUpgrade.PairClamp => ("Фиксатор пары", "Удерживает яйцо в чаше, пока подводишь к нему пару.", ""),
            WorkshopUpgrade.FlexibleDelivery => ("Гибкая поставка", "Некоторые покупатели предложат два варианта заказа.", ""),
            WorkshopUpgrade.Handle => ("Ручная передача", "Удерживай ручку, чтобы крутить автомат.", "Workshop/transmission"),
            WorkshopUpgrade.Motor => ("Электромотор", "Крутит автомат, пока ты занимаешься лотком и альбомом.", "Workshop/motor"),
            WorkshopUpgrade.FasterMotor => ("Быстрый привод", "Мотор завершает оборот примерно за три секунды.", "Workshop/rapid-motor"),
            WorkshopUpgrade.Hopper => ("Большой накопитель", "Мотор запасает до 50 базовых яиц.", "Workshop/hopper"),
            WorkshopUpgrade.BowlFour => ("Глубокая чаша", "Вмещает четыре яйца.", "basket-quad"),
            WorkshopUpgrade.BowlSeven => ("Широкий лоток", "Вмещает семь яиц.", "basket-scene"),
            _ => ("Лоток мастера", "Вмещает десять яиц.", "basket-scene")
        };

        void DrawWorkshopRepeats()
        {
            Label(new Rect(42, 112, 397, 47), "Обмен фигурок", 28, ShopInk, align: TextAnchor.MiddleLeft);

            int count = 0;
            foreach (int toy in P.Found)
                if (_game.TradableRepeats(toy) > 0) count++;
            if (count == 0)
            {
                var desk = new Rect(150, 211, 180, 187);
                Panel(desk, Hex("EAE2C9"), 35);
                if (P.Found.Count > 0)
                    InspectionArt(Inset(desk, 13), P.Found[0]);
                else
                    Image(Inset(desk, 20), "Album/Illustrated/bakery-complete");
                Label(new Rect(60, 421, 360, 84), "Когда найдёшь повторную фигурку, здесь её можно будет обменять на монеты.", 19,
                    ShopMuted, true);
                return;
            }

            Label(new Rect(43, 158, 396, 47), "Выбери повторку. Первая фигурка остаётся в альбоме.", 17,
                ShopMuted, true, TextAnchor.MiddleLeft);
            _workshopScroll = GUI.BeginScrollView(new Rect(38, 213, 405, 532), _workshopScroll,
                new Rect(0, 0, 388, count * 76), false, false);
            float y = 0;
            foreach (int toy in P.Found)
            {
                int repeats = _game.TradableRepeats(toy);
                if (repeats == 0) continue;
                Fill(new Rect(1, y + 72, 381, 1), ShopLine);
                InspectionArt(new Rect(12, y + 6, 55, 58), toy);
                Label(new Rect(79, y + 7, 184, 29), EggGame.ToyNames[toy], 17, ShopInk, true, TextAnchor.MiddleLeft);
                Label(new Rect(79, y + 38, 184, 24), $"К обмену · {repeats}", 15, ShopMuted, align: TextAnchor.MiddleLeft);
                int price = _game.RepeatPrice(toy);
                if (WorkshopAction(new Rect(270, y + 16, 108, 39), $"+{price} мон.", true) && _game.TradeRepeat(toy))
                {
                    Toast($"+{price} мон. за повтор");
                    Save();
                }
                y += 76;
            }
            GUI.EndScrollView();
        }

        static string CompactCoins(int coins) => coins < 100000 ? coins.ToString() : $"{coins / 1000} тыс.";
        int TrayFeedEgg => _trayFeedEgg > 0 && _game.StockForEgg(_trayFeedEgg) > 0 ? _trayFeedEgg : _game.NextStockEgg();

        void DrawTrayFeed()
        {
            int egg = _trayFeedEgg = TrayFeedEgg;
            if (egg == 0) return;
            var selector = new Rect(34, 218, 279, 42);
            Plate(selector, Paper, 15);
            Image(new Rect(84, 222, 23, 31), FoilAsset(egg));
            Label(new Rect(107, 220, 164, 37), $"{_game.CampaignSeries(egg - 1).Name} · {_game.StockForEgg(egg)}", 16, Ink);
            if (Button(new Rect(41, 222, 34, 33), "‹", false, 20)) CycleTrayFeed(-1);
            if (Button(new Rect(273, 222, 34, 33), "›", false, 20)) CycleTrayFeed(1);
        }

        void CycleTrayFeed(int direction)
        {
            int count = EggAlbum.Series.Length;
            for (int offset = 1; offset <= count; offset++)
            {
                int egg = 1 + (_trayFeedEgg - 1 + count + offset * direction) % count;
                if (_game.StockForEgg(egg) == 0) continue;
                _trayFeedEgg = egg;
                return;
            }
        }
    }
}
