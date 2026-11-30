using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        static readonly Rect UnwrapArt = new Rect(75, 229, 330, 330);
        int _unwrapPointerControl;
        Vector2 _unwrapPress;
        Vector2 _previousUnwrapPointer;

        void OpeningWindow()
        {
            Fill(new Rect(0, 0, W, H), new Color(.23f, .16f, .12f, .63f));
            if (_game.Unwrapping == UnwrapStage.Reward && Now - _rewardRevealAt >= CapsuleRevealDuration)
            {
                DrawToyViewer(P.PendingToy, true);
                return;
            }
            if (_game.Unwrapping == UnwrapStage.Assembly &&
                Now - _workbenchEnteredAt >= CapsuleAssemblyHandoff)
            {
                DrawWorkbench();
                return;
            }
            if (_game.Unwrapping == UnwrapStage.Reward && _workbenchFinishedAt > -1 &&
                Now - _workbenchFinishedAt < CapsuleRevealDuration)
            {
                DrawWorkbench(finished: true);
                return;
            }
            Plate(new Rect(17, 150, 446, 550), Cream, 32);
            HandleUnwrapPointer();
            switch (_game.Unwrapping)
            {
                case UnwrapStage.Foil:
                    Label(new Rect(40, 178, 400, 56), "Сними фольгу", 32, Ink);
                    DrawFoil();
                    DrawUnwrapHint("Веди ползунок по пунктиру вокруг яйца");
                    if (_game.QuickUnwrapAvailable &&
                        Button(new Rect(113, 718, 254, 47), "Открыть ключом", true, 19) &&
                        _game.QuickUnwrap())
                    {
                        CancelUnwrapGesture();
                        _rewardRevealAt = Now;
                        Save();
                    }
                    break;
                case UnwrapStage.Chocolate:
                    Label(new Rect(40, 178, 400, 56), "Разбей шоколад", 32, Ink);
                    DrawChocolate();
                    DrawLastFoilFold();
                    DrawUnwrapHint($"Кликай по яйцу · {P.PendingUnwrapProgress} из {EggGame.ChocolateHits}");
                    break;
                case UnwrapStage.Capsule:
                    Label(new Rect(40, 178, 400, 56), "Разъедини капсулу", 32, Ink);
                    DrawCapsule();
                    int removed = P.PendingUnwrapProgress;
                    string hint = removed == EggGame.CapsuleTop ? "Потяни нижнюю половинку вниз"
                        : removed == EggGame.CapsuleBottom ? "Потяни верхнюю половинку вверх"
                        : "Потяни верхнюю половинку вверх, а нижнюю вниз";
                    DrawUnwrapHint(hint);
                    break;
                case UnwrapStage.Assembly:
                    Label(new Rect(40, 178, 400, 56), "Детали игрушки", 32, Ink);
                    DrawCapsule();
                    break;
                default:
                    DrawCapsuleRewardArt(P.PendingToy);
                    Label(new Rect(40, 188, 400, 65), EggGame.ToyNames[P.PendingToy], 33, Ink);
                    break;
            }
        }

        void DrawUnwrapHint(string hint)
        {
            int stage = (int)_game.Unwrapping;
            for (int i = 0; i < 3; i++)
                Panel(new Rect(214 + i * 20, 562, 11, 11), i <= stage ? Coral : Hex("D9BDA0"), 5.5f);
            var message = new Rect(48, 592, 384, 66);
            Panel(message, Hex("EAD9C2"), 21);
            Label(Inset(message, 8), hint, 22, Ink, true);
        }

        void HandleUnwrapPointer()
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            var input = Event.current;
            if (_game.Unwrapping is UnwrapStage.Reward or UnwrapStage.Assembly || Now - _stepAt < .16f) return;
            Vector2 pointer = input.mousePosition;

            if (input.type == EventType.MouseDown && input.button == 0 && GUIUtility.hotControl == 0)
            {
                if (!CanStartUnwrap(pointer)) return;
                GUIUtility.hotControl = control;
                _unwrapPointerControl = control;
                _unwrapPress = _previousUnwrapPointer = pointer;
                input.Use();
            }
            else if (_unwrapPointerControl == control && GUIUtility.hotControl == control &&
                (input.type == EventType.MouseDrag || (input.type == EventType.MouseUp && input.button == 0)))
            {
                bool released = input.type == EventType.MouseUp;
                if (_game.Unwrapping == UnwrapStage.Foil) FollowFoil(pointer);
                else if (_game.Unwrapping == UnwrapStage.Capsule)
                    HandleCapsulePull(pointer, released);
                else if (released && (pointer - _unwrapPress).sqrMagnitude < 30 * 30 &&
                    _game.HitChocolate(_chocolatePress))
                {
                    RecordChocolateHit();
                    UnwrapChanged(UnwrapStage.Chocolate);
                }

                if (released)
                {
                    GUIUtility.hotControl = 0;
                    ResetUnwrapPointer();
                }
                input.Use();
            }
        }

        bool CanStartUnwrap(Vector2 pointer)
        {
            switch (_game.Unwrapping)
            {
                case UnwrapStage.Foil:
                    return (pointer - FoilPosition(P.PendingFoilPeel * (FoilSeam.Length - 1))).sqrMagnitude <=
                        FoilTouchRadius * FoilTouchRadius;
                case UnwrapStage.Chocolate:
                    _chocolatePress = ChocolatePosition(pointer);
                    return HitsChocolate(_chocolatePress);
                case UnwrapStage.Capsule:
                    return TryGrabCapsule(pointer);
                default:
                    return false;
            }
        }

        void UnwrapChanged(UnwrapStage previousStage)
        {
            if (_game.Unwrapping != previousStage)
            {
                _stepAt = Now;
                if (previousStage == UnwrapStage.Foil)
                {
                    _foilExitAt = Now;
                    _foilExitFrom = Mathf.Clamp01(_shownPeel);
                }
                if (_game.Unwrapping == UnwrapStage.Capsule) ResetCapsulePresentation();
                if (_game.Unwrapping == UnwrapStage.Assembly) BeginWorkbench();
                if (_game.Unwrapping == UnwrapStage.Reward)
                {
                    CloseToyViewer();
                    _rewardRevealAt = Now;
                    _workbenchFinishedAt = previousStage == UnwrapStage.Assembly ? _rewardRevealAt : -10;
                }
                CancelUnwrapGesture();
                Save();
            }
            else if (!PracticingAssembly && !_dirty)
            {
                _dirty = true;
                _saveAt = Now + .25f;
            }
        }

        void CancelUnwrapGesture()
        {
            CancelWorkbenchGesture();
            if (_unwrapPointerControl != 0) _releasePointer = true;
            ResetUnwrapPointer();
        }

        void ResetUnwrapPointer()
        {
            _unwrapPointerControl = 0;
            _capsuleHalf = 0;
            _capsuleTravel = 0;
        }

        static void UnwrapStroke(Vector2 start, Vector2 end, Color color, float thickness)
        {
            Vector2 edge = end - start;
            var matrix = GUI.matrix;
            float angle = Mathf.Atan2(edge.y, edge.x) * Mathf.Rad2Deg;
            GUI.matrix = matrix * Matrix4x4.TRS(start, Quaternion.AngleAxis(angle, Vector3.forward),
                Vector3.one) * Matrix4x4.Translate(-start);
            Panel(new Rect(start.x - 1, start.y - thickness / 2, edge.magnitude + 2, thickness), color, thickness / 2);
            GUI.matrix = matrix;
        }
    }
}

