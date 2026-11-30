using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        static readonly Rect SkipLesson = new Rect(324, 25, 129, 44);
        static Rect MachineLesson => new Rect(HandleSocket.x - 88, HandleSocket.y - 88, 176, 176);
        static readonly Rect TrayDropLesson = new Rect(30, 102, 321, 75);
        static readonly Rect TrayOpenLesson = new Rect(33, 707, 414, 65);
        static readonly Rect RewardLesson = new Rect(54, 751, 372, 64);

        readonly struct Lesson
        {
            public readonly Rect Place;
            public readonly string Title, Hint;
            public bool Active => Title != null;

            public Lesson(Rect place, string title, string hint)
            { Place = place; Title = title; Hint = hint; }
        }

        bool _lessonPointer;
        int _inspection = -1;

        void InspectToy(int toy)
        {
            CloseToyViewer();
            _inspection = toy;
            if (P.TutorialInspectedToy) return;
            P.TutorialInspectedToy = true;
            Save();
        }

        void DrawToyDetails() => DrawToyViewer(_inspection, false);

        Lesson CurrentLesson()
        {
            if (P.TutorialDismissed || _inspection >= 0 || _debugOpen || StickerBookVisible ||
                AlbumInsertAnimating || CoinArriving || _coinPointer != 0) return default;
            bool first = !P.TutorialInspectedToy && P.Found.Count <= 1;
            if (Opening)
            {
                if (!first) return default;
                switch (_game.Unwrapping)
                {
                    case UnwrapStage.Foil:
                        return new Lesson(new Rect(111, 234, 258, 303), "Сними фольгу", "Проведи ползунок по пунктиру.");
                    case UnwrapStage.Chocolate:
                        return new Lesson(new Rect(146, 263, 188, 270), "Расколи шоколад", $"Нажимай на скорлупу. Удары: {P.PendingUnwrapProgress} из {EggGame.ChocolateHits}.");
                    case UnwrapStage.Capsule:
                        Rect half = P.PendingUnwrapProgress == EggGame.CapsuleTop
                            ? Rect.MinMaxRect(146, 292, 334, CapsuleBottomRect.yMax) : CapsuleTopRect;
                        return P.PendingUnwrapProgress == EggGame.CapsuleTop
                            ? new Lesson(half, "Открой капсулу", "Потяни нижнюю половинку вниз.")
                            : new Lesson(half, "Открой капсулу", "Потяни верхнюю половинку вверх.");
                    case UnwrapStage.Assembly:
                        return default;
                    default:
                        return Now - _rewardRevealAt >= CapsuleRevealDuration
                            ? new Lesson(RewardLesson, "Первая находка", "Помести игрушку в альбом.") : default;
                }
            }

            if (_game.NewOnboarding) return OpeningFirstLesson();
            if (!P.LegacyCampaign) return CampaignLesson();
            if (_screen == 3) return default;

            if (first)
            {
                if (P.Found.Count == 1)
                {
                    if (_screen != 2) return new Lesson(NavigationRect(2), "Открой коллекцию", "Твоя первая игрушка уже в альбоме.");
                    Rect toy = AlbumToyBounds(P.Found[0]);
                    Rect spot = Intersect(AlbumList, GrowLessonRect(toy, 7));
                    return spot.width > 8 && spot.height > 8
                        ? new Lesson(spot, "Рассмотри находку", "Нажми на игрушку, чтобы увидеть её крупнее.") : default;
                }
                if (P.Basket.Count > 0)
                {
                    if (_screen != 1) return new Lesson(NavigationRect(1), "Открой лоток", "Твоё яйцо ждёт в чашке.");
                    if (!_game.HasBasketEgg(_selected))
                        return new Lesson(EggLessonRect(0), "Выбери яйцо", "Нажми на яйцо в чашке.");
                    return new Lesson(TrayOpenLesson, "Открой яйцо", "Внутри первая игрушка.");
                }
                if (_game.BasketStock > 0)
                    return _screen != 1 ? new Lesson(NavigationRect(1), "Открой лоток", "Первое яйцо готово.")
                        : new Lesson(TrayDropLesson, "Положи яйцо в чашку", "Нажми «Бросить яйцо».");
                return _screen != 0 ? new Lesson(NavigationRect(0), "Открой автомат", "Здесь можно получить первое яйцо.")
                    : MachineCoinLesson("Нажимай на ручку, пока шкала сверху не заполнится.");
            }

            if (!_game.CanMerge || P.TutorialMergedEgg || _game.SeriesCount(1) > 0 || _game.ArchivedDeepComplete) return default;
            if (_screen != 1)
            {
                if (_screen == 0 && P.Basket.Count + _game.BasketStock < 2)
                    return MachineCoinLesson("Для первого слияния понадобятся два одинаковых яйца.");
                return new Lesson(NavigationRect(1), "Попробуй слияние", "Новая чашка вмещает два яйца.");
            }
            if (P.Basket.Count >= 2)
            {
                Rect a = EggLessonRect(0), b = EggLessonRect(1);
                Rect zone = Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin),
                    Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
                if (!_game.CanMergeBasketEggs(0, 1)) return default;
                return new Lesson(zone, "Соедини одинаковые яйца", "Перетащи одно на другое и отпусти, когда контур станет зелёным.");
            }
            if (_game.BasketStock > 0) return new Lesson(TrayDropLesson, "Подготовь пару", "Нажми «Бросить яйцо» по разу на каждое яйцо.");
            return new Lesson(NavigationRect(0), "Получи ещё яйцо", "Вернись в автомат и заряди его.");
        }

        Lesson CampaignLesson()
        {
            if (!_game.TrayUnlocked)
                return MachineCoinLesson($"Выпусти два яйца. Готово: {P.IntroEggsIssued} из 2.");

            if (!_game.FirstMergeDone)
            {
                if (_screen != 1) return new Lesson(NavigationRect(1), "Открылся лоток", "В чаше есть место для двух яиц.");
                if (P.Basket.Count < 2)
                    return new Lesson(TrayDropLesson, "Подготовь одинаковую пару", "Выкладывай яйца по одному.");
                if (_basket.Position(0).y < 350 || _basket.Position(1).y < 350) return default;
                return new Lesson(LessonArea(EggLessonRect(0), EggLessonRect(1)), "Соедини два яйца",
                    "Перетащи яйцо на пару. Отпусти, когда появится зелёный контур.");
            }

            if (!_game.AlbumUnlocked)
            {
                if (P.Basket.Count > 0 && _screen == 1)
                    return !_game.CanOpenBasketEgg(_selected)
                        ? new Lesson(EggLessonRect(0), "Выбери яйцо", "Нажми на яйцо в чаше.")
                        : new Lesson(TrayOpenLesson, "Открой базовое яйцо", "Внутри первая игрушка.");
                if (P.Basket.Count > 0 || _game.BasketStock > 0)
                    return _screen == 1
                        ? new Lesson(TrayDropLesson, "Положи яйцо в чашу", "Из него достанешь первую игрушку.")
                        : new Lesson(NavigationRect(1), "Вернись к лотку", "Теперь можно открыть базовое яйцо.");
                return _screen == 0
                    ? MachineCoinLesson("Получи ещё одно яйцо для первой находки.")
                    : new Lesson(NavigationRect(0), "Вернись к автомату", "Соединённое яйцо ждёт в гнезде. Выпусти базовое яйцо для первой игрушки.");
            }

            if (_game.MarketUnlocked && P.OrdersCompleted == 0) return FirstOrderLesson();

            if (_game.WorkshopUnlocked && !_game.HasUpgrade(WorkshopUpgrade.Gear) && P.Coins >= EggGame.UpgradePrice(WorkshopUpgrade.Gear))
            {
                if (GuestDeparting) return default;
                return _screen == 3
                    ? new Lesson(TreeBuyRect, "Установи шестерню", "Каждый выпуск будет занимать 40 нажатий вместо 50.")
                    : new Lesson(NavigationRect(3), "Открылись улучшения", _game.NewOnboarding
                        ? "Заработанные монеты можно потратить на шестерню." : "Монет от первого заказа хватит на шестерню.");
            }

            if (_screen == 2 && P.Found.Count == 1 && !P.TutorialInspectedToy)
            {
                Rect spot = Intersect(AlbumList, GrowLessonRect(AlbumToyBounds(P.Found[0]), 7));
                if (spot.width > 8 && spot.height > 8)
                    return new Lesson(spot, "Рассмотри находку", "Нажми на игрушку в иллюстрации.");
            }
            return default;
        }

        Lesson OpeningFirstLesson()
        {
            if (!_game.TrayUnlocked) return MachineCoinLesson("Нажимай на ручку, пока автомат не выпустит первое яйцо.");
            if (!_game.SeriesComplete(0))
            {
                if (_screen == 2 && P.Found.Count == 1 && !P.TutorialInspectedToy)
                {
                    Rect spot = Intersect(AlbumList, GrowLessonRect(AlbumToyBounds(P.Found[0]), 7));
                    if (spot.width > 8 && spot.height > 8)
                        return new Lesson(spot, "Первая игрушка в альбоме", "Нажми на фигурку, чтобы рассмотреть её.");
                }
                if (P.Basket.Count > 0)
                {
                    if (_screen != 1) return new Lesson(NavigationRect(1), "Вернись в лоток", "Яйцо ждёт в рюмке.");
                    if (_basket.Position(0).y < 400) return default;
                    return _game.CanOpenBasketEgg(_selected)
                        ? new Lesson(TrayOpenLesson, "Открой яйцо", "Внутри деталь истории мастерской.")
                        : new Lesson(EggLessonRect(0), "Выбери яйцо", "Нажми на яйцо в рюмке.");
                }
                if (_game.BasketStock > 0)
                    return _screen == 1 ? new Lesson(TrayDropLesson, "Положи яйцо в рюмку", "Нажми «Бросить яйцо».")
                        : new Lesson(NavigationRect(1), "Открой лоток", "Яйцо готово к распаковке.");
                if (_screen != 0)
                    return new Lesson(NavigationRect(0), "Вернись к автомату", "Для следующей игрушки нужно ещё одно яйцо.");
                if (P.Coins == 0 && !_game.PaidTurn && _game.RequiredCoinWork >= 0)
                    return new Lesson(CoinWork, "Заработай монету", _game.RequiredCoinWork == 0
                        ? "Открой подработку и повтори порядок." : "Открой подработку и разложи яйца по образцу.");
                return MachineCoinLesson("Выпусти яйцо для следующей игрушки.");
            }

            if (!_game.FirstMergeDone && P.Basket.Count + _game.BasketStock < 2)
                return _screen == 0 ? MachineCoinLesson("Для тренировки слияния нужны два яйца.")
                    : new Lesson(NavigationRect(0), "Подготовь пару", "Получи два одинаковых яйца в автомате.");

            int merged = P.Basket.IndexOf(EggGame.Special);
            if (_game.FirstMergeDone && _game.SeriesCount(1) == 0 && merged >= 0)
            {
                if (_screen != 1) return new Lesson(NavigationRect(1), "Новое яйцо", "Оно появилось после слияния.");
                return _selected == merged ? new Lesson(TrayOpenLesson, "Открой новое яйцо", "Оно начнёт следующую коллекцию.")
                    : new Lesson(EggLessonRect(merged), "Выбери новое яйцо", "Такие яйца получаются слиянием.");
            }
            if (_game.SeriesCount(1) > 0 && !_game.WorkshopUnlocked)
                return _screen == 0 ? new Lesson(CoinWork, "Новая подработка", "Возьми любое задание, чтобы заработать на оснастку.")
                    : new Lesson(NavigationRect(0), "Заработай на оснастку", "Вернись к автомату. Под блюдцем открылись новые задания.");
            return CampaignLesson();
        }

        Lesson FirstOrderLesson()
        {
            int basic = P.Basket.IndexOf(EggGame.Ordinary);
            if (_screen == 1 && basic >= 0)
            {
                if (_basket.Position(basic).y < 350 || !CounterReady) return default;
                return new Lesson(LessonArea(EggLessonRect(basic), OrderReach), "Первый заказ",
                    "Перетащи базовое яйцо покупателю и отпусти. Он заплатит 4 монеты.");
            }
            if (basic >= 0 || _game.StockForEgg(EggGame.Ordinary) > 0)
            {
                if (_screen != 1) return new Lesson(NavigationRect(1), "Открылись заказы", "Первый покупатель ждёт в лотке.");
                if (P.Basket.Count >= _game.BasketCapacity) return default;
                return new Lesson(TrayDropLesson, "Подготовь заказ", "Покупателю нужно одно базовое яйцо.");
            }
            return _screen == 0 ? MachineCoinLesson("Выпусти одно базовое яйцо для покупателя.")
                : new Lesson(NavigationRect(0), "Открылись заказы", "Выпусти одно базовое яйцо для первого покупателя.");
        }

        static Rect LessonArea(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin),
            Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        Lesson MachineCoinLesson(string hint)
        {
            if (_game.PaidTurn) return new Lesson(MachineLesson, "Поверни ручку", hint);
            return P.Coins > 0
                ? new Lesson(CoinPickup, "Вставь монету", "Возьми монету с блюдца и перетащи в латунный паз.")
                : new Lesson(CoinWork, "Заработай монету", "Открой «Подработка» под блюдцем.");
        }

        Rect EggLessonRect(int index)
        {
            Vector2 at = _basket.Position(index);
            return new Rect(at.x - 53, at.y - 59, 106, 118);
        }

        static Rect Intersect(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin),
            Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));

        static Rect GrowLessonRect(Rect rect, float offset) =>
            Rect.MinMaxRect(rect.xMin - offset, rect.yMin - offset, rect.xMax + offset, rect.yMax + offset);

        void GateLessonInput(Lesson lesson)
        {
            if (!lesson.Active) { _lessonPointer = false; return; }
            if (GUI.Button(SkipLesson, GUIContent.none, GUIStyle.none))
            {
                P.TutorialDismissed = true;
                _lessonPointer = false;
                Save();
                return;
            }

            var evt = Event.current;
            if (evt.type == EventType.MouseDown)
            {
                _lessonPointer = lesson.Place.Contains(evt.mousePosition);
                if (!_lessonPointer)
                {
                    if (evt.button == 0 && _screen == 0 && !Opening && _game.CanRecoverCoin &&
                        new Rect(0, MachineSceneTop, W, 635).Contains(evt.mousePosition))
                        RejectUnpaidTurn();
                    evt.Use();
                }
            }
            else if (evt.type == EventType.MouseUp)
            {
                if (!_lessonPointer && !lesson.Place.Contains(evt.mousePosition)) evt.Use();
                _lessonPointer = false;
            }
            else if (evt.type == EventType.MouseDrag && !_lessonPointer) evt.Use();
            else if (evt.type == EventType.ScrollWheel) evt.Use();
        }

        void DrawLesson(Lesson lesson)
        {
            if (!lesson.Active || P.TutorialDismissed || Event.current.type != EventType.Repaint) return;
            Rect hole = Intersect(new Rect(0, 0, W, H), lesson.Place);
            Color dim = new Color(.08f, .075f, .11f, .72f);
            Fill(new Rect(0, 0, W, hole.yMin), dim);
            Fill(new Rect(0, hole.yMax, W, H - hole.yMax), dim);
            Fill(new Rect(0, hole.yMin, hole.xMin, hole.height), dim);
            Fill(new Rect(hole.xMax, hole.yMin, W - hole.xMax, hole.height), dim);
            Outline(GrowLessonRect(hole, 3), Hex("FFD27F"), 10, 3f);

            float y = hole.yMax > 690 ? Mathf.Max(90, hole.yMin - 115) : Mathf.Min(hole.yMax + 19, 698);
            var instruction = new Rect(31, y, 418, 87);
            Plate(instruction, Cream, 19);
            Label(new Rect(42, y + 7, 396, 30), lesson.Title, 23, Ink);
            Label(new Rect(48, y + 39, 384, 40), lesson.Hint, 18, Ink, true);
            Panel(SkipLesson, Hex("F3DEB7"), 14);
            Label(SkipLesson, "Пропустить", 17, Ink);
        }
    }
}
