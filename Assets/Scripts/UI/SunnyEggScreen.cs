using System;
using System.Collections.Generic;
using System.IO;
using Faunaria.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen : MonoBehaviour
    {
        const float W = 480, H = 900;
        static readonly Vector2 HandleSocket = MachinePoint(424, 822);
        static readonly Vector2 MachineOutlet = MachinePoint(425, 1055);
        static readonly Vector2 HandleHub = new Vector2(627f / 1254, 629f / 1254);
        static readonly Color Ink = Hex("143E46"), Cream = Hex("FFF0D9"), Coral = Hex("FB7157"), Mint = Hex("6DC3B3"), Muted = Hex("60534A"), Primary = Hex("9B382C");
        static readonly string[] Tabs = { "Автомат", "Лоток", "Коллекция", "Улучшения" };
        readonly Dictionary<string, Texture2D> _art = new Dictionary<string, Texture2D>();
        readonly Dictionary<string, GUIStyle> _styles = new Dictionary<string, GUIStyle>();
        Texture2D _toyShadow;
        EggGame _game; EggSave _save; Font _font;
        SunnyBasket _basket;
        static readonly string[] VesselArt = { "basket-cup-small", "basket-duo", "basket-quad", "basket-scene", "basket-scene" };
        Vector2 _grabOffset, _dragPointer;
        Vector2 HeldEggPosition => _dragPointer + _grabOffset;
        static readonly Color MatchColor = Hex("59EDDF"), ReadyColor = Hex("D6FF72");
        int _screen, _selected = -1, _dragFrom = -1;
        float _angle, _targetAngle, _stepAt, _saveAt, _motorAt, _mergeAt = -10, _toastAt = -10;
        bool _dirty, _saveError, _dragged;
        bool _debugOpen, _confirmReset, _releasePointer;
        Vector2 _dragStart; string _toast;
        EggProgress P => _game.Progress;
        bool Opening => P.PendingToy >= 0;
        float Now => Time.unscaledTime;

        void Awake()
        {
            bool qa = Array.IndexOf(Environment.GetCommandLineArgs(), "-sunny-qa") >= 0;
            string qaPath = Path.Combine(Application.persistentDataPath, "sunny-qa.json");
            _save = qa ? new EggSave(qaPath) : new EggSave();
            var progress = _save.Load();
            if (qa && !File.Exists(qaPath) && !File.Exists(qaPath + ".bak")) progress.Stock = 8;
            _game = new EggGame(progress);
            _game.MigrateBasket();
            _basket = new SunnyBasket();
            _basket.Configure(_game.BasketTier, P.Basket.Count);
            _font = Resources.Load<Font>("Fonts/Nunito") ?? TapaiFont.Bold;
            string fontFile = Path.Combine(Application.streamingAssetsPath, "Sunny", "Nunito.ttf");
            if (File.Exists(fontFile)) { try { _font = new Font(fontFile); } catch (Exception e) { Debug.LogWarning(e.Message); } }
            foreach (var camera in Camera.allCameras)
            { var data = camera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); if (data != null) data.renderPostProcessing = false; }
            if (Opening) _screen = 1;
            else if (_game.AlbumInsertSeries >= 0)
            {
                _screen = 2;
                BeginAlbumInsert();
            }
        }
        void Update()
        {
            if (PracticingAssembly) return;
            _angle = Mathf.MoveTowards(_angle, _targetAngle, Time.unscaledDeltaTime * 900);
            if (_angle >= 360 && _targetAngle >= 360) { _angle -= 360; _targetAngle -= 360; }
            float now = Now;
            _drops.RemoveAll(drop => drop.HasExited(now - drop.StartTime));
            if (_dirty && Now >= _saveAt) Save();

            _basket.Update(Time.unscaledDeltaTime, _screen == 1 && !Opening && !_debugOpen, _dragged);
            if (_debugOpen || _coinWorkOpen) return;
            UpdateHeldCoin();
            UpdateAlbumInsert();
            UpdateGuestReaction();

            if (_game.HasMotor && P.MotorRunning && !Opening && _coinPointer == 0 && !CoinArriving &&
                (_game.PaidTurn || P.Coins > 0) &&
                P.Stock <= _game.MotorStockLimit - _game.EggsPerTurn && Now >= _motorAt)
            {
                _motorAt = Now + 45f / _game.MotorSpeed;
                Turn(true);
            }
            var space = Keyboard.current?.spaceKey;
            if (_screen == 0 && !Opening && _inspection < 0 && space != null &&
                (_game.HasUpgrade(WorkshopUpgrade.Handle) ? space.isPressed : space.wasPressedThisFrame))
                ManualTurn();
        }
        void OnApplicationPause(bool pause) { if (pause) SuspendInput(); }
        void OnApplicationFocus(bool focus) { if (!focus) SuspendInput(); }
        void OnDestroy()
        {
            CloseToyViewer();
            DisposeFoilSheet();
            DisposeChocolateArt();
            _basket?.Dispose();
            _coinStudio?.Dispose();
            DisposeStickerFold();
            if (_toyShadow != null) Destroy(_toyShadow);
        }

        void SuspendInput()
        {
            CancelUnwrapGesture();
            CancelAlbumGesture();
            if (_viewerDrag != 0) { _viewerDrag = 0; _releasePointer = true; }
            CancelEggDrag();
            CancelCoinDrag();
            CancelStickerGesture();
            CancelWorkDrag();
            if (_dirty) Save();
        }
        void OnApplicationQuit() { if (_dirty) Save(); }
        void Save()
        {
            if (PracticingAssembly) return;
            try { _save.Write(P); _dirty = false; _saveError = false; }
            catch (Exception e) { if (!_saveError) Debug.LogWarning(e.Message); _saveError = _dirty = true; _saveAt = Now + 3; }
        }
        void Turn(bool motor = false)
        {
            if (Opening || (!_game.PaidTurn && (!motor || P.Coins == 0))) return;
            _targetAngle += 18;
            bool charged = _game.Turn(motor, out var issued);
            if (charged)
            {
                if (_basket.Tier != _game.BasketTier) UpdateBasketTier();
                if (_screen == 0)
                {
                    for (int i = 0; i < issued; i++)
                        _drops.Add(new EggFlight(Now + i * .17f));
                }
                if (issued > 1) Toast($"Выдано яиц · {issued}");
                Save();
            }
            else if (!_dirty) { _dirty = true; _saveAt = Now + .5f; }
        }

        void ManualTurn()
        {
            if (CoinArriving || Now < _manualAt) return;
            if (!_game.PaidTurn)
            {
                if (_game.CanRecoverCoin) RejectUnpaidTurn();
                return;
            }
            if (_game.HasUpgrade(WorkshopUpgrade.Handle)) _manualAt = Now + .034f;
            Turn();
        }
        void OnGUI()
        {
            if (_game == null) return;
            var input = Event.current;
            if (input.type == EventType.KeyUp)
            {
                if (PracticingAssembly && input.keyCode is KeyCode.F9 or KeyCode.Escape)
                {
                    EndAssemblyPractice();
                    input.Use();
                }
                else if (input.keyCode == KeyCode.F9)
                {
                    SetDebugOpen(!_debugOpen);
                    input.Use();
                }
                else if (_debugOpen && input.keyCode == KeyCode.Escape)
                {
                    if (_confirmReset) _confirmReset = false;
                    else if (_debugAssemblyPicker) _debugAssemblyPicker = false;
                    else SetDebugOpen(false);
                    input.Use();
                }
                else if (input.keyCode == KeyCode.Escape && _coinWorkOpen)
                {
                    BackFromCoinWork();
                    input.Use();
                }
                else if (input.keyCode == KeyCode.Escape && _inspection >= 0)
                {
                    CloseToyViewer();
                    _inspection = -1;
                    input.Use();
                }
            }
            if (_releasePointer)
            {
                GUIUtility.hotControl = 0;
                _releasePointer = false;
            }
            GUI.color = Color.white; Fill(new Rect(0, 0, Screen.width, Screen.height), Hex("EDC5A4"));
            Rect safe = Screen.safeArea; float scale = Mathf.Min(safe.width / W, safe.height / H);
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.center.x - W * scale / 2, Screen.height - safe.yMax + (safe.height - H * scale) / 2), Quaternion.identity, new Vector3(scale, scale, 1));
            GUI.BeginGroup(new Rect(0, 0, W, H));
            Fill(new Rect(0, 0, W, H), Hex("F5C7A3"));
            if (PracticingAssembly)
            {
                DrawAssemblyPractice();
                GUI.EndGroup();
                GUI.matrix = old;
                return;
            }
            if (_debugOpen || _inspection >= 0 || _coinWorkOpen)
            {
                if (_debugOpen) DrawDebugMenu();
                else if (_coinWorkOpen) DrawCoinWork();
                else DrawToyDetails();
                GUI.EndGroup();
                GUI.matrix = old;
                return;
            }
            Lesson lesson = CurrentLesson();
            GateLessonInput(lesson);
            if (_screen == 0) DrawMachineBackdrop();
            if (_screen == 2)
            {
                var cover = new Rect(0, 0, W, H);
                Fill(cover, Hex("31504A"));
                Image(cover, "Album/bookcloth", ScaleMode.ScaleAndCrop);
            }
            if (_screen == 1) Image(new Rect(0, 0, W, H), VesselArt[_game.BasketTier], ScaleMode.StretchToFill);
            GUI.enabled = !Opening;
            if (_screen == 0) Machine();
            else if (_screen == 1) Tray();
            else if (_screen == 2)
            {
                if (StickerBookVisible) DrawStickerBook();
                else Collection();
            }
            else DrawWorkshop();
            if (_screen == 2 && !(StickerBookVisible && StickerUnpacking)) DrawAlbumHeader();
            else if (_screen == 0) DrawMachineHeader();
            else if (_screen == 1)
            {
                var title = new Rect(24, 18, 220, 68);
                Plate(title, Cream, 30);
                Label(Inset(title, 8), Tabs[_screen], 35, Ink);
                DrawTrayWallet();
            }
            Navigation(); if (_screen == 0) FallingEggs();
            if (_saveError || Now - _toastAt < 2.3f)
            {
                var notice = new Rect(24, 160, 432, 58);
                Plate(notice, Cream, 22);
                Label(Inset(notice, 8), _saveError ? "Не удалось сохранить прогресс" : _toast,
                    19, _saveError ? Primary : Ink, true);
            }
            GUI.enabled = true; if (Opening) OpeningWindow();
            DrawLesson(lesson);
            GUI.EndGroup();
            GUI.matrix = old;

            // The regular buttons get the pointer first. The background catches the rest of the window.
            if (_screen == 0 && !Opening && !_coinWorkOpen)
            {
                var hit = new Rect(0, 0, Screen.width, Screen.height);
                bool turn = _game.HasUpgrade(WorkshopUpgrade.Handle)
                    ? GUI.RepeatButton(hit, GUIContent.none, GUIStyle.none)
                    : GUI.Button(hit, GUIContent.none, GUIStyle.none);
                if (turn) ManualTurn();
            }
        }

        void UpdateBasketTier()
        {
            _game.FitBasket();
            if (_basket.Tier == _game.BasketTier) return;
            CancelEggDrag();
            _selected = -1;
            _basket.Configure(_game.BasketTier, P.Basket.Count);
        }

        void SetDebugOpen(bool open)
        {
            CancelUnwrapGesture();
            CancelAlbumGesture();
            CancelCoinDrag();
            CancelStickerGesture();
            CancelWorkDrag();
            _debugOpen = open;
            if (!open) _debugAssemblyPicker = false;
            _viewerDrag = 0;
            _confirmReset = false;
            CancelEggDrag();
            _releasePointer = true;
        }

        void DrawDebugMenu()
        {
            if (_debugAssemblyPicker) { DrawAssemblyPicker(); return; }
            Plate(new Rect(16, 35, 448, 830), Cream, 28);
            Label(new Rect(36, 53, 253, 45), "Отладка · F9", 31, Ink, align: TextAnchor.MiddleLeft);
            if (Button(new Rect(321, 57, 120, 38), "Закрыть", false, 17)) SetDebugOpen(false);

            if (_confirmReset)
            {
                Label(new Rect(40, 282, 400, 56), "Сбросить сохранение?", 29, Ink);
                Label(new Rect(48, 354, 384, 86), "Исчезнут заряд, яйца, собранные игрушки и настройки игры.", 22, Ink, true);
                if (Button(new Rect(47, 483, 178, 54), "Отмена", false, 21)) _confirmReset = false;
                if (Button(new Rect(241, 483, 192, 54), "Сбросить", true, 21)) ResetProgress();
                return;
            }

            Label(new Rect(38, 113, 104, 38), $"Яйца · {_game.BasketStock}", 19, Ink, align: TextAnchor.MiddleLeft);
            if (Button(new Rect(153, 112, 143, 38), "+10 монет", false, 17))
            {
                P.Coins = (int)Math.Min(int.MaxValue, (long)P.Coins + 10);
                Save();
            }
            if (Button(new Rect(306, 112, 136, 38), "Сборка", true, 17)) _debugAssemblyPicker = true;
            if (Button(new Rect(38, 157, 124, 45), "+1 яйцо", false, 17)) AddDebugEggs(1);
            if (Button(new Rect(170, 157, 124, 45), "+10 яиц", false, 17)) AddDebugEggs(10);
            int debugEgg = EggAlbum.Series[_debugSeries].EggType;
            if (Button(new Rect(302, 157, 140, 45), "+2 яйца серии", false, 17))
            {
                if (debugEgg == EggGame.Ordinary) AddDebugEggs(2);
                else
                {
                    P.EggReserve[debugEgg - 1] = (int)Math.Min(int.MaxValue, (long)P.EggReserve[debugEgg - 1] + 2);
                    Save();
                }
            }

            Label(new Rect(38, 214, 194, 37), $"Пакетики · {P.StickerPackets.Count}", 19, Ink, align: TextAnchor.MiddleLeft);
            if (Button(new Rect(243, 214, 199, 37), "+1 пакетик серии", false, 16))
            {
                P.StickerPackets.Add(_debugSeries);
                Save();
            }

            GUI.enabled = !Opening;
            if (Button(new Rect(38, 265, 49, 33), "‹", false, 23))
                _debugSeries = (_debugSeries + EggAlbum.Series.Length - 1) % EggAlbum.Series.Length;
            if (Button(new Rect(393, 265, 49, 33), "›", false, 23))
                _debugSeries = (_debugSeries + 1) % EggAlbum.Series.Length;
            Label(new Rect(98, 265, 284, 33), "Выбор серии", 18, Ink);
            var series = _game.CampaignSeries(_debugSeries);
            Label(new Rect(38, 305, 253, 36), series.Name, 23, Ink, align: TextAnchor.MiddleLeft);
            bool complete = _game.SeriesComplete(_debugSeries);
            if (Button(new Rect(282, 305, 160, 36), complete ? "Убрать серию" : "Собрать серию", false, 17))
            {
                foreach (int toy in _game.CampaignToys(_debugSeries)) SetDebugToy(toy, !complete);
                RefreshDebugProgress();
            }
            int[] debugToys = _game.CampaignToys(_debugSeries);
            for (int slot = 0; slot < debugToys.Length; slot++)
            {
                int toy = debugToys[slot];
                float y = 349 + slot * 30;
                Label(new Rect(43, y, 245, 27), EggGame.ToyNames[toy], 17, Ink, align: TextAnchor.MiddleLeft);
                bool found = _game.HasToy(toy);
                if (Button(new Rect(300, y, 142, 27), found ? "Убрать" : "Открыть", found, 15))
                {
                    SetDebugToy(toy, !found);
                    RefreshDebugProgress();
                }
            }
            if (Button(new Rect(38, 660, 404, 43), "Открыть альбом и ультраредкие копии", false, 18))
            {
                for (int seriesIndex = 0; seriesIndex < EggAlbum.Series.Length; seriesIndex++)
                foreach (int toy in _game.CampaignToys(seriesIndex))
                {
                    SetDebugToy(toy, true);
                    if (EggAlbum.Toys[toy].HasUltra && !P.UltraToys.Contains(toy)) P.UltraToys.Add(toy);
                }
                RefreshDebugProgress();
            }
            GUI.enabled = true;
            if (Button(new Rect(38, 711, 404, 42), P.PreferToyModels ? "Игрушки · 3D при наличии модели" : "Игрушки · 2D", false, 19))
            {
                P.PreferToyModels = !P.PreferToyModels;
                CloseToyViewer();
                CloseToyViewer();
                Save();
            }
            if (Opening)
                Label(new Rect(38, 753, 404, 19), "Изменение коллекций после распаковки", 14, Muted);
            else if (_saveError)
                Label(new Rect(38, 753, 404, 19), "Не удалось сохранить прогресс", 14, Primary);
            if (Button(new Rect(38, 774, 404, 55), "Сбросить сохранение", true, 22)) _confirmReset = true;
        }

        void AddDebugEggs(int count)
        {
            P.Stock = (int)Math.Min(int.MaxValue, (long)P.Stock + count);
            P.IntroEggsIssued = Mathf.Max(P.IntroEggsIssued, Mathf.Min(2, P.Stock));
            UpdateBasketTier();
            Save();
        }

        void SetDebugToy(int toy, bool found)
        {
            if (found)
            {
                if (!_game.HasToy(toy)) P.Found.Add(toy);
                return;
            }
            P.Found.Remove(toy);
            if (toy == EggGame.Robot || toy == EggGame.Rocket || toy == EggGame.Satellite) P.LegacyMergeUnlocked = false;
            if (toy == EggGame.Rover || toy == EggGame.Saucer) P.LegacyMotorUnlocked = false;
        }

        void RefreshDebugProgress()
        {
            if (!_game.HasMotor) P.MotorRunning = false;
            UpdateBasketTier();
            Save();
        }

        void ResetProgress()
        {
            CloseToyViewer();
            _rewardRevealAt = -10;
            _workbenchEnteredAt = _workbenchFinishedAt = _workbenchClickAt = -10;
            _instructionsOpen = false;
            _albumUnroll = 0;
            ResetFoilFeedback();
            ResetChocolateFeedback();
            _basket.Clear();
            _game = new EggGame(new EggProgress());
            _basket.Configure(_game.BasketTier, 0);
            _workshopPage = WorkshopPage.Upgrades;
            _workshopSelection = WorkshopUpgrade.Gear;
            _treeScroll = Vector2.zero;
            _workshopScroll = Vector2.zero;
            CloseCoinWork();
            ResetStickerBook();
            _departingGuest = null;
            _handoverAt = _departureAt = -10;
            _coinFlightAt = -10;
            _inspection = -1;
            _selected = -1;
            _angle = _targetAngle = 0;
            _debugSeries = 0;
            _albumScroll = 0;
            _mergeAt = _toastAt = -10;
            _drops.Clear();
            GoTo(0);
            Save();
            _confirmReset = false;
            if (!_saveError) SetDebugOpen(false);
        }

        void Machine()
        {
            Plate(new Rect(32, 105, 416, 45), Cream, 22);
            Panel(new Rect(47, 117, 298, 20), Hex("CEAD88"), 10);
            Panel(new Rect(49, 119, 294, 16), Hex("DEC09A"), 8);
            float fill = 294f * P.Charge / _game.ChargeLimit;
            if (fill > 0) { Panel(new Rect(49, 119, fill, 16), Coral, 8); Panel(new Rect(53, 121, Mathf.Max(0, fill - 8), 4), Hex("FFB89A"), 2); }
            Label(new Rect(355, 107, 82, 38), $"{P.Charge / 10} / {_game.ChargeLimit / 10}", 20, Ink);
            DrawMachineUpgrades();
            DrawHandle();
            DrawMachineCoinScene();
            var hint = new Rect(85, 725, 310, 48);
            Plate(hint, Cream, 22);
            string action = _game.CanRecoverCoin ? "Заработай монету" : !_game.PaidTurn ? "Перетащи монету в паз" :
                _game.HasUpgrade(WorkshopUpgrade.Handle) ? "Удерживай ручку" : "Нажимай на ручку";
            bool rejected = CoinRejection > 0;
            if (rejected) action = _game.CanOpenWork ? "Нет монет · открой подработку" : "Нет монет · яйцо ждёт в лотке";
            Label(Inset(hint, 5), action, 22, rejected ? Primary : Ink);
            if (_game.HasMotor)
            {
                string motor = !P.MotorRunning ? "Включить мотор" :
                    !_game.PaidTurn && P.Coins == 0 ? "Мотор · ждёт монеты" :
                    P.Stock > _game.MotorStockLimit - _game.EggsPerTurn ? "Мотор · запас полон" : "Мотор включён";
                if (Button(new Rect(105, 779, 270, 33), motor, false, 15))
                {
                    P.MotorRunning = !P.MotorRunning;
                    Save();
                }
            }
            else
            {
                var power = new Rect(102, 780, 276, 30);
                Panel(power, Cream, 15);
                Label(power, "Ручной привод", 17, Ink);
            }
        }
        void DrawHandle()
        {
            if (Event.current.type != EventType.Repaint) return;
            const float size = 168;
            var screenMatrix = GUI.matrix;
            GUI.matrix = screenMatrix * Matrix4x4.TRS(HandleSocket,
                Quaternion.AngleAxis(_angle + CoinRejectionAngle, Vector3.forward), Vector3.one) * Matrix4x4.Translate(-HandleSocket);
            var handle = new Rect(HandleSocket - HandleHub * size, Vector2.one * size);
            Image(handle, "handle-arms-centered");
            GUI.matrix = screenMatrix;
            Image(handle, "handle-fixed-cap");
        }

        void Tray()
        {
            HandleBasketInput();

            int target = _dragged && !IsOrderDrop(_dragPointer) ? MergeTarget(_dragFrom, _dragPointer) : -1;
            if (Event.current.type == EventType.Repaint)
            {
                for (int index = 0; index < P.Basket.Count; index++)
                {
                    if (_dragged && index == _dragFrom) continue;
                    Color? outline = _basket.IsPinned(index) ? SlotRim : index == _selected ? Cream : (Color?)null;
                    if (_dragged && _game.CanMergeBasketEggs(_dragFrom, index))
                        outline = index == target ? (Color?)null : MatchColor;
                    DrawBasketEgg(index, outline);
                }
                if (target >= 0) DrawBasketEgg(target, ReadyColor, outlineOnly: true);
            }
            DrawCustomer();
            if (_dragged && Event.current.type == EventType.Repaint)
                DrawBasketEgg(_dragFrom, null, opacity: target < 0 ? 1 : .72f);

            bool enabled = GUI.enabled;
            GUI.enabled = enabled && _game.BasketStock > 0 && P.Basket.Count < _game.BasketCapacity;
            if (Button(new Rect(34, 106, 310, 67), "Бросить яйцо", true, 22) &&
                _game.DropBasketEgg(_game.SeriesComplete(4) ? TrayFeedEgg : 0))
            {
                _basket.Drop();
                _selected = P.Basket.Count - 1;
                Save();
            }
            GUI.enabled = enabled;
            var stock = new Rect(356, 112, 90, 55);
            Plate(stock, Cream, 22);
            Label(stock, $"×{_game.BasketStock}", 23, Ink);
            if (_game.SeriesComplete(4) && _game.BasketStock > 0) DrawTrayFeed();
            if (_game.HasMergeRefund)
            {
                var refund = new Rect(35, 182, 274, 29);
                Plate(refund, Cream, 15);
                Label(refund, $"Возврат яйца · {P.RoverMerges} из {_game.RoverCycle} слияний", 17, Ink);
            }
            DrawStarterEggCradle();

            string hint = BasketHint(target);
            if (hint != null)
            {
                var message = new Rect(30, 658, 420, 44);
                Panel(message, Cream, 18);
                Label(Inset(message, 6), hint, 18, Ink, true);
            }

            GUI.enabled = enabled && _game.CanOpenBasketEgg(_selected) && !_dragged;
            if (Button(new Rect(37, 711, 406, 57), "Открыть яйцо", false, 25))
                StartOpening(_selected);
            GUI.enabled = enabled;
            if (_game.HasUpgrade(WorkshopUpgrade.PairClamp) && _game.HasBasketEgg(_selected) && !_dragged)
            {
                bool pinned = _basket.IsPinned(_selected);
                if (Button(new Rect(118, 775, 244, 34), pinned ? "Освободить яйцо" : "Зафиксировать яйцо", pinned, 16))
                    _basket.TogglePin(_selected);
            }
        }

        void DrawStarterEggCradle()
        {
            if (P.IntroHeldEggs <= 0) return;
            var shelf = new Rect(33, _game.HasMergeRefund ? 271 : 182, 264, 52);
            bool ready = _game.StarterEggReady;
            Plate(shelf, ready ? Paper : Hex("E9D6B4"), 16);
            Image(new Rect(shelf.x + 9, shelf.y + 4, 36, 44), FoilAsset(EggGame.Special));
            var caption = new Rect(shelf.x + 54, shelf.y + 3, 202, 46);
            if (!ready)
            {
                Label(caption, $"Запечатано · {_game.SeriesCount(0)}/{_game.FirstSeriesSize}", 17, Ink);
                return;
            }
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && P.Basket.Count < _game.BasketCapacity;
            if (Button(caption, P.IntroHeldEggs == 1 ? "Достать яйцо" : $"Достать яйцо · {P.IntroHeldEggs}", false, 16) &&
                _game.DropStarterEgg())
            {
                _basket.Drop();
                _selected = P.Basket.Count - 1;
                Save();
            }
            GUI.enabled = enabled;
        }

        string BasketHint(int target)
        {
            if (target >= 0) return "Отпусти, чтобы соединить";
            if (_game.CanMerge && !_game.FirstMergeDone) return P.Basket.Count < 2 ? "Подготовь два одинаковых яйца" : "Перетащи яйцо на такое же";
            if (P.Basket.Count >= _game.BasketCapacity)
                return _game.BasketTier == 0 ? "Рюмка занята. Открой яйцо" : $"Все места заняты · {P.Basket.Count} из {_game.BasketCapacity}";
            if (!_game.CanMerge) return $"Собери «{_game.CampaignSeries(0).Name}» · {_game.SeriesCount(0)} из {_game.FirstSeriesSize}";
            if (_game.HasBasketEgg(_selected))
            {
                int egg = P.Basket[_selected];
                if (egg < EggAlbum.Series.Length && !_game.CanMergeTier(egg))
                    return $"Для следующего слияния собери «{_game.CampaignSeries(egg - 1).Name}»";
            }
            if (_game.BasketStock == 0 && P.Basket.Count == 0) return "Запас пуст. Получи яйца в автомате";
            return null;
        }

        void DrawBasketEgg(int index, Color? outline, bool outlineOnly = false, float opacity = 1)
        {
            bool held = _dragged && index == _dragFrom;
            Vector2 center = held ? HeldEggPosition : _basket.Position(index);
            float angle = held ? 0 : _basket.Angle(index);
            float pulse = 1 + (index == _selected ? Mathf.Sin(Mathf.Clamp01((Now - _mergeAt) / .32f) * Mathf.PI) * .12f : 0);
            Vector2 size = EggVisualSize * pulse;
            var rect = new Rect(center - size / 2, size);
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.TRS(center, Quaternion.AngleAxis(angle, Vector3.forward), Vector3.one)
                * Matrix4x4.Translate(-center);
            int egg = P.Basket[index];
            if (outline.HasValue)
            {
                Color previous = GUI.color;
                GUI.color *= outline.Value;
                Image(rect, EggOutline(egg), ScaleMode.StretchToFill);
                GUI.color = previous;
            }
            if (!outlineOnly)
            {
                Color previous = GUI.color;
                GUI.color *= new Color(1, 1, 1, opacity);
                Texture wrapper = EggWrapper(egg);
                if (wrapper != null) GUI.DrawTexture(rect, wrapper, ScaleMode.StretchToFill, true);
                GUI.color = previous;
            }
            GUI.matrix = matrix;
        }

        void HandleBasketInput()
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            if (!GUI.enabled) return;

            var input = Event.current;
            if (input.type == EventType.MouseDown && input.button == 0 && GUIUtility.hotControl == 0)
            {
                if (input.mousePosition.y < 173 || input.mousePosition.y > 648) return;
                int index = PickEgg(input.mousePosition);
                if (index < 0) return;
                GUIUtility.hotControl = control;
                _dragFrom = index;
                _dragPointer = _dragStart = input.mousePosition;
                _grabOffset = _basket.Position(index) - _dragStart;
                input.Use();
            }
            else if (input.type == EventType.MouseDrag && _dragFrom >= 0 && GUIUtility.hotControl == control)
            {
                _dragPointer = input.mousePosition;
                if (!_dragged && IsDrag(_dragPointer))
                {
                    _dragged = true;
                    _basket.Hold(_dragFrom);
                }
                input.Use();
            }
            else if (input.type == EventType.MouseUp && input.button == 0 && _dragFrom >= 0 && GUIUtility.hotControl == control)
            {
                GUIUtility.hotControl = 0;
                int from = _dragFrom;
                _dragFrom = -1;
                _dragPointer = input.mousePosition;
                if (_dragged || IsDrag(_dragPointer))
                {
                    bool forOrder = IsOrderDrop(_dragPointer);
                    if (forOrder && HandOverEgg(from))
                    {
                        _dragged = false;
                        input.Use();
                        return;
                    }
                    int to = forOrder ? -1 : MergeTarget(from, _dragPointer);
                    int tier = P.Basket[from];
                    int stockBeforeMerge = _game.StockForEgg(tier);
                    bool sealedEgg = tier == EggGame.Ordinary && _game.SealsStarterMerge;
                    if (to >= 0 && _game.MergeBasketEggs(from, to))
                    {
                        if (sealedEgg)
                        {
                            _basket.Remove(Mathf.Max(from, to));
                            _basket.Remove(Mathf.Min(from, to));
                            _selected = -1;
                        }
                        else
                        {
                            _basket.Remove(from);
                            _selected = to > from ? to - 1 : to;
                            _basket.Bump(_selected);
                        }
                        _mergeAt = Now;
                        Save();
                        Toast(sealedEgg ? "Яйца соединены · результат в гнезде" :
                            _game.StockForEgg(tier) > stockBeforeMerge ? "Слияние · яйцо вернулось в запас" : "Яйца соединены");
                    }
                    else
                    {
                        _basket.Release(from, HeldEggPosition);
                        _selected = from;
                    }
                }
                else
                    _selected = from;
                _dragged = false;
                input.Use();
            }
        }

        bool IsDrag(Vector2 pointer) => (pointer - _dragStart).sqrMagnitude >= 36;

        int PickEgg(Vector2 position)
        {
            for (int index = P.Basket.Count - 1; index >= 0; index--)
            {
                if (EggDistance(index, position) <= 1) return index;
            }
            return -1;
        }

        float EggDistance(int index, Vector2 position)
        {
            Vector2 offset = position - _basket.Position(index);
            Vector2 local = Quaternion.AngleAxis(-_basket.Angle(index), Vector3.forward) * offset;
            return new Vector2(local.x / (SunnyBasket.EggWidth / 2), local.y / (SunnyBasket.EggHeight / 2)).sqrMagnitude;
        }

        int MergeTarget(int from, Vector2 pointer)
        {
            if (!new Rect(0, 173, W, 475).Contains(pointer)) return -1;
            int target = -1;
            float nearest = 1f;
            for (int index = 0; index < P.Basket.Count; index++)
            {
                if (!_game.CanMergeBasketEggs(from, index)) continue;
                // Accept either the point being grabbed or the center of the held egg over a valid target.
                float distance = Mathf.Min(EggDistance(index, pointer), EggDistance(index, HeldEggPosition));
                if (distance > nearest) continue;
                target = index;
                nearest = distance;
            }
            return target;
        }

        void CancelEggDrag()
        {
            if (_basket != null && _dragged && _dragFrom >= 0)
                _basket.Release(_dragFrom, HeldEggPosition);
            if (_dragFrom >= 0) _releasePointer = true;
            _dragFrom = -1;
            _dragged = false;
        }

        void StartOpening(int index)
        {
            if (!_game.HasBasketEgg(index)) return;
            if (!_game.OpenBasketEgg(index)) return;
            ResetFoilFeedback();
            ResetChocolateFeedback();
            _basket.Remove(index);
            UpdateBasketTier();
            _selected = -1;
            _stepAt = Now;
            Save();
        }

        void Sparkles(Vector2 center, float t)
        { for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5 + .2f; Vector2 pos = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (140 + 20 * t); Label(new Rect(pos.x - 18, pos.y - 18, 36, 36), "✦", i % 2 == 0 ? 32 : 21, Hex("E9AB27")); } }
        void DrawToyShadow(Rect bounds, Vector2 footprint)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_toyShadow == null)
            {
                const int size = 32;
                _toyShadow = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 offset = new Vector2((x + .5f) / size * 2 - 1, (y + .5f) / size * 2 - 1);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1 - offset.sqrMagnitude), 2) * .64f;
                    _toyShadow.SetPixel(x, y, new Color(.12f, .075f, .08f, alpha));
                }
                _toyShadow.Apply(false, true);
            }

            float width = bounds.width * footprint.y;
            float height = Mathf.Clamp(bounds.height * .13f, 8, 26);
            float center = bounds.x + bounds.width * footprint.x;
            GUI.DrawTexture(new Rect(center - width / 2, bounds.yMax - height * .65f, width, height), _toyShadow);
        }

        Rect NavigationRect(int index)
        {
            int count = 0, position = 0;
            for (int tab = 0; tab < Tabs.Length; tab++)
            {
                if (!ScreenUnlocked(tab)) continue;
                if (tab < index) position++;
                count++;
            }
            float width = 448f / count;
            return new Rect(17 + position * width, 826, width - 2, 61);
        }

        void Navigation()
        {
            Plate(new Rect(12, 820, 456, 72), Hex("FCF1DF"), 26);
            long ready = _game.BasketStock + (_game.StarterEggReady ? P.IntroHeldEggs : 0);
            for (int i = 0; i < Tabs.Length; i++)
            {
                if (!ScreenUnlocked(i)) continue;
                Rect tab = NavigationRect(i);
                bool active = _screen == i;
                if (active)
                {
                    Panel(tab, Hex("F5E0B8"), 21, Hex("C4A67B"));
                    Panel(new Rect(tab.center.x - 10, tab.yMax - 5, 20, 2), Hex("AC6347"), 1);
                }
                if (i < 3) Sprite(new Rect(tab.center.x - 19, tab.y + 2, 38, 34), "Album/navigation-collectorria", i, 3, 1);
                else DrawWorkshopIcon(new Rect(tab.center.x - 17, tab.y + 3, 34, 33));
                Label(new Rect(tab.x, tab.y + 35, tab.width, 21), Tabs[i], 17,
                    active ? Hex("432923") : Hex("624D41"));
                if (i == 1 && ready > 0)
                {
                    Rect badge = new Rect(tab.center.x + 24, tab.y + 7, 25, 21);
                    Panel(badge, Hex("955145"), 10);
                    Label(badge, ready > 99 ? "99+" : ready.ToString(), 12, Cream);
                }
                if (GUI.Button(tab, GUIContent.none, GUIStyle.none)) GoTo(i);
            }
        }
        bool ScreenUnlocked(int screen) => screen switch
        {
            0 => true,
            1 => _game.TrayUnlocked,
            2 => _game.AlbumUnlocked,
            3 => _game.WorkshopUnlocked,
            _ => false
        };

        void GoTo(int screen)
        {
            if (!ScreenUnlocked(screen)) return;
            CancelEggDrag();
            CancelAlbumGesture();
            CancelCoinDrag();
            CancelStickerGesture();
            if (_screen != screen) _showAlbumToys = false;
            _screen = screen;
        }
        void Toast(string text) { _toast = text; _toastAt = Now; }
        Texture2D Art(string name)
        {
            if (!_art.TryGetValue(name, out var tex))
            {
                tex = Resources.Load<Texture2D>("Sunny/" + name);
                string path = Path.Combine(Application.streamingAssetsPath, "Sunny", name + ".png");
                if (!File.Exists(path)) path = Path.ChangeExtension(path, ".jpg");
                if (tex == null && File.Exists(path))
                { tex = new Texture2D(2, 2, TextureFormat.RGBA32, false); tex.LoadImage(File.ReadAllBytes(path), true); tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Bilinear; }
                _art[name] = tex;
            }
            return tex;
        }
        void Image(Rect r, string name, ScaleMode mode = ScaleMode.ScaleToFit)
        { if (Event.current.type != EventType.Repaint) return; var tex = Art(name); if (tex != null) GUI.DrawTexture(r, tex, mode, true); }
        void Sprite(Rect r, string name, int index, int cols, int rows, Color? tint = null)
        {
            if (Event.current.type != EventType.Repaint) return; var tex = Art(name); if (tex == null) return;
            float ratio = (tex.width / (float)cols) / (tex.height / (float)rows);
            if (r.width / r.height > ratio) { float w = r.height * ratio; r.x += (r.width - w) / 2; r.width = w; }
            else { float h = r.width / ratio; r.y += (r.height - h) / 2; r.height = h; }
            Color old = GUI.color; GUI.color *= tint ?? Color.white;
            GUI.DrawTextureWithTexCoords(r, tex, new Rect((index % cols) / (float)cols, 1 - (index / cols + 1) / (float)rows, 1f / cols, 1f / rows), true); GUI.color = old;
        }
        void InspectionArt(Rect r, int toy)
        {
            var item = EggAlbum.Toys[toy];
            string full = "Album/Portraits/" + item.ModelKey;
            if (Art(full) != null) Image(r, full);
            else Toy(r, toy);
        }
        void Toy(Rect r, int toy, Color? color = null, ScaleMode mode = ScaleMode.ScaleToFit)
        {
            var old = GUI.color;
            GUI.color *= color ?? Color.white;
            AlbumToy item = EggAlbum.Toys[toy];
            if (item.Art == "bakery") Image(r, "Album/Portraits/" + item.ModelKey, mode);
            else if (item.ArtSlot < 0) Image(r, "collection-" + item.Art, mode);
            else Sprite(r, "Album/" + item.Art + "-toys", item.ArtSlot, 5, 2);
            GUI.color = old;
        }
        void Label(Rect r, string text, int size, Color color, bool wrap = false, TextAnchor align = TextAnchor.MiddleCenter)
        {
            if (Event.current.type != EventType.Repaint) return;
            var content = new GUIContent(text);
            GUIStyle style;
            while (true)
            {
                style = LabelStyle(size, color, wrap, align);
                Vector2 textSize = style.CalcSize(content);
                bool fits = wrap
                    ? style.CalcHeight(content, r.width) <= r.height
                    : textSize.x <= r.width && textSize.y <= r.height;
                if (fits || size <= 12) break;
                size--;
            }
            GUI.Label(r, content, style);
        }

        GUIStyle LabelStyle(int size, Color color, bool wrap, TextAnchor align)
        {
            string key = size + "/" + ColorUtility.ToHtmlStringRGBA(color) + "/" + wrap + "/" + align;
            if (_styles.TryGetValue(key, out var style)) return style;
            style = new GUIStyle
            {
                font = _font,
                fontSize = size,
                fontStyle = FontStyle.Bold,
                alignment = align,
                wordWrap = wrap,
                clipping = TextClipping.Clip
            };
            style.normal.textColor = color;
            _styles.Add(key, style);
            return style;
        }

        bool Button(Rect r, string text, bool primary, int size)
        {
            bool enabled = GUI.enabled;
            Plate(r, enabled ? (primary ? Primary : Cream) : Hex("E9D7C7"), Mathf.Min(24, r.height / 2));
            Label(Inset(r, 6), text, size, enabled && primary ? Cream : enabled ? Ink : Muted);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }
        static void Plate(Rect r, Color c, float radius)
        {
            var shadow = r;
            shadow.y += 4;
            Panel(shadow, new Color(.39f, .23f, .13f, .28f), radius);
            Panel(r, c, radius);
        }
        static Rect Inset(Rect r, float a) => new Rect(r.x + a, r.y + a, r.width - a * 2, r.height - a * 2);
        static void Panel(Rect r, Color c, float radius, Color? stroke = null) => UIGfx.Panel(r, c, radius, stroke, 1);
        static void Fill(Rect r, Color c) { if (Event.current.type != EventType.Repaint) return; var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }
        static Color Hex(string s) { ColorUtility.TryParseHtmlString("#" + s, out var c); return c; }
        static void Outline(Rect r, Color c, float radius, float weight) { if (Event.current.type == EventType.Repaint) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, weight, radius); }
        static void Line(Vector2 a, Vector2 b, Color c, float width = 2.5f)
        { var matrix = GUI.matrix; GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg, a); Fill(new Rect(a.x, a.y - width / 2, Vector2.Distance(a, b), width), c); GUI.matrix = matrix; }

    }
}
