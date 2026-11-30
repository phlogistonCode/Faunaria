using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        static readonly Rect WorkBack = new Rect(365, 34, 79, 37);
        static readonly int[] WorkEggs = { 1, 2, 3, 4 };
        static readonly Color WorkTeal = Hex("254D43"), WorkLinen = Hex("F9E6C6");
        static readonly Color WorkGold = Hex("F7D071"), WorkEdge = Hex("C39361");
        const int WorkTiles = 4;
        const float WorkBeat = .58f, WorkSwapDuration = .23f;
        readonly int[] _workPattern = new int[WorkTiles], _workPieces = new int[WorkTiles];
        bool _coinWorkOpen, _workWon, _workWrong, _workPlaying;
        WorkKind _workMode;
        int _workWage;
        int _workStep, _workFlashSlot = -1, _workPointer, _workDragFrom = -1, _workMoveFrom = -1, _workMoveTo = -1;
        float _workPreviewAt, _workFlashAt = -10, _workMoveAt = -10, _workWonAt;
        Vector2 _workDragOffset, _workDragAt, _workMoveStart;

        bool WorkMoving => Now - _workMoveAt < WorkSwapDuration;
        bool WorkPreview => Now < _workPreviewAt + WorkTiles * WorkBeat;
        bool GuidedWork => _game.RequiredCoinWork >= 0;

        void OpenCoinWork()
        {
            if (!_game.CanOpenWork) return;
            _coinWorkOpen = true;
            _workPlaying = _workWon = false;
        }

        void CloseCoinWork()
        {
            CancelWorkDrag();
            _coinWorkOpen = _workPlaying = _workWon = false;
        }

        void BackFromCoinWork()
        {
            if ((!_workPlaying && !_workWon) || !_game.CanOpenWork) { CloseCoinWork(); return; }
            CancelWorkDrag();
            _workPlaying = _workWon = false;
        }

        void BeginCoinWork(WorkKind mode)
        {
            if (!_game.WorkAvailable(mode)) return;
            CancelWorkDrag();
            _workMode = mode;
            _workPlaying = true;
            _workWon = false;
            _workWrong = false;
            _workStep = 0;
            _workFlashAt = _workMoveAt = -10;
            for (int i = 0; i < WorkTiles; i++)
                _workPattern[i] = _workPieces[i] = i;
            ShuffleWorkTiles(_workPattern);
            if (GuidedWork && mode == WorkKind.Sort)
            {
                System.Array.Copy(_workPattern, _workPieces, WorkTiles);
                (_workPieces[1], _workPieces[2]) = (_workPieces[2], _workPieces[1]);
            }
            else ShuffleWorkTiles(_workPieces);
            if (WorkMatches())
                (_workPieces[0], _workPieces[3]) = (_workPieces[3], _workPieces[0]);
            PlayWorkPreview();
            PrepareExtraWork();
        }

        static void ShuffleWorkTiles(int[] slots)
        {
            for (int i = slots.Length - 1; i > 0; i--)
            {
                int other = Random.Range(0, i + 1);
                (slots[i], slots[other]) = (slots[other], slots[i]);
            }
        }

        bool WorkMatches()
        {
            for (int i = 0; i < WorkTiles; i++)
                if (_workPieces[i] != _workPattern[i]) return false;
            return true;
        }

        void PlayWorkPreview()
        {
            _workStep = 0;
            _workPreviewAt = Now + .45f;
        }

        void DrawCoinWork()
        {
            Image(new Rect(0, 0, W, H), "Assembly/workbench", ScaleMode.ScaleAndCrop);
            Fill(new Rect(0, 0, W, H), new Color(.09f, .13f, .08f, .16f));
            Plate(new Rect(23, 24, 434, 76), Paper, 21);
            string title = _workPlaying ? WorkTitle(_workMode) : "Подработка";
            Label(new Rect(42, 29, 298, 38), title, 28, Ink, align: TextAnchor.MiddleLeft);
            Coin(new Rect(42, 72, 16, 16));
            Label(new Rect(66, 63, 243, 34), CompactCoins(P.Coins), 17, Ink, align: TextAnchor.MiddleLeft);
            if (Button(WorkBack, "Назад", false, 16))
            {
                BackFromCoinWork();
                return;
            }

            if (_workWon) { DrawWorkReward(); return; }
            if (!_workPlaying) { DrawWorkBoard(); return; }
            Plate(new Rect(25, 182, 430, 498), WorkLinen, 22);
            switch (_workMode)
            {
                case WorkKind.Sequence: DrawSequenceWork(); break;
                case WorkKind.Sort: DrawSortingWork(); break;
                case WorkKind.Packing: DrawPackingWork(); break;
                case WorkKind.Stamp: DrawStampWork(); break;
            }
        }

        static string WorkTitle(WorkKind mode) => mode switch
        {
            WorkKind.Sequence => "Запомни порядок",
            WorkKind.Sort => "Сортировка",
            WorkKind.Packing => "Сбор посылки",
            _ => "Почтовая печать"
        };

        void DrawWorkBoard()
        {
            Plate(new Rect(25, 125, 430, 61), WorkLinen, 16);
            Label(new Rect(39, 133, 402, 44), GuidedWork ? "Выбери подсвеченное задание" : "Выбери работу и получи монеты", 19, Ink, true);
            DrawWorkCard(WorkKind.Sequence, 204, "Повтори подсвеченную последовательность.");
            DrawWorkCard(WorkKind.Sort, 339, "Разложи яйца по образцу.");
            DrawWorkCard(WorkKind.Packing, 474, "Собери нужное количество яиц для посылки.");
            DrawWorkCard(WorkKind.Stamp, 609, "Поверни печать и поставь её ровно.");
        }

        void DrawWorkCard(WorkKind kind, float y, string hint)
        {
            var card = new Rect(25, y, 430, 117);
            bool ready = _game.WorkAvailable(kind);
            if (ready && GuidedWork) Panel(Inset(card, -4), WorkGold, 21);
            Plate(card, ready ? Paper : Hex("E0D7C0"), 17);
            var badge = new Rect(38, y + 16, 76, 77);
            Panel(badge, ready ? Hex("E4E8CA") : Hex("CBC8B2"), 13);
            if (kind == WorkKind.Packing) DrawWorkParcel(Inset(badge, 12));
            else if (kind == WorkKind.Stamp) DrawWorkSeal(badge.center, 27, 0, WorkTeal, true);
            else DrawWorkEgg(badge.center, kind == WorkKind.Sequence ? 0 : 1, 57, kind == WorkKind.Sequence ? -12 : 7);
            Label(new Rect(129, y + 10, 294, 36), WorkTitle(kind), 21, Ink, align: TextAnchor.MiddleLeft);
            Label(new Rect(129, y + 42, 295, 37), ready ? hint : kind is WorkKind.Packing or WorkKind.Stamp
                ? "Откроется после первой серии" : "Сначала заверши текущее задание", 15, Muted, true, TextAnchor.MiddleLeft);
            if (ready)
            {
                Coin(new Rect(132, y + 85, 18, 18));
                Label(new Rect(157, y + 79, 89, 31), $"+{_game.WorkReward(kind)}", 17, WorkTeal, align: TextAnchor.MiddleLeft);
                if (Button(new Rect(333, y + 78, 108, 31), "Начать", true, 15)) BeginCoinWork(kind);
            }
        }

        static Rect SequenceTile(int index) => new Rect(87 + (index % 2) * 162, 311 + (index / 2) * 141, 142, 122);
        static Rect SortingTile(int index) => new Rect(43 + index * 100, 487, 94, 105);

        void DrawSequenceWork()
        {
            float age = Now - _workPreviewAt;
            int beat = Mathf.FloorToInt(age / WorkBeat);
            bool showing = beat >= 0 && beat < WorkTiles;
            float phase = showing ? (age - beat * WorkBeat) / WorkBeat : 0;
            string instruction = WorkPreview ? "Смотри, какие яйца загораются." : "Нажми на яйца в том же порядке.";
            Label(new Rect(51, 229, 378, 49), instruction, 22, Ink, true);
            for (int i = 0; i < WorkTiles; i++)
            {
                var dot = new Rect(196 + i * 26, 278, 12, 12);
                bool lit = WorkPreview ? showing && i <= beat : i < _workStep;
                Panel(dot, lit ? Hex("B2612E") : Hex("D2AE7F"), 6);
            }

            for (int tile = 0; tile < WorkTiles; tile++)
            {
                bool active = showing && _workPattern[beat] == tile && phase < .79f;
                float feedback = tile == _workFlashSlot ? Mathf.Clamp01(1 - (Now - _workFlashAt) / .32f) : 0;
                float pulse = active ? Mathf.Sin(Mathf.Clamp01(phase / .79f) * Mathf.PI) : feedback;
                Rect rect = SequenceTile(tile);
                bool suggested = GuidedWork && !WorkPreview && _workStep < WorkTiles && _workPattern[_workStep] == tile;
                DrawWorkTile(rect, tile, pulse, active || suggested || feedback > 0, feedback > 0 && _workWrong);
                if (active)
                    Label(new Rect(rect.x + 9, rect.y + 5, 24, 27), (beat + 1).ToString(), 17, Ink);

                if (!WorkPreview && GUI.Button(rect, GUIContent.none, GUIStyle.none))
                {
                    _workFlashSlot = tile;
                    _workFlashAt = Now;
                    _workWrong = tile != _workPattern[_workStep];
                    if (_workWrong)
                    {
                        _workStep = 0;
                        _workPreviewAt = Now + .69f;
                    }
                    else if (++_workStep == WorkTiles) { FinishCoinWork(); return; }
                }
            }
            if (!WorkPreview && Button(new Rect(131, 602, 218, 39), "Показать снова", false, 17))
                PlayWorkPreview();
        }

        void DrawSortingWork()
        {
            HandleWorkSorting();
            Label(new Rect(50, 230, 380, 47), "Разложи яйца как на образце.", 22, Ink, true);
            var sample = new Rect(43, 293, 394, 96);
            Panel(sample, Hex("DABE93"), 16, WorkEdge);
            for (int i = 0; i < WorkTiles; i++)
            {
                var at = new Rect(58 + i * 99, 300, 71, 77);
                Image(at, FoilAsset(WorkEggs[_workPattern[i]]));
            }
            Label(new Rect(52, 418, 376, 44), "Перетащи яйцо на нужное место.", 18, Muted, true);

            for (int i = 0; i < WorkTiles; i++)
            {
                Rect tile = SortingTile(i);
                bool over = _workDragFrom >= 0 && tile.Contains(_workDragAt);
                bool placed = !WorkMoving && _workDragFrom < 0 && _workPieces[i] == _workPattern[i];
                Panel(tile, over || placed ? Hex("E1E9C5") : Hex("E6C699"), 15, over || placed ? Hex("829767") : WorkEdge);
                if (i == _workDragFrom || WorkMoving && (i == _workMoveFrom || i == _workMoveTo)) continue;
                DrawWorkEgg(tile.center, _workPieces[i], 69, 0);
            }
            if (WorkMoving)
            {
                float t = Mathf.SmoothStep(0, 1, (Now - _workMoveAt) / WorkSwapDuration);
                Vector2 start = SortingTile(_workMoveFrom).center;
                Vector2 end = SortingTile(_workMoveTo).center;
                var moved = Vector2.Lerp(_workMoveStart, end, t);
                moved.y -= Mathf.Sin(t * Mathf.PI) * 10;
                DrawWorkEgg(moved, _workPieces[_workMoveTo], Mathf.Lerp(77, 69, t), 0);
                if (_workMoveFrom != _workMoveTo)
                {
                    var swapped = Vector2.Lerp(end, start, t);
                    swapped.y += Mathf.Sin(t * Mathf.PI) * 24;
                    DrawWorkEgg(swapped, _workPieces[_workMoveFrom], 69, 0);
                }
            }
            else if (_workDragFrom >= 0)
                DrawWorkEgg(_workDragAt + _workDragOffset, _workPieces[_workDragFrom], 77, 0);
            else if (WorkMatches())
                FinishCoinWork();
        }

        void HandleWorkSorting()
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            if (WorkMoving || _workWon) return;
            var input = Event.current;
            if (_workPointer == 0 && GUIUtility.hotControl == 0 && input.type == EventType.MouseDown && input.button == 0)
            {
                for (int slot = 0; slot < WorkTiles; slot++)
                {
                    Rect tile = SortingTile(slot);
                    if (!tile.Contains(input.mousePosition)) continue;
                    _workDragFrom = slot;
                    _workPointer = GUIUtility.hotControl = control;
                    _workDragAt = input.mousePosition;
                    _workDragOffset = tile.center - _workDragAt;
                    input.Use();
                    return;
                }
            }
            else if (_workPointer != 0 && GUIUtility.hotControl == _workPointer)
            {
                if (input.type == EventType.MouseDrag)
                {
                    _workDragAt = input.mousePosition;
                    input.Use();
                }
                else if (input.type == EventType.MouseUp && input.button == 0)
                {
                    _workDragAt = input.mousePosition;
                    _workMoveFrom = _workMoveTo = _workDragFrom;
                    for (int slot = 0; slot < WorkTiles; slot++)
                        if (SortingTile(slot).Contains(_workDragAt)) _workMoveTo = slot;
                    (_workPieces[_workMoveFrom], _workPieces[_workMoveTo]) =
                        (_workPieces[_workMoveTo], _workPieces[_workMoveFrom]);
                    _workMoveAt = Now;
                    _workMoveStart = _workDragAt + _workDragOffset;
                    _workPointer = GUIUtility.hotControl = 0;
                    _workDragFrom = -1;
                    input.Use();
                }
            }
        }

        void DrawWorkTile(Rect rect, int egg, float pulse, bool lit, bool wrong)
        {
            Panel(rect, lit ? wrong ? Hex("E8AD98") : Hex("F8D78F") : Hex("E8CCA3"), 18, WorkEdge);
            if (lit) Outline(Inset(rect, 4), wrong ? Hex("A85C4E") : WorkGold, 14, 2);
            DrawWorkEgg(rect.center + Vector2.up * 5 * pulse, egg, Mathf.Min(89, rect.height * .98f) + 9 * pulse, 4 * pulse);
        }

        void DrawWorkEgg(Vector2 center, int egg, float size, float lean)
        {
            if (Event.current.type != EventType.Repaint) return;
            var previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(lean, center);
            Image(new Rect(center - Vector2.one * size / 2, Vector2.one * size), FoilAsset(WorkEggs[egg]));
            GUI.matrix = previous;
        }

        void FinishCoinWork()
        {
            if (_workWon) return;
            _workWage = _game.ClaimCoinWorkWage(_workMode);
            if (_workWage <= 0) return;
            _workWon = true;
            _workWonAt = Now;
            Save();
        }

        void DrawWorkReward()
        {
            Plate(new Rect(53, 255, 374, 361), Paper, 26);
            Label(new Rect(75, 275, 330, 54), "Работа готова!", 29, Ink);
            float growth = Mathf.SmoothStep(0, 1, (Now - _workWonAt) / .37f);
            float span = Mathf.Lerp(47, 103, growth);
            Coin(new Rect(new Vector2(240, 410) - Vector2.one * span / 2, Vector2.one * span));
            Label(new Rect(82, 476, 316, 37), _workWage == 1 ? "+1 монета" : $"+{_workWage} монеты", 22, WorkTeal);
            if (Button(new Rect(105, 532, 270, 48), _game.CanOpenWork ? "К заданиям" : "К автомату", true, 20)) BackFromCoinWork();
        }

        void CancelWorkDrag()
        {
            if (_workPointer == 0) return;
            _workPointer = 0;
            _workDragFrom = -1;
            _releasePointer = true;
        }
    }
}
