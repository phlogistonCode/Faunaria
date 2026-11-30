using System;
using System.Collections.Generic;
using System.IO;
using Faunaria.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Faunaria.UI
{
    public sealed class EggGameScreen : MonoBehaviour
    {
        const float Width = 420, Height = 740;
        const float FlightTime = .65f;
        static readonly Color Paper = TapaiPalette.Hex("#FFF4DF");
        static readonly Color Ink = TapaiPalette.Hex("#40263C");
        static readonly Color Muted = TapaiPalette.Hex("#77545F");
        static readonly Color Wine = TapaiPalette.Hex("#A2253C");
        static readonly Color Line = TapaiPalette.Hex("#DFC3AB");
        static readonly Color Cream = TapaiPalette.Hex("#FFF9EC");
        static readonly Color Violet = TapaiPalette.Hex("#663A85");
        static readonly string[] Screens = { "Автомат", "Лоток", "Коллекция" };
        static readonly string[] OpeningActions = { "Снять фольгу", "Разломить шоколад", "Открыть капсулу", "В коллекцию" };
        static readonly string[] OpeningArt = { "egg", "chocolate", "capsule" };

        readonly Dictionary<string, Texture2D> _art = new Dictionary<string, Texture2D>();
        readonly List<float> _drops = new List<float>();
        EggGame _game;
        EggSave _save;
        int _screen, _selected = -1, _dragFrom = -1, _opening, _flyingToy = -1, _openedEgg;
        bool _dragged, _dirty, _saveError;
        float _angle, _angleTarget, _stepAt, _flightAt, _lastClickAt = -1f, _motorAt, _saveAt;
        int _lastClicked = -1;
        Vector2 _scroll, _dragStart;
        Vector2? _touchScroll;
        float _seriesAt = -10f;

        EggProgress Progress => _game.Progress;
        bool Opening => Progress.PendingToy >= 0;
        float Now => Time.unscaledTime;

        void Awake()
        {
            _save = new EggSave();
            _game = new EggGame(_save.Load());
            if (Opening) { _screen = 1; _opening = 3; }
        }

        void Update()
        {
            _angle = Mathf.MoveTowards(_angle, _angleTarget, Time.unscaledDeltaTime * 1200f);
            _drops.RemoveAll(drop => Now - drop >= .72f);
            if (_flyingToy >= 0 && Now - _flightAt >= FlightTime) _flyingToy = -1;
            if (_dirty && Now >= _saveAt) Save();
            if (_game.HasMotor && Progress.MotorRunning && !Opening && Progress.Stock < _game.MotorStockLimit && Now >= _motorAt)
            {
                _motorAt = Now + 45f / _game.MotorSpeed;
                Turn(true);
            }
            if (_screen == 0 && !Opening && Keyboard.current?.spaceKey.wasPressedThisFrame == true) Turn();
        }

        void OnApplicationPause(bool paused) { if (paused && _dirty) Save(); }
        void OnApplicationFocus(bool focused) { if (!focused && _dirty) Save(); }
        void OnApplicationQuit() { if (_dirty) Save(); }

        void Save()
        {
            try
            {
                _save.Write(Progress);
                _dirty = false;
                _saveError = false;
            }
            catch (Exception error)
            {
                if (!_saveError) Debug.LogWarning("Не удалось записать сохранение яиц: " + error.Message);
                _saveError = true;
                _dirty = true;
                _saveAt = Now + 3f;
            }
        }

        void Turn(bool motor = false)
        {
            _angleTarget += 12f;
            if (_game.Turn(motor))
            {
                if (_screen == 0) _drops.Add(Now);
                Save();
            }
            else if (!_dirty)
            {
                _dirty = true;
                _saveAt = Now + .7f;
            }
        }

        void OnGUI()
        {
            if (_game == null) return;
            Fill(new Rect(0, 0, Screen.width, Screen.height), Ink);
            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / Width, safe.height / Height);
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.center.x - Width * scale / 2,
                Screen.height - safe.yMax + (safe.height - Height * scale) / 2, 0), Quaternion.identity,
                new Vector3(scale, scale, 1));

            Fill(new Rect(0, 0, Width, Height), Paper);
            GUI.enabled = !Opening;
            Header();
            if (_screen == 0) Machine();
            else if (_screen == 1) Tray();
            else Collection();
            Navigation();
            if (_saveError) Text(new Rect(104, 43, 251, 17), "Сохранение недоступно", 11, Wine, TextAnchor.MiddleRight);
            GUI.enabled = true;
            if (Opening) OpeningWindow();
            GUI.matrix = previous;
        }

        void Header()
        {
            Fill(new Rect(0, 0, Width, 68), Cream);
            Fill(new Rect(0, 67, Width, 1), Line);
            Text(new Rect(22, 7, 300, 36), "Collectorria", 29, Ink);
            Text(new Rect(23, 43, 270, 17), "ШОКОЛАДНЫЕ СЮРПРИЗЫ", 10, Wine);
            Image(new Rect(365, 9, 36, 49), "egg");
        }

        void Machine()
        {
            Text(new Rect(22, 83, 220, 37), "Автомат", 29, Ink);
            Text(new Rect(244, 87, 154, 29), $"{Progress.Charge / 10f:0.#} / 50", 19, Wine, TextAnchor.MiddleRight);
            Panel(new Rect(23, 124, 374, 7), Line, 4);
            if (Progress.Charge > 0) Panel(new Rect(23, 124, 374f * Progress.Charge / EggGame.FullCharge, 7), Wine, 4);

            Panel(new Rect(23, 148, 374, 467), Cream, 23, Line);
            Panel(new Rect(42, 165, 336, 424), TapaiPalette.Hex("#FAECD9"), 160);
            Image(new Rect(87, 175, 246, 409), "machine");
            DrawKnob(new Vector2(210, 366));
            Text(new Rect(35, 583, 350, 25), "Тапай по крутилке", 15, Wine, TextAnchor.MiddleCenter);
            if (_game.HasMotor && Button(new Rect(90, 629, 240, 42), Progress.MotorRunning ? "Мотор · включён" : "Включить мотор", Violet))
            {
                Progress.MotorRunning = !Progress.MotorRunning;
                _motorAt = Now + .45f;
                Save();
            }
            else if (!_game.HasMotor)
                Text(new Rect(26, 629, 368, 38), $"Заряд за тап  ·  {_game.TapPower / 10f:0.0}", 14, Muted, TextAnchor.MiddleCenter);
        }

        void DrawKnob(Vector2 center)
        {
            var hitArea = new Rect(center.x - 44, center.y - 43, 88, 86);
            if (GUI.Button(hitArea, GUIContent.none, GUIStyle.none)) Turn();
            if (Event.current.type != EventType.Repaint) return;

            var plate = new Rect(center.x - 30, center.y - 30, 60, 60);
            Image(plate, "knob");

            // Both textures use the exact center of the same square as their axis.
            var old = GUI.matrix;
            var pivot = new Vector3(center.x, center.y, 0);
            var turn = Matrix4x4.Rotate(Quaternion.Euler(0, 0, _angle));
            GUI.matrix = old * Matrix4x4.Translate(pivot) * turn * Matrix4x4.Translate(-pivot);
            Image(plate, "knob-handle");
            GUI.matrix = old;
        }

        void FallingEggs()
        {
            GUI.BeginGroup(new Rect(0, 0, Width, Height));
            foreach (float drop in _drops)
            {
                float t = Mathf.Clamp01((Now - drop) / .7f);
                var bounds = new Rect(188 + 57 * t, 402 + 394 * t * t, 44, 59);
                var old = GUI.matrix;
                GUIUtility.RotateAroundPivot(t * 155f, bounds.center);
                Image(bounds, "egg");
                GUI.matrix = old;
            }
            GUI.EndGroup();
        }

        void Tray()
        {
            Text(new Rect(22, 84, 370, 38), "Лоток", 29, Ink);
            string hint = _game.CanMerge ? "Соедини два обычных яйца" : "Выложи яйцо и открой сюрприз";
            Text(new Rect(23, 126, 374, 24), hint, 14, Muted);
            Panel(new Rect(22, 170, 376, 255), TapaiPalette.Hex("#F3DFCC"), 20, Line);
            for (int cell = 0; cell < _game.CellCount; cell++) DrawCell(cell);
            HandleCells();
            if (_dragged && _dragFrom >= 0 && Event.current.type == EventType.Repaint)
                DrawEgg(new Rect(Event.current.mousePosition - new Vector2(27, 36), new Vector2(54, 72)), Progress.Cells[_dragFrom]);

            bool interactive = GUI.enabled;
            GUI.enabled = interactive && _game.HasEgg(_selected);
            if (Button(new Rect(22, 441, 376, 51), "Открыть", Wine)) StartOpening(_selected);
            GUI.enabled = interactive;
            if (_game.CanMerge)
            {
                GUI.enabled = interactive && Progress.Cells[0] == EggGame.Ordinary && Progress.Cells[1] == EggGame.Ordinary;
                if (Button(new Rect(22, 499, 376, 42), "Соединить яйца", Violet)) Merge(0, 1);
                GUI.enabled = interactive;
            }
            else Text(new Rect(28, 496, 364, 46), $"Вторая клетка · Мини-космос {_game.SeriesCount(0)}/{EggAlbum.SeriesSize}", 13, Muted, TextAnchor.MiddleCenter);

            var stock = new Rect(22, 555, 376, 79);
            Panel(stock, Cream, 15, Line);
            Image(new Rect(36, 567, 37, 51), "egg");
            Text(new Rect(88, 567, 235, 24), "Запас яиц", 17, Ink);
            bool full = _game.HasEgg(0) && (_game.CellCount == 1 || _game.HasEgg(1));
            string stockHint = full ? "Освободи клетку" : Progress.Stock > 0 ? "Тапни, чтобы выложить" : "Получить яйцо в автомате";
            Text(new Rect(88, 595, 245, 20), stockHint, 12, Muted);
            Text(new Rect(326, 567, 53, 49), $"×{Progress.Stock}", 21, Wine, TextAnchor.MiddleRight);
            if (GUI.Button(stock, GUIContent.none, GUIStyle.none))
            {
                int cell = _game.Place();
                if (cell >= 0) { _selected = cell; Save(); }
                else if (Progress.Stock == 0 && !full) GoTo(0);
            }
            bool doubleTap = GUI.Toggle(new Rect(25, 646, 370, 29), Progress.DoubleTap, "  Открывать двойным тапом");
            if (Progress.DoubleTap != doubleTap)
            {
                Progress.DoubleTap = doubleTap;
                Save();
            }
        }

        Rect CellRect(int cell) => new Rect(_game.CellCount == 1 ? 141 : 54 + cell * 174, 212, 138, 161);

        void DrawCell(int cell)
        {
            var bounds = CellRect(cell);
            bool selected = _selected == cell;
            Panel(bounds, Cream, 16, selected ? Wine : Line, selected ? 3 : 1);
            if (!_game.HasEgg(cell))
            {
                Text(bounds, "+", 35, Muted, TextAnchor.MiddleCenter);
                return;
            }
            int egg = Progress.Cells[cell];
            DrawEgg(new Rect(bounds.x + 26, bounds.y + 8, 86, 112), egg);
            Text(new Rect(bounds.x + 3, bounds.yMax - 38, bounds.width - 6, 30), egg == EggGame.Special ? "Особое яйцо" : "Обычное яйцо", 13, Ink, TextAnchor.MiddleCenter);
        }

        void HandleCells()
        {
            if (!GUI.enabled) return;
            Event input = Event.current;
            Vector2 pointer = input.mousePosition;
            if (input.type == EventType.MouseDown && input.button == 0)
            {
                for (int cell = 0; cell < _game.CellCount; cell++)
                {
                    if (!_game.HasEgg(cell) || !CellRect(cell).Contains(pointer)) continue;
                    _dragFrom = cell;
                    _dragStart = pointer;
                    _dragged = false;
                    input.Use();
                    break;
                }
            }
            else if (input.type == EventType.MouseDrag && _dragFrom >= 0)
            {
                _dragged |= (pointer - _dragStart).sqrMagnitude > 64;
                input.Use();
            }
            else if (input.type == EventType.MouseUp && _dragFrom >= 0)
            {
                int cell = _dragFrom;
                _dragFrom = -1;
                if (_dragged && _game.CanMerge && CellRect(1 - cell).Contains(pointer)) Merge(cell, 1 - cell);
                else if (!_dragged && CellRect(cell).Contains(pointer))
                {
                    _selected = cell;
                    if (Progress.DoubleTap && _lastClicked == cell && Now - _lastClickAt < .32f) StartOpening(cell);
                    _lastClickAt = Now;
                    _lastClicked = cell;
                }
                input.Use();
            }
        }

        void Merge(int from, int to)
        {
            if (!_game.Merge(from, to)) return;
            _selected = to;
            Save();
        }

        void StartOpening(int cell)
        {
            if (!_game.HasEgg(cell)) return;
            _openedEgg = Progress.Cells[cell];
            if (!_game.Open(cell)) return;
            _selected = -1;
            _lastClicked = -1;
            _opening = 0;
            _stepAt = Now;
            Save();
        }

        void OpeningWindow()
        {
            Fill(new Rect(0, 0, Width, Height), new Color(.16f, .07f, .17f, .78f));
            Panel(new Rect(23, 111, 374, 515), Cream, 24, Line, 2);
            int toy = Progress.PendingToy;
            bool reward = _opening == 3;
            Text(new Rect(39, 128, 342, 28), reward ? (Progress.PendingNew ? "НОВАЯ ИГРУШКА" : "ПОВТОР") : "РАСПАКОВКА", 12, Wine, TextAnchor.MiddleCenter);
            Text(new Rect(36, 163, 348, 42), reward ? EggGame.ToyNames[toy] : "Шоколадное яйцо", 24, Ink, TextAnchor.MiddleCenter);
            var art = new Rect(40, 216, 340, 234);
            Panel(art, TapaiPalette.Hex("#EAD8F0"), 16);
            Image(art, "moon", ScaleMode.ScaleAndCrop, new Color(1, 1, 1, .62f));
            float t = Mathf.Clamp01((Now - _stepAt) / .36f);
            float size = 181 * (1f - .28f * (1 - t) * (1 - t) + .12f * Mathf.Sin(t * Mathf.PI));
            var item = new Rect(210 - size / 2, 333 - size / 2, size, size);
            if (reward) Sparkles(art.center, t);
            if (reward) DrawAlbumToy(item, toy);
            else if (_opening == 0) DrawEgg(item, EggAlbum.GetSeries(EggGame.SeriesOf(toy)).EggType);
            else Image(item, OpeningArt[_opening]);
            if (_opening > 0 && t < 1f) DrawOpeningFragments(art.center, t);

            string bonus = Progress.PendingUltra ? "Ультраредкая копия" : Progress.PendingNew ? "Новая игрушка" : "Уже в коллекции";
            string unlock = EggAlbum.GetSeries(EggGame.SeriesOf(toy)).Milestone;
            if (reward)
            {
                Text(new Rect(42, 459, 336, 31), bonus, 18, Wine, TextAnchor.MiddleCenter);
                if (Progress.PendingSeries) Text(new Rect(38, 495, 344, 39), unlock, 13, Violet, TextAnchor.MiddleCenter, true);
            }
            else Text(new Rect(45, 467, 330, 36), $"{_opening + 1} из 3", 14, Muted, TextAnchor.MiddleCenter);

            if (Button(new Rect(42, 551, 336, 49), OpeningActions[_opening], Wine) && Now - _stepAt > .15f)
            {
                if (!reward) { _opening++; _stepAt = Now; return; }
                bool isNew = Progress.PendingNew;
                if (Progress.PendingSeries) _seriesAt = Now;
                _game.FinishOpening();
                Save();
                GoTo(2);
                _scroll.y = EggGame.SeriesOf(toy) * 276f;
                if (isNew && EggGame.SeriesOf(toy) < 2) { _flyingToy = toy; _flightAt = Now; }
            }
        }

        void DrawOpeningFragments(Vector2 center, float progress)
        {
            if (Event.current.type != EventType.Repaint) return;
            string previous = _opening == 1 && _openedEgg == EggGame.Special ? "special-egg" : OpeningArt[_opening - 1];
            float spread = 49 * Mathf.SmoothStep(0, 1, progress);
            var tint = new Color(1, 1, 1, 1 - progress);
            for (int side = -1; side <= 1; side += 2)
            {
                var half = new Rect(center.x + (side == -1 ? -91 : 0) + side * spread,
                    center.y - 91 + 27 * progress * progress, 91, 182);
                GUI.BeginGroup(half);
                Image(new Rect(side == -1 ? 0 : -91, 0, 182, 182), previous, ScaleMode.ScaleToFit, tint);
                GUI.EndGroup();
            }
        }

        static void Sparkles(Vector2 center, float progress)
        {
            if (Event.current.type != EventType.Repaint) return;
            for (int index = 0; index < 8; index++)
            {
                float angle = index * Mathf.PI / 4 + .18f;
                Vector2 ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 dot = center + ray * Mathf.Lerp(45, 99, progress);
                float alpha = Mathf.Lerp(.95f, .48f, progress);
                Text(new Rect(dot.x - 11, dot.y - 11, 22, 22), "✦", index % 2 == 0 ? 18 : 12,
                    new Color(1, .93f, .68f, alpha), TextAnchor.MiddleCenter);
            }
        }

        void Collection()
        {
            Text(new Rect(22, 84, 374, 39), "Коллекция", 29, Ink);
            Text(new Rect(23, 126, 374, 24), $"Игрушки  ·  {Progress.Found.Count} / {EggGame.ToyNames.Length}", 14, Muted);
            _scroll = GUI.BeginScrollView(new Rect(22, 160, 378, 517), _scroll, new Rect(0, 0, 359, 553), false, false);
            DrawSeries(0, "Мини-космос", "Вторая клетка и слияние", "moon");
            DrawSeries(1, EggAlbum.Series[1].Name, "Автоматический мотор", "deep-space");
            GUI.EndScrollView();
            ScrollCollectionWithTouch();

            if (_flyingToy >= 0)
            {
                int series = EggGame.SeriesOf(_flyingToy);
                Vector2 target = ToyRect(_flyingToy, series).center + new Vector2(22, 160 - _scroll.y);
                float t = Mathf.Clamp01((Now - _flightAt) / FlightTime);
                Vector2 pos = Vector2.Lerp(new Vector2(210, 333), target, Mathf.SmoothStep(0, 1, t));
                pos.y -= 44 * Mathf.Sin(Mathf.PI * t);
                float size = Mathf.Lerp(160, ToyRect(_flyingToy, series).width, t);
                DrawAlbumToy(new Rect(pos.x - size / 2, pos.y - size / 2, size, size), _flyingToy);
            }
        }

        void ScrollCollectionWithTouch()
        {
            var touch = Touchscreen.current?.primaryTouch;
            if (!GUI.enabled || touch == null || !touch.press.isPressed)
            {
                _touchScroll = null;
                return;
            }
            if (Event.current.type != EventType.Repaint) return;
            Vector2 physical = touch.position.ReadValue();
            Vector2 pointer = GUIUtility.ScreenToGUIPoint(new Vector2(physical.x, Screen.height - physical.y));
            if (_touchScroll.HasValue) _scroll.y = Mathf.Clamp(_scroll.y + _touchScroll.Value.y - pointer.y, 0, 36);
            if (_touchScroll.HasValue || new Rect(22, 160, 378, 517).Contains(pointer)) _touchScroll = pointer;
        }

        void DrawSeries(int series, string name, string bonus, string background)
        {
            float y = series * 276;
            int total = EggAlbum.SeriesSize;
            int found = _game.SeriesCount(series);
            Panel(new Rect(0, y, 358, 261), Cream, 15, Line);
            Text(new Rect(12, y + 7, 251, 34), name, 19, Ink);
            Text(new Rect(250, y + 7, 95, 34), $"{found} из {total}", 13, Wine, TextAnchor.MiddleRight);
            Rect stage = SeriesStage(series);
            Panel(stage, Violet, 0);
            Image(stage, background, ScaleMode.ScaleAndCrop);
            foreach (int toy in EggAlbum.Series[series].Toys)
            {
                bool visible = Progress.Found.Contains(toy) && (!Opening || !Progress.PendingNew || Progress.PendingToy != toy) && toy != _flyingToy;
                if (visible) DrawAlbumToy(ToyRect(toy, series), toy);
            }
            string caption = found == total ? "Получено · " + bonus : series == 1 && !_game.CanMerge ? "Откроется после «Мини-космоса»" : "За всю серию · " + bonus;
            Text(new Rect(11, y + 221, 336, 32), caption, 12, Violet);
        }

        static Rect SeriesStage(int series) => new Rect(8, 44 + series * 276, 342, 174);

        static Rect ToyRect(int toy, int series)
        {
            var stage = SeriesStage(series);
            int slot = EggAlbum.Toys[toy].Slot;
            Vector2 pos = new Vector2((slot % 5 + .5f) / 5, (slot / 5 + .5f) / 2);
            const float size = 63;
            return new Rect(stage.x + stage.width * pos.x - size / 2, stage.y + stage.height * pos.y - size / 2, size, size);
        }

        void Navigation()
        {
            Panel(new Rect(0, 690, Width, 50), Cream, 0);
            Fill(new Rect(0, 689, Width, 1), Line);
            for (int index = 0; index < Screens.Length; index++)
            {
                var bounds = new Rect(8 + index * 135, 696, 134, 36);
                bool active = index == _screen;
                if (active) Panel(bounds, TapaiPalette.Hex("#F4DDD4"), 12);
                string caption = Screens[index];
                if (index == 1 && Progress.Stock > 0) caption += $"  ·  {Progress.Stock}";
                Text(bounds, caption, 14, active ? Wine : Ink, TextAnchor.MiddleCenter);
                if (GUI.Button(bounds, GUIContent.none, GUIStyle.none)) GoTo(index);
            }
            if (_screen == 0) FallingEggs();
            if (_screen == 2 && Now - _seriesAt < 2.7f)
            {
                Panel(new Rect(86, 611, 248, 44), Violet, 13);
                Text(new Rect(86, 611, 248, 44), "Серия собрана!", 16, Cream, TextAnchor.MiddleCenter);
            }
        }

        void GoTo(int screen)
        {
            if (_screen == screen) return;
            _screen = screen;
            _dragFrom = -1;
            _lastClicked = -1;
            _touchScroll = null;
        }

        void DrawEgg(Rect bounds, int type) => Image(bounds, type == EggGame.Special ? "special-egg" : "egg");

        void DrawAlbumToy(Rect rect, int toy)
        {
            if (Event.current.type != EventType.Repaint) return;
            AlbumToy item = EggAlbum.Toys[toy];
            if (item.ArtSlot < 0) { Image(rect, item.Art); return; }
            var atlas = Resources.Load<Texture2D>("Sunny/Album/" + item.Art + "-toys");
            if (atlas != null)
                GUI.DrawTextureWithTexCoords(rect, atlas, new Rect(item.ArtSlot % 5 / 5f, .5f - item.ArtSlot / 5 * .5f, .2f, .5f), true);
        }

        void Image(Rect bounds, string name, ScaleMode scale = ScaleMode.ScaleToFit, Color? tint = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!_art.TryGetValue(name, out Texture2D texture)) _art[name] = texture = LoadArt(name);
            if (texture == null) return;
            var color = GUI.color;
            GUI.color = tint ?? Color.white;
            GUI.DrawTexture(bounds, texture, scale, true);
            GUI.color = color;
        }

        static Texture2D LoadArt(string name)
        {
            var texture = Resources.Load<Texture2D>("Eggs/" + name);
            if (texture != null || Application.platform != RuntimePlatform.WindowsPlayer) return texture;

            string extension = name == "moon" || name == "deep-space" ? ".jpg" : ".png";
            string path = Path.Combine(Application.streamingAssetsPath, "Eggs", name + extension);
            if (!File.Exists(path)) return null;
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (texture.LoadImage(File.ReadAllBytes(path), true)) return texture;
            Destroy(texture);
            return null;
        }

        static bool Button(Rect bounds, string label, Color fill)
        {
            Panel(bounds, GUI.enabled ? fill : Line, 12);
            Text(bounds, label, 16, GUI.enabled ? Cream : Muted, TextAnchor.MiddleCenter);
            return GUI.Button(bounds, GUIContent.none, GUIStyle.none);
        }

        static void Text(Rect bounds, string label, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false) =>
            GUI.Label(bounds, label, TapaiFont.Get(size, color, align, wrap));

        static void Panel(Rect bounds, Color color, float radius, Color? border = null, float weight = 1) =>
            UIGfx.Panel(bounds, color, radius, border ?? Color.clear, border.HasValue ? weight : 0);

        static void Fill(Rect bounds, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(bounds, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
