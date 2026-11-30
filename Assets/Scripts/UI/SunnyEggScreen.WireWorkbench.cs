using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        const float WireFaceDuration = .44f, WireRunDelay = .58f, WireReleaseDuration = 1.43f;
        static readonly string[] WireSteps = { "Вставь ключ", "Поставь катушку", "Подключи провод", "Заведи жучка" };
        static readonly Quaternion WireFront = Quaternion.Euler(-11, -65, 3);
        float _wireRunAt = -10, _wireDegrees, _wirePointerAngle, _wireCrankSign = 1;
        Quaternion _wireTurnFrom;
        bool _wireRunSoundPlayed;
        int _wireTooth;
        AudioSource _wireAudio;
        float WireRunProgress => _wireRunAt < 0 ? 0 : Mathf.InverseLerp(WireRunDelay, WireReleaseDuration, Now - _wireRunAt);

        void DrawWireWorkbench(int toy, bool ultra, int index, AssemblyStep step, bool ready)
        {
            StartSpatialWorkbench(toy);
            if (index != _spatialStep)
            {
                bool firstView = _spatialStep < 0;
                _spatialStep = index;
                _spatialHeld = 0;
                _spatialRotateMode = false;
                _spatialSnapAt = _wireRunAt = -10;
                _wireDegrees = 0;
                _wireTooth = 0;
                var view = step.Motion switch
                {
                    AssemblyMotion.RouteWire => Quaternion.Euler(-24, -16, -5),
                    AssemblyMotion.WindKey => Quaternion.Euler(-14, 51, -5),
                    _ => step.Part == 2 ? Quaternion.Euler(-22, 51, -8) : Quaternion.Euler(-46, 13, -5)
                };
                if (firstView) _spatialOrbit = view;
                else
                {
                    _spatialFocusFrom = _spatialOrbit;
                    _spatialFocusTo = view;
                    _spatialFocusAt = Now;
                }
            }
            UpdateSpatialFocus();
            if (UpdateWireCelebration()) return;

            DrawWireBenchSurface(step.Motion);
            PoseSpatialWorkbench(toy, ultra, index, step);
            if (ready && _wireRunAt < 0 && _spatialSnapAt < 0)
            {
                if (step.Motion == AssemblyMotion.Insert) HandleSpatialInput(toy, ultra, index, step);
                else HandleWireAction(toy, ultra, index, step);
            }
            if (_game.Unwrapping != UnwrapStage.Assembly || AdvanceSpatialSnap(step)) return;

            if (Event.current.type == EventType.Repaint)
            {
                Vector2 ground = _toyPreview.WireGroundContact();
                DrawToyShadow(new Rect(ground.x - 106, ground.y - 8, 212, 25), new Vector2(.5f, .73f));
                if (step.Motion == AssemblyMotion.Insert)
                {
                    for (int part = 1; part <= 2; part++)
                    {
                        if (_spatialPoses[part].Seated || _spatialHeld == part) continue;
                        Vector2 at = LoosePartCenter(toy, part);
                        DrawToyShadow(new Rect(at.x - 46, at.y + 34, 92, 13), new Vector2(.5f, .7f));
                    }
                }
                Texture view = _toyPreview.RenderSpatialAssembly();
                if (view != null) GUI.DrawTexture(WorkbenchViewport, view, ScaleMode.StretchToFill, true);
                if (index == 0)
                {
                    var baseTag = new Rect(159, Mathf.Clamp(ground.y + 12, 492, 521), 162, 29);
                    Panel(baseTag, Hex("34473E"), 9);
                    Label(baseTag, "Корпус на столе", 15, Hex("F7E5BB"));
                }
                if (step.Motion == AssemblyMotion.Insert) DrawWirePartLabels(toy, step.Part);
                DrawWireInstructionScroll(toy, ultra, index);
            }
            DrawWireInstruction(index, step);
        }

        void DrawWireBenchSurface(AssemblyMotion motion)
        {
            Fill(new Rect(0, 0, W, H), Hex("A76D44"));
            Image(new Rect(0, 0, W, H), "Assembly/workbench", ScaleMode.ScaleAndCrop);
            var title = new Rect(30, 24, 420, 57);
            Plate(title, Cream, 23);
            Label(title, "Жучок Катушка", 32, Ink);
            if (motion == AssemblyMotion.Insert)
                Panel(PartsPile, new Color(.075f,.12f,.08f,.41f), 22, new Color(.77f,.68f,.48f,.49f));
        }

        void DrawWireInstructionScroll(int toy, bool ultra, int index)
        {
            const float paperWidth = 422, paperHeight = 121;
            float unfurl = Mathf.SmoothStep(0, 1, (Now - _workbenchEnteredAt - CapsuleAssemblyHandoff) / .47f);
            float shown = Mathf.Lerp(16, paperWidth, unfurl);
            var paper = new Rect(29, 96, shown, paperHeight);
            Panel(new Rect(paper.x + 3, paper.y + 6, shown, paperHeight), new Color(.18f,.10f,.03f,.38f), 13);
            GUI.BeginGroup(paper);
            Panel(new Rect(4, 2, paperWidth - 8, paperHeight - 4), Hex("F6E5BC"), 8, Hex("D0A46F"));
            Label(new Rect(19, 5, paperWidth - 38, 21), "Порядок сборки", 15, Hex("76532D"), align: TextAnchor.MiddleLeft);
            Fill(new Rect(19, 28, paperWidth - 38, 1), Hex("D2AE78"));
            for (int slot = 0; slot < WireSteps.Length; slot++)
            {
                var cell = new Rect(17 + slot * 98, 33, 94, 78);
                if (slot == index) Panel(cell, Hex("E0E6C1"), 7, Hex("B2BD93"));
                if (slot > 0) Fill(new Rect(cell.x - 2, 43, 1, 60), Hex("DDC293"));
                Label(new Rect(cell.x + 4, cell.y + 2, 17, 19), slot < index ? "✓" : (slot + 1).ToString(), 13, Hex("6B572E"));
                DrawWireScrollFigure(toy, ultra, slot, new Rect(cell.x + 18, cell.y + 6, 70, 44));
                Label(new Rect(cell.x + 3, cell.y + 50, 88, 25), WireSteps[slot], 14, Ink, true);
            }
            GUI.EndGroup();
            DrawPaperRoll(paper.x + 2, paper.y - 2, paperHeight + 4);
            DrawPaperRoll(paper.xMax - 11, paper.y - 2, paperHeight + 4);
        }

        void DrawWireScrollFigure(int toy, bool ultra, int slot, Rect view)
        {
            if (slot < 2)
            {
                int part = slot == 0 ? 2 : 1;
                var loose = new Rect(view.x, view.y + 5, 24, 34);
                DrawWorkbenchPiece(part, WorkbenchInstructionPiece(part, loose));
                Label(new Rect(view.x + 23, view.y + 11, 13, 20), "›", 16, Hex("96703C"));
                DrawWorkbenchDiagram(toy, ultra, slot + 1, new Rect(view.x + 36, view.y + 2, 33, 40));
                return;
            }
            if (slot != 2)
            {
                var key = new Rect(view.x + 6, view.y + 2, 43, view.height - 3);
                DrawWorkbenchPiece(2, WorkbenchInstructionPiece(2, key));
                Label(new Rect(view.xMax - 24, view.y, 25, 30), "↻", 23, Hex("96703C"));
                return;
            }
            Vector2 from = new Vector2(view.x + 7, view.center.y + 10);
            Vector2 end = from + new Vector2(27, -13);
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f;
                Vector2 dot = from + new Vector2(27 * t, -13 * Mathf.SmoothStep(0, 1, t));
                Panel(new Rect(dot.x - 1.5f, dot.y - 1.5f, 3, 3), Hex("A76C42"), 1.5f);
            }
            Panel(new Rect(end.x - 2, end.y - 4, 8, 8), Hex("70BCA9"), 3, Hex("50746B"));
            Panel(new Rect(end.x + 11, end.y - 9, 17, 17), Hex("70BCA9"), 8, Hex("9D7242"));
            Panel(new Rect(end.x + 16, end.y - 4, 7, 7), Hex("324A42"), 3);
        }

        void DrawPaperRoll(float x, float y, float height)
        {
            Panel(new Rect(x, y, 11, height), Hex("C8A46A"), 5);
            Panel(new Rect(x + 2, y + 2, 5, height - 4), Hex("FFECC5"), 2);
            Panel(new Rect(x + 1, y + height - 7, 9, 7), Hex("AB814C"), 4);
        }

        void DrawWirePartLabels(int toy, int needed)
        {
            for (int part = 1; part <= 2; part++)
            {
                if (_spatialPoses[part].Seated || _spatialHeld == part) continue;
                float x = LoosePartCenter(toy, part).x;
                var area = new Rect(x - 52, 655, 104, 25);
                if (part == needed) Panel(area, Hex("F1D8A9"), 9);
                Label(area, part == 1 ? "Катушка" : "Ключ", 15, part == needed ? Ink : Cream);
            }
        }

        void DrawWireInstruction(int index, AssemblyStep step)
        {
            var card = new Rect(53, 706, 374, 90);
            Plate(card, Cream, 16);
            string title = index switch { 0 => "Установи ключ", 1 => "Установи катушку", 2 => "Подключи провод", _ => "Заведи жучка" };
            string gesture = index switch
            {
                0 => "Ключ входит в гнездо сзади.",
                1 => "Катушка садится на крепление сверху.",
                2 => "Возьми свободный наконечник катушки.",
                _ => _wireRunAt < 0 ? "Возьми ключ за ушко и крути по часовой." : "Пружина заведена."
            };
            if (_spatialFit.Ready && step.Motion == AssemblyMotion.Insert) gesture = "Отпусти деталь.";
            Label(new Rect(71, 714, 338, 31), title, 22, Ink);
            Label(new Rect(71, 747, 338, 32), gesture, 16, Ink, true);
            if (step.Motion == AssemblyMotion.WindKey)
            {
                Panel(new Rect(76, 781, 328, 4), Hex("D7C5A2"), 2);
                if (_wireDegrees > 0) Panel(new Rect(76, 781, Mathf.Max(2, _wireDegrees / 360 * 328), 4), Hex("69A77F"), 2);
            }
            if (_spatialHeld > 0 && _spatialSnapAt < 0)
            {
                var controls = new Rect(50, 805, 380, 33);
                Panel(controls, Hex("3F4D3D"), 13);
                Label(controls, "ПКМ · поворот детали   Перетяни коврик · поворот корпуса", 14, Cream, true);
            }
        }

        void HandleWireAction(int toy, bool ultra, int index, AssemblyStep step)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            var input = Event.current;
            Vector2 pointer = input.mousePosition;
            if (input.type == EventType.MouseDown && input.button == 0 && GUIUtility.hotControl == 0 && SpatialInteraction.Contains(pointer))
            {
                _spatialGesture = BenchGesture.Orbit;
                if (step.Motion == AssemblyMotion.RouteWire && (pointer - _toyPreview.WireTipScreen).sqrMagnitude <= 32 * 32)
                    _spatialGesture = BenchGesture.RouteWire;
                if (step.Motion == AssemblyMotion.WindKey && _toyPreview.SocketGuide(2).Visible &&
                    _toyPreview.HitSpatialPart(2, pointer) && _toyPreview.WireKeyAngle(pointer, out _wirePointerAngle, out _wireCrankSign))
                    _spatialGesture = BenchGesture.WindKey;
                _spatialControl = GUIUtility.hotControl = control;
                _spatialPointer = pointer;
                _spatialDragPivot = _toyPreview.SpatialPartCenter(0);
                _spatialFocusAt = -10;
                input.Use();
                return;
            }
            if (_spatialControl != control || GUIUtility.hotControl != control ||
                (input.type != EventType.MouseDrag && (input.type != EventType.MouseUp || input.button != 0))) return;

            bool released = input.type == EventType.MouseUp;
            if (_spatialGesture == BenchGesture.Orbit)
                _spatialOrbit = ToyPreviewStage.DragSpatial(_spatialOrbit, _spatialPointer, pointer, _spatialDragPivot, 146);
            else if (_spatialGesture == BenchGesture.WindKey && _toyPreview.WireKeyAngle(pointer, out float angle, out _))
            {
                float delta = Mathf.DeltaAngle(_wirePointerAngle, angle);
                _wireDegrees = Mathf.Clamp(_wireDegrees + Mathf.Clamp(delta * _wireCrankSign, -55, 55), 0, 360);
                _wirePointerAngle = angle;
                int tooth = Mathf.FloorToInt(_wireDegrees / 45);
                if (tooth > _wireTooth) PlayWireSound("ratchet");
                _wireTooth = tooth;
                if (_wireDegrees >= 354)
                {
                    _wireRunAt = Now;
                    _wireTurnFrom = _spatialOrbit;
                    _wireRunSoundPlayed = false;
                    released = true;
                }
            }
            _spatialPointer = pointer;
            PoseSpatialWorkbench(toy, ultra, index, step);
            if (released)
            {
                bool connected = _spatialGesture == BenchGesture.RouteWire && _toyPreview.CanAttachWire(pointer);
                ResetSpatialInput();
                if (connected)
                {
                    PlayWireSound("seat");
                    FinishSpatialStep(step.Motion);
                }
            }
            input.Use();
        }

        bool UpdateWireCelebration()
        {
            if (_wireRunAt < 0) return false;
            float elapsed = Now - _wireRunAt;
            _spatialOrbit = Quaternion.Slerp(_wireTurnFrom, WireFront, Mathf.SmoothStep(0, 1, elapsed / WireFaceDuration));
            if (elapsed >= WireRunDelay && !_wireRunSoundPlayed)
            {
                PlayWireSound("run");
                _wireRunSoundPlayed = true;
            }
            if (elapsed < WireReleaseDuration) return false;
            FinishSpatialStep(AssemblyMotion.WindKey);
            return true;
        }

        void PlayWireSound(string effect)
        {
            var clip = Resources.Load<AudioClip>("Sunny/Assembly/Sounds/" + effect);
            if (clip == null) return;
            if (_wireAudio == null) _wireAudio = gameObject.AddComponent<AudioSource>();
            _wireAudio.PlayOneShot(clip, effect == "ratchet" ? .28f : .38f);
        }
    }
}
